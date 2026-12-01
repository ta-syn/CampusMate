using System;
using System.Collections.Generic;

namespace CampusMate.Models;

/// <summary>
/// Represents a homework, lab report, or project deliverable tied to a course.
/// </summary>
public sealed class Assignment
{
    public int Id { get; set; }
    public Guid SyncId { get; set; } = Guid.NewGuid();
    public int CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime DueDate { get; set; }
    public TimeOnly? DueTime { get; set; }
    public AssignmentStatus Status { get; set; } = AssignmentStatus.Pending;
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public double? ObtainedMarks { get; set; }
    public double? MaxMarks { get; set; }
    public double? WeightPercentage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Course Course { get; set; } = null!;
    public ICollection<StudyTask> StudyTasks { get; set; } = [];
}
