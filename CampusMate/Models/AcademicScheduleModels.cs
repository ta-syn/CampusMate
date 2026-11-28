using System;
using System.Collections.Generic;
using System.Globalization;

namespace CampusMate.Models;

/// <summary>
/// Input model for creating or updating a recurring weekly <see cref="ClassSchedule"/>.
/// </summary>
public sealed record ClassScheduleInput(
    int CourseId,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string Room);

/// <summary>
/// Input model for recording or updating a course <see cref="Attendance"/> entry.
/// </summary>
public sealed record AttendanceInput(
    int CourseId,
    DateOnly ClassDate,
    AttendanceStatus Status,
    string? Remarks);

/// <summary>
/// Time-of-day state for a class scheduled on the current calendar weekday.
/// </summary>
public enum ScheduleTimeStatus
{
    Upcoming = 0,
    InProgress = 1,
    Completed = 2
}

/// <summary>
/// UI-friendly projection wrapping a persisted <see cref="ClassSchedule"/> with course info and time labels.
/// </summary>
public sealed record ClassScheduleItem
{
    public ClassScheduleItem(ClassSchedule schedule, ScheduleTimeStatus? todayStatus = null)
    {
        SourceSchedule = schedule;
        Id = schedule.Id;
        CourseId = schedule.CourseId;
        CourseCode = schedule.Course?.CourseCode ?? $"Course #{schedule.CourseId}";
        CourseName = schedule.Course?.CourseName ?? "Unknown Course";
        DayOfWeek = schedule.DayOfWeek;
        DayTitle = schedule.DayOfWeek.ToString();
        StartTime = schedule.StartTime;
        EndTime = schedule.EndTime;
        Room = schedule.Room;
        TimeRangeDisplay = $"{FormatTime(schedule.StartTime)} – {FormatTime(schedule.EndTime)}";
        DurationDisplay = $"{(schedule.EndTime - schedule.StartTime).TotalMinutes:0} min";
        TodayStatus = todayStatus;

        (StatusBadgeLabel, StatusTone) = todayStatus switch
        {
            ScheduleTimeStatus.InProgress => ("In Progress", SemanticTone.Success),
            ScheduleTimeStatus.Upcoming => ("Upcoming", SemanticTone.Primary),
            ScheduleTimeStatus.Completed => ("Completed", SemanticTone.Neutral),
            _ => (schedule.DayOfWeek.ToString()[..3], SemanticTone.Accent)
        };
    }

    public ClassSchedule SourceSchedule { get; }
    public int Id { get; }
    public int CourseId { get; }
    public string CourseCode { get; }
    public string CourseName { get; }
    public DayOfWeek DayOfWeek { get; }
    public string DayTitle { get; }
    public TimeOnly StartTime { get; }
    public TimeOnly EndTime { get; }
    public string Room { get; }
    public string TimeRangeDisplay { get; }
    public string DurationDisplay { get; }
    public ScheduleTimeStatus? TodayStatus { get; }
    public string StatusBadgeLabel { get; }
    public SemanticTone StatusTone { get; }

    public static string FormatTime(TimeOnly time) =>
        time.ToString("hh:mm tt", CultureInfo.InvariantCulture);
}

/// <summary>
/// Groups sorted class schedule entries under a single weekday for the weekly routine view.
/// </summary>
public sealed record WeekdayScheduleGroup(
    DayOfWeek Day,
    string DayTitle,
    bool IsToday,
    IReadOnlyList<ClassScheduleItem> Classes)
{
    public bool HasClasses => Classes.Count > 0;
    public bool IsEmptyDay => Classes.Count == 0;
    public string ClassCountLabel => Classes.Count == 0
        ? "No Classes"
        : Classes.Count == 1 ? "1 Class" : $"{Classes.Count} Classes";
}

