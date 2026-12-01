using System;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Application-wide persistent Pomodoro / Focus Timer engine that survives page navigation
/// and logs completed focus sessions directly into StudyTasks.
/// </summary>
public interface IFocusTimerService : IDisposable
{
    event Action<FocusTimerSnapshot>? StateChanged;
    event Action<FocusTimerSnapshot, int>? SessionCompleted;

    FocusTimerSnapshot CurrentState { get; }

    void Start(
        FocusSessionMode mode,
        int? customMinutes = null,
        int? linkedTaskId = null,
        string? linkedTaskTitle = null);

    void Pause();

    void Resume();

    void Reset();

    Task CompleteNowAsync(CancellationToken cancellationToken = default);

    Task AdvanceTickAsync(int seconds = 1, CancellationToken cancellationToken = default);
}
