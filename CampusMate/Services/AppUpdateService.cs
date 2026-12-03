using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Privacy-preserving GitHub Releases update checker for CampusMate.
/// Sends only a read-only anonymous HTTPS GET to the official ta-syn/CampusMate releases endpoint.
/// </summary>
public sealed class AppUpdateService : IAppUpdateService, IDisposable
{
    public const string RepositoryOwner = "ta-syn";
    public const string RepositoryName = "CampusMate";
    public const string LatestReleaseApiUrl = $"https://api.github.com/repos/{RepositoryOwner}/{RepositoryName}/releases/latest";
    public const string ReleasesFallbackWebUrl = $"https://github.com/{RepositoryOwner}/{RepositoryName}/releases";

    private static readonly Uri LatestReleaseApiUri = new(LatestReleaseApiUrl);
    private static readonly Uri ReleasesFallbackUri = new(ReleasesFallbackWebUrl);
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(8);
    private const int MaxResponseBytes = 512 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IAppInfoService _appInfoService;
    private readonly HttpClient _httpClient;
    private readonly OSPlatform _targetPlatform;
    private readonly Architecture _targetArchitecture;
    private readonly SemaphoreSlim _checkGate = new(1, 1);
    private readonly object _stateLock = new();
    private AppUpdateCheckResult _currentState;
    private bool _disposed;

    public AppUpdateService(
        IAppInfoService appInfoService,
        HttpMessageHandler? httpMessageHandler = null,
        OSPlatform? targetPlatformOverride = null,
        Architecture? targetArchitectureOverride = null)
    {
        ArgumentNullException.ThrowIfNull(appInfoService);
        _appInfoService = appInfoService;
        _targetPlatform = targetPlatformOverride ?? DetectCurrentPlatform();
        _targetArchitecture = targetArchitectureOverride ?? RuntimeInformation.ProcessArchitecture;

        _httpClient = httpMessageHandler is null
            ? new HttpClient()
            : new HttpClient(httpMessageHandler, disposeHandler: false);

        _httpClient.Timeout = Timeout.InfiniteTimeSpan;
        _httpClient.DefaultRequestHeaders.Accept.Clear();
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        _httpClient.DefaultRequestHeaders.UserAgent.Clear();
        _httpClient.DefaultRequestHeaders.UserAgent.Add(
            new ProductInfoHeaderValue("CampusMate", NormalizeUserAgentVersion(_appInfoService.Version)));
        _httpClient.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");

        var currentVersion = AppUpdateVersionComparer.NormalizeVersionTag(_appInfoService.Version) ?? _appInfoService.Version;
        _currentState = new AppUpdateCheckResult(
            Status: AppUpdateStatus.NotChecked,
            CurrentVersion: currentVersion,
            LatestVersion: null,
            ReleaseTitle: null,
            ReleaseNotesSummary: null,
            ReleasePageUri: ReleasesFallbackUri,
            DownloadUri: ReleasesFallbackUri,
            DownloadAssetName: null,
            CheckedAtUtc: null,
            StatusMessage: "Automatic update check runs on launch.");
    }

    public event Action<AppUpdateCheckResult>? UpdateStateChanged;

    public AppUpdateCheckResult CurrentState
    {
        get
        {
            lock (_stateLock)
            {
                return _currentState;
            }
        }
    }

