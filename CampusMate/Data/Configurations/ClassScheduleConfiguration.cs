using CampusMate.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusMate.Data.Configurations;

public sealed class ClassScheduleConfiguration : IEntityTypeConfiguration<ClassSchedule>
{
    public void Configure(EntityTypeBuilder<ClassSchedule> builder)
    {
        builder.ToTable("ClassSchedules", table =>
            table.HasCheckConstraint(
                "CK_ClassSchedules_TimeOrder",
                "\"EndTime\" > \"StartTime\""));

        builder.HasKey(cs => cs.Id);
        builder.Property(cs => cs.SyncId).IsRequired();
        builder.HasIndex(cs => cs.SyncId).IsUnique();

        builder.Property(cs => cs.DayOfWeek)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(16);

        builder.Property(cs => cs.StartTime).IsRequired();
        builder.Property(cs => cs.EndTime).IsRequired();
        builder.Property(cs => cs.Room).IsRequired().HasMaxLength(80);
        builder.Property(cs => cs.SessionKind)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(24)
            .HasDefaultValue(AttendanceSessionType.Lecture);
        builder.Property(cs => cs.CreatedAt).IsRequired();
        builder.Property(cs => cs.UpdatedAt).IsRequired();

        builder.HasIndex(cs => new { cs.CourseId, cs.DayOfWeek, cs.StartTime });
        builder.HasIndex(cs => new { cs.DayOfWeek, cs.StartTime });

        builder.HasOne(cs => cs.Course)
            .WithMany(c => c.ClassSchedules)
            .HasForeignKey(cs => cs.CourseId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
