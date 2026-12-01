using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Evaluates upcoming classes, deadlines, exams, attendance warnings, focus completions,
/// and update events into an actionable Notification Center inbox with optional OS alerts.
/// </summary>
public interface IReminderSchedulerService
{
    event Action? NotificationsChanged;

    IReadOnlyList<AppNotificationItem> VisibleNotifications { get; }

    int UnreadCount { get; }

    Task RefreshAcademicRemindersAsync(
        DateTime? nowLocalOverride = null,
        CancellationToken cancellationToken = default);

    void AddNotification(
        NotificationCategory category,
        string title,
        string message,
        SemanticTone tone,
        AppSection? targetSection = null,
        int? targetRecordId = null,
        string? dedupeKey = null,
        bool sendDesktopAlertIfEnabled = false);

    void MarkRead(string id);

    void MarkAllRead();

    void Dismiss(string id);

    void Snooze(string id, TimeSpan duration, DateTimeOffset? nowUtcOverride = null);

    void ClearReadAndDismissed();
}
