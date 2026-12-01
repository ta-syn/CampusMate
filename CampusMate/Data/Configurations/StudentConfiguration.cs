using CampusMate.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusMate.Data.Configurations;

public sealed class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("Students", table =>
            table.HasCheckConstraint(
                "CK_Students_FailedLoginCount",
                "\"FailedLoginCount\" >= 0"));
        builder.HasKey(s => s.Id);

        builder.Property(s => s.FullName).IsRequired().HasMaxLength(120);
        builder.Property(s => s.StudentId).IsRequired().HasMaxLength(40).UseCollation("NOCASE");
        builder.Property(s => s.Email).IsRequired().HasMaxLength(160).UseCollation("NOCASE");
        builder.Property(s => s.Department).IsRequired().HasMaxLength(100);
        builder.Property(s => s.University).IsRequired().HasMaxLength(150);
        builder.Property(s => s.Semester).IsRequired().HasMaxLength(60);
        builder.Property(s => s.PasswordHash).HasMaxLength(256);
        builder.Property(s => s.PasswordSalt).HasMaxLength(128);
        builder.Property(s => s.RecoveryKeyHash).HasMaxLength(256);
        builder.Property(s => s.RecoveryKeySalt).HasMaxLength(128);
        builder.Property(s => s.FailedLoginCount).IsRequired().HasDefaultValue(0);
        builder.Property(s => s.LockoutUntilUtc);
        builder.Property(s => s.AvatarData);
        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.UpdatedAt).IsRequired();

        builder.HasIndex(s => s.StudentId).IsUnique();
        builder.HasIndex(s => s.Email).IsUnique();
    }
}
