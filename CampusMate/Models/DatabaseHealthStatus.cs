namespace CampusMate.Models;

/// <summary>
/// Summarizes the verified health and migration state of the local SQLite database.
/// </summary>
public sealed record DatabaseHealthStatus(
    bool IsConnected,
    bool DatabaseFileExists,
    string DatabasePath,
    int TableCount,
    int AppliedMigrationsCount,
    int PendingMigrationsCount,
    string StatusMessage);

/// <summary>
/// Summary returned after WAL truncation, SQLite index optimization, VACUUM compaction, and old tombstone pruning.
/// </summary>
public sealed record DatabaseMaintenanceSummary(
    long BytesBefore,
    long BytesAfter,
    int PrunedTombstoneCount,
    System.DateTimeOffset CompletedAtUtc)
{
    public long BytesReclaimed => System.Math.Max(0, BytesBefore - BytesAfter);
}
