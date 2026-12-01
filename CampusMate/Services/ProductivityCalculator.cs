using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Shared, pure domain calculation helpers for Notes summaries, Study Task status evaluation,
/// Monday-start weekly planner calculations, and zero-safe study completion percentages.
/// </summary>
public static class ProductivityCalculator
{
    /// <summary>
    /// Computes task completion rate using: (CompletedTasks / TotalTasks) * 100.
    /// Returns null when TotalTasks == 0 to avoid division by zero.
    /// </summary>
    public static double? CalculateCompletionPercentage(int completedCount, int totalCount)
    {
        if (totalCount <= 0)
        {
            return null;
        }

        return Math.Round((double)completedCount / totalCount * 100.0, 2);
    }

    public static string FormatPercentage(double? percentage) =>
        percentage.HasValue
            ? $"{percentage.Value.ToString("0.##", CultureInfo.InvariantCulture)}%"
            : "N/A";

    /// <summary>
    /// Determines whether a StudyTask is Completed, Overdue, or Pending without persisting "Overdue".
    /// </summary>
    public static (StudyTaskStatusState Status, string Label, SemanticTone Tone) ClassifyStudyTaskStatus(
        DateOnly? dueDate,
        bool isCompleted,
        DateOnly todayLocal)
    {
        if (isCompleted)
        {
            return (StudyTaskStatusState.Completed, "Completed", SemanticTone.Success);
        }

        if (dueDate.HasValue && dueDate.Value < todayLocal)
        {
            var lateDays = todayLocal.DayNumber - dueDate.Value.DayNumber;
            var label = lateDays == 1 ? "Overdue · 1 day" : $"Overdue · {lateDays} days";
            return (StudyTaskStatusState.Overdue, label, SemanticTone.Danger);
        }

        if (dueDate.HasValue && dueDate.Value == todayLocal)
        {
            return (StudyTaskStatusState.Pending, "Due Today", SemanticTone.Warning);
        }

        return (StudyTaskStatusState.Pending, "Pending", SemanticTone.Primary);
    }

    public static StudyTaskListItem ToStudyTaskListItem(StudyTask task, DateOnly todayLocal)
    {
        ArgumentNullException.ThrowIfNull(task);

        DateOnly? normalizedDueDate = task.DueDate.HasValue
            ? AcademicDeadlinesCalculator.NormalizeToLocalDate(task.DueDate.Value)
            : null;

        var (status, label, tone) = ClassifyStudyTaskStatus(normalizedDueDate, task.IsCompleted, todayLocal);

        return new StudyTaskListItem(
            task: task,
            normalizedDueDate: normalizedDueDate,
            calculatedStatus: status,
            statusLabel: label,
            statusTone: tone,
            priorityLabel: AcademicDeadlinesCalculator.FormatPriority(task.Priority),
            priorityTone: AcademicDeadlinesCalculator.GetPriorityTone(task.Priority));
    }

    /// <summary>
    /// Resolves Monday as the consistent start of the planner week across month and year boundaries.
    /// </summary>
    public static DateOnly GetMondayOfWeek(DateOnly referenceDate)
    {
        var daysSinceMonday = ((int)referenceDate.DayOfWeek + 6) % 7;
        return referenceDate.AddDays(-daysSinceMonday);
    }

    public static IReadOnlyList<StudyPlannerDayColumn> BuildWeeklyPlannerDays(
        DateOnly weekStartMonday,
        IReadOnlyList<StudyTaskListItem> allTasks,
        DateOnly selectedDate,
        DateOnly todayLocal)
    {
        ArgumentNullException.ThrowIfNull(allTasks);

        var tasksByDate = allTasks
            .Where(t => t.DueDate.HasValue)
            .GroupBy(t => t.DueDate!.Value)
            .ToDictionary(
                g => g.Key,
                g => g.OrderBy(t => t.IsCompleted)
                    .ThenByDescending(t => t.Priority)
                    .ThenBy(t => t.Title, StringComparer.OrdinalIgnoreCase)
                    .ToList());

        var columns = new List<StudyPlannerDayColumn>(7);
        for (var i = 0; i < 7; i++)
        {
            var date = weekStartMonday.AddDays(i);
            IReadOnlyList<StudyTaskListItem> dayTasks = tasksByDate.TryGetValue(date, out var found)
                ? found
                : [];

            var completed = dayTasks.Count(t => t.IsCompleted);
            var total = dayTasks.Count;
            var summary = total == 0 ? "0 tasks" : $"{completed}/{total} done";

            columns.Add(new StudyPlannerDayColumn(
                Date: date,
                DayShortLabel: date.ToString("ddd", CultureInfo.InvariantCulture),
                DayNumberLabel: date.ToString("MMM d", CultureInfo.InvariantCulture),
                FullDayLabel: date.ToString("dddd, MMM d, yyyy", CultureInfo.InvariantCulture),
                IsToday: date == todayLocal,
                IsSelected: date == selectedDate,
                Tasks: dayTasks,
                TotalCount: total,
                CompletedCount: completed,
                CountSummary: summary));
        }

        return columns;
    }

