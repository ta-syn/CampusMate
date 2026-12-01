using System;
using System.IO;
using System.Text;
using CampusMate.Infrastructure;
using Microsoft.Data.Sqlite;

namespace CampusMate.Data;

/// <summary>
/// Shared SQLCipher encryption, plaintext header inspection, and WAL-safe export/rekey helpers
/// shared between <see cref="Services.DatabaseInitializer"/> and <see cref="Services.DatabaseBackupService"/>.
/// </summary>
public static class SqliteCipherHelper
{
    private static readonly byte[] SqlitePlaintextMagicHeader = Encoding.ASCII.GetBytes("SQLite format 3\0");

    public static bool HasPlaintextSqliteHeader(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return false;
        }

        Span<byte> header = stackalloc byte[16];
        using var stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);
        var read = stream.Read(header);
        return read == 16 && header.SequenceEqual(SqlitePlaintextMagicHeader);
    }

    public static void ExportToPortablePlaintext(
        string sourceDatabasePath,
        string? sourceEncryptionKey,
        string plaintextDestinationPath)
    {
        SqliteHardeningInterceptor.EnsureInitialized();
        DeleteFileQuietly(plaintextDestinationPath);
        DeleteSidecars(plaintextDestinationPath);

        if (HasPlaintextSqliteHeader(sourceDatabasePath) || string.IsNullOrEmpty(sourceEncryptionKey))
        {
            BackupSameCipherMode(sourceDatabasePath, key: null, plaintextDestinationPath);
            return;
        }

        var sourceConnStr = new SqliteConnectionStringBuilder
        {
            DataSource = sourceDatabasePath,
            Mode = SqliteOpenMode.ReadWrite,
            Password = sourceEncryptionKey,
            Pooling = false,
            DefaultTimeout = 5
        }.ConnectionString;

        // Pre-create empty destination file with 0600 permissions so SQLCipher ATTACH can open and populate it cleanly.
        File.WriteAllBytes(plaintextDestinationPath, []);
        FileSecurityHelper.RestrictOwnerOnlyPermissions(plaintextDestinationPath);

        using var conn = new SqliteConnection(sourceConnStr);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            ATTACH DATABASE $dest AS backup_plain KEY '';
            SELECT sqlcipher_export('backup_plain');
            DETACH DATABASE backup_plain;
            """;
        cmd.Parameters.AddWithValue("$dest", plaintextDestinationPath);
        cmd.ExecuteNonQuery();
    }

    public static void WriteEncryptedFromPlaintextSource(
        string plaintextSourcePath,
        string encryptedTargetPath,
        string targetEncryptionKey)
    {
        SqliteHardeningInterceptor.EnsureInitialized();
        var targetDir = Path.GetDirectoryName(encryptedTargetPath) ?? Path.GetTempPath();
        Directory.CreateDirectory(targetDir);

        var tempCipherPath = Path.Combine(
            targetDir,
            $".{Path.GetFileName(encryptedTargetPath)}.{Guid.NewGuid():N}.ciphertmp");

        try
        {
            File.WriteAllBytes(tempCipherPath, []);
            FileSecurityHelper.RestrictOwnerOnlyPermissions(tempCipherPath);

            var plainConnStr = new SqliteConnectionStringBuilder
            {
                DataSource = plaintextSourcePath,
                Mode = SqliteOpenMode.ReadWrite,
                Pooling = false,
                DefaultTimeout = 5
            }.ConnectionString;

            using (var conn = new SqliteConnection(plainConnStr))
            {
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = """
                    ATTACH DATABASE $target AS cipher_target KEY $key;
                    SELECT sqlcipher_export('cipher_target');
                    DETACH DATABASE cipher_target;
                    """;
                cmd.Parameters.AddWithValue("$target", tempCipherPath);
                cmd.Parameters.AddWithValue("$key", targetEncryptionKey);
                cmd.ExecuteNonQuery();
            }

            SqliteConnection.ClearAllPools();
            DeleteSidecars(encryptedTargetPath);
            FileSecurityHelper.RestrictOwnerOnlyPermissions(tempCipherPath);
            File.Move(tempCipherPath, encryptedTargetPath, overwrite: true);
            FileSecurityHelper.RestrictDatabaseArtifactsPermissions(encryptedTargetPath);
        }
        finally
        {
            DeleteFileQuietly(tempCipherPath);
        }
    }

    private static void BackupSameCipherMode(string sourcePath, string? key, string destinationPath)
    {
        var sourceBuilder = new SqliteConnectionStringBuilder
        {
            DataSource = sourcePath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false,
            DefaultTimeout = 5
        };
        if (!string.IsNullOrEmpty(key))
        {
            sourceBuilder.Password = key;
        }

        var destBuilder = new SqliteConnectionStringBuilder
        {
            DataSource = destinationPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false,
            DefaultTimeout = 5
        };
        if (!string.IsNullOrEmpty(key))
        {
            destBuilder.Password = key;
        }

        using var sourceConn = new SqliteConnection(sourceBuilder.ConnectionString);
        using var destConn = new SqliteConnection(destBuilder.ConnectionString);
        sourceConn.Open();
        destConn.Open();
        sourceConn.BackupDatabase(destConn);
    }

    public static void DeleteSidecars(string dbPath)
    {
        DeleteFileQuietly($"{dbPath}-wal");
        DeleteFileQuietly($"{dbPath}-shm");
    }

    public static void DeleteFileQuietly(string path)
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
            // Ignore temporary file cleanup lock races.
        }
    }
}
