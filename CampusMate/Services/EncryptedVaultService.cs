using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Cross-platform AES-256-GCM + PBKDF2-SHA256 (600,000 iterations) encrypted snapshot engine
/// wrapping WAL-safe SQLite backups into authenticated `.cmvault` containers.
/// </summary>
public sealed class EncryptedVaultService : IEncryptedVaultService
{
    private const int SaltBytes = 16;
    private const int NonceBytes = 12;
    private const int TagBytes = 16;
    private const int KeyBytes = 32;
    private const int Pbkdf2Iterations = 600_000;
    private static readonly byte[] VaultMagic = Encoding.ASCII.GetBytes("CMVAULT1");

    private readonly IDatabaseBackupService _backupService;

    public EncryptedVaultService(IDatabaseBackupService backupService)
    {
        ArgumentNullException.ThrowIfNull(backupService);
        _backupService = backupService;
    }

    public async Task<EncryptedVaultSummary> ExportEncryptedVaultAsync(
        string destinationVaultPath,
        string passphrase,
        CancellationToken cancellationToken = default)
    {
        ValidateInputs(destinationVaultPath, passphrase, requireMinimumPassphrase: true);

        var fullVaultPath = Path.GetFullPath(destinationVaultPath.Trim());
        var destDir = Path.GetDirectoryName(fullVaultPath);
        if (!string.IsNullOrWhiteSpace(destDir))
        {
            Directory.CreateDirectory(destDir);
        }

        var tempDbPath = Path.Combine(Path.GetTempPath(), $"cm_vault_export_{Guid.NewGuid():N}.db");
        var tempOutPath = $"{fullVaultPath}.{Guid.NewGuid():N}.tmp";

        try
        {
            await _backupService.ExportBackupAsync(tempDbPath, cancellationToken).ConfigureAwait(false);
            var plainSqliteBytes = await File.ReadAllBytesAsync(tempDbPath, cancellationToken).ConfigureAwait(false);

            var salt = RandomNumberGenerator.GetBytes(SaltBytes);
            var nonce = RandomNumberGenerator.GetBytes(NonceBytes);
            var key = DeriveKey(passphrase, salt);
            var cipherBytes = new byte[plainSqliteBytes.Length];
            var tag = new byte[TagBytes];

            try
            {
                using var aes = new AesGcm(key, TagBytes);
                aes.Encrypt(nonce, plainSqliteBytes, cipherBytes, tag, VaultMagic);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
                CryptographicOperations.ZeroMemory(plainSqliteBytes);
            }

            await using (var fs = new FileStream(tempOutPath, FileMode.Create, FileAccess.Write, FileShare.None, 65536, useAsync: true))
            {
                await fs.WriteAsync(VaultMagic, cancellationToken).ConfigureAwait(false);
                await fs.WriteAsync(salt, cancellationToken).ConfigureAwait(false);
                await fs.WriteAsync(nonce, cancellationToken).ConfigureAwait(false);
                await fs.WriteAsync(tag, cancellationToken).ConfigureAwait(false);
                await fs.WriteAsync(cipherBytes, cancellationToken).ConfigureAwait(false);
            }

            File.Move(tempOutPath, fullVaultPath, overwrite: true);
            var len = new FileInfo(fullVaultPath).Length;
            return new EncryptedVaultSummary(fullVaultPath, len, DateTimeOffset.UtcNow);
        }
        finally
        {
            DeleteQuietly(tempDbPath);
            DeleteQuietly(tempOutPath);
        }
    }

    public async Task<DatabaseRestoreSummary> ImportEncryptedVaultAsync(
        string sourceVaultPath,
        string passphrase,
        CancellationToken cancellationToken = default)
    {
        ValidateInputs(sourceVaultPath, passphrase, requireMinimumPassphrase: false);

        var fullVaultPath = Path.GetFullPath(sourceVaultPath.Trim());
        if (!File.Exists(fullVaultPath))
        {
            throw new InputValidationException("The selected encrypted .cmvault file could not be found.");
        }

        var headerLen = VaultMagic.Length + SaltBytes + NonceBytes + TagBytes;
        var allBytes = await File.ReadAllBytesAsync(fullVaultPath, cancellationToken).ConfigureAwait(false);
        if (allBytes.Length <= headerLen + 32)
        {
            throw new InputValidationException("The selected file is too small or is not a valid CampusMate .cmvault archive.");
        }

        if (!allBytes.AsSpan(0, VaultMagic.Length).SequenceEqual(VaultMagic))
        {
            throw new InputValidationException("Unrecognized vault format. Choose an authentic .cmvault file exported by CampusMate.");
        }

        var offset = VaultMagic.Length;
        var salt = allBytes.AsSpan(offset, SaltBytes).ToArray();
        offset += SaltBytes;
        var nonce = allBytes.AsSpan(offset, NonceBytes);
        offset += NonceBytes;
        var tag = allBytes.AsSpan(offset, TagBytes);
        offset += TagBytes;
        var cipher = allBytes.AsSpan(offset);

        var key = DeriveKey(passphrase, salt);
        var plaintext = new byte[cipher.Length];
        var tempDbPath = Path.Combine(Path.GetTempPath(), $"cm_vault_import_{Guid.NewGuid():N}.db");

        try
        {
            try
            {
                using var aes = new AesGcm(key, TagBytes);
                aes.Decrypt(nonce, cipher, tag, plaintext, VaultMagic);
            }
            catch (CryptographicException)
            {
                throw new InputValidationException("Incorrect vault passphrase or corrupted .cmvault file.");
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
            }

            await File.WriteAllBytesAsync(tempDbPath, plaintext, cancellationToken).ConfigureAwait(false);
            CryptographicOperations.ZeroMemory(plaintext);

            return await _backupService.RestoreBackupAsync(tempDbPath, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
            DeleteQuietly(tempDbPath);
        }
    }

    private static byte[] DeriveKey(string passphrase, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(passphrase),
            salt,
            Pbkdf2Iterations,
            HashAlgorithmName.SHA256,
            KeyBytes);

    private static void ValidateInputs(string path, string passphrase, bool requireMinimumPassphrase)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new InputValidationException("Choose a valid .cmvault file path.");
        }

        if (string.IsNullOrEmpty(passphrase))
        {
            throw new InputValidationException("Enter a vault encryption passphrase.");
        }

        if (requireMinimumPassphrase && passphrase.Length < 8)
        {
            throw new InputValidationException("Vault passphrase must be at least 8 characters long.");
        }
    }

    private static void DeleteQuietly(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Ignore temp cleanup failure.
        }
    }
}
