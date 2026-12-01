using System;
using System.Collections.Generic;
using System.Globalization;

namespace CampusMate.Models;

/// <summary>
/// Validated transfer model for creating or updating a <see cref="Note"/> record.
/// </summary>
public sealed record NoteInput(
    int? CourseId,
    string Title,
    string Content,
    bool IsPinned,
    string? Tags = null);

/// <summary>
/// Validated transfer model for creating or updating a <see cref="StudyTask"/> record.
/// </summary>
public sealed record StudyTaskInput(
    string Title,
    string? Description,
    DateOnly? DueDate,
    TaskPriority Priority,
    bool IsCompleted,
    int? CourseId = null,
    int? AssignmentId = null,
    int? ExamId = null,
    int? EstimatedMinutes = null,
    StudyRecurrenceRule RecurrenceRule = StudyRecurrenceRule.None);

/// <summary>
/// Organization scope filter for the Notes workspace.
/// </summary>
public enum NotePinFilter
{
    All = 0,
    PinnedOnly = 1,
    UnpinnedOnly = 2
}

/// <summary>
/// Predictable sort orders supported in the Notes workspace.
/// </summary>
public enum NoteSortOption
{
    RecentlyUpdated = 0,
    RecentlyCreated = 1,
    OldestFirst = 2,
    TitleAsc = 3,
    TitleDesc = 4
}

/// <summary>
/// Computed status category for a <see cref="StudyTask"/> based on IsCompleted and DueDate.
/// </summary>
public enum StudyTaskStatusState
{
    Pending = 0,
    Completed = 1,
    Overdue = 2
}

/// <summary>
/// Status filter options for Study Planner search &amp; filtering.
/// </summary>
public enum StudyTaskFilterOption
{
    All = 0,
    Pending = 1,
    Completed = 2,
    Overdue = 3
}

/// <summary>
/// Predictable sort orders for Study Tasks.
/// </summary>
public enum StudyTaskSortOption
{
    DueDate = 0,
    RecentlyCreated = 1,
    RecentlyUpdated = 2,
    Priority = 3,
    Title = 4
}

/// <summary>
/// UI-friendly projection wrapping a persisted <see cref="Note"/> record.
/// </summary>
public sealed record NoteListItem
{
    public NoteListItem(Note note, string? activeSearchQuery = null)
    {
        SourceNote = note;
        Id = note.Id;
        CourseId = note.CourseId;
        HasCourse = note.CourseId.HasValue && note.Course is not null;
        CourseCode = note.Course?.CourseCode ?? (note.CourseId.HasValue ? $"Course #{note.CourseId}" : "Independent");
        CourseName = note.Course?.CourseName ?? "Standalone Study Note";
        CourseDisplay = HasCourse ? $"{CourseCode} — {CourseName}" : "Independent Note (No Course)";
        Title = note.Title;
        Content = note.Content;
        ContentPreview = NoteSnippetHelper.ExtractMatchSnippet(note.Content, activeSearchQuery);
        Tags = note.Tags ?? string.Empty;
        TagList = NoteSnippetHelper.ParseTags(note.Tags);
        HasTags = TagList.Count > 0;
        TagsDisplay = string.Join("  ", TagList);
        IsPinned = note.IsPinned;
        PinStatusLabel = note.IsPinned ? "Pinned" : "Standard";
        PinActionLabel = note.IsPinned ? "Unpin" : "Pin";
        CreatedAtDisplay = note.CreatedAt.ToLocalTime().ToString("MMM d, yyyy h:mm tt", CultureInfo.InvariantCulture);
        UpdatedAtDisplay = note.UpdatedAt.ToLocalTime().ToString("MMM d, yyyy h:mm tt", CultureInfo.InvariantCulture);
        TimestampsSummary =
            $"Created {note.CreatedAt.ToLocalTime():MMM d, yyyy} · Updated {note.UpdatedAt.ToLocalTime():MMM d, yyyy h:mm tt}";
    }

