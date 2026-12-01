using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusMate.Services;

/// <summary>
/// Manages short-lived <see cref="CampusMateDbContext"/> scopes via <see cref="IDbContextFactory{TContext}"/>,
/// explicit SQLite transactions, and user-safe error translation.
/// </summary>
public sealed class DatabaseService : IDatabaseService
{
    private readonly IDbContextFactory<CampusMateDbContext> _contextFactory;
    private readonly IDatabasePathProvider _pathProvider;

    public DatabaseService(
        IDbContextFactory<CampusMateDbContext> contextFactory,
        IDatabasePathProvider pathProvider)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        ArgumentNullException.ThrowIfNull(pathProvider);

        _contextFactory = contextFactory;
        _pathProvider = pathProvider;
    }

    public async Task<DatabaseHealthStatus> CheckConnectionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var canConnect = await context.Database.CanConnectAsync(cancellationToken);
            var tables = await GetTableNamesInternalAsync(context, cancellationToken);
            var applied = (await context.Database.GetAppliedMigrationsAsync(cancellationToken)).ToList();
            var pending = (await context.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
            var fileExists = File.Exists(_pathProvider.DatabaseFilePath);

            return new DatabaseHealthStatus(
                IsConnected: canConnect,
                DatabaseFileExists: fileExists,
                DatabasePath: _pathProvider.DatabaseFilePath,
                TableCount: tables.Count,
                AppliedMigrationsCount: applied.Count,
                PendingMigrationsCount: pending.Count,
                StatusMessage: canConnect
                    ? $"Connected · {tables.Count} tables ready"
                    : "Disconnected");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "DatabaseService.CheckConnectionAsync");
        }
    }

    public async Task<IReadOnlyList<string>> GetTableNamesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            return await GetTableNamesInternalAsync(context, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "DatabaseService.GetTableNamesAsync");
        }
    }

    public async Task ExecuteInTransactionAsync(
        Func<CampusMateDbContext, Task> operation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                await operation(context);
                await context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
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
            throw DatabaseErrorTranslator.Translate(ex, "DatabaseService.ExecuteInTransactionAsync");
        }
    }

    private static async Task<IReadOnlyList<string>> GetTableNamesInternalAsync(
        CampusMateDbContext context,
        CancellationToken cancellationToken)
    {
        var tables = new List<string>();
        var connection = context.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT name FROM sqlite_master " +
            "WHERE type = 'table' AND name NOT LIKE 'sqlite_%' AND name NOT LIKE '__EFMigrations%' " +
            "ORDER BY name;";

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            tables.Add(reader.GetString(0));
        }

        return tables;
    }

    public Task<DatabaseMaintenanceSummary> CompactAndOptimizeAsync(CancellationToken cancellationToken = default) =>
        DatabaseErrorTranslator.ExecuteAsync("DatabaseService.CompactAndOptimizeAsync", async () =>
        {
            var dbPath = _pathProvider.DatabaseFilePath;
            var walPath = $"{dbPath}-wal";
            var bytesBefore = GetFileLengthOrZero(dbPath) + GetFileLengthOrZero(walPath);
            var pruned = 0;

            await using (var context = await _contextFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false))
            {
                var cutoffUtc = DateTime.UtcNow.AddDays(-90);
                var oldTombstones = await context.SyncTombstones
                    .Where(t => t.DeletedAtUtc < cutoffUtc)
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);
                if (oldTombstones.Count > 0)
                {
                    pruned = oldTombstones.Count;
                    context.SyncTombstones.RemoveRange(oldTombstones);
                    await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                }

                await context.Database.ExecuteSqlRawAsync("PRAGMA wal_checkpoint(TRUNCATE);", cancellationToken).ConfigureAwait(false);
                await context.Database.ExecuteSqlRawAsync("PRAGMA optimize;", cancellationToken).ConfigureAwait(false);
                await context.Database.ExecuteSqlRawAsync("VACUUM;", cancellationToken).ConfigureAwait(false);
            }

            var bytesAfter = GetFileLengthOrZero(dbPath) + GetFileLengthOrZero(walPath);
            return new DatabaseMaintenanceSummary(bytesBefore, bytesAfter, pruned, DateTimeOffset.UtcNow);
        });

    public Task<string> BuildDiagnosticsReportAsync(string appVersion, CancellationToken cancellationToken = default) =>
        DatabaseErrorTranslator.ExecuteAsync("DatabaseService.BuildDiagnosticsReportAsync", async () =>
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
            var applied = (await context.Database.GetAppliedMigrationsAsync(cancellationToken).ConfigureAwait(false)).ToList();
            var pending = (await context.Database.GetPendingMigrationsAsync(cancellationToken).ConfigureAwait(false)).ToList();

            var conn = context.Database.GetDbConnection();
            if (conn.State != ConnectionState.Open)
            {
                await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
            }

            static async Task<string> ScalarPragmaAsync(System.Data.Common.DbConnection c, string sql, CancellationToken ct)
            {
                await using var cmd = c.CreateCommand();
                cmd.CommandText = sql;
                return (await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false))?.ToString() ?? "unknown";
            }

            var journalMode = await ScalarPragmaAsync(conn, "PRAGMA journal_mode;", cancellationToken).ConfigureAwait(false);
            var foreignKeys = await ScalarPragmaAsync(conn, "PRAGMA foreign_keys;", cancellationToken).ConfigureAwait(false);
            var secureDelete = await ScalarPragmaAsync(conn, "PRAGMA secure_delete;", cancellationToken).ConfigureAwait(false);

            var dbBytes = GetFileLengthOrZero(_pathProvider.DatabaseFilePath);
            var walBytes = GetFileLengthOrZero($"{_pathProvider.DatabaseFilePath}-wal");
            var encryptedAtRest = !SqliteCipherHelper.HasPlaintextSqliteHeader(_pathProvider.DatabaseFilePath);

            var sb = new StringBuilder();
            sb.AppendLine("=== CampusMate Support & Diagnostics Report (Zero PII) ===");
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "Generated UTC: {0:O}", DateTimeOffset.UtcNow));
            sb.AppendLine($"App Version: v{appVersion}");
            sb.AppendLine($"OS: {RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})");
            sb.AppendLine($"Runtime: {RuntimeInformation.FrameworkDescription}");
            sb.AppendLine($"Encrypted At Rest (SQLCipher AES-256): {encryptedAtRest}");
            sb.AppendLine($"SQLite Pragmas: journal_mode={journalMode}, foreign_keys={foreignKeys}, secure_delete={secureDelete}");
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "Storage Size: DB={0:N0} bytes, WAL={1:N0} bytes", dbBytes, walBytes));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "EF Core Migrations: applied={0}, pending={1}", applied.Count, pending.Count));
            sb.AppendLine("Row Counts:");
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  Semesters: {0}", await context.Semesters.CountAsync(cancellationToken).ConfigureAwait(false)));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  Courses: {0}", await context.Courses.CountAsync(cancellationToken).ConfigureAwait(false)));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  ClassSchedules: {0}", await context.ClassSchedules.CountAsync(cancellationToken).ConfigureAwait(false)));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  Attendances: {0}", await context.Attendances.CountAsync(cancellationToken).ConfigureAwait(false)));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  Assignments: {0}", await context.Assignments.CountAsync(cancellationToken).ConfigureAwait(false)));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  Exams: {0}", await context.Exams.CountAsync(cancellationToken).ConfigureAwait(false)));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  Notes: {0}", await context.Notes.CountAsync(cancellationToken).ConfigureAwait(false)));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  StudyTasks: {0}", await context.StudyTasks.CountAsync(cancellationToken).ConfigureAwait(false)));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  SyncTombstones: {0}", await context.SyncTombstones.CountAsync(cancellationToken).ConfigureAwait(false)));
            return sb.ToString();
        });

    private static long GetFileLengthOrZero(string path) =>
        File.Exists(path) ? new FileInfo(path).Length : 0L;
}
