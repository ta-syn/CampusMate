using CampusMate.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusMate.Data.Configurations;

public sealed class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    public void Configure(EntityTypeBuilder<Assignment> builder)
    {
        builder.ToTable("Assignments", table =>
        {
            table.HasCheckConstraint(
                "CK_Assignments_MaxMarks",
                "\"MaxMarks\" IS NULL OR \"MaxMarks\" > 0");
            table.HasCheckConstraint(
                "CK_Assignments_ObtainedMarks",
                "\"ObtainedMarks\" IS NULL OR \"ObtainedMarks\" >= 0");
            table.HasCheckConstraint(
                "CK_Assignments_WeightPercentage",
                "\"WeightPercentage\" IS NULL OR (\"WeightPercentage\" >= 0 AND \"WeightPercentage\" <= 100)");
        });
        builder.HasKey(a => a.Id);
        builder.Property(a => a.SyncId).IsRequired();
        builder.HasIndex(a => a.SyncId).IsUnique();

        builder.Property(a => a.Title).IsRequired().HasMaxLength(160);
        builder.Property(a => a.Description).HasMaxLength(2000);
        builder.Property(a => a.DueDate).IsRequired();
        builder.Property(a => a.DueTime);

        builder.Property(a => a.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(a => a.Priority)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(16);

        builder.Property(a => a.ObtainedMarks);
        builder.Property(a => a.MaxMarks);
        builder.Property(a => a.WeightPercentage);

        builder.Property(a => a.CreatedAt).IsRequired();
        builder.Property(a => a.UpdatedAt).IsRequired();

        builder.HasIndex(a => new { a.CourseId, a.DueDate });
        builder.HasIndex(a => a.DueDate);
        builder.HasIndex(a => new { a.Status, a.DueDate });

        builder.HasOne(a => a.Course)
            .WithMany(c => c.Assignments)
            .HasForeignKey(a => a.CourseId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