    public Note SourceNote { get; }
    public int Id { get; }
    public int? CourseId { get; }
    public bool HasCourse { get; }
    public string CourseCode { get; }
    public string CourseName { get; }
    public string CourseDisplay { get; }
    public string Title { get; }
    public string Content { get; }
    public string ContentPreview { get; }
    public string Tags { get; }
    public IReadOnlyList<string> TagList { get; }
    public bool HasTags { get; }
    public string TagsDisplay { get; }
    public bool IsPinned { get; }
    public string PinStatusLabel { get; }
    public string PinActionLabel { get; }
    public string CreatedAtDisplay { get; }
    public string UpdatedAtDisplay { get; }
    public string TimestampsSummary { get; }
}

/// <summary>
/// Live SQLite-derived summary metrics for Notes.
/// </summary>
public sealed record NoteSummaryMetrics(
    int TotalCount,
    int PinnedCount,
    int CourseLinkedCount,
    int IndependentCount,
    IReadOnlyList<NoteListItem> RecentNotes,
    IReadOnlyList<NoteListItem> PinnedNotes);

/// <summary>
/// UI-friendly projection wrapping a persisted <see cref="StudyTask"/> with computed Overdue state.
/// </summary>
public sealed record StudyTaskListItem
{
    public StudyTaskListItem(
        StudyTask task,
        DateOnly? normalizedDueDate,
        StudyTaskStatusState calculatedStatus,
        string statusLabel,
        SemanticTone statusTone,
        string priorityLabel,
        SemanticTone priorityTone)
    {
        SourceTask = task;
        Id = task.Id;
        Title = task.Title;
        Description = task.Description ?? string.Empty;
        HasDescription = !string.IsNullOrWhiteSpace(task.Description);
        DueDate = normalizedDueDate;
        HasDueDate = normalizedDueDate.HasValue;
        DueDateDisplay = normalizedDueDate.HasValue
            ? normalizedDueDate.Value.ToString("MMM d, yyyy (ddd)", CultureInfo.InvariantCulture)
            : "No due date";
        Priority = task.Priority;
        PriorityLabel = priorityLabel;
        PriorityTone = priorityTone;
        IsCompleted = task.IsCompleted;
        IsOverdue = calculatedStatus == StudyTaskStatusState.Overdue;
        CalculatedStatus = calculatedStatus;
        StatusLabel = statusLabel;
        StatusTone = statusTone;
        CompletionActionLabel = task.IsCompleted ? "Reopen" : "Complete";
        CreatedAtDisplay = task.CreatedAt.ToLocalTime().ToString("MMM d, yyyy h:mm tt", CultureInfo.InvariantCulture);
        UpdatedAtDisplay = task.UpdatedAt.ToLocalTime().ToString("MMM d, yyyy h:mm tt", CultureInfo.InvariantCulture);
        TimestampsSummary =
            $"Created {task.CreatedAt.ToLocalTime():MMM d, yyyy} · Updated {task.UpdatedAt.ToLocalTime():MMM d, yyyy h:mm tt}";

        CourseId = task.CourseId;
        AssignmentId = task.AssignmentId;
        ExamId = task.ExamId;
        CourseCode = task.Course?.CourseCode;
        LinkedAssignmentTitle = task.Assignment?.Title;
        LinkedExamTitle = task.Exam?.Title;
        HasCourseLink = task.CourseId.HasValue && !string.IsNullOrWhiteSpace(CourseCode);
        HasAssignmentLink = task.AssignmentId.HasValue && !string.IsNullOrWhiteSpace(LinkedAssignmentTitle);
        HasExamLink = task.ExamId.HasValue && !string.IsNullOrWhiteSpace(LinkedExamTitle);

        LinkedTargetLabel = (HasCourseLink, HasAssignmentLink, HasExamLink) switch
        {
            (_, true, _) => HasCourseLink ? $"{CourseCode} · {LinkedAssignmentTitle}" : LinkedAssignmentTitle!,
            (_, _, true) => HasCourseLink ? $"{CourseCode} · {LinkedExamTitle}" : LinkedExamTitle!,
            (true, false, false) => CourseCode!,
            _ => string.Empty
        };
        HasLinkedTarget = !string.IsNullOrEmpty(LinkedTargetLabel);

        EstimatedMinutes = task.EstimatedMinutes;
        LoggedFocusMinutes = task.LoggedFocusMinutes;
        HasDurationEstimate = task.EstimatedMinutes is > 0 || task.LoggedFocusMinutes > 0;
        DurationDisplay = (task.EstimatedMinutes, task.LoggedFocusMinutes) switch
        {
            ({ } est, > 0) => $"{task.LoggedFocusMinutes}m / {est}m",
            ({ } est, 0) => $"{est}m est.",
            (null, > 0) => $"{task.LoggedFocusMinutes}m logged",
            _ => string.Empty
        };

        RecurrenceRule = task.RecurrenceRule;
        IsRecurring = task.RecurrenceRule != StudyRecurrenceRule.None;
        RecurrenceLabel = task.RecurrenceRule switch
        {
            StudyRecurrenceRule.Daily => "Daily",
            StudyRecurrenceRule.Weekdays => "Weekdays",
            StudyRecurrenceRule.Weekly => "Weekly",
            _ => string.Empty
        };
    }

