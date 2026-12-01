# 10 — Startup Splash & Platform-Aware GitHub Release Update Checker (`v1.2.0` — English + বাংলা)

> **অ্যাপ চালু হওয়ার ২-সেকেন্ডের স্প্ল্যাশ স্ক্রিন ও ডুয়াল-OS GitHub রিলিজ আপডেট চেকারের সম্পূর্ণ ডকুমেন্টেশন**
> Documents the desktop startup & release updater upgrades in **CampusMate (`v1.1.0 -> v1.2.0`)**:
> 1. **2-Second Minimum Obsidian Startup Splash Screen** (`DefaultMinimumStartupSplashDuration` in [App.axaml.cs](../../CampusMate/App.axaml.cs))
> 2. **Privacy-Safe In-App GitHub Release Update Checker** ([AppUpdateService.cs](../../CampusMate/Services/AppUpdateService.cs) + [SettingsView.axaml](../../CampusMate/Views/Settings/SettingsView.axaml) + [AppHeader.axaml](../../CampusMate/Views/Components/AppHeader.axaml))
>
> *(বাংলা সারসংক্ষেপ: CampusMate চালু হওয়ার সময় ২ সেকেন্ডের মসৃণ Obsidian লোডিং স্ক্রিন দেখায় যাতে ডাটাবেস লোড হলেও হঠাৎ ঝলক না লাগে, এবং প্রাইভেসি ঠিক রেখে GitHub Releases চেক করে নতুন ভার্সন এলে ভেতর থেকেই জানায়।)*

---

## 1. Two-Second Minimum Startup Splash (`StartupLoadingPanel`)

### Why Parallel Minimum Duration Matters
On Apple Silicon Macs, SQLite WAL initialization frequently finishes in `< 100 ms`. While fast, swapping from `StartupLoadingPanel` to `AuthView` or `MainWindow` workspace in under `0.1 s` caused the splash branding screen to flicker too fast to read. Setting a parallel **`2.0`-second minimum display floor** holds the splash cleanly without adding `2` extra seconds on top of slower disk boots.

| Implementation Detail | Exact Symbol / Value | Purpose |
|---|---|---|
| **Default Splash Floor** | `App.DefaultMinimumStartupSplashDuration` (`TimeSpan.FromSeconds(2)`) | Ensures crisp splash visibility on fast SSDs |
| **Parallel Execution** | `minimumDisplayTask = Task.Delay(targetSplashDuration, ct)` started *before* `InitializeAsync` | Total time = `max(2s, dbAndAuthInit)` — never `2s + dbInit` |
| **Cancellation Safety** | Linked `CancellationTokenSource` canceled in `desktop.Exit` (`OnFrameworkInitializationCompleted`) | Pressing `Cmd + Q` mid-splash exits cleanly via `OperationCanceledException` |
| **Testable Override** | Optional `TimeSpan? minimumSplashDuration` & `bool checkUpdatesOnLaunch = true` on `InitializeDesktopShellAsync` | Allows [HeadlessUiRenderTests.cs](../../CampusMate.Tests/HeadlessUiRenderTests.cs) to assert visibility at `300 ms` and completion `>= 1850 ms` without live HTTP |

*(বাংলা ব্যাখ্যা: ম্যাকের SSD দ্রুত হওয়ায় আগে স্প্ল্যাশ স্ক্রিন ১ সেকেন্ডেরও কম সময়ে অদৃশ্য হয়ে যেত। এখন `Task.Delay(2s)` এবং SQLite লোডিং **একসাথে** চলে, ফলে ২ সেকেন্ড সুন্দরভাবে দেখায় এবং ধীরে খুললে বাড়তি ২ সেকেন্ড অপেক্ষাও করতে হয় না। আর `Cmd+Q` দিলে সাথে সাথে বন্ধ হয়।)*

---

## 2. How End-User Updates Work (`v1.0.0 -> v2.0.0`)

Because CampusMate is an offline-first academic desktop app distributed without an Apple Developer paid background daemon, installing **`v1.0.0`** does **not** force-overwrite a friend's binary automatically without their consent. Instead, CampusMate notifies the user cleanly in-app whenever a newer release is published under **`https://github.com/ta-syn/CampusMate/releases/latest`**.

