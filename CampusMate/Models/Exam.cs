using System;
using System.Collections.Generic;

namespace CampusMate.Models;

/// <summary>
/// Represents an upcoming quiz, midterm, lab test, or final exam for a course.
/// </summary>
public sealed class Exam
{
    public int Id { get; set; }
    public Guid SyncId { get; set; } = Guid.NewGuid();
    public int CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime ExamDate { get; set; }
    public TimeOnly? StartTime { get; set; }
    public int? DurationMinutes { get; set; }
    public ExamType ExamType { get; set; } = ExamType.Midterm;
    public string? Location { get; set; }
    public string? Notes { get; set; }
    public double? ObtainedMarks { get; set; }
    public double? MaxMarks { get; set; }
    public double? WeightPercentage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Course Course { get; set; } = null!;
    public ICollection<StudyTask> StudyTasks { get; set; } = [];
}
