using System;
using System.Collections.Generic;
using System.Linq;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Centralized, pure domain helpers for Assignment deadline classification, Overdue detection,
/// Exam calendar-day countdowns, and in-app reminder generation.
/// </summary>
public static class AcademicDeadlinesCalculator
{
    public const int DueSoonThresholdDays = 7;

    /// <summary>
    /// Converts persisted <see cref="DateTime"/> values cleanly into a local calendar <see cref="DateOnly"/>
    /// without timezone-drift bugs between midnight UI dates and UTC timestamps.
    /// </summary>
    public static DateOnly NormalizeToLocalDate(DateTime value)
    {
        var normalized = value.Kind == DateTimeKind.Utc
            ? value.ToLocalTime()
            : value;

        return DateOnly.FromDateTime(normalized);
    }

    public static bool IsSubmittedStatus(AssignmentStatus status) =>
        status is AssignmentStatus.Submitted or AssignmentStatus.Completed;

    public static string FormatAssignmentStatus(AssignmentStatus status) => status switch
    {
        AssignmentStatus.Pending => "Pending",
        AssignmentStatus.InProgress => "In Progress",
        AssignmentStatus.Submitted or AssignmentStatus.Completed => "Submitted",
        AssignmentStatus.Overdue => "Pending",
        _ => status.ToString()
    };

    public static SemanticTone GetStoredStatusTone(AssignmentStatus status) => status switch
    {
        AssignmentStatus.Submitted or AssignmentStatus.Completed => SemanticTone.Success,
        AssignmentStatus.InProgress => SemanticTone.Primary,
        _ => SemanticTone.Warning
    };

    public static string FormatPriority(TaskPriority priority) => priority switch
    {
        TaskPriority.Low => "Low Priority",
        TaskPriority.Medium => "Medium Priority",
        TaskPriority.High => "High Priority",
        _ => priority.ToString()
    };

    public static SemanticTone GetPriorityTone(TaskPriority priority) => priority switch
    {
        TaskPriority.High => SemanticTone.Danger,
        TaskPriority.Medium => SemanticTone.Warning,
        _ => SemanticTone.Neutral
    };

    public static string FormatExamType(ExamType examType) => examType switch
    {
        ExamType.ClassTest => "Class Test",
        ExamType.LabTest => "Lab Test",
        _ => examType.ToString()
    };

    public static SemanticTone GetExamTypeTone(ExamType examType) => examType switch
    {
        ExamType.Final => SemanticTone.Danger,
        ExamType.Midterm => SemanticTone.Warning,
        ExamType.Quiz or ExamType.ClassTest => SemanticTone.Primary,
        ExamType.Practical or ExamType.LabTest => SemanticTone.Accent,
        _ => SemanticTone.Neutral
    };

    /// <summary>
    /// Converts a persisted <see cref="Assignment"/> into an <see cref="AssignmentListItem"/>
    /// with live Overdue and deadline classification.
    /// </summary>
    public static AssignmentListItem ToAssignmentListItem(Assignment assignment, DateOnly todayLocal)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        var dueDate = NormalizeToLocalDate(assignment.DueDate);
        var isSubmitted = IsSubmittedStatus(assignment.Status);
        var daysDelta = dueDate.DayNumber - todayLocal.DayNumber;

        AssignmentDeadlineState deadlineState;
        string deadlineLabel;
        SemanticTone deadlineTone;
        var isOverdue = false;

