using System;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Checks the official GitHub Releases feed for newer CampusMate versions without telemetry.
/// </summary>
public interface IAppUpdateService
{
    event Action<AppUpdateCheckResult>? UpdateStateChanged;

    AppUpdateCheckResult CurrentState { get; }

    Task<AppUpdateCheckResult> CheckForUpdatesAsync(
        bool isUserInitiated = false,
        CancellationToken cancellationToken = default);
}
