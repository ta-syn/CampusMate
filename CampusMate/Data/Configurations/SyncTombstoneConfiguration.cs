using CampusMate.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusMate.Data.Configurations;

public sealed class SyncTombstoneConfiguration : IEntityTypeConfiguration<SyncTombstone>
{
    public void Configure(EntityTypeBuilder<SyncTombstone> builder)
    {
        builder.ToTable("SyncTombstones");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.EntityType).IsRequired().HasMaxLength(32);
        builder.Property(t => t.EntitySyncId).IsRequired();
        builder.Property(t => t.DeletedAtUtc).IsRequired();

        builder.HasIndex(t => new { t.EntityType, t.EntitySyncId }).IsUnique();
        builder.HasIndex(t => t.DeletedAtUtc);
    }
}