    public static StudyPlannerSummaryMetrics SummarizeStudyTasks(
        IReadOnlyList<StudyTaskListItem> allTasks,
        DateOnly weekStartMonday,
        DateOnly todayLocal)
    {
        ArgumentNullException.ThrowIfNull(allTasks);

        var total = allTasks.Count;
        var completed = allTasks.Count(t => t.IsCompleted);
        var overdue = allTasks.Count(t => t.IsOverdue);
        var pending = allTasks.Count(t => !t.IsCompleted); // All active unfinished tasks (including overdue)
        var todayCount = allTasks.Count(t => t.DueDate == todayLocal);

        var percentage = CalculateCompletionPercentage(completed, total);
        var percentageDisplay = FormatPercentage(percentage);

        var weekEndSunday = weekStartMonday.AddDays(6);
        var weeklyTasks = allTasks
            .Where(t => t.DueDate.HasValue && t.DueDate.Value >= weekStartMonday && t.DueDate.Value <= weekEndSunday)
            .ToList();
        var weeklyTotal = weeklyTasks.Count;
        var weeklyCompleted = weeklyTasks.Count(t => t.IsCompleted);
        var weeklyPercentage = CalculateCompletionPercentage(weeklyCompleted, weeklyTotal);

        var tone = !percentage.HasValue
            ? SemanticTone.Neutral
            : percentage.Value >= 80.0
                ? SemanticTone.Success
                : percentage.Value >= 40.0 ? SemanticTone.Primary : SemanticTone.Warning;

        return new StudyPlannerSummaryMetrics(
            TotalCount: total,
            PendingCount: pending,
            CompletedCount: completed,
            OverdueCount: overdue,
            TodayCount: todayCount,
            CompletionPercentage: percentage,
            CompletionPercentageDisplay: percentageDisplay,
            CompletionProgressValue: percentage ?? 0.0,
            WeeklyTotalCount: weeklyTotal,
            WeeklyCompletedCount: weeklyCompleted,
            WeeklyPercentageDisplay: FormatPercentage(weeklyPercentage),
            CompletionTone: tone);
    }

    public static NoteSummaryMetrics SummarizeNotes(IReadOnlyList<NoteListItem> allNotes)
    {
        ArgumentNullException.ThrowIfNull(allNotes);

        var pinned = allNotes
            .Where(n => n.IsPinned)
            .OrderByDescending(n => n.SourceNote.UpdatedAt)
            .ThenByDescending(n => n.Id)
            .ToList();

        var recent = allNotes
            .OrderByDescending(n => n.SourceNote.UpdatedAt)
            .ThenByDescending(n => n.Id)
            .Take(5)
            .ToList();

        var courseLinked = allNotes.Count(n => n.CourseId.HasValue);
        var independent = allNotes.Count - courseLinked;

        return new NoteSummaryMetrics(
            TotalCount: allNotes.Count,
            PinnedCount: pinned.Count,
            CourseLinkedCount: courseLinked,
            IndependentCount: independent,
            RecentNotes: recent,
            PinnedNotes: pinned);
    }

