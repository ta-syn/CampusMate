using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Threading;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Thread-safe, testable Pomodoro / Focus Timer service supporting 25/5/15/Custom presets,
/// linked StudyTask minute logging via <see cref="IStudyPlannerService"/>, and live HUD updates.
/// </summary>
public sealed class FocusTimerService : IFocusTimerService
{
    private readonly IStudyPlannerService _studyPlannerService;
    private readonly object _syncLock = new();
    private CancellationTokenSource? _loopCts;
    private bool _disposed;

    private FocusSessionMode _mode = FocusSessionMode.Focus;
    private FocusTimerState _state = FocusTimerState.Idle;
    private int _plannedMinutes = 25;
    private int _remainingSeconds = 25 * 60;
    private int? _linkedTaskId;
    private string? _linkedTaskTitle;
    private int _completedFocusToday;
    private DateOnly _sessionDate = DateOnly.FromDateTime(DateTime.Today);

    public FocusTimerService(IStudyPlannerService studyPlannerService)
    {
        ArgumentNullException.ThrowIfNull(studyPlannerService);
        _studyPlannerService = studyPlannerService;
    }

    public event Action<FocusTimerSnapshot>? StateChanged;
    public event Action<FocusTimerSnapshot, int>? SessionCompleted;

    public FocusTimerSnapshot CurrentState
    {
        get
        {
            lock (_syncLock)
            {
                return BuildSnapshotUnsafe();
            }
        }
    }

    public void Start(
        FocusSessionMode mode,
        int? customMinutes = null,
        int? linkedTaskId = null,
        string? linkedTaskTitle = null)
    {
        var minutes = mode switch
        {
            FocusSessionMode.ShortBreak => 5,
            FocusSessionMode.LongBreak => 15,
            FocusSessionMode.Custom => Math.Clamp(customMinutes ?? 45, 1, 180),
            _ => customMinutes is > 0 ? Math.Clamp(customMinutes.Value, 1, 180) : 25
        };

        FocusTimerSnapshot snapshot;
        lock (_syncLock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            RolloverDayIfNeededUnsafe();

            StopBackgroundLoopUnsafe();
            _mode = mode;
            _plannedMinutes = minutes;
            _remainingSeconds = minutes * 60;
            _linkedTaskId = linkedTaskId is > 0 ? linkedTaskId : null;
            _linkedTaskTitle = string.IsNullOrWhiteSpace(linkedTaskTitle) ? null : linkedTaskTitle.Trim();
            _state = FocusTimerState.Running;

            StartBackgroundLoopUnsafe();
            snapshot = BuildSnapshotUnsafe();
        }

        PublishState(snapshot);
    }

    public void Pause()
    {
        FocusTimerSnapshot snapshot;
        lock (_syncLock)
        {
            if (_state != FocusTimerState.Running)
            {
                return;
            }

            StopBackgroundLoopUnsafe();
            _state = FocusTimerState.Paused;
            snapshot = BuildSnapshotUnsafe();
        }

        PublishState(snapshot);
    }

    public void Resume()
    {
        FocusTimerSnapshot snapshot;
        lock (_syncLock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_state != FocusTimerState.Paused || _remainingSeconds <= 0)
            {
                return;
            }

            _state = FocusTimerState.Running;
            StartBackgroundLoopUnsafe();
            snapshot = BuildSnapshotUnsafe();
        }

