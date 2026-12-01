namespace CampusMate.Models;

/// <summary>
/// Attendance status recorded for a single class session.
/// </summary>
public enum AttendanceStatus
{
    Present = 1,
    Absent = 2,
    Late = 3,
    Excused = 4
}

/// <summary>
/// Workflow status for a course assignment.
/// Phase 07 persists Pending, InProgress, or Submitted cleanly as strings while computing
/// Overdue dynamically from DueDate; Completed/Overdue remain here for Phase 04 schema compatibility.
/// </summary>
public enum AssignmentStatus
{
    Pending = 1,
    InProgress = 2,
    Completed = 3,
    Overdue = 4,
    Submitted = 5
}

/// <summary>
/// Shared urgency level for assignments and personal study tasks.
/// </summary>
public enum TaskPriority
{
    Low = 1,
    Medium = 2,
    High = 3
}

/// <summary>
/// Assessment category for a scheduled course exam.
/// </summary>
public enum ExamType
{
    Quiz = 1,
    Midterm = 2,
    Final = 3,
    LabTest = 4,
    Presentation = 5,
    Other = 6,
    ClassTest = 7,
    Practical = 8
}

/// <summary>
/// Distinguishes Lecture, Lab, Tutorial, and Regular attendance sessions on the same calendar date.
/// </summary>
public enum AttendanceSessionType
{
    Regular = 0,
    Lecture = 1,
    Lab = 2,
    Tutorial = 3,
    Extra = 4
}

/// <summary>
/// Grading scale presets for GPA and CGPA calculation.
/// </summary>
public enum GradeScalePreset
{
    Aiub40 = 0,
    UgcBangladesh40 = 1,
    UsStandard40 = 2
}

/// <summary>
/// Optional recurrence cadence for study habits and planner tasks.
/// </summary>
public enum StudyRecurrenceRule
{
    None = 0,
    Daily = 1,
    Weekdays = 2,
    Weekly = 3
}