```mermaid
flowchart TD
    Launch["CampusMate Desktop Launch (after 2s splash)"] --> Pref{"AutoCheckUpdates == true in .prefs.json?"}
    Pref -- "false" --> Skip["No network call (Settings manual check still works)"]
    Pref -- "true" --> API["Read-only HTTPS GET api.github.com/repos/ta-syn/CampusMate/releases/latest (8s timeout)"]
    API -- "Offline / Timeout / Error" --> Silent["Silent skip at startup (Warning status on manual check)"]
    API -- "Latest <= Current" --> UpToDate["Hidden header badge · 'Up to Date' in Settings"]
    API -- "Latest > Current (SemVer 2.0)" --> Notify["Header pill 'Update vX.Y.Z' + Settings card Download button"]
    Notify --> Click["Click Download -> Validate URL -> Open in System Browser"]
    Click --> Replace["User upgrades via .dmg (macOS) or -setup.exe / .zip (Windows)"]
    Replace --> SafeDB["User's SQLite DB (App Support / %LocalAppData%\\CampusMate\\campusmate.db) stays 100% intact"]
```

### Why User Data Is Never Lost Across Upgrades
- Executable binaries live inside `/Applications/CampusMate.app` (macOS) or `%LocalAppData%\Programs\CampusMate\CampusMate.exe` / portable folder (Windows).
- Student profiles, hashed passwords, avatars, courses, routines, attendance, exams, notes, study goals, and `.prefs.json` live separately inside **`~/Library/Application Support/CampusMate/`** (macOS) or **`%LocalAppData%\CampusMate\`** (Windows).
- Upgrading executables never deletes `campusmate.db`; EF Core `MigrateAsync()` applies any future schema migrations additively at next launch!

*(বাংলা ব্যাখ্যা: আপনার বন্ধু macOS বা Windows যাই ব্যবহার করুন না কেন, নতুন ভার্সন রিলিজ হলে অ্যাপের ভেতরেই **`Update vX.Y.Z`** বাটন ও Settings-এ নিজ নিজ OS অনুযায়ী **`Download ... (.dmg / -setup.exe)`** দেখাবে। নতুন ভার্সন ইনস্টল করলেও ভেতরের সব ডাটা ও লগইন অ্যাকাউন্ট ১০০% নিরাপদ থাকবে।)*

---

## 3. Architecture & File Breakdown

| File | Responsibility | Key Types / Members |
|---|---|---|
| [AppUpdateModels.cs](../../CampusMate/Models/AppUpdateModels.cs) | Immutable status model + deterministic SemVer 2.0 comparer | `AppUpdateStatus`, `AppUpdateCheckResult`, `AppUpdateVersionComparer` (`v1.10.0 > v1.2.0`, normal release > pre-release, `+build` stripped) |
| [IAppUpdateService.cs](../../CampusMate/Services/IAppUpdateService.cs) | Update checker contract & state event | `UpdateStateChanged`, `CurrentState`, `CheckForUpdatesAsync(...)` |
| [AppUpdateService.cs](../../CampusMate/Services/AppUpdateService.cs) | GitHub API client, platform-aware asset selector (`.dmg` on macOS arm64; `-setup.exe`/`.exe`/`.zip` on Windows x64), strict URI verifier & `IDisposable` gate | `CheckForUpdatesAsync`, `SelectPreferredAsset`, `IsTrustedGitHubReleaseUri`, `SummarizeReleaseNotes` |
| [IExternalLauncherService.cs](../../CampusMate/Services/IExternalLauncherService.cs) & [ExternalLauncherService.cs](../../CampusMate/Services/ExternalLauncherService.cs) | Safe external browser opener via Avalonia UI `TopLevel.Launcher` | `OpenTrustedReleaseUriAsync(Uri)` (blocks untrusted hosts/non-HTTPS) |
| [IAppPreferencesService.cs](../../CampusMate/Services/IAppPreferencesService.cs) & [AppPreferencesService.cs](../../CampusMate/Services/AppPreferencesService.cs) | Atomic lock-safe `.prefs.json` persistence | `LoadAutoCheckUpdates()` (defaults `true`), `SaveAutoCheckUpdates(bool)` preserving `ThemeMode` |
| [AppInfoService.cs](../../CampusMate/Services/AppInfoService.cs) | Dynamic app version & phase status metadata | `Version` (`AssemblyInformationalVersion`), `PhaseStatus => $"Release v{Version} · Ready"` |
| [MainViewModel.cs](../../CampusMate/ViewModels/MainViewModel.cs) & [AppHeader.axaml](../../CampusMate/Views/Components/AppHeader.axaml) | Startup check runner & top-bar `Update vX.Y.Z` clickable badge | `IsUpdateAvailable`, `UpdateBadgeText`, `GlobalSearchPlaceholder`, `OpenUpdatesSettingsCommand`, `CheckStartupUpdatesIfEnabledAsync` |
| [SettingsViewModel.cs](../../CampusMate/ViewModels/SettingsViewModel.cs) & [SettingsView.axaml](../../CampusMate/Views/Settings/SettingsView.axaml) | **`App Updates & Version`** card inside Settings | `CheckForUpdatesCommand`, `DownloadUpdateCommand`, `OpenReleaseNotesCommand`, `AutoCheckForUpdates` CheckBox, OS-aware preservation & backup hints |
| [package-macos.sh](../../scripts/package-macos.sh), [package-windows.ps1](../../scripts/package-windows.ps1) & [.github/workflows/release.yml](../../.github/workflows/release.yml) | Dual-OS dynamic SemVer packaging & Release tag pipeline | macOS `.dmg`/`.zip` (`osx-arm64`) + Windows `-setup.exe`/`.zip` (`win-x64`) + unified `SHA256SUMS.txt` |

---

## 4. Security, Privacy & Offline Guarantees

1. **Zero Student Data Transmitted:** Only an anonymous HTTPS `GET` is sent (`Accept: application/vnd.github+json`, `User-Agent: CampusMate/<version>`). Student IDs, names, database metrics, and IP telemetry are never uploaded.
2. **SHA-256 & Strict Destination Allow-List (`IsTrustedGitHubReleaseUri` + `SHA256SUMS.txt`):** Release downloads verify against **`SHA256SUMS.txt`**, and CampusMate rejects any URL unless `Scheme == "https"`, `Port == 443`, `UserInfo == ""`, `Host == "github.com"`, and normalized `AbsolutePath` starts with `/ta-syn/CampusMate/releases`. Non-matching paths, HTTP URLs, credentials in URLs, or dot-segment traversals (`/../`) fall back safely to `https://github.com/ta-syn/CampusMate/releases` and are refused by `ExternalLauncherService`.
3. **Response Bounds & Timeout:** Enforces an `8`-second cancellation timeout and a `512 KB` maximum payload stream buffer (`ReadBoundedUtf8Async`).
4. **Full User Opt-Out:** Unchecking **`Automatically check GitHub Releases for new versions when CampusMate launches`** in **Settings -> App Updates & Version** sets `"AutoCheckUpdates": false` inside `campusmate.db.prefs.json`, eliminating background requests completely (`0` HTTP calls at startup).

