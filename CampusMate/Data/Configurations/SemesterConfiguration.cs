using CampusMate.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusMate.Data.Configurations;

public sealed class SemesterConfiguration : IEntityTypeConfiguration<Semester>
{
    public void Configure(EntityTypeBuilder<Semester> builder)
    {
        builder.ToTable("Semesters");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.SyncId).IsRequired();
        builder.HasIndex(s => s.SyncId).IsUnique();

        builder.Property(s => s.Name).IsRequired().HasMaxLength(60).UseCollation("NOCASE");
        builder.Property(s => s.StartDate);
        builder.Property(s => s.EndDate);
        builder.Property(s => s.IsCurrent).IsRequired().HasDefaultValue(false);
        builder.Property(s => s.IsArchived).IsRequired().HasDefaultValue(false);
        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.UpdatedAt).IsRequired();

        builder.HasIndex(s => s.Name).IsUnique();
        builder.HasIndex(s => new { s.IsCurrent, s.IsArchived });
    }
}