        if (isSubmitted)
        {
            deadlineState = AssignmentDeadlineState.Submitted;
            deadlineLabel = "Submitted";
            deadlineTone = SemanticTone.Success;
        }
        else if (daysDelta < 0)
        {
            isOverdue = true;
            deadlineState = AssignmentDeadlineState.Overdue;
            var overdueDays = Math.Abs(daysDelta);
            deadlineLabel = overdueDays == 1 ? "Overdue · 1 day late" : $"Overdue · {overdueDays} days late";
            deadlineTone = SemanticTone.Danger;
        }
        else if (daysDelta == 0)
        {
            deadlineState = AssignmentDeadlineState.DueToday;
            deadlineLabel = "Due Today";
            deadlineTone = SemanticTone.Danger;
        }
        else if (daysDelta == 1)
        {
            deadlineState = AssignmentDeadlineState.DueTomorrow;
            deadlineLabel = "Due Tomorrow";
            deadlineTone = SemanticTone.Warning;
        }
        else if (daysDelta <= DueSoonThresholdDays)
        {
            deadlineState = AssignmentDeadlineState.DueSoon;
            deadlineLabel = $"Due Soon · {daysDelta} days left";
            deadlineTone = SemanticTone.Warning;
        }
        else
        {
            deadlineState = AssignmentDeadlineState.Upcoming;
            deadlineLabel = $"Due in {daysDelta} days";
            deadlineTone = SemanticTone.Primary;
        }

