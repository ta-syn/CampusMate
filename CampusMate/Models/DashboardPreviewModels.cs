namespace CampusMate.Models;

/// <summary>
/// Sample KPI card data for the Phase 03 Dashboard demonstration.
/// </summary>
public sealed record DashboardMetric(
    string Title,
    string Value,
    string Caption,
    string IconKey,
    SemanticTone Tone);

/// <summary>
/// Sample class schedule entry for today's timetable preview.
/// </summary>
public sealed record ScheduleItem(
    string CourseCode,
    string CourseName,
    string TimeRange,
    string Classroom,
    string SessionType);

/// <summary>
/// Sample upcoming assignment deadline preview.
/// </summary>
public sealed record TaskItem(
    string Title,
    string CourseCode,
    string DueLabel,
    string StatusLabel,
    SemanticTone StatusTone);

/// <summary>
/// Sample per-course attendance summary row.
/// </summary>
public sealed record AttendancePreviewItem(
    string CourseCode,
    string CourseName,
    int AttendedClasses,
    int TotalClasses,
    double Percentage,
    string StatusLabel,
    SemanticTone StatusTone)
{
    public bool IsWarning => StatusTone == SemanticTone.Warning;
}

/// <summary>
/// Sample recent activity feed item.
/// </summary>
public sealed record ActivityItem(
    string Title,
    string Detail,
    string TimeAgo,
    SemanticTone Tone);
