using System;

namespace CampusMate.Models;

/// <summary>
/// Represents an upcoming quiz, midterm, lab test, or final exam for a course.
/// </summary>
public sealed class Exam
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime ExamDate { get; set; }
    public ExamType ExamType { get; set; } = ExamType.Midterm;
    public string? Location { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Course Course { get; set; } = null!;
}
