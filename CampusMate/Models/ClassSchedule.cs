using System;

namespace CampusMate.Models;

/// <summary>
/// Represents a recurring weekly class or lab slot belonging to a course.
/// </summary>
public sealed class ClassSchedule
{
    public int Id { get; set; }
    public Guid SyncId { get; set; } = Guid.NewGuid();
    public int CourseId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string Room { get; set; } = string.Empty;
    public AttendanceSessionType SessionKind { get; set; } = AttendanceSessionType.Lecture;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Course Course { get; set; } = null!;
}
