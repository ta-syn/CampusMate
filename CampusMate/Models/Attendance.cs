using System;

namespace CampusMate.Models;

/// <summary>
/// Represents a student's attendance record for a specific course on a given date.
/// </summary>
public sealed class Attendance
{
    public int Id { get; set; }
    public Guid SyncId { get; set; } = Guid.NewGuid();
    public int CourseId { get; set; }
    public DateOnly ClassDate { get; set; }
    public AttendanceSessionType SessionType { get; set; } = AttendanceSessionType.Regular;
    public AttendanceStatus Status { get; set; }
    public string? Remarks { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Course Course { get; set; } = null!;
}
