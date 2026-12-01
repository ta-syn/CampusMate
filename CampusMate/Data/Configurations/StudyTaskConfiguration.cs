using CampusMate.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusMate.Data.Configurations;

public sealed class StudyTaskConfiguration : IEntityTypeConfiguration<StudyTask>
{
    public void Configure(EntityTypeBuilder<StudyTask> builder)
    {
        builder.ToTable("StudyTasks", table =>
        {
            table.HasCheckConstraint(
                "CK_StudyTasks_EstimatedMinutes",
                "\"EstimatedMinutes\" IS NULL OR (\"EstimatedMinutes\" >= 1 AND \"EstimatedMinutes\" <= 1440)");
            table.HasCheckConstraint(
                "CK_StudyTasks_LoggedFocusMinutes",
                "\"LoggedFocusMinutes\" >= 0");
        });
        builder.HasKey(st => st.Id);
        builder.Property(st => st.SyncId).IsRequired();
        builder.HasIndex(st => st.SyncId).IsUnique();

        builder.Property(st => st.CourseId);
        builder.Property(st => st.AssignmentId);
        builder.Property(st => st.ExamId);
        builder.Property(st => st.Title).IsRequired().HasMaxLength(160);
        builder.Property(st => st.Description).HasMaxLength(1000);

        builder.Property(st => st.Priority)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(16);

        builder.Property(st => st.EstimatedMinutes);
        builder.Property(st => st.LoggedFocusMinutes).IsRequired().HasDefaultValue(0);
        builder.Property(st => st.RecurrenceRule)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(16)
            .HasDefaultValue(StudyRecurrenceRule.None);

        builder.Property(st => st.IsCompleted).IsRequired().HasDefaultValue(false);
        builder.Property(st => st.CreatedAt).IsRequired();
        builder.Property(st => st.UpdatedAt).IsRequired();

        builder.HasIndex(st => new { st.IsCompleted, st.DueDate });
        builder.HasIndex(st => st.CourseId);
        builder.HasIndex(st => st.AssignmentId);
        builder.HasIndex(st => st.ExamId);

        builder.HasOne(st => st.Course)
            .WithMany(c => c.StudyTasks)
            .HasForeignKey(st => st.CourseId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(st => st.Assignment)
            .WithMany(a => a.StudyTasks)
            .HasForeignKey(st => st.AssignmentId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(st => st.Exam)
            .WithMany(e => e.StudyTasks)
            .HasForeignKey(st => st.ExamId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