    public StudyTask SourceTask { get; }
    public int Id { get; }
    public string Title { get; }
    public string Description { get; }
    public bool HasDescription { get; }
    public DateOnly? DueDate { get; }
    public bool HasDueDate { get; }
    public string DueDateDisplay { get; }
    public TaskPriority Priority { get; }
    public string PriorityLabel { get; }
    public SemanticTone PriorityTone { get; }
    public bool IsCompleted { get; }
    public bool IsOverdue { get; }
    public StudyTaskStatusState CalculatedStatus { get; }
    public string StatusLabel { get; }
    public SemanticTone StatusTone { get; }
    public string CompletionActionLabel { get; }
    public string CreatedAtDisplay { get; }
    public string UpdatedAtDisplay { get; }
    public string TimestampsSummary { get; }
    public int? CourseId { get; }
    public int? AssignmentId { get; }
    public int? ExamId { get; }
    public string? CourseCode { get; }
    public string? LinkedAssignmentTitle { get; }
    public string? LinkedExamTitle { get; }
    public bool HasCourseLink { get; }
    public bool HasAssignmentLink { get; }
    public bool HasExamLink { get; }
    public bool HasLinkedTarget { get; }
    public string LinkedTargetLabel { get; }
    public int? EstimatedMinutes { get; }
    public int LoggedFocusMinutes { get; }
    public bool HasDurationEstimate { get; }
    public string DurationDisplay { get; }
    public StudyRecurrenceRule RecurrenceRule { get; }
    public bool IsRecurring { get; }
    public string RecurrenceLabel { get; }
}

/// <summary>
/// Represents a single day column (Monday through Sunday) inside the Weekly Study Planner.
/// </summary>
public sealed record StudyPlannerDayColumn(
    DateOnly Date,
    string DayShortLabel,
    string DayNumberLabel,
    string FullDayLabel,
    bool IsToday,
    bool IsSelected,
    IReadOnlyList<StudyTaskListItem> Tasks,
    int TotalCount,
    int CompletedCount,
    string CountSummary)
{
    public bool HasTasks => Tasks.Count > 0;
    public bool IsEmptyDay => Tasks.Count == 0;
}

/// <summary>
/// Live SQLite-derived progress and daily/weekly planner summary metrics.
/// </summary>
public sealed record StudyPlannerSummaryMetrics(
    int TotalCount,
    int PendingCount,
    int CompletedCount,
    int OverdueCount,
    int TodayCount,
    double? CompletionPercentage,
    string CompletionPercentageDisplay,
    double CompletionProgressValue,
    int WeeklyTotalCount,
    int WeeklyCompletedCount,
    string WeeklyPercentageDisplay,
    SemanticTone CompletionTone);
