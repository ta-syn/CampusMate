using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace CampusMate.Services;

/// <summary>
/// Cryptographically hashes and verifies offline student passwords and recovery keys
/// using 128-bit random salts and OWASP 600,000-iteration PBKDF2-SHA256,
/// while seamlessly verifying and upgrading legacy 100,000-iteration hashes on login.
/// </summary>
public static class PasswordHasher
{
    private const string Version2Prefix = "v2$";
    private const string RecoveryKeyAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public const int SaltSizeBytes = 16;
    public const int KeySizeBytes = 32;
    public const int LegacyIterationCount = 100_000;
    public const int IterationCount = 600_000;

    public static (string Hash, string Salt) CreateHash(string password)
    {
        if (string.IsNullOrEmpty(password))
        {
            throw new ArgumentException("Password cannot be empty.", nameof(password));
        }

        var saltBytes = RandomNumberGenerator.GetBytes(SaltSizeBytes);
        var passwordBytes = Encoding.UTF8.GetBytes(password);
        byte[]? keyBytes = null;
        try
        {
            keyBytes = Rfc2898DeriveBytes.Pbkdf2(
                passwordBytes,
                saltBytes,
                IterationCount,
                HashAlgorithmName.SHA256,
                KeySizeBytes);

            var formattedHash = $"{Version2Prefix}{IterationCount.ToString(CultureInfo.InvariantCulture)}${Convert.ToBase64String(keyBytes)}";
            return (formattedHash, Convert.ToBase64String(saltBytes));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passwordBytes);
            if (keyBytes is not null)
            {
                CryptographicOperations.ZeroMemory(keyBytes);
            }
        }
    }

    public static bool Verify(string? password, string? storedHash, string? storedSalt) =>
        Verify(password, storedHash, storedSalt, out _);

    public static bool Verify(
        string? password,
        string? storedHash,
        string? storedSalt,
        out bool needsUpgrade)
    {
        needsUpgrade = false;

        if (string.IsNullOrEmpty(password) ||
            string.IsNullOrWhiteSpace(storedHash) ||
            string.IsNullOrWhiteSpace(storedSalt))
        {
            return false;
        }

        try
        {
            var saltBytes = Convert.FromBase64String(storedSalt);
            var iterations = LegacyIterationCount;
            var hashBase64 = storedHash;
            var isVersioned = storedHash.StartsWith(Version2Prefix, StringComparison.Ordinal);

            if (isVersioned)
            {
                var parts = storedHash.Split('$');
                if (parts.Length != 3 ||
                    !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out iterations) ||
                    iterations is < 10_000 or > 5_000_000)
                {
                    return false;
                }

                hashBase64 = parts[2];
            }

            var expectedHashBytes = Convert.FromBase64String(hashBase64);
            if (expectedHashBytes.Length == 0)
            {
                return false;
            }

            var passwordBytes = Encoding.UTF8.GetBytes(password);
            byte[]? actualHashBytes = null;
            try
            {
                actualHashBytes = Rfc2898DeriveBytes.Pbkdf2(
                    passwordBytes,
                    saltBytes,
                    iterations,
                    HashAlgorithmName.SHA256,
                    expectedHashBytes.Length);

                var valid = CryptographicOperations.FixedTimeEquals(actualHashBytes, expectedHashBytes);
                needsUpgrade = valid && (!isVersioned || iterations < IterationCount);
                return valid;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(passwordBytes);
                CryptographicOperations.ZeroMemory(expectedHashBytes);
                if (actualHashBytes is not null)
                {
                    CryptographicOperations.ZeroMemory(actualHashBytes);
                }
            }
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>
    /// Generates a cryptographically random 24-character human-readable recovery key (6 groups of 4 chars).
    /// </summary>
    public static string GenerateRecoveryKey()
    {
        Span<char> raw = stackalloc char[24];
        for (var i = 0; i < raw.Length; i++)
        {
            raw[i] = RecoveryKeyAlphabet[RandomNumberGenerator.GetInt32(RecoveryKeyAlphabet.Length)];
        }

        return string.Create(29, raw.ToArray(), static (span, chars) =>
        {
            var dst = 0;
            for (var i = 0; i < chars.Length; i++)
            {
                if (i > 0 && i % 4 == 0)
                {
                    span[dst++] = '-';
                }

                span[dst++] = chars[i];
            }
        });
    }

    public static string NormalizeRecoveryKey(string? recoveryKey)
    {
        if (string.IsNullOrWhiteSpace(recoveryKey))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(recoveryKey.Length);
        foreach (var ch in recoveryKey)
        {
            if (char.IsLetterOrDigit(ch))
            {
                sb.Append(char.ToUpperInvariant(ch));
            }
        }

        return sb.ToString();
    }
}
