using System;

namespace CampusMate.Models;

/// <summary>
/// Represents an isolated student workspace database profile for shared computers.
/// </summary>
public sealed record WorkspaceProfileEntry(
    string Id,
    string DisplayName,
    string RelativeDatabasePath,
    bool IsActive)
{
    public override string ToString() => IsActive ? $"{DisplayName} (Active)" : DisplayName;
}

/// <summary>
/// Metadata returned after creating an AES-256-GCM encrypted `.cmvault` snapshot.
/// </summary>
public sealed record EncryptedVaultSummary(
    string FilePath,
    long EncryptedBytes,
    DateTimeOffset CreatedAtUtc);

/// <summary>
/// Summary returned after merging a peer device's encrypted `.cmvault` snapshot into the active workspace
/// using deterministic natural-key matching and Last-Write-Wins timestamps inside a SQLite transaction.
/// </summary>
public sealed record VaultSyncMergeSummary(
    int InsertedCount,
    int UpdatedCount,
    int SkippedNewerLocalCount,
    DateTimeOffset MergedAtUtc,
    int DeletedByTombstoneCount = 0)
{
    public int TotalProcessedCount => InsertedCount + UpdatedCount + SkippedNewerLocalCount + DeletedByTombstoneCount;
}