    public async Task<AppUpdateCheckResult> CheckForUpdatesAsync(
        bool isUserInitiated = false,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        await _checkGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            var currentVersion = AppUpdateVersionComparer.NormalizeVersionTag(_appInfoService.Version) ?? _appInfoService.Version;
            var checkingState = new AppUpdateCheckResult(
                Status: AppUpdateStatus.Checking,
                CurrentVersion: currentVersion,
                LatestVersion: null,
                ReleaseTitle: null,
                ReleaseNotesSummary: null,
                ReleasePageUri: ReleasesFallbackUri,
                DownloadUri: ReleasesFallbackUri,
                DownloadAssetName: null,
                CheckedAtUtc: CurrentState.CheckedAtUtc,
                StatusMessage: "Checking GitHub Releases for updates...");
            PublishState(checkingState);

            try
            {
                using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeoutCts.CancelAfter(RequestTimeout);

                using var request = new HttpRequestMessage(HttpMethod.Get, LatestReleaseApiUri);
                using var response = await _httpClient
                    .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token)
                    .ConfigureAwait(false);

                if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    var noReleaseResult = new AppUpdateCheckResult(
                        Status: AppUpdateStatus.UpToDate,
                        CurrentVersion: currentVersion,
                        LatestVersion: currentVersion,
                        ReleaseTitle: null,
                        ReleaseNotesSummary: null,
                        ReleasePageUri: ReleasesFallbackUri,
                        DownloadUri: ReleasesFallbackUri,
                        DownloadAssetName: null,
                        CheckedAtUtc: DateTimeOffset.UtcNow,
                        StatusMessage: $"You are on CampusMate v{currentVersion}. No newer GitHub release is published yet.");
                    PublishState(noReleaseResult);
                    return noReleaseResult;
                }

                response.EnsureSuccessStatusCode();

