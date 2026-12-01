using System;
using System.Collections.Generic;
using System.Globalization;

namespace CampusMate.Models;

/// <summary>
/// Validated transfer model for creating or updating an <see cref="Assignment"/> record.
/// </summary>
public sealed record AssignmentInput(
    int CourseId,
    string Title,
    string? Description,
    DateOnly DueDate,
    TaskPriority Priority,
    AssignmentStatus Status,
    double? ObtainedMarks = null,
    double? MaxMarks = null,
    double? WeightPercentage = null,
    TimeOnly? DueTime = null);

/// <summary>
/// Validated transfer model for creating or updating an <see cref="Exam"/> record.
/// </summary>
public sealed record ExamInput(
    int CourseId,
    string Title,
    ExamType ExamType,
    DateOnly ExamDate,
    string? Location,
    string? Notes,
    double? ObtainedMarks = null,
    double? MaxMarks = null,
    double? WeightPercentage = null,
    TimeOnly? StartTime = null,
    int? DurationMinutes = null);

/// <summary>
/// Dynamically computed deadline category for an assignment relative to today's local date.
/// </summary>
public enum AssignmentDeadlineState
{
    Submitted = 0,
    Overdue = 1,
    DueToday = 2,
    DueTomorrow = 3,
    DueSoon = 4,
    Upcoming = 5
}

/// <summary>
/// Status filter options shown in the Assignments page filter bar.
/// </summary>
public enum AssignmentFilterOption
{
    All = 0,
    Pending = 1,
    InProgress = 2,
    Submitted = 3,
    Overdue = 4
}

/// <summary>
/// Sort options for the Assignments list.
/// </summary>
public enum AssignmentSortOption
{
    DueDate = 0,
    RecentlyAdded = 1,
    Title = 2,
    Priority = 3,
    Status = 4
}

/// <summary>
/// Filter options for upcoming vs completed exams.
/// </summary>
public enum ExamStatusFilter
{
    All = 0,
    Upcoming = 1,
    Completed = 2
}

/// <summary>
/// Sort options for the Exams schedule.
/// </summary>
public enum ExamSortOption
{
    NearestFirst = 0,
    LatestFirst = 1,
    RecentlyAdded = 2,
    Title = 3
}

/// <summary>
/// UI-friendly projection wrapping a persisted <see cref="Assignment"/> with calculated deadline indicators.
/// </summary>
public sealed record AssignmentListItem
{
    public AssignmentListItem(
        Assignment assignment,
        DateOnly normalizedDueDate,
        bool isSubmitted,
        bool isOverdue,
        int deadlineDaysDelta,
        AssignmentDeadlineState deadlineState,
        string deadlineLabel,
        SemanticTone deadlineTone,
        string storedStatusLabel,
        SemanticTone storedStatusTone,
        string priorityLabel,
        SemanticTone priorityTone)
    {
        SourceAssignment = assignment;
        Id = assignment.Id;
        CourseId = assignment.CourseId;
        CourseCode = assignment.Course?.CourseCode ?? $"Course #{assignment.CourseId}";
        CourseName = assignment.Course?.CourseName ?? "Unknown Course";
        CourseDisplay = $"{CourseCode} — {CourseName}";
        Title = assignment.Title;
        Description = assignment.Description ?? string.Empty;
        HasDescription = !string.IsNullOrWhiteSpace(assignment.Description);
        DueDate = normalizedDueDate;
        DueTime = assignment.DueTime;
        HasDueTime = assignment.DueTime.HasValue;
        DueTimeDisplay = assignment.DueTime.HasValue
            ? assignment.DueTime.Value.ToString("hh:mm tt", CultureInfo.InvariantCulture)
            : string.Empty;
        DueDateDisplay = assignment.DueTime.HasValue
            ? $"{normalizedDueDate.ToString("MMM d, yyyy (ddd)", CultureInfo.InvariantCulture)} · {DueTimeDisplay}"
            : normalizedDueDate.ToString("MMM d, yyyy (ddd)", CultureInfo.InvariantCulture);
        StoredStatus = assignment.Status;
        StoredStatusLabel = storedStatusLabel;
        StoredStatusTone = storedStatusTone;
        IsSubmitted = isSubmitted;
        IsOverdue = isOverdue;
        DeadlineDaysDelta = deadlineDaysDelta;
        DeadlineState = deadlineState;
        DeadlineLabel = deadlineLabel;
        DeadlineTone = deadlineTone;
        Priority = assignment.Priority;
        PriorityLabel = priorityLabel;
        PriorityTone = priorityTone;
        CreatedAtDisplay = assignment.CreatedAt.ToLocalTime().ToString("MMM d, yyyy h:mm tt", CultureInfo.InvariantCulture);
        UpdatedAtDisplay = assignment.UpdatedAt.ToLocalTime().ToString("MMM d, yyyy h:mm tt", CultureInfo.InvariantCulture);
        TimestampsSummary = $"Added {assignment.CreatedAt.ToLocalTime():MMM d, yyyy} · Updated {assignment.UpdatedAt.ToLocalTime():MMM d, yyyy h:mm tt}";
        ObtainedMarks = assignment.ObtainedMarks;
        MaxMarks = assignment.MaxMarks;
        WeightPercentage = assignment.WeightPercentage;
        HasScore = assignment.ObtainedMarks.HasValue && assignment.MaxMarks is > 0;
        HasWeight = assignment.WeightPercentage is > 0;
        ScoreDisplay = HasScore
            ? string.Format(
                CultureInfo.InvariantCulture,
                "{0:0.##} / {1:0.##} ({2:0.#}%)",
                assignment.ObtainedMarks!.Value,
                assignment.MaxMarks!.Value,
                (assignment.ObtainedMarks.Value / assignment.MaxMarks.Value) * 100.0)
            : string.Empty;
        WeightDisplay = HasWeight
            ? string.Format(CultureInfo.InvariantCulture, "{0:0.#}% wt", assignment.WeightPercentage!.Value)
            : string.Empty;
    }

