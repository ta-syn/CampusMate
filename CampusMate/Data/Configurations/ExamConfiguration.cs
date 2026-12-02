using CampusMate.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusMate.Data.Configurations;

public sealed class ExamConfiguration : IEntityTypeConfiguration<Exam>
{
    public void Configure(EntityTypeBuilder<Exam> builder)
    {
        builder.ToTable("Exams", table =>
        {
            table.HasCheckConstraint(
                "CK_Exams_DurationMinutes",
                "\"DurationMinutes\" IS NULL OR (\"DurationMinutes\" >= 5 AND \"DurationMinutes\" <= 720)");
            table.HasCheckConstraint(
                "CK_Exams_MaxMarks",
                "\"MaxMarks\" IS NULL OR \"MaxMarks\" > 0");
            table.HasCheckConstraint(
                "CK_Exams_ObtainedMarks",
                "\"ObtainedMarks\" IS NULL OR \"ObtainedMarks\" >= 0");
            table.HasCheckConstraint(
                "CK_Exams_WeightPercentage",
                "\"WeightPercentage\" IS NULL OR (\"WeightPercentage\" >= 0 AND \"WeightPercentage\" <= 100)");
        });
        builder.HasKey(e => e.Id);
        builder.Property(e => e.SyncId).IsRequired();
        builder.HasIndex(e => e.SyncId).IsUnique();

        builder.Property(e => e.Title).IsRequired().HasMaxLength(160);
        builder.Property(e => e.ExamDate).IsRequired();
        builder.Property(e => e.StartTime);
        builder.Property(e => e.DurationMinutes);

        builder.Property(e => e.ExamType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(24);

        builder.Property(e => e.Location).HasMaxLength(120);
        builder.Property(e => e.Notes).HasMaxLength(1500);
        builder.Property(e => e.ObtainedMarks);
        builder.Property(e => e.MaxMarks);
        builder.Property(e => e.WeightPercentage);
        builder.Property(e => e.CreatedAt).IsRequired();
        builder.Property(e => e.UpdatedAt).IsRequired();

        builder.HasIndex(e => new { e.CourseId, e.ExamDate });
        builder.HasIndex(e => e.ExamDate);

        builder.HasOne(e => e.Course)
            .WithMany(c => c.Exams)
            .HasForeignKey(e => e.CourseId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