---

## 5. Automated Verification ([AppUpdateTests.cs](../../CampusMate.Tests/AppUpdateTests.cs))

All update checks are tested **100% offline** using deterministic stub `HttpMessageHandler` instances (`0` live GitHub API calls during `dotnet test`):
- `SemVerComparer_EvaluatesVersionsAccurately` (`12` test cases: major/minor/patch, pre-release precedence, build metadata, invalid tags)
- `AppUpdateService_DetectsNewRelease_SelectsMacDmgAsset_AndSummarizesNotes` (verifies `arm64.dmg` beats `.zip` on macOS)
- `AppUpdateService_SelectsPlatformMatchingInstaller_AcrossWindowsMacAndFallbackReleases` (verifies Windows X64 prefers `-setup.exe` -> `.zip`, rejects `arm64`/`.dmg`, and macOS rejects `.exe`)
- `AppUpdateService_RejectsUntrustedDownloadUrls_AndFallsBackToOfficialReleases` (blocks third-party hosts, HTTP URLs, embedded credentials, and `/../` traversal)
- `AppUpdateService_HandlesUpToDate_NotFound_AndOfflineGracefully`
- `AppPreferencesService_PreservesThemeAndAutoUpdateFlagsAcrossSaves`
- `MainAndSettingsViewModels_SyncUpdateState_RespectAutoCheckToggle_AndCleanUp`
- `ServiceRegistration_ResolvesUpdateAndLauncherServices_WithoutAmbiguity`
- [HeadlessUiRenderTests.cs](../../CampusMate.Tests/HeadlessUiRenderTests.cs): `AppHeaderAndSettingsView_RenderUpdatePillAndCardCleanly_WithoutNetwork` verifies the top-bar badge and Settings card controls visually in Avalonia Headless mode.