    public Assignment SourceAssignment { get; }
    public int Id { get; }
    public int CourseId { get; }
    public string CourseCode { get; }
    public string CourseName { get; }
    public string CourseDisplay { get; }
    public string Title { get; }
    public string Description { get; }
    public bool HasDescription { get; }
    public DateOnly DueDate { get; }
    public TimeOnly? DueTime { get; }
    public bool HasDueTime { get; }
    public string DueTimeDisplay { get; }
    public string DueDateDisplay { get; }
    public AssignmentStatus StoredStatus { get; }
    public string StoredStatusLabel { get; }
    public SemanticTone StoredStatusTone { get; }
    public bool IsSubmitted { get; }
    public bool IsOverdue { get; }
    public int DeadlineDaysDelta { get; }
    public AssignmentDeadlineState DeadlineState { get; }
    public string DeadlineLabel { get; }
    public SemanticTone DeadlineTone { get; }
    public TaskPriority Priority { get; }
    public string PriorityLabel { get; }
    public SemanticTone PriorityTone { get; }
    public string CreatedAtDisplay { get; }
    public string UpdatedAtDisplay { get; }
    public string TimestampsSummary { get; }
    public double? ObtainedMarks { get; }
    public double? MaxMarks { get; }
    public double? WeightPercentage { get; }
    public bool HasScore { get; }
    public bool HasWeight { get; }
    public string ScoreDisplay { get; }
    public string WeightDisplay { get; }
}

/// <summary>
/// Live SQLite-derived summary metrics for all assignments.
/// </summary>
public sealed record AssignmentSummaryMetrics(
    int TotalCount,
    int PendingCount,
    int InProgressCount,
    int SubmittedCount,
    int OverdueCount,
    string NearestDeadlineSummary,
    AssignmentListItem? NearestAssignment);

