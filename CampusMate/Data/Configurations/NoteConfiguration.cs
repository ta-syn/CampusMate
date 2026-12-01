using CampusMate.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusMate.Data.Configurations;

public sealed class NoteConfiguration : IEntityTypeConfiguration<Note>
{
    public void Configure(EntityTypeBuilder<Note> builder)
    {
        builder.ToTable("Notes");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.SyncId).IsRequired();
        builder.HasIndex(n => n.SyncId).IsUnique();

        builder.Property(n => n.Title).IsRequired().HasMaxLength(160);
        builder.Property(n => n.Content).IsRequired().HasMaxLength(100000);
        builder.Property(n => n.Tags).HasMaxLength(500);
        builder.Property(n => n.IsPinned).IsRequired().HasDefaultValue(false);
        builder.Property(n => n.CreatedAt).IsRequired();
        builder.Property(n => n.UpdatedAt).IsRequired();

        builder.HasIndex(n => n.CourseId);
        builder.HasIndex(n => new { n.CourseId, n.UpdatedAt });
        builder.HasIndex(n => new { n.IsPinned, n.UpdatedAt });

        // Preserve independent study notes even if the linked course is deleted
        builder.HasOne(n => n.Course)
            .WithMany(c => c.Notes)
            .HasForeignKey(n => n.CourseId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
