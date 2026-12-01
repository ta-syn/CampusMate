namespace CampusMate.Models;

/// <summary>
/// Supported Pomodoro / Focus timer session presets.
/// </summary>
public enum FocusSessionMode
{
    Focus = 0,
    ShortBreak = 1,
    LongBreak = 2,
    Custom = 3
}

/// <summary>
/// Execution state for the persistent in-app Focus/Pomodoro timer.
/// </summary>
public enum FocusTimerState
{
    Idle = 0,
    Running = 1,
    Paused = 2,
    Completed = 3
}

/// <summary>
/// Immutable snapshot of the active Focus/Pomodoro timer surfaced in both Study Planner and the top header pill.
/// </summary>
public sealed record FocusTimerSnapshot(
    FocusSessionMode Mode,
    FocusTimerState State,
    int PlannedMinutes,
    int RemainingSeconds,
    double ProgressFraction,
    int? LinkedTaskId,
    string? LinkedTaskTitle,
    int CompletedFocusSessionsToday,
    string TimeRemainingDisplay,
    string ModeLabel,
    bool IsRunning,
    bool IsPaused,
    bool IsActive)
{
    public string HeaderPillLabel => HasLinkedTask
        ? $"{TimeRemainingDisplay} · {Truncate(LinkedTaskTitle!, 18)}"
        : $"{TimeRemainingDisplay} · {ModeLabel}";

    public bool HasLinkedTask => !string.IsNullOrWhiteSpace(LinkedTaskTitle);

    private static string Truncate(string text, int maxLen) =>
        text.Length <= maxLen ? text : $"{text[..(maxLen - 1)].TrimEnd()}…";
}
