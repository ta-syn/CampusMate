using System;

namespace CampusMate.Models;

/// <summary>
/// Represents an actionable personal study task or revision goal.
/// </summary>
public sealed class StudyTask
{
    public int Id { get; set; }
    public Guid SyncId { get; set; } = Guid.NewGuid();
    public int? CourseId { get; set; }
    public int? AssignmentId { get; set; }
    public int? ExamId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime? DueDate { get; set; }
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public int? EstimatedMinutes { get; set; }
    public int LoggedFocusMinutes { get; set; }
    public StudyRecurrenceRule RecurrenceRule { get; set; } = StudyRecurrenceRule.None;
    public bool IsCompleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Course? Course { get; set; }
    public Assignment? Assignment { get; set; }
    public Exam? Exam { get; set; }
}
