using System;
using System.Collections.Generic;
using System.Globalization;

namespace CampusMate.Models;

/// <summary>
/// Represents an academic semester/term partitioning enrolled courses, routines,
/// attendance logs, and term GPAs cleanly while preserving historical records.
/// </summary>
public sealed class Semester
{
    public int Id { get; set; }
    public Guid SyncId { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public bool IsCurrent { get; set; }
    public bool IsArchived { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Course> Courses { get; set; } = [];
}

/// <summary>
/// Validated transfer input for creating or updating an academic <see cref="Semester"/>.
/// </summary>
public sealed record SemesterInput(
    string Name,
    DateOnly? StartDate = null,
    DateOnly? EndDate = null,
    bool IsCurrent = false,
    bool IsArchived = false);

/// <summary>
/// UI-friendly projection wrapping a persisted <see cref="Semester"/> with formatted range and course counts.
/// </summary>
public sealed record SemesterListItem
{
    public SemesterListItem(Semester semester, int courseCount = 0)
    {
        SourceSemester = semester;
        Id = semester.Id;
        Name = semester.Name;
        StartDate = semester.StartDate;
        EndDate = semester.EndDate;
        IsCurrent = semester.IsCurrent;
        IsArchived = semester.IsArchived;
        CourseCount = courseCount;

        DateRangeDisplay = (semester.StartDate, semester.EndDate) switch
        {
            ({ } start, { } end) => $"{start:MMM d, yyyy} – {end:MMM d, yyyy}",
            ({ } start, null) => $"Starts {start:MMM d, yyyy}",
            (null, { } end) => $"Ends {end:MMM d, yyyy}",
            _ => "Dates not set"
        };

        CourseCountLabel = courseCount == 1 ? "1 Course" : $"{courseCount} Courses";
        (StatusLabel, StatusTone) = semester.IsCurrent
            ? ("Current Term", SemanticTone.Success)
            : semester.IsArchived
                ? ("Archived", SemanticTone.Neutral)
                : ("Active", SemanticTone.Primary);
    }

    public Semester SourceSemester { get; }
    public int Id { get; }
    public string Name { get; }
    public DateOnly? StartDate { get; }
    public DateOnly? EndDate { get; }
    public bool IsCurrent { get; }
    public bool IsArchived { get; }
    public int CourseCount { get; }
    public string DateRangeDisplay { get; }
    public string CourseCountLabel { get; }
    public string StatusLabel { get; }
    public SemanticTone StatusTone { get; }

    public override string ToString() => IsCurrent ? $"{Name} (Current)" : Name;
}
