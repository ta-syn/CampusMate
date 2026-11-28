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
