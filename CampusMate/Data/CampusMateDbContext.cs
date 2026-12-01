using CampusMate.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusMate.Data;

/// <summary>
/// Entity Framework Core database context for CampusMate's local SQLite database.
/// </summary>
public sealed class CampusMateDbContext : DbContext
{
    public CampusMateDbContext(DbContextOptions<CampusMateDbContext> options)
        : base(options)
    {
    }

    public DbSet<Student> Students => Set<Student>();
    public DbSet<Semester> Semesters => Set<Semester>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<ClassSchedule> ClassSchedules => Set<ClassSchedule>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<Exam> Exams => Set<Exam>();
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<StudyTask> StudyTasks => Set<StudyTask>();
    public DbSet<SyncTombstone> SyncTombstones => Set<SyncTombstone>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CampusMateDbContext).Assembly);
    }
}
