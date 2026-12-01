using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Shared, pure domain calculation helpers for class time conflicts, today class status,
/// university weekday ordering, and weighted attendance percentages.
/// </summary>
public static class AttendanceCalculator
{
    public const double MinimumSafeAttendanceThreshold = 80.0;

    /// <summary>
    /// Standard Saturday-through-Friday university week ordering.
    /// </summary>
    public static readonly IReadOnlyList<DayOfWeek> UniversityWeekOrder =
    [
        DayOfWeek.Saturday,
        DayOfWeek.Sunday,
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday
    ];

    /// <summary>
    /// Standard half-open interval overlap check: back-to-back slots (newStart == existingEnd) do not overlap.
    /// </summary>
    public static bool HasTimeOverlap(
        TimeOnly newStart,
        TimeOnly newEnd,
        TimeOnly existingStart,
        TimeOnly existingEnd) =>
        newStart < existingEnd && newEnd > existingStart;

    /// <summary>
    /// Determines whether a class scheduled today is upcoming, currently running, or already completed.
    /// </summary>
    public static ScheduleTimeStatus ClassifyTodayStatus(
        TimeOnly startTime,
        TimeOnly endTime,
        TimeOnly currentTime)
    {
        if (currentTime < startTime)
        {
            return ScheduleTimeStatus.Upcoming;
        }

        if (currentTime >= startTime && currentTime < endTime)
        {
            return ScheduleTimeStatus.InProgress;
        }

        return ScheduleTimeStatus.Completed;
    }

    /// <summary>
    /// Computes attendance percentage using: (Present / (Present + Absent + Late)) * 100.
    /// Returns null when total recorded classes is zero to avoid division by zero.
    /// </summary>
    public static double? CalculatePercentage(int presentCount, int absentCount, int lateCount)
    {
        var total = presentCount + absentCount + lateCount;
        if (total <= 0)
        {
            return null;
        }

        return Math.Round((double)presentCount / total * 100.0, 2);
    }

    public static string FormatPercentage(double? percentage) =>
        percentage.HasValue
            ? $"{percentage.Value.ToString("0.##", CultureInfo.InvariantCulture)}%"
            : "N/A";

    /// <summary>
    /// Computes the attendance summary for a single course from its recorded sessions.
    /// </summary>
    public static CourseAttendanceSummary CalculateCourseSummary(
        Course course,
        IEnumerable<Attendance> attendanceRecords)
    {
        ArgumentNullException.ThrowIfNull(course);
        ArgumentNullException.ThrowIfNull(attendanceRecords);

        var present = 0;
        var absent = 0;
        var late = 0;

        foreach (var record in attendanceRecords)
        {
            switch (record.Status)
            {
                case AttendanceStatus.Present:
                    present++;
                    break;
                case AttendanceStatus.Absent:
                    absent++;
                    break;
                case AttendanceStatus.Late:
                    late++;
                    break;
            }
        }

        return CalculateCourseSummaryFromCounts(course, present, absent, late);
    }

    /// <summary>
    /// Computes the attendance summary for a single course directly from aggregated Present/Absent/Late counts.
    /// </summary>
    public static CourseAttendanceSummary CalculateCourseSummaryFromCounts(
        Course course,
        int present,
        int absent,
        int late)
    {
        ArgumentNullException.ThrowIfNull(course);

        var total = present + absent + late;
        var percentage = CalculatePercentage(present, absent, late);
        var formatted = FormatPercentage(percentage);

        if (total == 0)
        {
            return new CourseAttendanceSummary(
                CourseId: course.Id,
                CourseCode: course.CourseCode,
                CourseName: course.CourseName,
                PresentCount: 0,
                AbsentCount: 0,
                LateCount: 0,
                TotalRecordedClasses: 0,
                AttendancePercentage: null,
                PercentageDisplay: "N/A",
                ProgressValue: 0,
                IsWarning: false,
                StatusLabel: "No Data",
                StatusTone: SemanticTone.Neutral);
        }

        var isSafe = percentage!.Value >= MinimumSafeAttendanceThreshold;
        var isDanger = percentage.Value < 65.0;
        var tone = isSafe ? SemanticTone.Success : isDanger ? SemanticTone.Danger : SemanticTone.Warning;
        var label = isSafe ? "Safe" : "Below 80%";

        return new CourseAttendanceSummary(
            CourseId: course.Id,
            CourseCode: course.CourseCode,
            CourseName: course.CourseName,
            PresentCount: present,
            AbsentCount: absent,
            LateCount: late,
            TotalRecordedClasses: total,
            AttendancePercentage: percentage,
            PercentageDisplay: formatted,
            ProgressValue: percentage.Value,
            IsWarning: !isSafe,
            StatusLabel: label,
            StatusTone: tone);
    }

    /// <summary>
    /// Computes weighted overall attendance across all courses:
    /// (Total Present Across Courses / Total Recorded Classes Across Courses) * 100.
    /// </summary>
    public static OverallAttendanceSummary CalculateOverallSummary(
        IReadOnlyCollection<CourseAttendanceSummary> courseSummaries)
    {
        ArgumentNullException.ThrowIfNull(courseSummaries);

        var totalPresent = courseSummaries.Sum(s => s.PresentCount);
        var totalAbsent = courseSummaries.Sum(s => s.AbsentCount);
        var totalLate = courseSummaries.Sum(s => s.LateCount);
        var totalRecorded = totalPresent + totalAbsent + totalLate;
        var coursesWithRecords = courseSummaries.Count(s => s.TotalRecordedClasses > 0);
        var overallPct = CalculatePercentage(totalPresent, totalAbsent, totalLate);
        var formatted = FormatPercentage(overallPct);

        if (totalRecorded == 0)
        {
            return new OverallAttendanceSummary(
                TotalCourses: courseSummaries.Count,
                CoursesWithRecords: 0,
                TotalPresent: 0,
                TotalAbsent: 0,
                TotalLate: 0,
                TotalRecordedClasses: 0,
                OverallPercentage: null,
                PercentageDisplay: "N/A",
                BreakdownSummary: "No attendance records recorded yet",
                StatusTone: SemanticTone.Neutral);
        }

        var tone = overallPct!.Value >= MinimumSafeAttendanceThreshold
            ? SemanticTone.Success
            : overallPct.Value < 65.0
                ? SemanticTone.Danger
                : SemanticTone.Warning;

        var breakdown =
            $"{totalPresent} Present · {totalAbsent} Absent · {totalLate} Late ({totalRecorded} total)";

        return new OverallAttendanceSummary(
            TotalCourses: courseSummaries.Count,
            CoursesWithRecords: coursesWithRecords,
            TotalPresent: totalPresent,
            TotalAbsent: totalAbsent,
            TotalLate: totalLate,
            TotalRecordedClasses: totalRecorded,
            OverallPercentage: overallPct,
            PercentageDisplay: formatted,
            BreakdownSummary: breakdown,
            StatusTone: tone);
    }
}