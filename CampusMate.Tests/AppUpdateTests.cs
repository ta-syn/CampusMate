using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

public class AppUpdateTests
{
    [Theory]
    [InlineData("v2.0.0", "1.0.0", true)]
    [InlineData("2.1.0", "2.0.9", true)]
    [InlineData("v1.10.0", "v1.2.0", true)]
    [InlineData("1.0.1", "1.0.0", true)]
    [InlineData("2.0.0", "2.0.0-rc.1", true)]
    [InlineData("2.0.0-beta.2", "2.0.0-beta.1", true)]
    [InlineData("1.0.0", "1.0.0", false)]
    [InlineData("v1.0.0+commit123", "1.0.0", false)]
    [InlineData("1.0.0-rc.1", "1.0.0", false)]
    [InlineData("0.9.9", "1.0.0", false)]
    [InlineData("", "1.0.0", false)]
    [InlineData("invalid-tag", "1.0.0", false)]
    public void SemVerComparer_EvaluatesVersionsAccurately(string candidate, string current, bool expectedNewer)
    {
        Assert.Equal(expectedNewer, AppUpdateVersionComparer.IsNewerVersion(candidate, current));
    }

    [Fact]
    public async Task AppUpdateService_DetectsNewRelease_SelectsMacDmgAsset_AndSummarizesNotes()
    {
        var ct = TestContext.Current.CancellationToken;
        const string releaseJson = """
        {
          "tag_name": "v2.0.0",
          "name": "CampusMate v2.0.0 — Semester Sync & Export",
          "html_url": "https://github.com/ta-syn/CampusMate/releases/tag/v2.0.0",
          "draft": false,
          "body": "## Highlights\n- Added smart study streak summaries\n- Improved dark contrast across cards",
          "assets": [
            {
              "name": "CampusMate-2.0.0.zip",
              "state": "uploaded",
              "browser_download_url": "https://github.com/ta-syn/CampusMate/releases/download/v2.0.0/CampusMate-2.0.0.zip"
            },
            {
              "name": "CampusMate-2.0.0-osx-arm64.dmg",
              "state": "uploaded",
              "browser_download_url": "https://github.com/ta-syn/CampusMate/releases/download/v2.0.0/CampusMate-2.0.0-osx-arm64.dmg"
            }
          ]
        }
        """;

        using var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(releaseJson, Encoding.UTF8, "application/json")
        });
        using var service = new AppUpdateService(
            new StubAppInfoService("1.0.0"),
            handler,
            targetPlatformOverride: OSPlatform.OSX,
            targetArchitectureOverride: Architecture.Arm64);

        var result = await service.CheckForUpdatesAsync(isUserInitiated: true, ct);

        Assert.Equal(AppUpdateStatus.UpdateAvailable, result.Status);
        Assert.True(result.IsUpdateAvailable);
        Assert.Equal("1.0.0", result.CurrentVersion);
        Assert.Equal("2.0.0", result.LatestVersion);
        Assert.Equal("CampusMate v2.0.0 — Semester Sync & Export", result.ReleaseTitle);
        Assert.Contains("Added smart study streak summaries", result.ReleaseNotesSummary);
        Assert.Equal("CampusMate-2.0.0-osx-arm64.dmg", result.DownloadAssetName);
        Assert.Equal(
            "https://github.com/ta-syn/CampusMate/releases/download/v2.0.0/CampusMate-2.0.0-osx-arm64.dmg",
            result.DownloadUri?.ToString());
        Assert.Equal(
            "https://github.com/ta-syn/CampusMate/releases/tag/v2.0.0",
            result.ReleasePageUri?.ToString());
    }

    [Fact]
    public async Task AppUpdateService_SelectsPlatformMatchingInstaller_AcrossWindowsMacAndFallbackReleases()
    {
        var ct = TestContext.Current.CancellationToken;
        const string mixedReleaseJson = """
        {
          "tag_name": "v2.0.0",
          "name": "CampusMate v2.0.0",
          "html_url": "https://github.com/ta-syn/CampusMate/releases/tag/v2.0.0",
          "draft": false,
          "body": "Multi-platform release",
          "assets": [
            {
              "name": "SHA256SUMS.txt",
              "state": "uploaded",
              "browser_download_url": "https://github.com/ta-syn/CampusMate/releases/download/v2.0.0/SHA256SUMS.txt"
            },
            {
              "name": "CampusMate-2.0.0-osx-arm64.zip",
              "state": "uploaded",
              "browser_download_url": "https://github.com/ta-syn/CampusMate/releases/download/v2.0.0/CampusMate-2.0.0-osx-arm64.zip"
            },
            {
              "name": "CampusMate-2.0.0-osx-arm64.dmg",
              "state": "uploaded",
              "browser_download_url": "https://github.com/ta-syn/CampusMate/releases/download/v2.0.0/CampusMate-2.0.0-osx-arm64.dmg"
            },
            {
              "name": "CampusMate-2.0.0-win-arm64.zip",
              "state": "uploaded",
              "browser_download_url": "https://github.com/ta-syn/CampusMate/releases/download/v2.0.0/CampusMate-2.0.0-win-arm64.zip"
            },
            {
              "name": "CampusMate-2.0.0-win-x64.zip",
              "state": "uploaded",
              "browser_download_url": "https://github.com/ta-syn/CampusMate/releases/download/v2.0.0/CampusMate-2.0.0-win-x64.zip"
            },
            {
              "name": "CampusMate-2.0.0-win-x64-setup.exe",
              "state": "uploaded",
              "browser_download_url": "https://github.com/ta-syn/CampusMate/releases/download/v2.0.0/CampusMate-2.0.0-win-x64-setup.exe"
            }
          ]
        }
        """;

        using var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(mixedReleaseJson, Encoding.UTF8, "application/json")
        });

        using (var macService = new AppUpdateService(new StubAppInfoService("1.0.0"), handler, OSPlatform.OSX, Architecture.Arm64))
        {
            var res = await macService.CheckForUpdatesAsync(true, ct);
            Assert.Equal("CampusMate-2.0.0-osx-arm64.dmg", res.DownloadAssetName);
        }

        using (var winX64Service = new AppUpdateService(new StubAppInfoService("1.0.0"), handler, OSPlatform.Windows, Architecture.X64))
        {
            var res = await winX64Service.CheckForUpdatesAsync(true, ct);
            Assert.Equal("CampusMate-2.0.0-win-x64-setup.exe", res.DownloadAssetName);
        }

        // Windows X64 with portable ZIP only (no setup.exe) selects win-x64.zip rather than Mac .dmg or win-arm64.zip.
        const string winZipOnlyJson = """
        {
          "tag_name": "v2.0.0",
          "html_url": "https://github.com/ta-syn/CampusMate/releases/tag/v2.0.0",
          "draft": false,
          "assets": [
            {
              "name": "CampusMate-2.0.0-osx-arm64.dmg",
              "state": "uploaded",
              "browser_download_url": "https://github.com/ta-syn/CampusMate/releases/download/v2.0.0/CampusMate-2.0.0-osx-arm64.dmg"
            },
            {
              "name": "CampusMate-2.0.0-win-arm64.zip",
              "state": "uploaded",
              "browser_download_url": "https://github.com/ta-syn/CampusMate/releases/download/v2.0.0/CampusMate-2.0.0-win-arm64.zip"
            },
            {
              "name": "CampusMate-2.0.0-win-x64.zip",
              "state": "uploaded",
              "browser_download_url": "https://github.com/ta-syn/CampusMate/releases/download/v2.0.0/CampusMate-2.0.0-win-x64.zip"
            }
          ]
        }
        """;

        using var zipHandler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(winZipOnlyJson, Encoding.UTF8, "application/json")
        });
        using (var winZipService = new AppUpdateService(new StubAppInfoService("1.0.0"), zipHandler, OSPlatform.Windows, Architecture.X64))
        {
            var res = await winZipService.CheckForUpdatesAsync(true, ct);
            Assert.Equal("CampusMate-2.0.0-win-x64.zip", res.DownloadAssetName);
        }

        // Windows must NEVER fall back to a macOS .dmg/.zip asset when Windows assets are absent.
        const string macOnlyJson = """
        {
          "tag_name": "v1.1.0",
          "html_url": "https://github.com/ta-syn/CampusMate/releases/tag/v1.1.0",
          "draft": false,
          "assets": [
            {
              "name": "CampusMate-1.1.0-osx-arm64.dmg",
              "state": "uploaded",
              "browser_download_url": "https://github.com/ta-syn/CampusMate/releases/download/v1.1.0/CampusMate-1.1.0-osx-arm64.dmg"
            },
            {
              "name": "CampusMate-1.1.0-osx-arm64.zip",
              "state": "uploaded",
              "browser_download_url": "https://github.com/ta-syn/CampusMate/releases/download/v1.1.0/CampusMate-1.1.0-osx-arm64.zip"
            }
          ]
        }
        """;

        using var macOnlyHandler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(macOnlyJson, Encoding.UTF8, "application/json")
        });
        using var winFallbackService = new AppUpdateService(new StubAppInfoService("1.0.0"), macOnlyHandler, OSPlatform.Windows, Architecture.X64);
        var fallbackRes = await winFallbackService.CheckForUpdatesAsync(true, ct);
        Assert.Null(fallbackRes.DownloadAssetName);
        Assert.Equal("https://github.com/ta-syn/CampusMate/releases/tag/v1.1.0", fallbackRes.DownloadUri?.ToString());
    }

    [Fact]
    public async Task AppUpdateService_RejectsUntrustedDownloadUrls_AndFallsBackToOfficialReleases()
    {
        var ct = TestContext.Current.CancellationToken;
        const string suspiciousJson = """
        {
          "tag_name": "v2.5.0",
          "name": "Spoofed Release",
          "html_url": "https://evil.example/fake/releases",
          "draft": false,
          "body": "Test",
          "assets": [
            {
              "name": "CampusMate-2.5.0-osx-arm64.dmg",
              "state": "uploaded",
              "browser_download_url": "https://github.com/attacker/CampusMate/releases/download/v2.5.0/malware.dmg"
            }
          ]
        }
        """;

        using var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(suspiciousJson, Encoding.UTF8, "application/json")
        });
        using var service = new AppUpdateService(new StubAppInfoService("1.0.0"), handler);

        var result = await service.CheckForUpdatesAsync(isUserInitiated: true, ct);

        Assert.Equal(AppUpdateStatus.UpdateAvailable, result.Status);
        Assert.Null(result.DownloadAssetName);
        Assert.Equal(AppUpdateService.ReleasesFallbackWebUrl, result.ReleasePageUri?.ToString());
        Assert.Equal(AppUpdateService.ReleasesFallbackWebUrl, result.DownloadUri?.ToString());

        var launcher = new ExternalLauncherService();
        Assert.False(await launcher.OpenTrustedReleaseUriAsync(new Uri("https://evil.example/malware.dmg")));
        Assert.False(await launcher.OpenTrustedReleaseUriAsync(new Uri("http://github.com/ta-syn/CampusMate/releases")));
        Assert.False(await launcher.OpenTrustedReleaseUriAsync(new Uri("https://github.com/ta-syn/CampusMate/releases/../../other/repo")));
        Assert.False(AppUpdateService.IsTrustedGitHubReleaseUri(new Uri("https://user:pass@github.com/ta-syn/CampusMate/releases")));
    }

    [Fact]
    public async Task AppUpdateService_HandlesUpToDate_NotFound_AndOfflineGracefully()
    {
        var ct = TestContext.Current.CancellationToken;

        // 1. Same version => UpToDate
        using (var upToDateHandler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"tag_name":"v1.0.0","draft":false}""", Encoding.UTF8, "application/json")
        }))
        using (var service = new AppUpdateService(new StubAppInfoService("1.0.0"), upToDateHandler))
        {
            var result = await service.CheckForUpdatesAsync(isUserInitiated: true, ct);
            Assert.Equal(AppUpdateStatus.UpToDate, result.Status);
            Assert.False(result.IsUpdateAvailable);
        }

        // 2. 404 (no published GitHub release yet) => UpToDate safely
        using (var notFoundHandler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound)))
        using (var service = new AppUpdateService(new StubAppInfoService("1.0.0"), notFoundHandler))
        {
            var result = await service.CheckForUpdatesAsync(isUserInitiated: true, ct);
            Assert.Equal(AppUpdateStatus.UpToDate, result.Status);
            Assert.False(result.IsUpdateAvailable);
        }

        // 3. Offline network exception => OfflineOrError without throwing
        using (var offlineHandler = new StubHttpMessageHandler(_ => throw new HttpRequestException("No internet")))
        using (var service = new AppUpdateService(new StubAppInfoService("1.0.0"), offlineHandler))
        {
            var silent = await service.CheckForUpdatesAsync(isUserInitiated: false, ct);
            Assert.Equal(AppUpdateStatus.OfflineOrError, silent.Status);
            Assert.Contains("offline", silent.StatusMessage, StringComparison.OrdinalIgnoreCase);

            var manual = await service.CheckForUpdatesAsync(isUserInitiated: true, ct);
            Assert.Equal(AppUpdateStatus.OfflineOrError, manual.Status);
            Assert.Contains("GitHub Releases", manual.StatusMessage, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void AppPreferencesService_PreservesThemeAndAutoUpdateFlagsAcrossSaves()
    {
        var dbPath = CreateTempDbPath();
        try
        {
            var prefs = new AppPreferencesService(new DatabasePathProvider(dbPath));

            // Default before file creation: AutoCheckUpdates = true, ThemeMode = System
            Assert.True(prefs.LoadAutoCheckUpdates());
            Assert.Equal(AppThemeMode.System, prefs.LoadThemeMode());

            prefs.SaveThemeMode(AppThemeMode.Dark);
            Assert.True(prefs.LoadAutoCheckUpdates());

            prefs.SaveAutoCheckUpdates(false);
            Assert.Equal(AppThemeMode.Dark, prefs.LoadThemeMode());
            Assert.False(prefs.LoadAutoCheckUpdates());

            prefs.SaveThemeMode(AppThemeMode.Light);
            Assert.Equal(AppThemeMode.Light, prefs.LoadThemeMode());
            Assert.False(prefs.LoadAutoCheckUpdates());

            // Corrupt JSON falls back safely to defaults
            File.WriteAllText(prefs.PreferencesFilePath, "{ bad-json");
            Assert.True(prefs.LoadAutoCheckUpdates());
            Assert.Equal(AppThemeMode.System, prefs.LoadThemeMode());
        }
        finally
        {
            CleanupDbFiles(dbPath);
        }
    }

    [Fact]
    public async Task MainAndSettingsViewModels_SyncUpdateState_RespectAutoCheckToggle_AndCleanUp()
    {
        var ct = TestContext.Current.CancellationToken;
        var dbPath = CreateTempDbPath();

        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, dbPath);

        using var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""
            {
              "tag_name": "v2.0.0",
              "name": "CampusMate v2.0.0",
              "html_url": "https://github.com/ta-syn/CampusMate/releases/tag/v2.0.0",
              "draft": false,
              "body": "- Faster PDF export",
              "assets": [
                {
                  "name": "CampusMate-2.0.0-osx-arm64.dmg",
                  "state": "uploaded",
                  "browser_download_url": "https://github.com/ta-syn/CampusMate/releases/download/v2.0.0/CampusMate-2.0.0-osx-arm64.dmg"
                },
                {
                  "name": "CampusMate-2.0.0-win-x64-setup.exe",
                  "state": "uploaded",
                  "browser_download_url": "https://github.com/ta-syn/CampusMate/releases/download/v2.0.0/CampusMate-2.0.0-win-x64-setup.exe"
                }
              ]
            }
            """, Encoding.UTF8, "application/json")
        });

        using var fakeUpdateService = new AppUpdateService(new StubAppInfoService("1.0.0"), handler);
        var fakeLauncher = new RecordingLauncherService();
        services.AddSingleton<IAppUpdateService>(fakeUpdateService);
        services.AddSingleton<IExternalLauncherService>(fakeLauncher);

        await using var provider = services.BuildServiceProvider();
        try
        {
            await provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync(ct);

            var auth = provider.GetRequiredService<IAuthService>();
            await auth.RegisterAsync(new RegisterStudentInput(
                FullName: "Test Student",
                StudentId: "24-10001-1",
                Email: "24-10001-1@student.aiub.edu",
                Department: "CSE",
                University: "AIUB",
                Semester: "Fall 2026",
                Password: "Password@123",
                ConfirmPassword: "Password@123"), ct);

            var prefs = provider.GetRequiredService<IAppPreferencesService>();
            var mainVm = provider.GetRequiredService<MainViewModel>();

            // When AutoCheckUpdates is disabled, startup check sends zero requests.
            prefs.SaveAutoCheckUpdates(false);
            await mainVm.CheckStartupUpdatesIfEnabledAsync(ct);
            Assert.Equal(0, handler.CallCount);
            Assert.False(mainVm.IsUpdateAvailable);

            // Re-enable preference and navigate to Settings, then run manual check.
            prefs.SaveAutoCheckUpdates(true);
            mainVm.OpenUpdatesSettingsCommand.Execute(null);
            Assert.Equal(AppSection.Settings, mainVm.CurrentSection);

            var settingsVm = Assert.IsType<SettingsViewModel>(mainVm.CurrentPage);
            Assert.True(settingsVm.AutoCheckForUpdates);

            await settingsVm.CheckForUpdatesAsync(ct);

            var expectedAsset = OperatingSystem.IsWindows()
                ? "CampusMate-2.0.0-win-x64-setup.exe"
                : "CampusMate-2.0.0-osx-arm64.dmg";

            Assert.Equal(1, handler.CallCount);
            Assert.True(mainVm.IsUpdateAvailable);
            Assert.Equal("Update v2.0.0", mainVm.UpdateBadgeText);
            Assert.Equal(OperatingSystem.IsMacOS() ? "Global search... (⌘K)" : "Global search... (Ctrl+K)", mainVm.GlobalSearchPlaceholder);
            Assert.True(settingsVm.IsUpdateAvailable);
            Assert.Equal("v2.0.0 Ready", settingsVm.UpdateStatusBadgeText);
            Assert.Equal(SemanticTone.Success, settingsVm.UpdateStatusTone);
            Assert.Equal($"Download {expectedAsset}", settingsVm.UpdateDownloadButtonLabel);

            await settingsVm.DownloadUpdateAsync();
            await settingsVm.OpenReleaseNotesAsync();

            Assert.Equal(2, fakeLauncher.OpenedUris.Count);
            Assert.EndsWith(expectedAsset, fakeLauncher.OpenedUris[0].ToString(), StringComparison.Ordinal);
            Assert.EndsWith("/tag/v2.0.0", fakeLauncher.OpenedUris[1].ToString(), StringComparison.Ordinal);

            // Turning off AutoCheckForUpdates via ViewModel persists to preferences store.
            settingsVm.AutoCheckForUpdates = false;
            Assert.False(prefs.LoadAutoCheckUpdates());

            // Cleanup detaches cleanly without throwing on later updates.
            mainVm.NavigateCommand.Execute(AppSection.Dashboard);
            mainVm.Dispose();
        }
        finally
        {
            CleanupDbFiles(dbPath);
        }
    }

    [Fact]
    public void ServiceRegistration_ResolvesUpdateAndLauncherServices_WithoutAmbiguity()
    {
        var dbPath = CreateTempDbPath();
        try
        {
            var services = new ServiceCollection();
            ServiceRegistration.ConfigureServices(services, dbPath);

            using var provider = services.BuildServiceProvider();
            var updateService = provider.GetRequiredService<IAppUpdateService>();
            var launcherService = provider.GetRequiredService<IExternalLauncherService>();
            var mainVm = provider.GetRequiredService<MainViewModel>();

            Assert.NotNull(updateService);
            Assert.NotNull(launcherService);
            Assert.NotNull(mainVm);

            mainVm.Dispose();
        }
        finally
        {
            CleanupDbFiles(dbPath);
        }
    }

    [Fact]
    public async Task AppUpdateService_RejectsArm64OnIntelMac_SkipsPrerelease_ClearsStaleFields_AndStripsInlineMarkdown()
    {
        var ct = TestContext.Current.CancellationToken;
        var mode = 0;

        using var handler = new StubHttpMessageHandler(_ =>
        {
            if (mode == 0)
            {
                const string x64MacArm64OnlyJson = """
                {
                  "tag_name": "v2.0.0",
                  "name": "CampusMate v2.0.0",
                  "html_url": "https://github.com/ta-syn/CampusMate/releases/tag/v2.0.0",
                  "draft": false,
                  "prerelease": false,
                  "body": "## What is New\n- Support **[macOS Release Notes](https://github.com/ta-syn/CampusMate)** with `SQLite WAL` speedups",
                  "assets": [
                    {
                      "name": "CampusMate-2.0.0-osx-arm64.dmg",
                      "state": "uploaded",
                      "browser_download_url": "https://github.com/ta-syn/CampusMate/releases/download/v2.0.0/CampusMate-2.0.0-osx-arm64.dmg"
                    }
                  ]
                }
                """;
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(x64MacArm64OnlyJson, Encoding.UTF8, "application/json")
                };
            }

            if (mode == 1)
            {
                const string prereleaseJson = """
                {
                  "tag_name": "v2.1.0-rc.1",
                  "name": "Pre-release",
                  "html_url": "https://github.com/ta-syn/CampusMate/releases/tag/v2.1.0-rc.1",
                  "draft": false,
                  "prerelease": true,
                  "assets": []
                }
                """;
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(prereleaseJson, Encoding.UTF8, "application/json")
                };
            }

            throw new HttpRequestException("Offline now");
        });

        using var service = new AppUpdateService(
            new StubAppInfoService("1.2.0"),
            handler,
            targetPlatformOverride: OSPlatform.OSX,
            targetArchitectureOverride: Architecture.X64);

        var updateResult = await service.CheckForUpdatesAsync(isUserInitiated: true, ct);
        Assert.Equal(AppUpdateStatus.UpdateAvailable, updateResult.Status);
        // Intel macOS must NOT pick an arm64-only .dmg binary asset; falls back cleanly to release page.
        Assert.Null(updateResult.DownloadAssetName);
        Assert.Equal(new Uri("https://github.com/ta-syn/CampusMate/releases/tag/v2.0.0"), updateResult.DownloadUri);
        Assert.NotNull(updateResult.ReleaseNotesSummary);
        Assert.DoesNotContain("**", updateResult.ReleaseNotesSummary, StringComparison.Ordinal);
        Assert.DoesNotContain("`", updateResult.ReleaseNotesSummary, StringComparison.Ordinal);
        Assert.DoesNotContain("](", updateResult.ReleaseNotesSummary, StringComparison.Ordinal);
        Assert.Contains("macOS Release Notes", updateResult.ReleaseNotesSummary, StringComparison.Ordinal);
        Assert.Contains("SQLite WAL", updateResult.ReleaseNotesSummary, StringComparison.Ordinal);

        mode = 1;
        var prereleaseResult = await service.CheckForUpdatesAsync(isUserInitiated: true, ct);
        Assert.Equal(AppUpdateStatus.UpToDate, prereleaseResult.Status);

        mode = 2;
        var offlineResult = await service.CheckForUpdatesAsync(isUserInitiated: true, ct);
        Assert.Equal(AppUpdateStatus.OfflineOrError, offlineResult.Status);
        Assert.Null(offlineResult.LatestVersion);
        Assert.Null(offlineResult.ReleaseTitle);
        Assert.Null(offlineResult.ReleaseNotesSummary);
        Assert.Null(offlineResult.DownloadAssetName);
        Assert.Equal(new Uri("https://github.com/ta-syn/CampusMate/releases"), offlineResult.DownloadUri);
    }

    private static string CreateTempDbPath() =>
        Path.Combine(Path.GetTempPath(), "CampusMateTests", $"updates_{Guid.NewGuid():N}.db");

    private static void CleanupDbFiles(string dbPath)
    {
        var dir = Path.GetDirectoryName(dbPath);
        if (dir is null || !Directory.Exists(dir))
        {
            return;
        }

        foreach (var file in Directory.GetFiles(dir, $"{Path.GetFileName(dbPath)}*"))
        {
            try
            {
                File.Delete(file);
            }
            catch
            {
                // Ignore temp cleanup races.
            }
        }
    }

    private sealed class StubAppInfoService(string version) : IAppInfoService
    {
        public string ApplicationName => "CampusMate";
        public string Subtitle => "Test";
        public string Version => version;
        public string TargetFramework => ".NET 10 LTS";
        public string UiFramework => "Avalonia";
        public string PhaseStatus => $"Release v{version} · Ready";
        public string RuntimePlatform => "macOS (Arm64)";
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CallCount++;
            return Task.FromResult(responder(request));
        }
    }

    private sealed class RecordingLauncherService : IExternalLauncherService
    {
        public List<Uri> OpenedUris { get; } = [];

        public Task<bool> OpenTrustedReleaseUriAsync(Uri uri)
        {
            OpenedUris.Add(uri);
            return Task.FromResult(true);
        }
    }
}