        PublishState(snapshot);
    }

    public void Reset()
    {
        FocusTimerSnapshot snapshot;
        lock (_syncLock)
        {
            StopBackgroundLoopUnsafe();
            _state = FocusTimerState.Idle;
            _remainingSeconds = _plannedMinutes * 60;
            snapshot = BuildSnapshotUnsafe();
        }

        PublishState(snapshot);
    }

    public Task CompleteNowAsync(CancellationToken cancellationToken = default)
    {
        int elapsedMinutes;
        int? taskId;
        FocusSessionMode mode;

        lock (_syncLock)
        {
            if (_state is FocusTimerState.Idle or FocusTimerState.Completed)
            {
                return Task.CompletedTask;
            }

            StopBackgroundLoopUnsafe();
            var totalPlannedSeconds = Math.Max(60, _plannedMinutes * 60);
            var elapsedSeconds = Math.Max(60, totalPlannedSeconds - _remainingSeconds);
            elapsedMinutes = Math.Clamp((int)Math.Round(elapsedSeconds / 60.0), 1, 180);
            taskId = _linkedTaskId;
            mode = _mode;
            _remainingSeconds = 0;
            _state = FocusTimerState.Completed;
        }

        return FinalizeCompletionAsync(mode, taskId, elapsedMinutes, cancellationToken);
    }

    public Task AdvanceTickAsync(int seconds = 1, CancellationToken cancellationToken = default)
    {
        if (seconds <= 0)
        {
            return Task.CompletedTask;
        }

        bool reachedZero = false;
        int plannedMinutes;
        int? taskId;
        FocusSessionMode mode;
        FocusTimerSnapshot? tickSnapshot = null;

        lock (_syncLock)
        {
            if (_state != FocusTimerState.Running)
            {
                return Task.CompletedTask;
            }

            _remainingSeconds = Math.Max(0, _remainingSeconds - seconds);
            if (_remainingSeconds == 0)
            {
                reachedZero = true;
                StopBackgroundLoopUnsafe();
                _state = FocusTimerState.Completed;
            }
            else
            {
                tickSnapshot = BuildSnapshotUnsafe();
            }

            plannedMinutes = _plannedMinutes;
            taskId = _linkedTaskId;
            mode = _mode;
        }

        if (!reachedZero && tickSnapshot is not null)
        {
            PublishState(tickSnapshot);
            return Task.CompletedTask;
        }

        return FinalizeCompletionAsync(mode, taskId, plannedMinutes, cancellationToken);
    }

    private async Task FinalizeCompletionAsync(
        FocusSessionMode mode,
        int? linkedTaskId,
        int minutesCompleted,
        CancellationToken cancellationToken)
    {
        var isFocusSession = mode is FocusSessionMode.Focus or FocusSessionMode.Custom;
        if (isFocusSession && linkedTaskId.HasValue)
        {
            try
            {
                await _studyPlannerService.LogStudyMinutesAsync(linkedTaskId.Value, minutesCompleted, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning($"FocusTimerService could not log {minutesCompleted}m to StudyTask #{linkedTaskId.Value}: {ex.Message}");
            }
        }

        FocusTimerSnapshot snapshot;
        lock (_syncLock)
        {
            RolloverDayIfNeededUnsafe();
            if (isFocusSession)
            {
                _completedFocusToday++;
            }

            snapshot = BuildSnapshotUnsafe();
        }

        PublishState(snapshot);
        PublishSessionCompleted(snapshot, minutesCompleted);
    }

    private void StartBackgroundLoopUnsafe()
    {
        // Only run background wall-clock loop when Avalonia Application dispatcher is active or manually ticking isn't needed;
        // safe even inside unit tests as CTS is cleanly cancelled on Dispose/Reset/Pause.
        var cts = new CancellationTokenSource();
        _loopCts = cts;
        _ = RunTickLoopAsync(cts);
    }

    private void StopBackgroundLoopUnsafe()
    {
        if (_loopCts is null)
        {
            return;
        }

        try
        {
            _loopCts.Cancel();
            _loopCts.Dispose();
        }
        catch
        {
            // Ignore disposal races.
        }
        finally
        {
            _loopCts = null;
        }
    }

    private async Task RunTickLoopAsync(CancellationTokenSource cts)
    {
        try
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
            while (await timer.WaitForNextTickAsync(cts.Token).ConfigureAwait(false))
            {
                if (_disposed || cts.IsCancellationRequested)
                {
                    break;
                }

                await AdvanceTickAsync(1, cts.Token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal stop.
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"FocusTimer loop terminated unexpectedly: {ex.Message}");
        }
    }

    private void RolloverDayIfNeededUnsafe()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (today != _sessionDate)
        {
            _sessionDate = today;
            _completedFocusToday = 0;
        }
    }

    private FocusTimerSnapshot BuildSnapshotUnsafe()
    {
        var totalSeconds = Math.Max(60, _plannedMinutes * 60);
        var elapsed = Math.Clamp(totalSeconds - _remainingSeconds, 0, totalSeconds);
        var fraction = Math.Clamp((double)elapsed / totalSeconds, 0.0, 1.0);
        var mins = _remainingSeconds / 60;
        var secs = _remainingSeconds % 60;

        var modeLabel = _mode switch
        {
            FocusSessionMode.ShortBreak => "Short Break",
            FocusSessionMode.LongBreak => "Long Break",
            FocusSessionMode.Custom => "Custom Focus",
            _ => "Focus"
        };

        return new FocusTimerSnapshot(
            Mode: _mode,
            State: _state,
            PlannedMinutes: _plannedMinutes,
            RemainingSeconds: _remainingSeconds,
            ProgressFraction: fraction,
            LinkedTaskId: _linkedTaskId,
            LinkedTaskTitle: _linkedTaskTitle,
            CompletedFocusSessionsToday: _completedFocusToday,
            TimeRemainingDisplay: $"{mins:00}:{secs:00}",
            ModeLabel: modeLabel,
            IsRunning: _state == FocusTimerState.Running,
            IsPaused: _state == FocusTimerState.Paused,
            IsActive: _state is FocusTimerState.Running or FocusTimerState.Paused);
    }

    private void PublishState(FocusTimerSnapshot snapshot)
    {
        var handler = StateChanged;
        if (handler is null)
        {
            return;
        }

        if (Application.Current?.ApplicationLifetime is not null && !Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (!_disposed)
                {
                    handler.Invoke(snapshot);
                }
            });
            return;
        }

        handler.Invoke(snapshot);
    }

    private void PublishSessionCompleted(FocusTimerSnapshot snapshot, int minutesCompleted)
    {
        var handler = SessionCompleted;
        if (handler is null)
        {
            return;
        }

        if (Application.Current?.ApplicationLifetime is not null && !Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (!_disposed)
                {
                    handler.Invoke(snapshot, minutesCompleted);
                }
            });
            return;
        }

        handler.Invoke(snapshot, minutesCompleted);
    }

    public void Dispose()
    {
        lock (_syncLock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            StopBackgroundLoopUnsafe();
        }
    }
}
