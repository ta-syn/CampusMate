using System;
using System.Collections.Generic;

namespace CampusMate.Models;

/// <summary>
/// Represents a university course and links schedules, attendance, assignments, exams, and notes.
/// </summary>
public sealed class Course
{
    public int Id { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public double CreditHours { get; set; }
    public string? InstructorName { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ClassSchedule> ClassSchedules { get; set; } = [];
    public ICollection<Attendance> Attendances { get; set; } = [];
    public ICollection<Assignment> Assignments { get; set; } = [];
    public ICollection<Exam> Exams { get; set; } = [];
    public ICollection<Note> Notes { get; set; } = [];
}
