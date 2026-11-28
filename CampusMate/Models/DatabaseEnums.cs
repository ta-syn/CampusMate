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
/// </summary>
public enum AssignmentStatus
{
    Pending = 1,
    InProgress = 2,
    Completed = 3,
    Overdue = 4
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
    Other = 6
}
