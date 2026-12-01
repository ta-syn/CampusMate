using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Models;
using Microsoft.Data.Sqlite;

namespace CampusMate.Services;

/// <summary>
/// Implements online WAL-safe SQLite database backup exports and integrity/schema-verified restores
/// with automatic rollback protection if migration fails.
/// </summary>
public sealed class DatabaseBackupService : IDatabaseBackupService
{
    private const long MinimumValidSqliteBytes = 100;
    private static readonly byte[] SqliteMagicHeader = Encoding.ASCII.GetBytes("SQLite format 3\0");

    private readonly IDatabasePathProvider _pathProvider;
    private readonly IDatabaseInitializer _databaseInitializer;
    private readonly IAuthService _authService;

    public DatabaseBackupService(
        IDatabasePathProvider pathProvider,
        IDatabaseInitializer databaseInitializer,
        IAuthService authService)
    {
        ArgumentNullException.ThrowIfNull(pathProvider);
        ArgumentNullException.ThrowIfNull(databaseInitializer);
        ArgumentNullException.ThrowIfNull(authService);

        _pathProvider = pathProvider;
        _databaseInitializer = databaseInitializer;
        _authService = authService;
    }

    public async Task<DatabaseBackupSummary> ExportBackupAsync(
        string destinationFilePath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(destinationFilePath))
        {
            throw new InputValidationException("Choose a destination file path for the database backup.");
        }

        var fullDestination = Path.GetFullPath(destinationFilePath.Trim());
        var fullSource = Path.GetFullPath(_pathProvider.DatabaseFilePath);

        if (string.Equals(fullDestination, fullSource, StringComparison.OrdinalIgnoreCase))
        {
            throw new InputValidationException("Choose a backup destination different from the active database file.");
        }

        if (!File.Exists(fullSource))
        {
            throw new InputValidationException("The active local SQLite database file does not exist yet.");
        }

        var destDir = Path.GetDirectoryName(fullDestination);
        var tempDestination = Path.Combine(
            string.IsNullOrWhiteSpace(destDir) ? Path.GetTempPath() : destDir,
            $".{Path.GetFileName(fullDestination)}.{Guid.NewGuid():N}.tmp");

