namespace CampusMate.Models;

/// <summary>
/// Clean validated input transfer model for creating or updating the active student profile.
/// </summary>
public sealed record StudentInput(
    string FullName,
    string StudentId,
    string Email,
    string Department,
    string University,
    string Semester);

/// <summary>
/// Clean validated input transfer model for creating or updating a course record.
/// </summary>
public sealed record CourseInput(
    string CourseCode,
    string CourseName,
    double CreditHours,
    string? InstructorName,
    string? Description,
    int? SemesterId = null,
    double? TargetAttendancePercent = null,
    string? FinalLetterGrade = null,
    double? FinalNumericScore = null,
    string? ColorHex = null);

/// <summary>
/// Supported credit-hour filters backed directly by <see cref="Course.CreditHours"/>.
/// </summary>
public enum CourseCreditFilter
{
    All = 0,
    UpToTwo = 1,
    Three = 2,
    FourOrMore = 3
}

/// <summary>
/// Supported sort orders for the Courses workspace.
/// </summary>
public enum CourseSortOption
{
    CourseName = 0,
    CourseCode = 1,
    CreditHours = 2,
    RecentlyAdded = 3
}
