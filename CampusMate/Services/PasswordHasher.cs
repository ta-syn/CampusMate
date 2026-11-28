using System;
using System.Security.Cryptography;
using System.Text;

namespace CampusMate.Services;

/// <summary>
/// Cryptographically hashes and verifies offline student passwords using
/// 128-bit random salts and 100,000-iteration PBKDF2-SHA256.
/// </summary>
public static class PasswordHasher
{
    public const int SaltSizeBytes = 16;
    public const int KeySizeBytes = 32;
    public const int IterationCount = 100_000;

    public static (string Hash, string Salt) CreateHash(string password)
    {
        if (string.IsNullOrEmpty(password))
        {
            throw new ArgumentException("Password cannot be empty.", nameof(password));
        }

        var saltBytes = RandomNumberGenerator.GetBytes(SaltSizeBytes);
        var keyBytes = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            saltBytes,
            IterationCount,
            HashAlgorithmName.SHA256,
            KeySizeBytes);

        return (Convert.ToBase64String(keyBytes), Convert.ToBase64String(saltBytes));
    }

    public static bool Verify(string? password, string? storedHash, string? storedSalt)
    {
        if (string.IsNullOrEmpty(password) ||
            string.IsNullOrWhiteSpace(storedHash) ||
            string.IsNullOrWhiteSpace(storedSalt))
        {
            return false;
        }

        try
        {
            var saltBytes = Convert.FromBase64String(storedSalt);
            var expectedHashBytes = Convert.FromBase64String(storedHash);
            var actualHashBytes = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password),
                saltBytes,
                IterationCount,
                HashAlgorithmName.SHA256,
                expectedHashBytes.Length);

            return CryptographicOperations.FixedTimeEquals(actualHashBytes, expectedHashBytes);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
