using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Infrastructure;
using CampusMate.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusMate.Services;

/// <summary>
/// Ensures the application-data folder exists, applies pending EF Core migrations safely
/// (never calling EnsureDeleted), configures WAL journaling, and reports startup status.
/// </summary>
public sealed class DatabaseInitializer : IDatabaseInitializer
{
    private readonly IDbContextFactory<CampusMateDbContext> _contextFactory;
    private readonly IDatabasePathProvider _pathProvider;

    public DatabaseInitializer(
        IDbContextFactory<CampusMateDbContext> contextFactory,
        IDatabasePathProvider pathProvider)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        ArgumentNullException.ThrowIfNull(pathProvider);

        _contextFactory = contextFactory;
        _pathProvider = pathProvider;
    }

    public DatabaseHealthStatus? LastStatus { get; private set; }
    public string? LastErrorMessage { get; private set; }

    public async Task<DatabaseHealthStatus> InitializeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _pathProvider.EnsureDirectoryExists();
            await EnsureLegacyPlaintextDatabaseEncryptedAsync(cancellationToken);

            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            // Apply only pending migrations; never delete or overwrite an existing database.
            await context.Database.MigrateAsync(cancellationToken);

            // Enable Write-Ahead Logging for safer concurrent desktop reads/writes and apply 0600 permissions.
            await context.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", cancellationToken);
            FileSecurityHelper.RestrictDatabaseArtifactsPermissions(_pathProvider.DatabaseFilePath);

            var applied = (await context.Database.GetAppliedMigrationsAsync(cancellationToken)).ToList();
            var pending = (await context.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
            var tableCount = await CountUserTablesAsync(context, cancellationToken);
            var canConnect = await context.Database.CanConnectAsync(cancellationToken);
            var fileExists = File.Exists(_pathProvider.DatabaseFilePath);

            var status = new DatabaseHealthStatus(
                IsConnected: canConnect,
                DatabaseFileExists: fileExists,
                DatabasePath: _pathProvider.DatabaseFilePath,
                TableCount: tableCount,
                AppliedMigrationsCount: applied.Count,
                PendingMigrationsCount: pending.Count,
                StatusMessage: $"Connected (SQLCipher AES-256) · {tableCount} tables · {applied.Count} migration(s)");

            LastStatus = status;
            LastErrorMessage = null;
            return status;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            var translated = DatabaseErrorTranslator.Translate(ex, "DatabaseInitializer.InitializeAsync");
            var wrapped = translated.ErrorKind == DatabaseErrorKind.UnexpectedError
                ? new DatabaseOperationException(
                    DatabaseErrorKind.MigrationFailed,
                    "Failed to initialize or migrate the local CampusMate database.",
                    translated.TechnicalDetails,
                    ex)
                : translated;

            LastErrorMessage = wrapped.UserMessage;
            throw wrapped;
        }
    }

    private static async Task<int> CountUserTablesAsync(
        CampusMateDbContext context,
        CancellationToken cancellationToken)
    {
        var connection = context.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT COUNT(*) FROM sqlite_master " +
            "WHERE type = 'table' AND name NOT LIKE 'sqlite_%' AND name NOT LIKE '__EFMigrations%';";

        var scalar = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(scalar);
    }

    private async Task EnsureLegacyPlaintextDatabaseEncryptedAsync(CancellationToken cancellationToken)
    {
        var dbPath = _pathProvider.DatabaseFilePath;
        if (!SqliteCipherHelper.HasPlaintextSqliteHeader(dbPath))
        {
            return;
        }

        var key = _pathProvider.GetOrCreateDatabaseKey();
        if (string.IsNullOrWhiteSpace(key))
        {
            return;
        }

        await Task.Run(() =>
        {
            SqliteConnection.ClearAllPools();
            SqliteCipherHelper.WriteEncryptedFromPlaintextSource(dbPath, dbPath, key);
        }, cancellationToken);
    }
}
