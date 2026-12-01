using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Security;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Threading;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Thread-safe Notification Center &amp; reminder scheduler evaluating class windows, assignment/exam deadlines,
/// low-attendance alerts, focus session completions, and update availability.
/// </summary>
public sealed class ReminderSchedulerService : IReminderSchedulerService
{
    private readonly IClassRoutineService _classRoutineService;
    private readonly IAssignmentService _assignmentService;
    private readonly IExamService _examService;
    private readonly IAttendanceService _attendanceService;
    private readonly IAppPreferencesService _preferencesService;

    private readonly object _syncLock = new();
    private readonly Dictionary<string, AppNotificationItem> _itemsById = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ReminderPersistedState> _persistedStates = new(StringComparer.Ordinal);
    private bool _persistedStatesLoaded;
    private DateTimeOffset? _lastKnownUtcNow;

    public ReminderSchedulerService(
        IClassRoutineService classRoutineService,
        IAssignmentService assignmentService,
        IExamService examService,
        IAttendanceService attendanceService,
        IAppPreferencesService preferencesService)
    {
        ArgumentNullException.ThrowIfNull(classRoutineService);
        ArgumentNullException.ThrowIfNull(assignmentService);
        ArgumentNullException.ThrowIfNull(examService);
        ArgumentNullException.ThrowIfNull(attendanceService);
        ArgumentNullException.ThrowIfNull(preferencesService);

        _classRoutineService = classRoutineService;
        _assignmentService = assignmentService;
        _examService = examService;
        _attendanceService = attendanceService;
        _preferencesService = preferencesService;
    }

    public event Action? NotificationsChanged;

    public IReadOnlyList<AppNotificationItem> VisibleNotifications
    {
        get
        {
            lock (_syncLock)
            {
                var now = _lastKnownUtcNow ?? DateTimeOffset.UtcNow;
                return GetVisibleSnapshotUnsafe(now);
            }
        }
    }

    public int UnreadCount
    {
        get
        {
            lock (_syncLock)
            {
                var now = _lastKnownUtcNow ?? DateTimeOffset.UtcNow;
                return _itemsById.Values.Count(n => IsCurrentlyVisible(n, now) && !n.IsRead);
            }
        }
    }

