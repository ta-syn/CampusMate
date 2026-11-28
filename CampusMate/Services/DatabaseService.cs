using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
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
}
