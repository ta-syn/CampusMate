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