    /// <summary>
    /// Builds a 42-day (6x7 Monday–Sunday) unified monthly calendar combining recurring classes,
    /// assignment deadlines, exams, and scheduled study tasks.
    /// </summary>
    public static IReadOnlyList<MonthlyCalendarDayCell> BuildMonthlyCalendarGrid(
        DateOnly monthAnchor,
        DateOnly today,
        DateOnly selectedDate,
        IReadOnlyList<ClassScheduleItem> schedules,
        IReadOnlyList<AssignmentListItem> assignments,
        IReadOnlyList<ExamListItem> exams,
        IReadOnlyList<StudyTaskListItem> studyTasks)
    {
        ArgumentNullException.ThrowIfNull(schedules);
        ArgumentNullException.ThrowIfNull(assignments);
        ArgumentNullException.ThrowIfNull(exams);
        ArgumentNullException.ThrowIfNull(studyTasks);

        var firstOfMonth = new DateOnly(monthAnchor.Year, monthAnchor.Month, 1);
        var leadingOffset = ((int)firstOfMonth.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        var gridStart = firstOfMonth.AddDays(-leadingOffset);

        var schedulesByDay = schedules
            .GroupBy(s => s.DayOfWeek)
            .ToDictionary(g => g.Key, g => g.OrderBy(s => s.StartTime).ToList());

        var assignmentsByDate = assignments
            .GroupBy(a => a.DueDate)
            .ToDictionary(g => g.Key, g => g.ToList());

        var examsByDate = exams
            .GroupBy(e => e.ExamDate)
            .ToDictionary(g => g.Key, g => g.ToList());

        var tasksByDate = studyTasks
            .Where(t => t.DueDate.HasValue)
            .GroupBy(t => t.DueDate!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        var cells = new List<MonthlyCalendarDayCell>(42);
        for (var i = 0; i < 42; i++)
        {
            var date = gridStart.AddDays(i);
            var isCurrentMonth = date.Year == monthAnchor.Year && date.Month == monthAnchor.Month;
            var events = new List<MonthlyCalendarEventItem>();

            if (examsByDate.TryGetValue(date, out var dayExams))
            {
                foreach (var ex in dayExams)
                {
                    events.Add(new MonthlyCalendarEventItem(
                        Kind: CalendarEventKind.Exam,
                        CategoryLabel: $"Exam · {ex.CourseCode}",
                        Title: ex.Title,
                        TimeOrMetaLabel: $"{ex.ExamDateDisplay} · {ex.LocationDisplay}",
                        Tone: SemanticTone.Danger,
                        AccentHex: CourseColorPalette.Resolve(ex.SourceExam.Course?.ColorHex, ex.CourseCode)));
                }
            }

            if (assignmentsByDate.TryGetValue(date, out var dayAssigns))
            {
                foreach (var a in dayAssigns)
                {
                    events.Add(new MonthlyCalendarEventItem(
                        Kind: CalendarEventKind.Assignment,
                        CategoryLabel: a.CourseCode,
                        Title: a.Title,
                        TimeOrMetaLabel: $"{a.DeadlineLabel} · {a.StoredStatusLabel}",
                        Tone: a.IsSubmitted ? SemanticTone.Success : SemanticTone.Warning,
                        AccentHex: CourseColorPalette.Resolve(a.SourceAssignment.Course?.ColorHex, a.CourseCode),
                        IsCompletedOrSubmitted: a.IsSubmitted));
                }
            }

            if (tasksByDate.TryGetValue(date, out var dayTasks))
            {
                foreach (var t in dayTasks)
                {
                    events.Add(new MonthlyCalendarEventItem(
                        Kind: CalendarEventKind.StudyTask,
                        CategoryLabel: t.CourseId.HasValue && !string.IsNullOrWhiteSpace(t.CourseCode) ? t.CourseCode : "Study",
                        Title: t.Title,
                        TimeOrMetaLabel: t.DurationDisplay,
                        Tone: t.IsCompleted ? SemanticTone.Success : SemanticTone.Accent,
                        AccentHex: "#8B5CF6",
                        IsCompletedOrSubmitted: t.IsCompleted));
                }
            }

            if (isCurrentMonth && schedulesByDay.TryGetValue(date.DayOfWeek, out var dayClasses))
            {
                foreach (var c in dayClasses)
                {
                    events.Add(new MonthlyCalendarEventItem(
                        Kind: CalendarEventKind.Class,
                        CategoryLabel: c.CourseCode,
                        Title: c.CourseName,
                        TimeOrMetaLabel: $"{c.TimeRangeDisplay} · {c.Room}",
                        Tone: SemanticTone.Primary,
                        AccentHex: c.CourseColorHex));
                }
            }

            cells.Add(new MonthlyCalendarDayCell(
                Date: date,
                DayNumber: date.Day,
                IsCurrentMonth: isCurrentMonth,
                IsToday: date == today,
                IsSelected: date == selectedDate,
                Events: events));
        }

        return cells;
    }
}