    public async Task RefreshAcademicRemindersAsync(
        DateTime? nowLocalOverride = null,
        CancellationToken cancellationToken = default)
    {
        var nowLocal = nowLocalOverride ?? DateTime.Now;
        var nowUtc = nowLocalOverride.HasValue
            ? new DateTimeOffset(DateTime.SpecifyKind(nowLocal, DateTimeKind.Local)).ToUniversalTime()
            : DateTimeOffset.UtcNow;
        var today = DateOnly.FromDateTime(nowLocal);
        var nowTime = TimeOnly.FromDateTime(nowLocal);

        var classesToday = await _classRoutineService.GetTodaysSchedulesAsync(nowLocal, cancellationToken).ConfigureAwait(false);
        var (_, assignments) = await _assignmentService.GetAssignmentOverviewAsync(nowLocal, cancellationToken).ConfigureAwait(false);
        var (_, exams) = await _examService.GetExamOverviewAsync(nowLocal, cancellationToken).ConfigureAwait(false);
        var (attendanceSummaries, _) = await _attendanceService.GetAttendanceSummariesAsync(cancellationToken).ConfigureAwait(false);
        var globalTarget = _preferencesService.LoadTargetAttendancePercent();

        var newlyTriggeredForDesktop = new List<(string Title, string Message)>();

        lock (_syncLock)
        {
            EnsurePersistedStatesLoadedUnsafe();
            _lastKnownUtcNow = nowUtc;

            // 1. Upcoming or active classes today (within next 45 minutes or in progress)
            foreach (var cls in classesToday)
            {
                var minutesUntilStart = (int)(cls.StartTime.ToTimeSpan() - nowTime.ToTimeSpan()).TotalMinutes;
                var inProgress = cls.StartTime <= nowTime && nowTime < cls.EndTime;
                if (!inProgress && minutesUntilStart is < 0 or > 45)
                {
                    continue;
                }

                var id = $"class-{cls.Id}-{today:yyyyMMdd}";
                var title = inProgress
                    ? $"{cls.CourseCode} In Progress Now"
                    : minutesUntilStart == 0
                        ? $"{cls.CourseCode} Starting Now"
                        : $"{cls.CourseCode} Starts in {minutesUntilStart}m";
                var msg = $"{cls.CourseName} · {cls.TimeRangeDisplay} · {cls.Room}";

                if (UpsertGeneratedUnsafe(id, NotificationCategory.ClassStarting, "Class", title, msg,
                    inProgress ? SemanticTone.Success : SemanticTone.Accent,
                    AppSection.Routine, cls.Id, nowUtc))
                {
                    newlyTriggeredForDesktop.Add((title, msg));
                }
            }

            // 2. Urgent / overdue assignments
            foreach (var assignment in assignments.Where(a => !a.IsSubmitted && a.DeadlineDaysDelta <= 1))
            {
                var id = $"assign-{assignment.Id}-{assignment.DeadlineState}";
                var timeSuffix = assignment.HasDueTime ? $" at {assignment.DueTimeDisplay}" : string.Empty;
                var msg = $"{assignment.CourseCode} · {assignment.DeadlineLabel}{timeSuffix}";
                if (UpsertGeneratedUnsafe(id, NotificationCategory.AssignmentDeadline, "Assignment",
                    assignment.Title, msg, assignment.DeadlineTone,
                    AppSection.Assignments, assignment.Id, nowUtc))
                {
                    if (assignment.DeadlineDaysDelta == 0)
                    {
                        newlyTriggeredForDesktop.Add(($"Assignment Due: {assignment.Title}", msg));
                    }
                }
            }

            // 3. Upcoming exams within 3 days
            foreach (var exam in exams.Where(e => e.IsUpcoming && e.DaysUntilExam <= 3))
            {
                var id = $"exam-{exam.Id}-{exam.DaysUntilExam}";
                var locSuffix = exam.HasLocation ? $" · {exam.Location}" : string.Empty;
                var timeSuffix = exam.HasStartTime ? $" · {exam.TimeWindowDisplay}" : string.Empty;
                var msg = $"{exam.CourseCode} · {exam.CountdownLabel}{timeSuffix}{locSuffix}";

                if (UpsertGeneratedUnsafe(id, NotificationCategory.ExamUpcoming, "Exam",
                    $"{exam.Title} ({exam.ExamTypeLabel})", msg, exam.CountdownTone,
                    AppSection.Exams, exam.Id, nowUtc))
                {
                    if (exam.DaysUntilExam <= 1)
                    {
                        newlyTriggeredForDesktop.Add(($"Upcoming Exam: {exam.Title}", msg));
                    }
                }
            }

            // 4. Low attendance alerts
            foreach (var summary in attendanceSummaries.Where(s => s.TotalRecordedClasses > 0 && s.AttendancePercentage.HasValue && s.AttendancePercentage.Value < s.TargetPercent))
            {
                var id = $"attendance-low-{summary.CourseId}";
                var msg = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} is at {1:0.#}% (below {2:0.#}% target).",
                    summary.CourseName,
                    summary.AttendancePercentage!.Value,
                    summary.TargetPercent);

                UpsertGeneratedUnsafe(id, NotificationCategory.AttendanceAlert, "Attendance",
                    $"{summary.CourseCode} Attendance Below Target", msg,
                    SemanticTone.Warning, AppSection.Attendance, summary.CourseId, nowUtc);
            }
        }

        PublishChanged();

