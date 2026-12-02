using CampusMate.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusMate.Data.Configurations;

public sealed class AttendanceConfiguration : IEntityTypeConfiguration<Attendance>
{
    public void Configure(EntityTypeBuilder<Attendance> builder)
    {
        builder.ToTable("Attendances");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.SyncId).IsRequired();
        builder.HasIndex(a => a.SyncId).IsUnique();

        builder.Property(a => a.ClassDate).IsRequired();
        builder.Property(a => a.SessionType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(16)
            .HasDefaultValue(AttendanceSessionType.Regular);
        builder.Property(a => a.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(16);

        builder.Property(a => a.Remarks).HasMaxLength(300);
        builder.Property(a => a.CreatedAt).IsRequired();
        builder.Property(a => a.UpdatedAt).IsRequired();

        // Enforce at most one attendance entry per course per calendar date per session type
        // so Lecture and Lab on the same day never overwrite each other.
        builder.HasIndex(a => new { a.CourseId, a.ClassDate, a.SessionType }).IsUnique();
        builder.HasIndex(a => a.ClassDate);

        builder.HasOne(a => a.Course)
            .WithMany(c => c.Attendances)
            .HasForeignKey(a => a.CourseId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
