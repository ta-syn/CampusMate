using System;

namespace CampusMate.Models;

/// <summary>
/// Tombstone marker recording deletion of an entity's immutable <see cref="EntitySyncId"/>
/// so encrypted E2EE vault merges propagate deletions accurately without resurrecting deleted rows.
/// </summary>
public sealed class SyncTombstone
{
    public int Id { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public Guid EntitySyncId { get; set; }
    public DateTime DeletedAtUtc { get; set; } = DateTime.UtcNow;
}
