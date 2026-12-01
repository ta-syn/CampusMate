using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Infrastructure;

namespace CampusMate.Services;

/// <summary>
/// AES-256-GCM user-scoped encrypted credential store kept cleanly alongside the workspace folder
/// with restricted owner permissions (0600 on Unix) so secrets never touch plaintext JSON prefs or SQLite.
/// </summary>
public sealed class SecureCredentialStore : ISecureCredentialStore, IDisposable
{
    private const string MagicPrefix = "CMSEC1:";
    private static readonly JsonSerializerOptions IndentedJsonOptions = new() { WriteIndented = true };
    private readonly string _secretsFilePath;
    private readonly string _keyFilePath;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _disposed;

    public SecureCredentialStore(IDatabasePathProvider databasePathProvider)
    {
        ArgumentNullException.ThrowIfNull(databasePathProvider);
        var dir = databasePathProvider.DatabaseDirectory;
        _secretsFilePath = Path.Combine(dir, $"{Path.GetFileName(databasePathProvider.DatabaseFilePath)}.secrets.json");
        _keyFilePath = Path.Combine(dir, $"{Path.GetFileName(databasePathProvider.DatabaseFilePath)}.keystore");
    }

    public async Task SaveSecretAsync(string keyName, string? secretValue, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(keyName);
        if (string.IsNullOrWhiteSpace(secretValue))
        {
            await DeleteSecretAsync(keyName, cancellationToken).ConfigureAwait(false);
            return;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var dict = await ReadAllUnsafeAsync(cancellationToken).ConfigureAwait(false);
            var key = await GetOrCreateMasterKeyUnsafeAsync(cancellationToken).ConfigureAwait(false);
            dict[keyName.Trim()] = EncryptString(secretValue.Trim(), key);
            await WriteAllUnsafeAsync(dict, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<string?> LoadSecretAsync(string keyName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(keyName);

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var dict = await ReadAllUnsafeAsync(cancellationToken).ConfigureAwait(false);
            if (!dict.TryGetValue(keyName.Trim(), out var cipher) || string.IsNullOrWhiteSpace(cipher))
            {
                return null;
            }

            var key = await GetOrCreateMasterKeyUnsafeAsync(cancellationToken).ConfigureAwait(false);
            return DecryptString(cipher, key);
        }
        catch
        {
            return null;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task DeleteSecretAsync(string keyName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(keyName);

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var dict = await ReadAllUnsafeAsync(cancellationToken).ConfigureAwait(false);
            if (dict.Remove(keyName.Trim()))
            {
                await WriteAllUnsafeAsync(dict, cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<Dictionary<string, string>> ReadAllUnsafeAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_secretsFilePath))
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }

        var json = await File.ReadAllTextAsync(_secretsFilePath, cancellationToken).ConfigureAwait(false);
        return JsonSerializer.Deserialize<Dictionary<string, string>>(json)
            ?? new Dictionary<string, string>(StringComparer.Ordinal);
    }

    private async Task WriteAllUnsafeAsync(Dictionary<string, string> dict, CancellationToken cancellationToken)
    {
        var dir = Path.GetDirectoryName(_secretsFilePath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var json = JsonSerializer.Serialize(dict, IndentedJsonOptions);
        var tmp = $"{_secretsFilePath}.{Guid.NewGuid():N}.tmp";
        await File.WriteAllTextAsync(tmp, json, cancellationToken).ConfigureAwait(false);
        RestrictOwnerOnlyPermissions(tmp);
        File.Move(tmp, _secretsFilePath, overwrite: true);
    }

    private async Task<byte[]> GetOrCreateMasterKeyUnsafeAsync(CancellationToken cancellationToken)
    {
        var dir = Path.GetDirectoryName(_keyFilePath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        if (File.Exists(_keyFilePath))
        {
            var existing = await File.ReadAllBytesAsync(_keyFilePath, cancellationToken).ConfigureAwait(false);
            if (existing.Length == 32)
            {
                return existing;
            }
        }

        var masterKey = RandomNumberGenerator.GetBytes(32);
        var tmp = $"{_keyFilePath}.{Guid.NewGuid():N}.tmp";
        await File.WriteAllBytesAsync(tmp, masterKey, cancellationToken).ConfigureAwait(false);
        RestrictOwnerOnlyPermissions(tmp);
        File.Move(tmp, _keyFilePath, overwrite: true);
        return masterKey;
    }

    private static string EncryptString(string plaintext, byte[] key)
    {
        var plainBytes = Encoding.UTF8.GetBytes(plaintext);
        var nonce = RandomNumberGenerator.GetBytes(12);
        var cipher = new byte[plainBytes.Length];
        var tag = new byte[16];

        using var aes = new AesGcm(key, 16);
        aes.Encrypt(nonce, plainBytes, cipher, tag);

        var combined = new byte[12 + 16 + cipher.Length];
        Buffer.BlockCopy(nonce, 0, combined, 0, 12);
        Buffer.BlockCopy(tag, 0, combined, 12, 16);
        Buffer.BlockCopy(cipher, 0, combined, 28, cipher.Length);
        return MagicPrefix + Convert.ToBase64String(combined);
    }

    private static string? DecryptString(string encoded, byte[] key)
    {
        if (!encoded.StartsWith(MagicPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        var raw = Convert.FromBase64String(encoded[MagicPrefix.Length..]);
        if (raw.Length < 28)
        {
            return null;
        }

        var nonce = raw.AsSpan(0, 12);
        var tag = raw.AsSpan(12, 16);
        var cipher = raw.AsSpan(28);
        var plain = new byte[cipher.Length];

        using var aes = new AesGcm(key, 16);
        aes.Decrypt(nonce, cipher, tag, plain);
        return Encoding.UTF8.GetString(plain);
    }

    private static void RestrictOwnerOnlyPermissions(string path) =>
        FileSecurityHelper.RestrictOwnerOnlyPermissions(path);

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _gate.Dispose();
    }
}
