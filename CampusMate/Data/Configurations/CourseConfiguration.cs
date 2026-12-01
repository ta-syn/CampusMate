using CampusMate.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusMate.Data.Configurations;

public sealed class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> builder)
    {
        builder.ToTable("Courses", table =>
        {
            table.HasCheckConstraint(
                "CK_Courses_CreditHours",
                "\"CreditHours\" >= 0 AND \"CreditHours\" <= 10");
            table.HasCheckConstraint(
                "CK_Courses_TargetAttendancePercent",
                "\"TargetAttendancePercent\" IS NULL OR (\"TargetAttendancePercent\" >= 1 AND \"TargetAttendancePercent\" <= 100)");
            table.HasCheckConstraint(
                "CK_Courses_FinalNumericScore",
                "\"FinalNumericScore\" IS NULL OR (\"FinalNumericScore\" >= 0 AND \"FinalNumericScore\" <= 100)");
        });

        builder.HasKey(c => c.Id);
        builder.Property(c => c.SyncId).IsRequired();
        builder.HasIndex(c => c.SyncId).IsUnique();

        builder.Property(c => c.SemesterId);
        builder.Property(c => c.CourseCode).IsRequired().HasMaxLength(24).UseCollation("NOCASE");
        builder.Property(c => c.CourseName).IsRequired().HasMaxLength(140);
        builder.Property(c => c.CreditHours).IsRequired();
        builder.Property(c => c.InstructorName).HasMaxLength(120);
        builder.Property(c => c.Description).HasMaxLength(1000);
        builder.Property(c => c.TargetAttendancePercent);
        builder.Property(c => c.FinalLetterGrade).HasMaxLength(8);
        builder.Property(c => c.FinalNumericScore);
        builder.Property(c => c.ColorHex).HasMaxLength(16);
        builder.Property(c => c.CreatedAt).IsRequired();
        builder.Property(c => c.UpdatedAt).IsRequired();

        builder.HasIndex(c => new { c.SemesterId, c.CourseCode }).IsUnique();
        builder.HasIndex(c => c.CourseCode);

        builder.HasOne(c => c.Semester)
            .WithMany(s => s.Courses)
            .HasForeignKey(c => c.SemesterId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