                var payloadJson = await ReadBoundedUtf8Async(response.Content, timeoutCts.Token).ConfigureAwait(false);
                var release = JsonSerializer.Deserialize<GitHubReleaseDto>(payloadJson, JsonOptions);
                var checksumUri = FindChecksumAssetUri(release?.Assets);
                lock (_stateLock)
                {
                    _latestChecksumUri = checksumUri;
                }
                var result = EvaluateRelease(release, currentVersion, _targetPlatform, _targetArchitecture);
                PublishState(result);
                return result;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception)
            {
                var errorMessage = isUserInitiated
                    ? "Could not reach GitHub Releases right now. Check your internet connection and try again."
                    : "Automatic check skipped while offline or unreachable.";

                var offlineResult = new AppUpdateCheckResult(
                    Status: AppUpdateStatus.OfflineOrError,
                    CurrentVersion: currentVersion,
                    LatestVersion: null,
                    ReleaseTitle: null,
                    ReleaseNotesSummary: null,
                    ReleasePageUri: ReleasesFallbackUri,
                    DownloadUri: ReleasesFallbackUri,
                    DownloadAssetName: null,
                    CheckedAtUtc: DateTimeOffset.UtcNow,
                    StatusMessage: errorMessage);
                PublishState(offlineResult);
                return offlineResult;
            }
        }
        finally
        {
            if (!_disposed)
            {
                _checkGate.Release();
            }
        }
    }

    /// <summary>
    /// Restricts navigable update and download URLs strictly to HTTPS endpoints belonging to ta-syn/CampusMate.
    /// </summary>
    public static bool IsTrustedGitHubReleaseUri(Uri? uri)
    {
        if (uri is null || !uri.IsAbsoluteUri)
        {
            return false;
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!string.IsNullOrEmpty(uri.UserInfo) || (uri.Port != 443 && !uri.IsDefaultPort))
        {
            return false;
        }

        if (!string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var expectedPrefix = $"/{RepositoryOwner}/{RepositoryName}/";
        var releasesRoot = $"/{RepositoryOwner}/{RepositoryName}/releases";
        return uri.AbsolutePath.StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase) &&
               uri.AbsolutePath.StartsWith(releasesRoot, StringComparison.OrdinalIgnoreCase);
    }

    public static string SummarizeReleaseNotes(string? rawNotes, int maxLength = 320)
    {
        if (string.IsNullOrWhiteSpace(rawNotes))
        {
            return "See the official GitHub Release page for full changelog details.";
        }

        var lines = rawNotes
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var builder = new StringBuilder();
        foreach (var rawLine in lines)
        {
            var cleaned = CleanMarkdownLine(rawLine);
            if (string.IsNullOrWhiteSpace(cleaned))
            {
                continue;
            }

            if (builder.Length > 0)
            {
                builder.Append(" · ");
            }

            builder.Append(cleaned);
            if (builder.Length >= maxLength)
            {
                break;
            }
        }

        var result = builder.ToString().Trim();
        if (string.IsNullOrEmpty(result))
        {
            return "See the official GitHub Release page for full changelog details.";
        }

        if (result.Length > maxLength)
        {
            return $"{result[..(maxLength - 1)].TrimEnd()}…";
        }

        return result;
    }

    private static AppUpdateCheckResult EvaluateRelease(
        GitHubReleaseDto? release,
        string currentVersion,
        OSPlatform targetPlatform,
        Architecture targetArchitecture)
    {
        var now = DateTimeOffset.UtcNow;

        if (release is null || release.Draft || release.Prerelease)
        {
            return new AppUpdateCheckResult(
                Status: AppUpdateStatus.UpToDate,
                CurrentVersion: currentVersion,
                LatestVersion: currentVersion,
                ReleaseTitle: null,
                ReleaseNotesSummary: null,
                ReleasePageUri: ReleasesFallbackUri,
                DownloadUri: ReleasesFallbackUri,
                DownloadAssetName: null,
                CheckedAtUtc: now,
                StatusMessage: $"You are up to date on CampusMate v{currentVersion}.");
        }

        var normalizedLatest = AppUpdateVersionComparer.NormalizeVersionTag(release.TagName);
        if (string.IsNullOrWhiteSpace(normalizedLatest))
        {
            return new AppUpdateCheckResult(
                Status: AppUpdateStatus.OfflineOrError,
                CurrentVersion: currentVersion,
                LatestVersion: null,
                ReleaseTitle: null,
                ReleaseNotesSummary: null,
                ReleasePageUri: ReleasesFallbackUri,
                DownloadUri: ReleasesFallbackUri,
                DownloadAssetName: null,
                CheckedAtUtc: now,
                StatusMessage: "Received an unrecognized release tag from GitHub.");
        }

        var releasePageUri = Uri.TryCreate(release.HtmlUrl, UriKind.Absolute, out var parsedHtmlUri) &&
                             IsTrustedGitHubReleaseUri(parsedHtmlUri)
            ? parsedHtmlUri
            : ReleasesFallbackUri;

        var (downloadUri, assetName) = SelectPreferredAsset(
            release.Assets,
            releasePageUri,
            targetPlatform,
            targetArchitecture);
        var title = string.IsNullOrWhiteSpace(release.Name) ? $"CampusMate v{normalizedLatest}" : release.Name.Trim();
        var summary = SummarizeReleaseNotes(release.Body);

        if (AppUpdateVersionComparer.IsNewerVersion(normalizedLatest, currentVersion))
        {
            return new AppUpdateCheckResult(
                Status: AppUpdateStatus.UpdateAvailable,
                CurrentVersion: currentVersion,
                LatestVersion: normalizedLatest,
                ReleaseTitle: title,
                ReleaseNotesSummary: summary,
                ReleasePageUri: releasePageUri,
                DownloadUri: downloadUri,
                DownloadAssetName: assetName,
                CheckedAtUtc: now,
                StatusMessage: $"CampusMate v{normalizedLatest} is available (installed: v{currentVersion}).");
        }

        return new AppUpdateCheckResult(
            Status: AppUpdateStatus.UpToDate,
            CurrentVersion: currentVersion,
            LatestVersion: normalizedLatest,
            ReleaseTitle: title,
            ReleaseNotesSummary: summary,
            ReleasePageUri: releasePageUri,
            DownloadUri: downloadUri,
            DownloadAssetName: assetName,
            CheckedAtUtc: now,
            StatusMessage: $"You are up to date (v{currentVersion}).");
    }

    private static (Uri DownloadUri, string? AssetName) SelectPreferredAsset(
        IReadOnlyList<GitHubReleaseAssetDto>? assets,
        Uri fallbackReleaseUri,
        OSPlatform targetPlatform,
        Architecture targetArchitecture)
    {
        if (assets is null || assets.Count == 0)
        {
            return (fallbackReleaseUri, null);
        }

        var trustedAssets = new List<(GitHubReleaseAssetDto Asset, Uri Uri, int Priority)>();
        foreach (var asset in assets)
        {
            if (asset is null || string.IsNullOrWhiteSpace(asset.Name) || string.IsNullOrWhiteSpace(asset.BrowserDownloadUrl))
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(asset.State) &&
                !string.Equals(asset.State, "uploaded", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!Uri.TryCreate(asset.BrowserDownloadUrl, UriKind.Absolute, out var assetUri) ||
                !IsTrustedGitHubReleaseUri(assetUri))
            {
                continue;
            }

            var priority = ScoreAssetPriority(asset.Name, targetPlatform, targetArchitecture);
            if (priority > 0)
            {
                trustedAssets.Add((asset, assetUri, priority));
            }
        }

        var best = trustedAssets
            .OrderByDescending(entry => entry.Priority)
            .FirstOrDefault();

        return best.Asset is null
            ? (fallbackReleaseUri, null)
            : (best.Uri, best.Asset.Name!.Trim());
    }

    internal static int ScoreAssetPriority(
        string assetName,
        OSPlatform targetPlatform,
        Architecture targetArchitecture)
    {
        var lower = assetName.Trim().ToLowerInvariant();
        if (lower.EndsWith(".txt", StringComparison.Ordinal) ||
            lower.EndsWith(".sha256", StringComparison.Ordinal))
        {
            return 0;
        }

        var looksMac = lower.EndsWith(".dmg", StringComparison.Ordinal) ||
                       lower.EndsWith(".pkg", StringComparison.Ordinal) ||
                       lower.Contains("osx", StringComparison.Ordinal) ||
                       lower.Contains("mac", StringComparison.Ordinal);

        var looksWin = lower.EndsWith(".exe", StringComparison.Ordinal) ||
                       lower.EndsWith(".msi", StringComparison.Ordinal) ||
                       lower.EndsWith(".msix", StringComparison.Ordinal) ||
                       lower.Contains("win", StringComparison.Ordinal);

        var looksLinux = lower.EndsWith(".appimage", StringComparison.Ordinal) ||
                         lower.EndsWith(".deb", StringComparison.Ordinal) ||
                         lower.EndsWith(".rpm", StringComparison.Ordinal) ||
                         lower.Contains("linux", StringComparison.Ordinal);

        if (targetPlatform == OSPlatform.OSX)
        {
            if (looksWin || looksLinux)
            {
                return 0;
            }

            var isUniversal = lower.Contains("universal", StringComparison.Ordinal);
            var hasArm64 = lower.Contains("arm64", StringComparison.Ordinal) ||
                           lower.Contains("apple-silicon", StringComparison.Ordinal);
            var hasX64 = lower.Contains("x64", StringComparison.Ordinal) ||
                         lower.Contains("intel", StringComparison.Ordinal);

            var isX64Only = hasX64 && !hasArm64 && !isUniversal;
            var isArm64Only = hasArm64 && !hasX64 && !isUniversal;

            if ((targetArchitecture == Architecture.Arm64 && isX64Only) ||
                (targetArchitecture == Architecture.X64 && isArm64Only))
            {
                return 0;
            }

            var archBoost = 0;
            if (targetArchitecture == Architecture.Arm64 && hasArm64)
            {
                archBoost += 20;
            }
            else if (targetArchitecture == Architecture.X64 && hasX64)
            {
                archBoost += 20;
            }
            else if (isUniversal)
            {
                archBoost += 15;
            }
            else if (lower.Contains("osx", StringComparison.Ordinal) ||
                     lower.Contains("mac", StringComparison.Ordinal))
            {
                archBoost += 10;
            }

            if (lower.EndsWith(".dmg", StringComparison.Ordinal))
            {
                return 100 + archBoost;
            }

            if (lower.EndsWith(".pkg", StringComparison.Ordinal))
            {
                return 80 + archBoost;
            }

            if (lower.EndsWith(".zip", StringComparison.Ordinal))
            {
                return 50 + archBoost;
            }

            return 0;
        }

        if (targetPlatform == OSPlatform.Windows)
        {
            if (looksMac || looksLinux)
            {
                return 0;
            }

            var isArm64 = lower.Contains("arm64", StringComparison.Ordinal);
            var isX64 = lower.Contains("x64", StringComparison.Ordinal) ||
                        lower.Contains("win64", StringComparison.Ordinal) ||
                        lower.Contains("amd64", StringComparison.Ordinal);

            if (targetArchitecture == Architecture.X64 && isArm64 && !isX64)
            {
                return 0;
            }

            var archBoost = 0;
            if (targetArchitecture == Architecture.Arm64 && isArm64)
            {
                archBoost += 20;
            }
            else if (targetArchitecture == Architecture.X64 && isX64)
            {
                archBoost += 20;
            }
            else if (isX64 && targetArchitecture == Architecture.Arm64)
            {
                archBoost += 5;
            }

            if (lower.EndsWith(".exe", StringComparison.Ordinal) ||
                lower.EndsWith(".msi", StringComparison.Ordinal) ||
                lower.EndsWith(".msix", StringComparison.Ordinal))
            {
                var setupBoost = lower.Contains("setup", StringComparison.Ordinal) ||
                                 lower.Contains("installer", StringComparison.Ordinal)
                    ? 10
                    : 0;
                return 100 + setupBoost + archBoost;
            }

            if (lower.EndsWith(".zip", StringComparison.Ordinal))
            {
                return 60 + archBoost;
            }

            return 0;
        }

        if (looksMac || looksWin)
        {
            return 0;
        }

        if (lower.EndsWith(".appimage", StringComparison.Ordinal))
        {
            return 100;
        }

        if (lower.EndsWith(".deb", StringComparison.Ordinal) ||
            lower.EndsWith(".rpm", StringComparison.Ordinal))
        {
            return 80;
        }

        if (lower.EndsWith(".tar.gz", StringComparison.Ordinal) ||
            lower.EndsWith(".zip", StringComparison.Ordinal))
        {
            return 50;
        }

        return 0;
    }

    private static OSPlatform DetectCurrentPlatform()
    {
        if (OperatingSystem.IsMacOS())
        {
            return OSPlatform.OSX;
        }

        if (OperatingSystem.IsWindows())
        {
            return OSPlatform.Windows;
        }

        return OSPlatform.Linux;
    }

    private static async Task<string> ReadBoundedUtf8Async(HttpContent content, CancellationToken cancellationToken)
    {
        if (content.Headers.ContentLength is > MaxResponseBytes)
        {
            throw new InvalidOperationException("GitHub release metadata response exceeded size limit.");
        }

        await using var stream = await content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        var buffer = new byte[8192];
        using var memory = new System.IO.MemoryStream();

        while (true)
        {
            var read = await stream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }

            if (memory.Length + read > MaxResponseBytes)
            {
                throw new InvalidOperationException("GitHub release metadata response exceeded size limit.");
            }

            memory.Write(buffer, 0, read);
        }

        return Encoding.UTF8.GetString(memory.GetBuffer(), 0, (int)memory.Length);
    }

    private static string NormalizeUserAgentVersion(string rawVersion)
    {
        var normalized = AppUpdateVersionComparer.NormalizeVersionTag(rawVersion);
        return string.IsNullOrWhiteSpace(normalized) ? "1.0.0" : normalized;
    }

    private void PublishState(AppUpdateCheckResult nextState)
    {
        lock (_stateLock)
        {
            _currentState = nextState;
        }

        var handler = UpdateStateChanged;
        if (handler is null)
        {
            return;
        }

        if (Avalonia.Application.Current is not null &&
            !Avalonia.Threading.Dispatcher.UIThread.CheckAccess())
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                if (!_disposed)
                {
                    handler.Invoke(CurrentState);
                }
            });
            return;
        }

        handler.Invoke(nextState);
    }

    private Uri? _latestChecksumUri;
    private AppUpdateDownloadResult _currentDownloadState = new(
        AppUpdateDownloadStatus.Idle,
        null,
        null,
        null,
        false,
        0,
        string.Empty);

    public event Action<AppUpdateDownloadResult>? DownloadStateChanged;

    public Uri? ChecksumFileUri
    {
        get
        {
            lock (_stateLock)
            {
                return _latestChecksumUri;
            }
        }
    }

    public AppUpdateDownloadResult CurrentDownloadState
    {
        get
        {
            lock (_stateLock)
            {
                return _currentDownloadState;
            }
        }
    }

    public async Task<AppUpdateDownloadResult> DownloadAndVerifyUpdateAsync(
        string destinationDirectory,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationDirectory);
        ObjectDisposedException.ThrowIf(_disposed, this);

        var snapshot = CurrentState;
        if (snapshot.Status != AppUpdateStatus.UpdateAvailable ||
            !IsTrustedGitHubReleaseUri(snapshot.DownloadUri) ||
            string.IsNullOrWhiteSpace(snapshot.DownloadAssetName))
        {
            var unavailable = new AppUpdateDownloadResult(
                AppUpdateDownloadStatus.Failed,
                null,
                null,
                null,
                false,
                0,
                "No direct GitHub release installer asset is currently available to download.");
            PublishDownloadState(unavailable);
            return unavailable;
        }

        var checksumUri = ChecksumFileUri;
        if (checksumUri is null || !IsTrustedGitHubReleaseUri(checksumUri))
        {
            var missingHash = new AppUpdateDownloadResult(
                AppUpdateDownloadStatus.VerificationFailed,
                null,
                null,
                null,
                false,
                0,
                "Release checksum manifest (SHA256SUMS.txt) was not found for this release. Download from GitHub Releases directly to inspect hashes.");
            PublishDownloadState(missingHash);
            return missingHash;
        }

        System.IO.Directory.CreateDirectory(destinationDirectory);
        var safeFileName = System.IO.Path.GetFileName(snapshot.DownloadAssetName);
        var targetFilePath = System.IO.Path.Combine(destinationDirectory, safeFileName);
        var tempFilePath = $"{targetFilePath}.{Guid.NewGuid():N}.part";

        try
        {
            PublishDownloadState(new AppUpdateDownloadResult(
                AppUpdateDownloadStatus.Downloading,
                null,
                null,
                null,
                false,
                0.02,
                $"Fetching SHA-256 checksum for {safeFileName}..."));

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromMinutes(10));

            using var checksumReq = new HttpRequestMessage(HttpMethod.Get, _latestChecksumUri);
            using var checksumResp = await _httpClient.SendAsync(checksumReq, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token)
                .ConfigureAwait(false);
            checksumResp.EnsureSuccessStatusCode();
            var sumsText = await ReadBoundedUtf8Async(checksumResp.Content, timeoutCts.Token).ConfigureAwait(false);
            var expectedSha256 = ParseSha256SumsFile(sumsText, safeFileName);

            if (string.IsNullOrWhiteSpace(expectedSha256))
            {
                var missingEntry = new AppUpdateDownloadResult(
                    AppUpdateDownloadStatus.VerificationFailed,
                    null,
                    null,
                    null,
                    false,
                    0,
                    $"Could not find a SHA-256 entry matching {safeFileName} in SHA256SUMS.txt.");
                PublishDownloadState(missingEntry);
                return missingEntry;
            }

            using var assetReq = new HttpRequestMessage(HttpMethod.Get, snapshot.DownloadUri);
            using var assetResp = await _httpClient.SendAsync(assetReq, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token)
                .ConfigureAwait(false);
            assetResp.EnsureSuccessStatusCode();

            var totalBytes = assetResp.Content.Headers.ContentLength;
            await using (var remoteStream = await assetResp.Content.ReadAsStreamAsync(timeoutCts.Token).ConfigureAwait(false))
            await using (var fileStream = new System.IO.FileStream(tempFilePath, System.IO.FileMode.Create, System.IO.FileAccess.Write, System.IO.FileShare.None, 65536, useAsync: true))
            {
                var buffer = new byte[65536];
                long bytesReadTotal = 0;
                int lastReportedPct = -1;

                while (true)
                {
                    var read = await remoteStream.ReadAsync(buffer, timeoutCts.Token).ConfigureAwait(false);
                    if (read == 0)
                    {
                        break;
                    }

                    if (bytesReadTotal + read > 512L * 1024 * 1024)
                    {
                        throw new InvalidOperationException("Installer download exceeded 512 MB safety ceiling.");
                    }

                    await fileStream.WriteAsync(buffer.AsMemory(0, read), timeoutCts.Token).ConfigureAwait(false);
                    bytesReadTotal += read;

                    if (totalBytes is > 0)
                    {
                        var fraction = Math.Clamp((double)bytesReadTotal / totalBytes.Value, 0.0, 0.99);
                        var pct = (int)(fraction * 100);
                        if (pct != lastReportedPct)
                        {
                            lastReportedPct = pct;
                            progress?.Report(fraction);
                            PublishDownloadState(new AppUpdateDownloadResult(
                                AppUpdateDownloadStatus.Downloading,
                                null,
                                expectedSha256,
                                null,
                                false,
                                fraction,
                                $"Downloading {safeFileName}... {pct}%"));
                        }
                    }
                }
            }

            PublishDownloadState(new AppUpdateDownloadResult(
                AppUpdateDownloadStatus.Verifying,
                null,
                expectedSha256,
                null,
                false,
                0.99,
                $"Verifying SHA-256 integrity of {safeFileName}..."));

            var actualSha256 = await ComputeFileSha256Async(tempFilePath, timeoutCts.Token).ConfigureAwait(false);
            if (!string.Equals(expectedSha256, actualSha256, StringComparison.OrdinalIgnoreCase))
            {
                DeleteFileQuietly(tempFilePath);
                var mismatch = new AppUpdateDownloadResult(
                    AppUpdateDownloadStatus.VerificationFailed,
                    null,
                    expectedSha256,
                    actualSha256,
                    false,
                    0,
                    $"SHA-256 verification failed for {safeFileName}! Expected {expectedSha256[..12]}…, got {actualSha256[..12]}…. Corrupt file deleted.");
                PublishDownloadState(mismatch);
                return mismatch;
            }

            System.IO.File.Move(tempFilePath, targetFilePath, overwrite: true);
            progress?.Report(1.0);

            var ready = new AppUpdateDownloadResult(
                AppUpdateDownloadStatus.VerifiedReady,
                targetFilePath,
                expectedSha256,
                actualSha256,
                true,
                1.0,
                $"SHA-256 verified! Saved {safeFileName} ready to install.");
            PublishDownloadState(ready);
            return ready;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            DeleteFileQuietly(tempFilePath);
            throw;
        }
        catch (Exception ex)
        {
            DeleteFileQuietly(tempFilePath);
            var failed = new AppUpdateDownloadResult(
                AppUpdateDownloadStatus.Failed,
                null,
                null,
                null,
                false,
                0,
                $"Could not download update installer: {ex.Message}");
            PublishDownloadState(failed);
            return failed;
        }
    }

    public static string? ParseSha256SumsFile(string? content, string targetAssetName)
    {
        if (string.IsNullOrWhiteSpace(content) || string.IsNullOrWhiteSpace(targetAssetName))
        {
            return null;
        }

        var lines = content.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var line in lines)
        {
            var tokens = line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length < 2)
            {
                continue;
            }

            var hash = tokens[0].Trim();
            if (!IsSha256Hex(hash))
            {
                continue;
            }

            var fileName = tokens[^1].Trim().TrimStart('*');
            if (fileName.Contains('/'))
            {
                fileName = fileName[(fileName.LastIndexOf('/') + 1)..];
            }

            if (string.Equals(fileName, targetAssetName, StringComparison.OrdinalIgnoreCase))
            {
                return hash.ToLowerInvariant();
            }
        }

        return null;
    }

    public static async Task<string> ComputeFileSha256Async(string filePath, CancellationToken cancellationToken = default)
    {
        await using var stream = System.IO.File.OpenRead(filePath);
        var digest = await System.Security.Cryptography.SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexString(digest).ToLowerInvariant();
    }

    private static Uri? FindChecksumAssetUri(List<GitHubReleaseAssetDto>? assets)
    {
        if (assets is null || assets.Count == 0)
        {
            return null;
        }

        var candidates = assets
            .Where(a => !string.IsNullOrWhiteSpace(a.Name) &&
                        !string.IsNullOrWhiteSpace(a.BrowserDownloadUrl) &&
                        (string.IsNullOrWhiteSpace(a.State) || string.Equals(a.State, "uploaded", StringComparison.OrdinalIgnoreCase)))
            .ToList();

        var preferred = candidates.FirstOrDefault(a =>
        {
            var lower = a.Name!.Trim().ToLowerInvariant();
            return lower is "sha256sums.txt" or "sha256sums";
        }) ?? candidates.FirstOrDefault(a =>
        {
            var lower = a.Name!.Trim().ToLowerInvariant();
            return lower.EndsWith(".sha256", StringComparison.Ordinal);
        });

        if (preferred is not null &&
            Uri.TryCreate(preferred.BrowserDownloadUrl, UriKind.Absolute, out var uri) &&
            IsTrustedGitHubReleaseUri(uri))
        {
            return uri;
        }

        return null;
    }

    private static bool IsSha256Hex(string value)
    {
        if (value.Length != 64)
        {
            return false;
        }

        foreach (var ch in value)
        {
            var isHex = (ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f') || (ch >= 'A' && ch <= 'F');
            if (!isHex)
            {
                return false;
            }
        }

        return true;
    }

    private static void DeleteFileQuietly(string path)
    {
        try
        {
            if (System.IO.File.Exists(path))
            {
                System.IO.File.Delete(path);
            }
        }
        catch
        {
            // Ignore cleanup failure.
        }
    }

    private void PublishDownloadState(AppUpdateDownloadResult state)
    {
        lock (_stateLock)
        {
            _currentDownloadState = state;
        }

        var handler = DownloadStateChanged;
        if (handler is null)
        {
            return;
        }

        if (Avalonia.Application.Current is not null &&
            !Avalonia.Threading.Dispatcher.UIThread.CheckAccess())
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                if (!_disposed)
                {
                    handler.Invoke(state);
                }
            });
            return;
        }

        handler.Invoke(state);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _httpClient.Dispose();
        _checkGate.Dispose();
    }

    private sealed class GitHubReleaseDto
    {
        [JsonPropertyName("tag_name")]
        public string? TagName { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("body")]
        public string? Body { get; set; }

        [JsonPropertyName("html_url")]
        public string? HtmlUrl { get; set; }

        [JsonPropertyName("draft")]
        public bool Draft { get; set; }

        [JsonPropertyName("prerelease")]
        public bool Prerelease { get; set; }

        [JsonPropertyName("assets")]
        public List<GitHubReleaseAssetDto>? Assets { get; set; }
    }

    private static string CleanMarkdownLine(string rawLine)
    {
        var line = rawLine.TrimStart('#', '*', '-', ' ', '\t').Trim();
        if (string.IsNullOrWhiteSpace(line))
        {
            return string.Empty;
        }

        // Convert [label](url) -> label cleanly before stripping inline formatting tokens.
        line = Regex.Replace(line, @"\[([^\]]+)\]\([^)]+\)", "$1");
        line = line.Replace("`", string.Empty, StringComparison.Ordinal);
        line = Regex.Replace(line, @"\*\*(.+?)\*\*", "$1");
        line = Regex.Replace(line, @"__(.+?)__", "$1");
        line = Regex.Replace(line, @"(?<!\w)\*(.+?)\*(?!\w)", "$1");
        line = Regex.Replace(line, @"\s{2,}", " ");
        return line.Trim();
    }

    private sealed class GitHubReleaseAssetDto
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("browser_download_url")]
        public string? BrowserDownloadUrl { get; set; }

        [JsonPropertyName("state")]
        public string? State { get; set; }
    }
}
