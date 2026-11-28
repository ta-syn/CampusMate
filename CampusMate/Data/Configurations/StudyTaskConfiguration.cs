using CampusMate.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusMate.Data.Configurations;

public sealed class StudyTaskConfiguration : IEntityTypeConfiguration<StudyTask>
{
    public void Configure(EntityTypeBuilder<StudyTask> builder)
    {
        builder.ToTable("StudyTasks");
        builder.HasKey(st => st.Id);

        builder.Property(st => st.Title).IsRequired().HasMaxLength(160);
        builder.Property(st => st.Description).HasMaxLength(1000);

        builder.Property(st => st.Priority)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(16);

        builder.Property(st => st.IsCompleted).IsRequired().HasDefaultValue(false);
        builder.Property(st => st.CreatedAt).IsRequired();
        builder.Property(st => st.UpdatedAt).IsRequired();

        builder.HasIndex(st => new { st.IsCompleted, st.DueDate });
    }
}
