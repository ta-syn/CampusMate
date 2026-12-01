using System.Data.Common;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CampusMate.Data;

/// <summary>
/// Bootstraps SQLCipher native bindings on module load and enforces hardened per-connection
/// SQLite PRAGMAs whenever EF Core opens a database connection.
/// </summary>
public sealed class SqliteHardeningInterceptor : DbConnectionInterceptor
{
    private const string ConnectionHardeningSql = """
        PRAGMA foreign_keys = ON;
        PRAGMA busy_timeout = 5000;
        PRAGMA synchronous = NORMAL;
        PRAGMA temp_store = MEMORY;
        PRAGMA secure_delete = ON;
        """;

    public static SqliteHardeningInterceptor Instance { get; } = new();

    private SqliteHardeningInterceptor()
    {
    }

    [ModuleInitializer]
    internal static void InitializeSqliteCipherProvider()
    {
        SQLitePCL.Batteries_V2.Init();
    }

    public static void EnsureInitialized()
    {
        // Calling ensures module initializer has executed before any direct Microsoft.Data.Sqlite usage.
    }

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        base.ConnectionOpened(connection, eventData);
        ApplyConnectionPragmas(connection);
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        await base.ConnectionOpenedAsync(connection, eventData, cancellationToken).ConfigureAwait(false);
        await ApplyConnectionPragmasAsync(connection, cancellationToken).ConfigureAwait(false);
    }

    private static void ApplyConnectionPragmas(DbConnection connection)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = ConnectionHardeningSql;
        cmd.ExecuteNonQuery();
    }

    private static async Task ApplyConnectionPragmasAsync(DbConnection connection, CancellationToken cancellationToken)
    {
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = ConnectionHardeningSql;
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