        try
        {
            if (!string.IsNullOrWhiteSpace(destDir))
            {
                Directory.CreateDirectory(destDir);
            }

            await Task.Run(() => CopySqliteDatabase(fullSource, tempDestination), cancellationToken);

            var info = new FileInfo(tempDestination);
            if (!info.Exists || info.Length < MinimumValidSqliteBytes)
            {
                throw new DatabaseOperationException(
                    DatabaseErrorKind.UnexpectedError,
                    "Backup export did not produce a readable SQLite file.",
                    $"Exported length was {(info.Exists ? info.Length : 0)} bytes.");
            }

            SqliteConnection.ClearAllPools();
            File.Move(tempDestination, fullDestination, overwrite: true);

            return new DatabaseBackupSummary(fullDestination, info.Length, DateTime.UtcNow);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (InputValidationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "DatabaseBackupService.ExportBackupAsync");
        }
        finally
        {
            DeleteFileQuietly(tempDestination);
        }
    }

    public async Task<DatabaseRestoreSummary> RestoreBackupAsync(
        string sourceFilePath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourceFilePath))
        {
            throw new InputValidationException("Select a valid CampusMate backup (.db) file to restore.");
        }

        var fullSource = Path.GetFullPath(sourceFilePath.Trim());
        var fullTarget = Path.GetFullPath(_pathProvider.DatabaseFilePath);

        if (string.Equals(fullSource, fullTarget, StringComparison.OrdinalIgnoreCase))
        {
            throw new InputValidationException("The selected file is already the active database.");
        }

        if (!File.Exists(fullSource))
        {
            throw new InputValidationException("The selected backup file could not be found.");
        }

        var info = new FileInfo(fullSource);
        if (info.Length < MinimumValidSqliteBytes || !HasValidSqliteMagicHeader(fullSource))
        {
            throw new InputValidationException(
                "The selected file is not a valid SQLite database backup (invalid file header).");
        }

        var verifyCopyPath = Path.Combine(
            Path.GetTempPath(),
            $"campusmate_restore_verify_{Guid.NewGuid():N}.db");
        var rollbackCopyPath = Path.Combine(
            Path.GetTempPath(),
            $"campusmate_restore_rollback_{Guid.NewGuid():N}.db");
        var hasRollbackCopy = false;

        try
        {
            // Verify schema and integrity on an isolated copy so the user's selected backup is never altered.
            File.Copy(fullSource, verifyCopyPath, overwrite: true);
            await Task.Run(() => ValidateCampusMateBackupIntegrityAndSchema(verifyCopyPath), cancellationToken);

            _pathProvider.EnsureDirectoryExists();
            if (File.Exists(fullTarget))
            {
                CopySqliteDatabase(fullTarget, rollbackCopyPath);
                hasRollbackCopy = true;
            }

            SqliteConnection.ClearAllPools();

            try
            {
                await Task.Run(() => CopySqliteDatabase(fullSource, fullTarget), cancellationToken);
                var status = await _databaseInitializer.InitializeAsync(cancellationToken);

                _authService.Logout(
                    "Backup restored and migrated safely. Sign in with the restored student account to continue.");

                return new DatabaseRestoreSummary(
                    SourceFilePath: fullSource,
                    AppliedMigrationsCount: status.AppliedMigrationsCount,
                    TableCount: status.TableCount,
                    RequiresReauthentication: true);
            }
            catch (Exception) when (hasRollbackCopy)
            {
                SqliteConnection.ClearAllPools();
                TryRestoreRollbackSnapshot(rollbackCopyPath, fullTarget);
                throw;
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (InputValidationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "DatabaseBackupService.RestoreBackupAsync");
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            DeleteFileQuietly(verifyCopyPath);
            DeleteFileQuietly(rollbackCopyPath);
        }
    }

    private static bool HasValidSqliteMagicHeader(string filePath)
    {
        Span<byte> header = stackalloc byte[16];
        using var stream = File.OpenRead(filePath);
        var read = stream.Read(header);
        return read == 16 && header.SequenceEqual(SqliteMagicHeader);
    }

    private static void ValidateCampusMateBackupIntegrityAndSchema(string verifyFilePath)
    {
        var connStr = new SqliteConnectionStringBuilder
        {
            DataSource = verifyFilePath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false,
            DefaultTimeout = 5
        }.ConnectionString;

        using var connection = new SqliteConnection(connStr);
        connection.Open();

        using (var integrityCmd = connection.CreateCommand())
        {
            integrityCmd.CommandText = "PRAGMA integrity_check;";
            var result = integrityCmd.ExecuteScalar()?.ToString();
            if (!string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase))
            {
                throw new InputValidationException(
                    "The selected SQLite backup failed integrity verification and cannot be restored.");
            }
        }

        using (var fkCmd = connection.CreateCommand())
        {
            fkCmd.CommandText = "PRAGMA foreign_key_check;";
            using var fkReader = fkCmd.ExecuteReader();
            if (fkReader.Read())
            {
                throw new InputValidationException(
                    "The selected SQLite backup contains broken foreign-key references and cannot be restored.");
            }
        }

        var tables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var tablesCmd = connection.CreateCommand())
        {
            tablesCmd.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table';";
            using var reader = tablesCmd.ExecuteReader();
            while (reader.Read())
            {
                if (!reader.IsDBNull(0))
                {
                    tables.Add(reader.GetString(0));
                }
            }
        }

        string[] requiredTables =
        [
            "Students",
            "Courses",
            "ClassSchedules",
            "Attendances",
            "Assignments",
            "Exams",
            "Notes",
            "StudyTasks",
            "__EFMigrationsHistory"
        ];

        if (requiredTables.Any(required => !tables.Contains(required)))
        {
            throw new InputValidationException(
                "The selected SQLite file is missing one or more required CampusMate tables.");
        }
    }

    private static void CopySqliteDatabase(string sourcePath, string destinationPath)
    {
        var sourceConnStr = new SqliteConnectionStringBuilder
        {
            DataSource = sourcePath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false,
            DefaultTimeout = 5
        }.ConnectionString;

        var destConnStr = new SqliteConnectionStringBuilder
        {
            DataSource = destinationPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false,
            DefaultTimeout = 5
        }.ConnectionString;

        using var sourceConn = new SqliteConnection(sourceConnStr);
        using var destConn = new SqliteConnection(destConnStr);
        sourceConn.Open();
        destConn.Open();
        sourceConn.BackupDatabase(destConn);
    }

    private static void TryRestoreRollbackSnapshot(string rollbackPath, string targetPath)
    {
        try
        {
            if (File.Exists(rollbackPath))
            {
                CopySqliteDatabase(rollbackPath, targetPath);
            }
        }
        catch
        {
            // Preserve the primary restore failure exception if emergency rollback also fails.
        }
    }

    private static void DeleteFileQuietly(string path)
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
