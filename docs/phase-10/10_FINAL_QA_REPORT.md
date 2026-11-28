# 10 — Final Quality Assurance Report (Phases 01–10 Summary)

Consolidates all quality assurance findings, defects caught, and final hardening applied through `CampusMate v1.0.0`.

---

## 1. Resolved Defects Ledger (`BUG-01` through `BUG-12`)

| ID | Severity | Area | Root Cause | Resolution & Proof |
|---|---|---|---|---|
| **BUG-01** | High | [DatabaseInitializer.cs](../CampusMate/Services/DatabaseInitializer.cs), [DatabaseService.cs](../CampusMate/Services/DatabaseService.cs) | `await using` around `GetDbConnection()` prematurely disposed EF Core's connection. | Kept `await using` strictly on `DbCommand`; verified in `QualityAssuranceTests`. |
| **BUG-02** | High | [SettingsViewModel.cs](../CampusMate/ViewModels/SettingsViewModel.cs), CTS ViewModels | Transient `SettingsViewModel` stayed subscribed to Singleton `ThemeChanged`; CTS lingered across routes. | Added `BaseViewModel.OnNavigatedFrom()` called by `NavigationService`; `0` leaked events. |
| **BUG-08** | High | [BaseViewModel.cs](../CampusMate/ViewModels/BaseViewModel.cs), Transient ViewModels | Root-DI `IDisposable` pinned transient ViewModels in `_disposables` until exit. | Removed `IDisposable` from transient ViewModels in favor of `OnNavigatedFrom()`; verified via GC `WeakReference`. |
| **BUG-03** | Medium | All 8 CRUD ViewModels | Ignored `bool` returned by `Delete*Async(...)`, showing false success banners. | Checked return boolean and rendered `ShowError` + list refresh when `false`. |
| **BUG-04** | Medium | [AcademicValidators.cs](../CampusMate/Services/AcademicValidators.cs) + 6 search services | Unescaped `%`, `_`, `\` wildcards matched unrelated rows in SQLite `LIKE`. | Added `BuildContainsLikePattern` (`\` before `%`/`_`) + `EF.Functions.Like(..., "\\")`. |
| **BUG-05** | Medium | [ServiceRegistration.cs](../CampusMate/Infrastructure/ServiceRegistration.cs), Copy | Legacy Phase 03 `DashboardPreviewService` still wired in DI & stale tooltips. | Retired dead preview service cleanly (keeping `DashboardMetric` DTO) + updated strings. |
| **BUG-06** | Medium | Switch/test formatting | `dotnet format` whitespace alignment drift across 5 files. | Formatted cleanly; `dotnet format --verify-no-changes` exited `0`. |
| **BUG-07** | Low | [QualityAssuranceTests.cs](../CampusMate.Tests/QualityAssuranceTests.cs) | Missing automated E2E restart, Bengali text, `1,095`-row perf & missing-ID edit coverage. | Added 6 targeted QA test cases; all `68/68` pass cleanly. |
| **BUG-09** | Low | [SettingsView.axaml](../CampusMate/Views/Settings/SettingsView.axaml) | Stale card subtitle *"future CRUD modules (no persistence yet)"*. | Updated copy & verified in `settings-patterns-dark.png`. |
| **BUG-10** | Low | [DashboardView.axaml](../CampusMate/Views/Dashboard/DashboardView.axaml), [SettingsView.axaml](../CampusMate/Views/Settings/SettingsView.axaml), [AppInfoService.cs](../CampusMate/Services/AppInfoService.cs) | Final Release audit spotted *"All 6 Core Modules Active"* above an 8-module description, stale `"Phase 09"` / `"Phase 04"` UI captions, and unused `SettingsViewModel.AppVersion`. | Updated copy cleanly to `"All 8 Core Modules Active"`, `"Release v1.0.0 · Ready"`, and displayed `Version` (`1.0.0`) inside Settings table; re-rendered PNGs cleanly. |
| **BUG-11** | Low | [Assets](../CampusMate/Assets/), [CampusMate.csproj](../CampusMate/CampusMate.csproj) | Used default `avalonia-logo.ico` template asset & lacked version/product metadata. | Replaced with branded `CampusMate.icns` / `campusmate.ico` / `campusmate-icon.png` + `v1.0.0` metadata. |
| **BUG-12** | Medium | [package-macos.sh](../scripts/package-macos.sh) | Multi-file `.dll` layout inside `Contents/MacOS/` failed strict Apple `codesign --verify --deep --strict`. | Switched to `-p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true`; `codesign --verify --strict` now passes cleanly (`Exit 0`). |

---

## 2. Static & Security Posture Summary
- **Zero raw SQL string concatenation**, zero secrets, zero network clients (`Offline-first`), `0` vulnerable NuGet packages, `110 / 110` accessible AXAML buttons across `38` views/components, `0` build errors/warnings across Debug, Release, and Publish.
