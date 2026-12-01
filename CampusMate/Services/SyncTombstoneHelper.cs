using System;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusMate.Services;

/// <summary>
/// Records deletion tombstones for syncable entities so multi-device encrypted vault merges
/// propagate deletions accurately without resurrecting deleted rows.
/// </summary>
public static class SyncTombstoneHelper
{
    public static async Task RecordDeletionAsync(
        CampusMateDbContext context,
        string entityType,
        Guid entitySyncId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(entityType);

        if (entitySyncId == Guid.Empty)
        {
            return;
        }

        var nowUtc = DateTime.UtcNow;
        var existing = await context.SyncTombstones
            .FirstOrDefaultAsync(t => t.EntityType == entityType && t.EntitySyncId == entitySyncId, cancellationToken)
            .ConfigureAwait(false);

        if (existing is not null)
        {
            existing.DeletedAtUtc = nowUtc;
        }
        else
        {
            context.SyncTombstones.Add(new SyncTombstone
            {
                EntityType = entityType,
                EntitySyncId = entitySyncId,
                DeletedAtUtc = nowUtc
            });
        }
    }
}
