using System;

namespace CampusMate.Models;

/// <summary>
/// Summary returned after creating a WAL-consistent SQLite backup copy.
/// </summary>
public sealed record DatabaseBackupSummary(
    string FilePath,
    long FileSizeBytes,
    DateTime CreatedAtUtc);

/// <summary>
/// Summary returned after verifying and restoring a SQLite database backup.
/// </summary>
public sealed record DatabaseRestoreSummary(
    string SourceFilePath,
    int AppliedMigrationsCount,
    int TableCount,
    bool RequiresReauthentication);
