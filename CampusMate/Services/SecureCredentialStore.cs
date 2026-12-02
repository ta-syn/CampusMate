using System;
using System.Collections.Generic;
using System.Diagnostics;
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
/// with restricted owner permissions (0600 on Unix / owner-only ACL on Windows) so secrets never touch plaintext JSON prefs or SQLite.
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
        byte[]? key = null;
        try
        {
            var normalizedKeyName = keyName.Trim();
            var dict = await ReadAllUnsafeAsync(cancellationToken).ConfigureAwait(false);
            key = await GetOrCreateMasterKeyUnsafeAsync(cancellationToken).ConfigureAwait(false);
            dict[normalizedKeyName] = EncryptString(secretValue.Trim(), key, Encoding.UTF8.GetBytes(normalizedKeyName));
            await WriteAllUnsafeAsync(dict, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            if (key is not null)
            {
                CryptographicOperations.ZeroMemory(key);
            }

            _gate.Release();
        }
    }

    public async Task<string?> LoadSecretAsync(string keyName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(keyName);

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        byte[]? key = null;
        try
        {
            var normalizedKeyName = keyName.Trim();
            var dict = await ReadAllUnsafeAsync(cancellationToken).ConfigureAwait(false);
            if (!dict.TryGetValue(normalizedKeyName, out var cipher) || string.IsNullOrWhiteSpace(cipher))
            {
                return null;
            }

            key = await GetOrCreateMasterKeyUnsafeAsync(cancellationToken).ConfigureAwait(false);
            return DecryptString(cipher, key, Encoding.UTF8.GetBytes(normalizedKeyName));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException or IOException or JsonException or InvalidOperationException)
        {
            Trace.TraceWarning($"SecureCredentialStore.LoadSecretAsync('{keyName}') failed: {ex.Message}");
            return null;
        }
        finally
        {
            if (key is not null)
            {
                CryptographicOperations.ZeroMemory(key);
            }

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
        await FileSecurityHelper.WriteAllTextRestrictedAsync(tmp, json, cancellationToken).ConfigureAwait(false);
        File.Move(tmp, _secretsFilePath, overwrite: true);
        FileSecurityHelper.RestrictOwnerOnlyPermissions(_secretsFilePath);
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

            CryptographicOperations.ZeroMemory(existing);
            throw new InvalidOperationException(
                $"Corrupt keystore file '{Path.GetFileName(_keyFilePath)}' (expected 32 bytes, got {existing.Length}).");
        }

        var masterKey = RandomNumberGenerator.GetBytes(32);
        var tmp = $"{_keyFilePath}.{Guid.NewGuid():N}.tmp";
        await FileSecurityHelper.WriteAllBytesRestrictedAsync(tmp, masterKey, cancellationToken).ConfigureAwait(false);
        File.Move(tmp, _keyFilePath, overwrite: true);
        FileSecurityHelper.RestrictOwnerOnlyPermissions(_keyFilePath);
        return masterKey;
    }

    private static string EncryptString(string plaintext, byte[] key, byte[] associatedData)
    {
        var plainBytes = Encoding.UTF8.GetBytes(plaintext);
        var nonce = RandomNumberGenerator.GetBytes(12);
        var cipher = new byte[plainBytes.Length];
        var tag = new byte[16];

        try
        {
            using var aes = new AesGcm(key, 16);
            aes.Encrypt(nonce, plainBytes, cipher, tag, associatedData);

            var combined = new byte[12 + 16 + cipher.Length];
            Buffer.BlockCopy(nonce, 0, combined, 0, 12);
            Buffer.BlockCopy(tag, 0, combined, 12, 16);
            Buffer.BlockCopy(cipher, 0, combined, 28, cipher.Length);
            return MagicPrefix + Convert.ToBase64String(combined);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plainBytes);
        }
    }

    private static string? DecryptString(string encoded, byte[] key, byte[] associatedData)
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

        try
        {
            using var aes = new AesGcm(key, 16);
            try
            {
                aes.Decrypt(nonce, cipher, tag, plain, associatedData);
            }
            catch (CryptographicException)
            {
                // Backward-compatible fallback for secrets stored prior to key-name AAD binding.
                aes.Decrypt(nonce, cipher, tag, plain);
            }

            return Encoding.UTF8.GetString(plain);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
        }
    }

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
