using System;

namespace CampusMate.Models;

/// <summary>
/// Course-level attendance bar &amp; threshold data point for native Skia vector visualization.
/// </summary>
public sealed record AttendanceBarPoint(
    int CourseId,
    string CourseCode,
    string CourseName,
    double Percentage,
    double TargetPercent,
    int TotalClasses,
    string ColorHex,
    bool MeetsTarget);

/// <summary>
/// Single calendar cell in the rolling multi-week study consistency heatmap.
/// </summary>
public sealed record StudyHeatmapCell(
    DateOnly Date,
    int CompletedTasks,
    int FocusMinutes,
    int IntensityLevel);

/// <summary>
/// Daily upcoming academic workload bucket across the next 14 days.
/// </summary>
public sealed record WorkloadDayPoint(
    DateOnly Date,
    string DayLabel,
    int AssignmentCount,
    int ExamCount,
    int StudyTaskCount,
    bool IsToday)
{
    public int TotalItems => AssignmentCount + ExamCount + StudyTaskCount;
}

/// <summary>
/// Course-level share of logged Pomodoro focus / completed study time for the Donut chart.
/// </summary>
public sealed record CourseStudySharePoint(
    int? CourseId,
    string CourseCode,
    string CourseName,
    int Minutes,
    double ShareFraction,
    string ColorHex)
{
    public string HoursDisplay => Minutes >= 60
        ? $"{Minutes / 60}h {Minutes % 60}m"
        : $"{Minutes}m";
}
