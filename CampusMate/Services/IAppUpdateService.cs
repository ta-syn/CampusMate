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

    event Action<AppUpdateDownloadResult>? DownloadStateChanged
    {
        add { }
        remove { }
    }

    Uri? ChecksumFileUri => null;

    AppUpdateDownloadResult CurrentDownloadState => new(
        AppUpdateDownloadStatus.Idle,
        null,
        null,
        null,
        false,
        0,
        string.Empty);

    Task<AppUpdateDownloadResult> DownloadAndVerifyUpdateAsync(
        string destinationDirectory,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(new AppUpdateDownloadResult(
            AppUpdateDownloadStatus.Failed,
            null,
            null,
            null,
            false,
            0,
            "In-app verified download is not supported by this update service instance."));
}
