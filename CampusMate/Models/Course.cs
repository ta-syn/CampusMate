using System;
using System.Collections.Generic;

namespace CampusMate.Models;

/// <summary>
/// Represents a university course and links schedules, attendance, assignments, exams, and notes.
/// </summary>
public sealed class Course
{
    public int Id { get; set; }
    public Guid SyncId { get; set; } = Guid.NewGuid();
    public int? SemesterId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public double CreditHours { get; set; }
    public string? InstructorName { get; set; }
    public string? Description { get; set; }
    public double? TargetAttendancePercent { get; set; }
    public string? FinalLetterGrade { get; set; }
    public double? FinalNumericScore { get; set; }
    public string? ColorHex { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Semester? Semester { get; set; }
    public ICollection<ClassSchedule> ClassSchedules { get; set; } = [];
    public ICollection<Attendance> Attendances { get; set; } = [];
    public ICollection<Assignment> Assignments { get; set; } = [];
    public ICollection<Exam> Exams { get; set; } = [];
    public ICollection<Note> Notes { get; set; } = [];
    public ICollection<StudyTask> StudyTasks { get; set; } = [];
}
