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
    /// Computes attendance percentage using: ((Present + Late * lateWeight) / (Present + Absent + Late)) * 100.
    /// Excused sessions are excluded from the denominator cleanly; returns null when total recorded sessions is zero.
    /// </summary>
    public static double? CalculatePercentage(
        int presentCount,
        int absentCount,
        int lateCount,
        double lateWeight = 0.0)
    {
        var total = presentCount + absentCount + lateCount;
        if (total <= 0)
        {
            return null;
        }

        var effectivePresent = presentCount + (Math.Clamp(lateWeight, 0.0, 1.0) * lateCount);
        return Math.Round((effectivePresent / total) * 100.0, 2);
    }

    public static string FormatPercentage(double? percentage) =>
        percentage.HasValue
            ? $"{percentage.Value.ToString("0.##", CultureInfo.InvariantCulture)}%"
            : "N/A";

    /// <summary>
    /// Computes how many classes can safely be skipped without dropping below targetPercent,
    /// OR how many consecutive classes must be attended to recover to targetPercent.
    /// </summary>
    public static (int SafeSkipsRemaining, int ClassesNeededToRecover, string Advice, SemanticTone Tone) CalculateMarginAdvice(
        double effectivePresent,
        int effectiveTotal,
        double targetPercent = MinimumSafeAttendanceThreshold)
    {
        var clampedTarget = Math.Clamp(targetPercent, 50.0, 100.0);
        if (effectiveTotal <= 0)
        {
            return (0, 0, $"No classes recorded · Target {clampedTarget:0.#}%", SemanticTone.Neutral);
        }

        var ratio = effectivePresent / effectiveTotal;
        var targetRatio = clampedTarget / 100.0;

        if (targetRatio >= 0.999999)
        {
            if (ratio >= 0.999999)
            {
                return (0, 0, "100% maintained · Don't miss the next class", SemanticTone.Warning);
            }

            return (0, -1, "100% target cannot be recovered once missed", SemanticTone.Danger);
        }

        if (ratio + 1e-9 >= targetRatio)
        {
            var safeSkips = Math.Max(0, (int)Math.Floor((effectivePresent / targetRatio) - effectiveTotal + 1e-9));
            if (safeSkips > 0)
            {
                var classWord = safeSkips == 1 ? "class" : "classes";
                return (
                    safeSkips,
                    0,
                    $"Safe: can miss {safeSkips} more {classWord} (min {clampedTarget:0.#}%)",
                    SemanticTone.Success);
            }

            return (
                0,
                0,
                $"On the edge: attend next class to stay ≥ {clampedTarget:0.#}%",
                SemanticTone.Warning);
        }

        var needed = Math.Max(1, (int)Math.Ceiling(((targetRatio * effectiveTotal) - effectivePresent) / (1.0 - targetRatio) - 1e-9));
        var neededWord = needed == 1 ? "class" : "classes";
        return (
            0,
            needed,
            $"Warning: attend next {needed} consecutive {neededWord} for {clampedTarget:0.#}%",
            SemanticTone.Danger);
    }

    /// <summary>
    /// Computes the attendance summary for a single course from its recorded sessions.
    /// </summary>
    public static CourseAttendanceSummary CalculateCourseSummary(
        Course course,
        IEnumerable<Attendance> attendanceRecords,
        double globalTargetPercent = MinimumSafeAttendanceThreshold,
        double lateWeight = 0.0)
    {
        ArgumentNullException.ThrowIfNull(course);
        ArgumentNullException.ThrowIfNull(attendanceRecords);

        var present = 0;
        var absent = 0;
        var late = 0;
        var excused = 0;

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
                case AttendanceStatus.Excused:
                    excused++;
                    break;
            }
        }

        return CalculateCourseSummaryFromCounts(course, present, absent, late, excused, globalTargetPercent, lateWeight);
    }

    /// <summary>
    /// Computes the attendance summary for a single course directly from aggregated counts.
    /// </summary>
    public static CourseAttendanceSummary CalculateCourseSummaryFromCounts(
        Course course,
        int present,
        int absent,
        int late,
        int excused = 0,
        double globalTargetPercent = MinimumSafeAttendanceThreshold,
        double lateWeight = 0.0)
    {
        ArgumentNullException.ThrowIfNull(course);

        var targetPercent = course.TargetAttendancePercent is { } overrideTarget
            ? Math.Clamp(overrideTarget, 50.0, 100.0)
            : Math.Clamp(globalTargetPercent, 50.0, 100.0);

        var clampedLateWeight = Math.Clamp(lateWeight, 0.0, 1.0);
        var total = present + absent + late;
        var effectivePresent = present + (clampedLateWeight * late);
        var percentage = CalculatePercentage(present, absent, late, clampedLateWeight);
        var formatted = FormatPercentage(percentage);

        if (total == 0)
        {
            var excusedNote = excused > 0
                ? $" · {excused} Excused (excluded from denominator)"
                : string.Empty;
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
                StatusLabel: excused > 0 ? $"{excused} Excused" : "No Data",
                StatusTone: SemanticTone.Neutral,
                ExcusedCount: excused,
                TargetPercent: targetPercent,
                SafeSkipsRemaining: 0,
                ClassesNeededToRecover: 0,
                MarginAdvice: $"Target {targetPercent:0.#}%{excusedNote}",
                MarginTone: SemanticTone.Neutral);
        }

        var isSafe = percentage!.Value >= targetPercent;
        var isDanger = percentage.Value < Math.Max(50.0, targetPercent - 15.0);
        var tone = isSafe ? SemanticTone.Success : isDanger ? SemanticTone.Danger : SemanticTone.Warning;
        var label = isSafe ? "Safe" : $"Below {targetPercent:0.#}%";
        var (safeSkips, needed, advice, marginTone) = CalculateMarginAdvice(effectivePresent, total, targetPercent);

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
            StatusTone: tone,
            ExcusedCount: excused,
            TargetPercent: targetPercent,
            SafeSkipsRemaining: safeSkips,
            ClassesNeededToRecover: needed,
            MarginAdvice: advice,
            MarginTone: marginTone);
    }

    /// <summary>
    /// Computes weighted overall attendance across all courses:
    /// ((Total Present + Late * lateWeight) / Total Effective Recorded Classes) * 100.
    /// </summary>
    public static OverallAttendanceSummary CalculateOverallSummary(
        IReadOnlyCollection<CourseAttendanceSummary> courseSummaries,
        double targetPercent = MinimumSafeAttendanceThreshold,
        double lateWeight = 0.0)
    {
        ArgumentNullException.ThrowIfNull(courseSummaries);

        var totalPresent = courseSummaries.Sum(s => s.PresentCount);
        var totalAbsent = courseSummaries.Sum(s => s.AbsentCount);
        var totalLate = courseSummaries.Sum(s => s.LateCount);
        var totalExcused = courseSummaries.Sum(s => s.ExcusedCount);
        var totalRecorded = totalPresent + totalAbsent + totalLate;
        var coursesWithRecords = courseSummaries.Count(s => s.TotalRecordedClasses > 0 || s.ExcusedCount > 0);
        var overallPct = CalculatePercentage(totalPresent, totalAbsent, totalLate, lateWeight);
        var formatted = FormatPercentage(overallPct);
        var clampedTarget = Math.Clamp(targetPercent, 50.0, 100.0);

        if (totalRecorded == 0)
        {
            return new OverallAttendanceSummary(
                TotalCourses: courseSummaries.Count,
                CoursesWithRecords: coursesWithRecords,
                TotalPresent: 0,
                TotalAbsent: 0,
                TotalLate: 0,
                TotalRecordedClasses: 0,
                OverallPercentage: null,
                PercentageDisplay: "N/A",
                BreakdownSummary: totalExcused > 0
                    ? $"{totalExcused} Excused recorded · no graded sessions yet"
                    : "No attendance records recorded yet",
                StatusTone: SemanticTone.Neutral,
                TotalExcused: totalExcused);
        }

        var tone = overallPct!.Value >= clampedTarget
            ? SemanticTone.Success
            : overallPct.Value < Math.Max(50.0, clampedTarget - 15.0)
                ? SemanticTone.Danger
                : SemanticTone.Warning;

        var excusedPart = totalExcused > 0 ? $" · {totalExcused} Excused" : string.Empty;
        var breakdown =
            $"{totalPresent} Present · {totalAbsent} Absent · {totalLate} Late{excusedPart} ({totalRecorded} graded · {clampedTarget:0.#}% target)";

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
            StatusTone: tone,
            TotalExcused: totalExcused);
    }
}