/// <summary>
/// UI-friendly projection wrapping a persisted <see cref="Exam"/> with calendar-day countdowns.
/// </summary>
public sealed record ExamListItem
{
    public ExamListItem(
        Exam exam,
        DateOnly normalizedExamDate,
        string examTypeLabel,
        SemanticTone examTypeTone,
        bool isUpcoming,
        bool isCompleted,
        int daysUntilExam,
        string countdownLabel,
        SemanticTone countdownTone)
    {
        SourceExam = exam;
        Id = exam.Id;
        CourseId = exam.CourseId;
        CourseCode = exam.Course?.CourseCode ?? $"Course #{exam.CourseId}";
        CourseName = exam.Course?.CourseName ?? "Unknown Course";
        CourseDisplay = $"{CourseCode} — {CourseName}";
        Title = exam.Title;
        ExamType = exam.ExamType;
        ExamTypeLabel = examTypeLabel;
        ExamTypeTone = examTypeTone;
        ExamDate = normalizedExamDate;
        StartTime = exam.StartTime;
        DurationMinutes = exam.DurationMinutes;
        HasStartTime = exam.StartTime.HasValue;
        HasDuration = exam.DurationMinutes is > 0;
        TimeWindowDisplay = (exam.StartTime, exam.DurationMinutes) switch
        {
            ({ } start, > 0 and var dur) => $"{start.ToString("hh:mm tt", CultureInfo.InvariantCulture)} ({dur} min)",
            ({ } start, _) => start.ToString("hh:mm tt", CultureInfo.InvariantCulture),
            (null, > 0 and var dur) => $"{dur} min",
            _ => string.Empty
        };
        ExamDateDisplay = HasStartTime
            ? $"{normalizedExamDate.ToString("MMM d, yyyy (ddd)", CultureInfo.InvariantCulture)} · {TimeWindowDisplay}"
            : normalizedExamDate.ToString("MMM d, yyyy (ddd)", CultureInfo.InvariantCulture);
        HasLocation = !string.IsNullOrWhiteSpace(exam.Location);
        Location = exam.Location ?? string.Empty;
        LocationDisplay = HasLocation ? exam.Location! : "Room / hall not specified";
        HasNotes = !string.IsNullOrWhiteSpace(exam.Notes);
        Notes = exam.Notes ?? string.Empty;
        IsUpcoming = isUpcoming;
        IsCompleted = isCompleted;
        DaysUntilExam = daysUntilExam;
        CountdownLabel = countdownLabel;
        CountdownTone = countdownTone;
        CreatedAtDisplay = exam.CreatedAt.ToLocalTime().ToString("MMM d, yyyy h:mm tt", CultureInfo.InvariantCulture);
        ObtainedMarks = exam.ObtainedMarks;
        MaxMarks = exam.MaxMarks;
        WeightPercentage = exam.WeightPercentage;
        HasScore = exam.ObtainedMarks.HasValue && exam.MaxMarks is > 0;
        HasWeight = exam.WeightPercentage is > 0;
        ScoreDisplay = HasScore
            ? string.Format(
                CultureInfo.InvariantCulture,
                "{0:0.##} / {1:0.##} ({2:0.#}%)",
                exam.ObtainedMarks!.Value,
                exam.MaxMarks!.Value,
                (exam.ObtainedMarks.Value / exam.MaxMarks.Value) * 100.0)
            : string.Empty;
        WeightDisplay = HasWeight
            ? string.Format(CultureInfo.InvariantCulture, "{0:0.#}% wt", exam.WeightPercentage!.Value)
            : string.Empty;
    }

    public Exam SourceExam { get; }
    public int Id { get; }
    public int CourseId { get; }
    public string CourseCode { get; }
    public string CourseName { get; }
    public string CourseDisplay { get; }
    public string Title { get; }
    public ExamType ExamType { get; }
    public string ExamTypeLabel { get; }
    public SemanticTone ExamTypeTone { get; }
    public DateOnly ExamDate { get; }
    public TimeOnly? StartTime { get; }
    public int? DurationMinutes { get; }
    public bool HasStartTime { get; }
    public bool HasDuration { get; }
    public string TimeWindowDisplay { get; }
    public string ExamDateDisplay { get; }
    public bool HasLocation { get; }
    public string Location { get; }
    public string LocationDisplay { get; }
    public bool HasNotes { get; }
    public string Notes { get; }
    public bool IsUpcoming { get; }
    public bool IsCompleted { get; }
    public int DaysUntilExam { get; }
    public string CountdownLabel { get; }
    public SemanticTone CountdownTone { get; }
    public string CreatedAtDisplay { get; }
    public double? ObtainedMarks { get; }
    public double? MaxMarks { get; }
    public double? WeightPercentage { get; }
    public bool HasScore { get; }
    public bool HasWeight { get; }
    public string ScoreDisplay { get; }
    public string WeightDisplay { get; }
}

/// <summary>
/// Live SQLite-derived summary metrics for scheduled exams.
/// </summary>
public sealed record ExamSummaryMetrics(
    int TotalCount,
    int UpcomingCount,
    int CompletedCount,
    string NextExamSummary,
    ExamListItem? NextExam);

/// <summary>
/// Session-level in-app deadline or exam reminder displayed without mutating database state.
/// </summary>
public sealed record DeadlineAlertItem(
    string CategoryBadge,
    string Title,
    string CourseCode,
    string DueOrExamLabel,
    SemanticTone Tone);