        return new AssignmentListItem(
            assignment: assignment,
            normalizedDueDate: dueDate,
            isSubmitted: isSubmitted,
            isOverdue: isOverdue,
            deadlineDaysDelta: daysDelta,
            deadlineState: deadlineState,
            deadlineLabel: deadlineLabel,
            deadlineTone: deadlineTone,
            storedStatusLabel: FormatAssignmentStatus(assignment.Status),
            storedStatusTone: GetStoredStatusTone(assignment.Status),
            priorityLabel: FormatPriority(assignment.Priority),
            priorityTone: GetPriorityTone(assignment.Priority));
    }

    public static AssignmentSummaryMetrics SummarizeAssignments(
        IReadOnlyList<AssignmentListItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var total = items.Count;
        var pending = items.Count(a => !a.IsSubmitted && a.StoredStatus != AssignmentStatus.InProgress);
        var inProgress = items.Count(a => !a.IsSubmitted && a.StoredStatus == AssignmentStatus.InProgress);
        var submitted = items.Count(a => a.IsSubmitted);
        var overdue = items.Count(a => a.IsOverdue);

        var nearest = items
            .Where(a => !a.IsSubmitted && !a.IsOverdue)
            .OrderBy(a => a.DueDate)
            .ThenByDescending(a => a.Priority)
            .FirstOrDefault()
            ?? items
                .Where(a => !a.IsSubmitted)
                .OrderBy(a => a.DueDate)
                .FirstOrDefault();

        var nearestText = nearest is null
            ? (total == 0 ? "No assignments scheduled" : "All assignments submitted")
            : $"{nearest.CourseCode}: {nearest.Title} ({nearest.DeadlineLabel})";

        return new AssignmentSummaryMetrics(
            TotalCount: total,
            PendingCount: pending,
            InProgressCount: inProgress,
            SubmittedCount: submitted,
            OverdueCount: overdue,
            NearestDeadlineSummary: nearestText,
            NearestAssignment: nearest);
    }

    /// <summary>
    /// Converts a persisted <see cref="Exam"/> into an <see cref="ExamListItem"/> using exact
    /// calendar-day difference without inventing exam start times.
    /// </summary>
    public static ExamListItem ToExamListItem(Exam exam, DateOnly todayLocal)
    {
        ArgumentNullException.ThrowIfNull(exam);

        var examDate = NormalizeToLocalDate(exam.ExamDate);
        var daysUntil = examDate.DayNumber - todayLocal.DayNumber;
        var isUpcoming = daysUntil >= 0;
        var isCompleted = daysUntil < 0;

        string countdownLabel;
        SemanticTone countdownTone;

        if (daysUntil < 0)
        {
            countdownLabel = "Exam date passed";
            countdownTone = SemanticTone.Neutral;
        }
        else if (daysUntil == 0)
        {
            countdownLabel = "Exam today";
            countdownTone = SemanticTone.Danger;
        }
        else if (daysUntil == 1)
        {
            countdownLabel = "Exam tomorrow";
            countdownTone = SemanticTone.Warning;
        }
        else if (daysUntil <= 3)
        {
            countdownLabel = $"Exam in {daysUntil} days";
            countdownTone = SemanticTone.Warning;
        }
        else if (daysUntil <= 7)
        {
            countdownLabel = $"Exam in {daysUntil} days";
            countdownTone = SemanticTone.Accent;
        }
        else
        {
            countdownLabel = $"Exam in {daysUntil} days";
            countdownTone = SemanticTone.Primary;
        }

        return new ExamListItem(
            exam: exam,
            normalizedExamDate: examDate,
            examTypeLabel: FormatExamType(exam.ExamType),
            examTypeTone: GetExamTypeTone(exam.ExamType),
            isUpcoming: isUpcoming,
            isCompleted: isCompleted,
            daysUntilExam: daysUntil,
            countdownLabel: countdownLabel,
            countdownTone: countdownTone);
    }

    public static ExamSummaryMetrics SummarizeExams(IReadOnlyList<ExamListItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var upcomingList = items
            .Where(e => e.IsUpcoming)
            .OrderBy(e => e.ExamDate)
            .ThenBy(e => e.Title)
            .ToList();

        var completedCount = items.Count(e => e.IsCompleted);
        var nextExam = upcomingList.FirstOrDefault();

        var nextSummary = nextExam is null
            ? (items.Count == 0 ? "No exams scheduled" : "No upcoming exams remaining")
            : $"{nextExam.CourseCode} · {nextExam.ExamTypeLabel} ({nextExam.CountdownLabel})";

        return new ExamSummaryMetrics(
            TotalCount: items.Count,
            UpcomingCount: upcomingList.Count,
            CompletedCount: completedCount,
            NextExamSummary: nextSummary,
            NextExam: nextExam);
    }

    /// <summary>
    /// Builds deterministic, non-mutating in-app reminders for urgent assignments and upcoming exams.
    /// </summary>
    public static IReadOnlyList<DeadlineAlertItem> BuildInAppReminders(
        IReadOnlyList<AssignmentListItem> assignments,
        IReadOnlyList<ExamListItem> exams,
        int maxCount = 5)
    {
        var candidates = new List<(int UrgencyTier, DateOnly SortDate, int SecondaryPriority, DeadlineAlertItem Alert)>();

        foreach (var item in assignments
            .Where(a => a.DeadlineState is AssignmentDeadlineState.Overdue or AssignmentDeadlineState.DueToday or AssignmentDeadlineState.DueTomorrow))
        {
            var (tier, badge) = item.DeadlineState switch
            {
                AssignmentDeadlineState.DueToday => (1, "ASSIGNMENT DUE TODAY"),
                AssignmentDeadlineState.DueTomorrow => (3, "ASSIGNMENT DUE TOMORROW"),
                _ => (4, "OVERDUE ASSIGNMENT")
            };

            candidates.Add((
                tier,
                item.DueDate,
                -(int)item.Priority,
                new DeadlineAlertItem(
                    CategoryBadge: badge,
                    Title: item.Title,
                    CourseCode: item.CourseCode,
                    DueOrExamLabel: $"{item.DeadlineLabel} · {item.DueDateDisplay}",
                    Tone: item.DeadlineTone)));
        }

        foreach (var exam in exams.Where(e => e.DaysUntilExam is 0 or 1))
        {
            var (tier, badge) = exam.DaysUntilExam == 0
                ? (0, "EXAM TODAY")
                : (2, "EXAM TOMORROW");

            candidates.Add((
                tier,
                exam.ExamDate,
                0,
                new DeadlineAlertItem(
                    CategoryBadge: badge,
                    Title: exam.Title,
                    CourseCode: exam.CourseCode,
                    DueOrExamLabel: $"{exam.CountdownLabel} · {exam.ExamTypeLabel} · {exam.LocationDisplay}",
                    Tone: exam.CountdownTone)));
        }

        return candidates
            .OrderBy(c => c.UrgencyTier)
            .ThenBy(c => c.SortDate)
            .ThenBy(c => c.SecondaryPriority)
            .Select(c => c.Alert)
            .Take(Math.Max(1, maxCount))
            .ToList();
    }
}