/// <summary>
/// Calculated per-course attendance counts and percentage summary.
/// </summary>
public sealed record CourseAttendanceSummary(
    int CourseId,
    string CourseCode,
    string CourseName,
    int PresentCount,
    int AbsentCount,
    int LateCount,
    int TotalRecordedClasses,
    double? AttendancePercentage,
    string PercentageDisplay,
    double ProgressValue,
    bool IsWarning,
    string StatusLabel,
    SemanticTone StatusTone);

/// <summary>
/// Weighted overall attendance summary across all courses.
/// </summary>
public sealed record OverallAttendanceSummary(
    int TotalCourses,
    int CoursesWithRecords,
    int TotalPresent,
    int TotalAbsent,
    int TotalLate,
    int TotalRecordedClasses,
    double? OverallPercentage,
    string PercentageDisplay,
    string BreakdownSummary,
    SemanticTone StatusTone);

/// <summary>
/// UI-friendly projection wrapping a persisted <see cref="Attendance"/> log row.
/// </summary>
public sealed record AttendanceHistoryItem
{
    public AttendanceHistoryItem(Attendance record)
    {
        SourceRecord = record;
        Id = record.Id;
        CourseId = record.CourseId;
        CourseCode = record.Course?.CourseCode ?? $"Course #{record.CourseId}";
        CourseName = record.Course?.CourseName ?? "Unknown Course";
        ClassDate = record.ClassDate;
        DateDisplay = record.ClassDate.ToString("MMM d, yyyy (ddd)", CultureInfo.InvariantCulture);
        Status = record.Status;
        StatusLabel = record.Status.ToString();
        StatusTone = record.Status switch
        {
            AttendanceStatus.Present => SemanticTone.Success,
            AttendanceStatus.Late => SemanticTone.Warning,
            AttendanceStatus.Absent => SemanticTone.Danger,
            _ => SemanticTone.Neutral
        };
        Remarks = record.Remarks ?? string.Empty;
        HasRemarks = !string.IsNullOrWhiteSpace(record.Remarks);
    }

    public Attendance SourceRecord { get; }
    public int Id { get; }
    public int CourseId { get; }
    public string CourseCode { get; }
    public string CourseName { get; }
    public DateOnly ClassDate { get; }
    public string DateDisplay { get; }
    public AttendanceStatus Status { get; }
    public string StatusLabel { get; }
    public SemanticTone StatusTone { get; }
    public string Remarks { get; }
    public bool HasRemarks { get; }
}

/// <summary>
/// Status filter options for the Attendance history view.
/// </summary>
public enum AttendanceStatusFilter
{
    All = 0,
    Present = 1,
    Absent = 2,
    Late = 3
}

/// <summary>
/// Real SQLite-backed snapshot displayed on the Dashboard view.
/// </summary>
public sealed record DashboardSummarySnapshot(
    string? ActiveStudentName,
    string? ActiveStudentContext,
    int ActiveCourseCount,
    double TotalCredits,
    int WeeklyScheduleCount,
    IReadOnlyList<DashboardMetric> SummaryMetrics,
    IReadOnlyList<ClassScheduleItem> TodaysSchedule,
    string TodayScheduleSubtitle,
    string TodayScheduleBadgeText,
    SemanticTone TodayScheduleBadgeTone,
    IReadOnlyList<CourseAttendanceSummary> CourseAttendanceOverview,
    OverallAttendanceSummary OverallAttendance,
    IReadOnlyList<Course> EnrolledCourses,
    AssignmentSummaryMetrics AssignmentSummary,
    IReadOnlyList<AssignmentListItem> UpcomingAssignments,
    ExamSummaryMetrics ExamSummary,
    IReadOnlyList<ExamListItem> UpcomingExams,
    IReadOnlyList<DeadlineAlertItem> DeadlineReminders,
    NoteSummaryMetrics NoteSummary,
    StudyPlannerSummaryMetrics StudySummary,
    IReadOnlyList<StudyTaskListItem> TodayStudyTasks,
    IReadOnlyList<StudyTaskListItem> UpcomingStudyTasks);