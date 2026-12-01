namespace CampusMate.Models;

/// <summary>
/// Lifecycle status for verified in-app release installer download &amp; SHA-256 verification.
/// </summary>
public enum AppUpdateDownloadStatus
{
    Idle = 0,
    Downloading = 1,
    Verifying = 2,
    VerifiedReady = 3,
    VerificationFailed = 4,
    Failed = 5
}

/// <summary>
/// Result of downloading an installer asset from GitHub Releases and checking its SHA-256 hash.
/// </summary>
public sealed record AppUpdateDownloadResult(
    AppUpdateDownloadStatus Status,
    string? DownloadedFilePath,
    string? ExpectedSha256,
    string? ActualSha256,
    bool ChecksumVerified,
    double ProgressFraction,
    string StatusMessage);