        if (_preferencesService.LoadDesktopNotificationsEnabled() && newlyTriggeredForDesktop.Count > 0)
        {
            var top = newlyTriggeredForDesktop[0];
            TrySendNativeDesktopAlert(top.Title, top.Message);
        }
    }

    public void AddNotification(
        NotificationCategory category,
        string title,
        string message,
        SemanticTone tone,
        AppSection? targetSection = null,
        int? targetRecordId = null,
        string? dedupeKey = null,
        bool sendDesktopAlertIfEnabled = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        var id = string.IsNullOrWhiteSpace(dedupeKey) ? $"manual-{Guid.NewGuid():N}" : dedupeKey.Trim();
        var nowUtc = DateTimeOffset.UtcNow;
        var categoryLabel = category switch
        {
            NotificationCategory.ClassStarting => "Class",
            NotificationCategory.AssignmentDeadline => "Assignment",
            NotificationCategory.ExamUpcoming => "Exam",
            NotificationCategory.AttendanceAlert => "Attendance",
            NotificationCategory.FocusTimer => "Focus Timer",
            NotificationCategory.AppUpdate => "Update",
            _ => "Alert"
        };

        lock (_syncLock)
        {
            EnsurePersistedStatesLoadedUnsafe();
            _lastKnownUtcNow = nowUtc;
            if (_itemsById.TryGetValue(id, out var existing) && existing.IsDismissed)
            {
                return;
            }

            _itemsById[id] = new AppNotificationItem(
                Id: id,
                Category: category,
                CategoryLabel: categoryLabel,
                Title: title.Trim(),
                Message: message.Trim(),
                TimestampLabel: nowUtc.ToLocalTime().ToString("h:mm tt", CultureInfo.InvariantCulture),
                Tone: tone,
                TargetSection: targetSection,
                TargetRecordId: targetRecordId,
                CreatedAtUtc: nowUtc,
                SnoozedUntilUtc: null,
                IsRead: false,
                IsDismissed: false);
        }

        PublishChanged();

        if (sendDesktopAlertIfEnabled && _preferencesService.LoadDesktopNotificationsEnabled())
        {
            TrySendNativeDesktopAlert(title.Trim(), message.Trim());
        }
    }

    public void MarkRead(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return;
        }

        Dictionary<string, ReminderPersistedState>? snapshotToSave = null;
        lock (_syncLock)
        {
            EnsurePersistedStatesLoadedUnsafe();
            if (_itemsById.TryGetValue(id, out var item) && !item.IsRead)
            {
                var updated = item with { IsRead = true };
                _itemsById[id] = updated;
                RecordPersistedStateUnsafe(updated, DateTimeOffset.UtcNow);
                snapshotToSave = SnapshotPersistedStatesUnsafe();
            }
        }

        if (snapshotToSave is not null)
        {
            _preferencesService.SaveReminderStates(snapshotToSave);
            PublishChanged();
        }
    }

    public void MarkAllRead()
    {
        Dictionary<string, ReminderPersistedState>? snapshotToSave = null;
        lock (_syncLock)
        {
            EnsurePersistedStatesLoadedUnsafe();
            var changed = false;
            var nowUtc = DateTimeOffset.UtcNow;
            foreach (var key in _itemsById.Keys.ToList())
            {
                var item = _itemsById[key];
                if (!item.IsRead && !item.IsDismissed)
                {
                    var updated = item with { IsRead = true };
                    _itemsById[key] = updated;
                    RecordPersistedStateUnsafe(updated, nowUtc);
                    changed = true;
                }
            }

            if (changed)
            {
                snapshotToSave = SnapshotPersistedStatesUnsafe();
            }
        }

        if (snapshotToSave is not null)
        {
            _preferencesService.SaveReminderStates(snapshotToSave);
            PublishChanged();
        }
    }

    public void Dismiss(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return;
        }

        Dictionary<string, ReminderPersistedState>? snapshotToSave = null;
        lock (_syncLock)
        {
            EnsurePersistedStatesLoadedUnsafe();
            if (_itemsById.TryGetValue(id, out var item) && !item.IsDismissed)
            {
                var updated = item with { IsDismissed = true, IsRead = true };
                _itemsById[id] = updated;
                RecordPersistedStateUnsafe(updated, DateTimeOffset.UtcNow);
                snapshotToSave = SnapshotPersistedStatesUnsafe();
            }
        }

        if (snapshotToSave is not null)
        {
            _preferencesService.SaveReminderStates(snapshotToSave);
            PublishChanged();
        }
    }

    public void Snooze(string id, TimeSpan duration, DateTimeOffset? nowUtcOverride = null)
    {
        if (string.IsNullOrWhiteSpace(id) || duration <= TimeSpan.Zero)
        {
            return;
        }

        Dictionary<string, ReminderPersistedState>? snapshotToSave = null;
        lock (_syncLock)
        {
            EnsurePersistedStatesLoadedUnsafe();
            var now = nowUtcOverride ?? _lastKnownUtcNow ?? DateTimeOffset.UtcNow;
            _lastKnownUtcNow = now;
            if (_itemsById.TryGetValue(id, out var item) && !item.IsDismissed)
            {
                var updated = item with { SnoozedUntilUtc = now.Add(duration) };
                _itemsById[id] = updated;
                RecordPersistedStateUnsafe(updated, now);
                snapshotToSave = SnapshotPersistedStatesUnsafe();
            }
        }

        if (snapshotToSave is not null)
        {
            _preferencesService.SaveReminderStates(snapshotToSave);
            PublishChanged();
        }
    }

    public void ClearReadAndDismissed()
    {
        Dictionary<string, ReminderPersistedState>? snapshotToSave = null;
        lock (_syncLock)
        {
            EnsurePersistedStatesLoadedUnsafe();
            var changed = false;
            var nowUtc = DateTimeOffset.UtcNow;
            foreach (var key in _itemsById.Where(kv => kv.Value.IsRead && !kv.Value.IsDismissed).Select(kv => kv.Key).ToList())
            {
                var updated = _itemsById[key] with { IsDismissed = true };
                _itemsById[key] = updated;
                RecordPersistedStateUnsafe(updated, nowUtc);
                changed = true;
            }

            if (changed)
            {
                snapshotToSave = SnapshotPersistedStatesUnsafe();
            }
        }

        if (snapshotToSave is not null)
        {
            _preferencesService.SaveReminderStates(snapshotToSave);
            PublishChanged();
        }
    }

    private bool UpsertGeneratedUnsafe(
        string id,
        NotificationCategory category,
        string categoryLabel,
        string title,
        string message,
        SemanticTone tone,
        AppSection targetSection,
        int? targetRecordId,
        DateTimeOffset nowUtc)
    {
        if (_itemsById.TryGetValue(id, out var existing))
        {
            if (existing.IsDismissed)
            {
                return false;
            }

            _itemsById[id] = existing with
            {
                Title = title,
                Message = message,
                Tone = tone
            };
            return false;
        }

        var isDismissed = false;
        var isRead = false;
        DateTimeOffset? snoozedUntilUtc = null;
        if (_persistedStates.TryGetValue(id, out var savedState))
        {
            isDismissed = savedState.IsDismissed;
            isRead = savedState.IsRead;
            snoozedUntilUtc = savedState.SnoozedUntilUtc;
        }

        _itemsById[id] = new AppNotificationItem(
            Id: id,
            Category: category,
            CategoryLabel: categoryLabel,
            Title: title,
            Message: message,
            TimestampLabel: nowUtc.ToLocalTime().ToString("h:mm tt", CultureInfo.InvariantCulture),
            Tone: tone,
            TargetSection: targetSection,
            TargetRecordId: targetRecordId,
            CreatedAtUtc: nowUtc,
            SnoozedUntilUtc: snoozedUntilUtc,
            IsRead: isRead,
            IsDismissed: isDismissed);

        if (isDismissed || (snoozedUntilUtc.HasValue && snoozedUntilUtc.Value > nowUtc))
        {
            return false;
        }

        return true;
    }

    private void EnsurePersistedStatesLoadedUnsafe()
    {
        if (_persistedStatesLoaded)
        {
            return;
        }

        _persistedStatesLoaded = true;
        foreach (var (key, state) in _preferencesService.LoadReminderStates())
        {
            _persistedStates[key] = state;
        }
    }

    private void RecordPersistedStateUnsafe(AppNotificationItem item, DateTimeOffset nowUtc)
    {
        _persistedStates[item.Id] = new ReminderPersistedState(
            item.IsDismissed,
            item.IsRead,
            item.SnoozedUntilUtc,
            nowUtc);
    }

    private Dictionary<string, ReminderPersistedState> SnapshotPersistedStatesUnsafe() =>
        new(_persistedStates, StringComparer.Ordinal);

    private List<AppNotificationItem> GetVisibleSnapshotUnsafe(DateTimeOffset now) =>
        _itemsById.Values
            .Where(n => IsCurrentlyVisible(n, now))
            .OrderBy(n => n.IsRead)
            .ThenByDescending(n => n.Tone == SemanticTone.Danger)
            .ThenByDescending(n => n.Tone == SemanticTone.Warning)
            .ThenByDescending(n => n.CreatedAtUtc)
            .ToList();

    private static bool IsCurrentlyVisible(AppNotificationItem item, DateTimeOffset nowUtc) =>
        !item.IsDismissed &&
        (!item.SnoozedUntilUtc.HasValue || item.SnoozedUntilUtc.Value <= nowUtc);

    private void PublishChanged()
    {
        var handler = NotificationsChanged;
        if (handler is null)
        {
            return;
        }

        if (Application.Current is not null && !Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => handler.Invoke());
            return;
        }

        handler.Invoke();
    }

    private static void TrySendNativeDesktopAlert(string title, string message)
    {
        try
        {
            // Never launch native alert processes during headless test execution
            if (AppDomain.CurrentDomain.GetAssemblies().Any(a =>
                    string.Equals(a.GetName().Name, "xunit.core", StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            var safeTitle = SanitizeSingleLine(title, 80);
            var safeBody = SanitizeSingleLine(message, 180);

            if (OperatingSystem.IsMacOS())
            {
                var script = $"display notification \"{EscapeAppleScript(safeBody)}\" with title \"CampusMate\" subtitle \"{EscapeAppleScript(safeTitle)}\"";
                var psi = new ProcessStartInfo("osascript")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                psi.ArgumentList.Add("-e");
                psi.ArgumentList.Add(script);
                using var process = Process.Start(psi);
            }
            else if (OperatingSystem.IsWindows())
            {
                var script = BuildWindowsToastPowerShellScript(safeTitle, safeBody);
                var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
                var psi = new ProcessStartInfo("powershell.exe")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                psi.ArgumentList.Add("-NoProfile");
                psi.ArgumentList.Add("-NonInteractive");
                psi.ArgumentList.Add("-WindowStyle");
                psi.ArgumentList.Add("Hidden");
                psi.ArgumentList.Add("-EncodedCommand");
                psi.ArgumentList.Add(encoded);
                using var process = Process.Start(psi);
            }
            else if (OperatingSystem.IsLinux())
            {
                var psi = new ProcessStartInfo("notify-send")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                psi.ArgumentList.Add($"CampusMate: {safeTitle}");
                psi.ArgumentList.Add(safeBody);
                using var process = Process.Start(psi);
            }
        }
        catch (Exception ex)
        {
            Trace.TraceInformation($"Desktop notification dispatch skipped: {ex.Message}");
        }
    }

    private static string SanitizeSingleLine(string value, int maxLen)
    {
        var single = new string(value.Where(c => !char.IsControl(c)).ToArray()).Trim();
        return single.Length <= maxLen ? single : $"{single[..(maxLen - 1)].TrimEnd()}…";
    }

    private static string EscapeAppleScript(string input) =>
        input.Replace("\\", "\\\\", StringComparison.Ordinal)
             .Replace("\"", "\\\"", StringComparison.Ordinal);

    public static string BuildWindowsToastPowerShellScript(string title, string message)
    {
        var xmlTitle = SecurityElement.Escape(SanitizeSingleLine(title, 80)) ?? "CampusMate Reminder";
        var xmlBody = SecurityElement.Escape(SanitizeSingleLine(message, 180)) ?? string.Empty;

        return
            "$ErrorActionPreference = 'SilentlyContinue'\n" +
            "[Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType = WindowsRuntime] | Out-Null\n" +
            "[Windows.Data.Xml.Dom.XmlDocument, Windows.Data.Xml.Dom.XmlDocument, ContentType = WindowsRuntime] | Out-Null\n" +
            "$xml = New-Object Windows.Data.Xml.Dom.XmlDocument\n" +
            "$xml.LoadXml(\"<toast><visual><binding template='ToastText02'><text id='1'>" + xmlTitle + "</text><text id='2'>" + xmlBody + "</text></binding></visual></toast>\")\n" +
            "$toast = [Windows.UI.Notifications.ToastNotification]::new($xml)\n" +
            "$appId = '{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}\\WindowsPowerShell\\v1.0\\powershell.exe'\n" +
            "[Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier($appId).Show($toast)";
    }
}
