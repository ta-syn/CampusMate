using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Pure chart dataset calculators for Dashboard and Attendance visual analytics.
/// </summary>
public static class DashboardAnalyticsCalculator
{
    public static IReadOnlyList<AttendanceBarPoint> BuildAttendanceBars(
        IReadOnlyList<CourseAttendanceSummary> attendanceSummaries,
        IReadOnlyDictionary<int, Course>? coursesById = null,
        double fallbackTargetPercent = 75.0)
    {
        ArgumentNullException.ThrowIfNull(attendanceSummaries);

        var clampedFallback = Math.Clamp(fallbackTargetPercent, 50.0, 100.0);
        return attendanceSummaries
            .OrderBy(s => s.CourseCode, StringComparer.OrdinalIgnoreCase)
            .Select(s =>
            {
                Course? course = null;
                coursesById?.TryGetValue(s.CourseId, out course);
                var target = course?.TargetAttendancePercent ?? s.TargetPercent;
                if (target < 50.0)
                {
                    target = clampedFallback;
                }

                var pct = s.TotalRecordedClasses > 0 && s.AttendancePercentage.HasValue
                    ? Math.Round(s.AttendancePercentage.Value, 1)
                    : 0.0;
                var colorHex = CourseColorPalette.Resolve(course?.ColorHex, s.CourseCode);

                return new AttendanceBarPoint(
                    CourseId: s.CourseId,
                    CourseCode: s.CourseCode,
                    CourseName: s.CourseName,
                    Percentage: pct,
                    TargetPercent: target,
                    TotalClasses: s.TotalRecordedClasses,
                    ColorHex: colorHex,
                    MeetsTarget: s.TotalRecordedClasses == 0 || pct >= target);
            })
            .ToList();
    }

    public static IReadOnlyList<StudyHeatmapCell> BuildStudyHeatmap(
        IReadOnlyList<StudyTaskListItem> tasks,
        DateOnly? todayLocalOverride = null,
        int weeks = 16)
    {
        ArgumentNullException.ThrowIfNull(tasks);

        var today = todayLocalOverride ?? DateOnly.FromDateTime(DateTime.Today);
        var weekCount = Math.Clamp(weeks, 4, 52);

        // Align end of grid to the Sunday of today's week so rows represent Mon..Sun cleanly.
        var daysSinceMonday = ((int)today.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        var currentWeekMonday = today.AddDays(-daysSinceMonday);
        var startMonday = currentWeekMonday.AddDays(-(weekCount - 1) * 7);
        var totalDays = weekCount * 7;

        var activityByDate = new Dictionary<DateOnly, (int Completed, int Minutes)>();
        foreach (var task in tasks)
        {
            if (!task.IsCompleted && task.LoggedFocusMinutes <= 0)
            {
                continue;
            }

            var activityDate = AcademicDeadlinesCalculator.NormalizeToLocalDate(task.SourceTask.UpdatedAt);
            if (activityDate < startMonday || activityDate > today)
            {
                continue;
            }

            activityByDate.TryGetValue(activityDate, out var current);
            activityByDate[activityDate] = (
                current.Completed + (task.IsCompleted ? 1 : 0),
                current.Minutes + Math.Max(0, task.LoggedFocusMinutes));
        }

        var cells = new List<StudyHeatmapCell>(totalDays);
        for (var i = 0; i < totalDays; i++)
        {
            var date = startMonday.AddDays(i);
            activityByDate.TryGetValue(date, out var metric);

            var score = (metric.Completed * 25) + metric.Minutes;
            var level = date > today
                ? 0
                : score switch
                {
                    <= 0 => 0,
                    < 25 => 1,
                    < 55 => 2,
                    < 95 => 3,
                    _ => 4
                };

            cells.Add(new StudyHeatmapCell(
                Date: date,
                CompletedTasks: metric.Completed,
                FocusMinutes: metric.Minutes,
                IntensityLevel: level));
        }

        return cells;
    }

    public static IReadOnlyList<WorkloadDayPoint> BuildUpcomingWorkload(
        IReadOnlyList<AssignmentListItem> assignments,
        IReadOnlyList<ExamListItem> exams,
        IReadOnlyList<StudyTaskListItem> studyTasks,
        DateOnly? todayLocalOverride = null,
        int days = 14)
    {
        ArgumentNullException.ThrowIfNull(assignments);
        ArgumentNullException.ThrowIfNull(exams);
        ArgumentNullException.ThrowIfNull(studyTasks);

        var today = todayLocalOverride ?? DateOnly.FromDateTime(DateTime.Today);
        var span = Math.Clamp(days, 7, 30);
        var points = new List<WorkloadDayPoint>(span);

        for (var i = 0; i < span; i++)
        {
            var day = today.AddDays(i);
            var assignCount = assignments.Count(a => !a.IsSubmitted && a.DueDate == day);
            var examCount = exams.Count(e => e.ExamDate == day);
            var taskCount = studyTasks.Count(t => !t.IsCompleted && t.DueDate == day);

            points.Add(new WorkloadDayPoint(
                Date: day,
                DayLabel: day.ToString("MMM d", CultureInfo.InvariantCulture),
                AssignmentCount: assignCount,
                ExamCount: examCount,
                StudyTaskCount: taskCount,
                IsToday: i == 0));
        }

        return points;
    }

    public static IReadOnlyList<CourseStudySharePoint> BuildStudyHoursDistribution(
        IReadOnlyList<StudyTaskListItem> studyTasks,
        IReadOnlyDictionary<int, Course>? coursesById = null)
    {
        ArgumentNullException.ThrowIfNull(studyTasks);

        var totals = new Dictionary<int, (int? CourseId, string Code, string Name, string ColorHex, int Minutes)>();
        foreach (var task in studyTasks)
        {
            var effectiveMinutes = task.LoggedFocusMinutes > 0
                ? task.LoggedFocusMinutes
                : (task.IsCompleted ? Math.Max(0, task.EstimatedMinutes ?? 25) : 0);

            if (effectiveMinutes <= 0)
            {
                continue;
            }

            var courseId = task.CourseId;
            var key = courseId ?? 0;

            Course? course = null;
            if (courseId.HasValue)
            {
                coursesById?.TryGetValue(courseId.Value, out course);
            }

            var code = !string.IsNullOrWhiteSpace(course?.CourseCode)
                ? course.CourseCode
                : (!string.IsNullOrWhiteSpace(task.CourseCode) && courseId.HasValue ? task.CourseCode : "General");
            var name = !string.IsNullOrWhiteSpace(course?.CourseName)
                ? course.CourseName
                : (courseId.HasValue ? (task.SourceTask.Course?.CourseName ?? code) : "Independent Study");
            var colorHex = courseId.HasValue
                ? CourseColorPalette.Resolve(course?.ColorHex, code)
                : "#64748B";

            totals.TryGetValue(key, out var existing);
            totals[key] = (courseId, code, name, colorHex, existing.Minutes + effectiveMinutes);
        }

        var totalAllMinutes = totals.Values.Sum(v => v.Minutes);
        if (totalAllMinutes <= 0)
        {
            return [];
        }

        return totals.Values
            .OrderByDescending(v => v.Minutes)
            .ThenBy(v => v.Code, StringComparer.OrdinalIgnoreCase)
            .Select(v => new CourseStudySharePoint(
                CourseId: v.CourseId,
                CourseCode: v.Code,
                CourseName: v.Name,
                Minutes: v.Minutes,
                ShareFraction: (double)v.Minutes / totalAllMinutes,
                ColorHex: v.ColorHex))
            .ToList();
    }
}
