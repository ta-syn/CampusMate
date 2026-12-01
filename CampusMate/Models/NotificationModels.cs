using System;

namespace CampusMate.Models;

/// <summary>
/// Categories for in-app and optional OS-level student reminders.
/// </summary>
public enum NotificationCategory
{
    ClassStarting = 0,
    AssignmentDeadline = 1,
    ExamUpcoming = 2,
    AttendanceAlert = 3,
    FocusTimer = 4,
    AppUpdate = 5,
    System = 6
}

/// <summary>
/// In-app notification card model supporting unread tracking, navigation deep-links, dismiss, and snooze.
/// </summary>
public sealed record AppNotificationItem(
    string Id,
    NotificationCategory Category,
    string CategoryLabel,
    string Title,
    string Message,
    string TimestampLabel,
    SemanticTone Tone,
    AppSection? TargetSection,
    int? TargetRecordId,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? SnoozedUntilUtc = null,
    bool IsRead = false,
    bool IsDismissed = false)
{
    public bool CanNavigate => TargetSection.HasValue;
}

/// <summary>
/// Lightweight persisted read, dismiss, and snooze state for a notification ID across app restarts.
/// </summary>
public sealed record ReminderPersistedState(
    bool IsDismissed,
    bool IsRead,
    DateTimeOffset? SnoozedUntilUtc,
    DateTimeOffset UpdatedAtUtc);
