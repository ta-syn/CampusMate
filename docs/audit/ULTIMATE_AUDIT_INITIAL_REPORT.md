# ULTIMATE AUDIT — INITIAL DISCOVERY REPORT (Historical Phase 1 Baseline)

> **Historical Baseline Note:** This report records the original **Phase 1 (`v1.0.0`)** discovery snapshot preserved for baseline traceability. For the current **Phases I–XII (`1105976`)** audit and verified **`9.5 / 10`** final score (`234` `.cs`, `54` `.axaml`, `176/176` tests, live SQLCipher), see [ULTIMATE_FINAL_EVALUATION_AND_SCORE_REPORT.md](./ULTIMATE_FINAL_EVALUATION_AND_SCORE_REPORT.md).
> **Audit Scope:** CampusMate — Student Life Manager (`v1.0.0`, `net10.0`, Avalonia UI `12.2.0`, EF Core SQLite `10.0.15`, `osx-arm64`)
> **Rule:** Strictly observational Phase 1 baseline recorded **before** any audit-driven code or documentation modifications.

---

## 1. Repository Inventory & Project Structure

Using a deterministic workspace walk excluding generated build/package folders (`.git/`, `bin/`, `obj/`, `releases/`), the repository contains **`377` files**:

| Category / Extension | Count | Scope & Examples |
|---|---:|---|
| C# Source & Tests (`.cs`) | `171` | App (`Program.cs`, `App.axaml.cs`, `Data/*`, `Infrastructure/*`, `Models/*`, `Services/*`, `ViewModels/*`, `Views/*/*.axaml.cs`), EF Migrations (`4` handwritten + `4` `.Designer.cs` + `ModelSnapshot.cs`), Tests (`20` files in `CampusMate.Tests/`) |
| Avalonia XAML (`.axaml`) | `46` | `App.axaml`, `Tokens.axaml`, `Icons.axaml`, `ObsidianLight.axaml`, `ObsidianDark.axaml`, `AppStyles.axaml`, `MainWindow.axaml`, `AuthView.axaml`, `10` page views, `29` components |
| Markdown Docs (`.md`) | `123` | `README.md` + `122` files under `docs/` (`README.md`, `phase-01..10/`, `reference/`) |
| Screenshots & Artwork (`.png`, `.icns`, `.ico`) | `31` | `28` headless Skia screenshots (`docs/screenshots/`) + `CampusMate.icns`, `campusmate.ico`, `brand-mark.png` |
| Solution / Project / Config / Build (`.sln`, `.csproj`, `.manifest`, `.gitignore`, `.sh`) | `6` | `CampusMate.sln`, `CampusMate.csproj`, `CampusMate.Tests.csproj`, `app.manifest`, `.gitignore`, `scripts/package-macos.sh` |

### Solution Projects
1. `CampusMate/CampusMate.csproj` — `WinExe`, `net10.0`, `<Nullable>enable</Nullable>`, self-contained `osx-arm64` desktop target.
2. `CampusMate.Tests/CampusMate.Tests.csproj` — `net10.0`, non-packable `xunit.v3` (`3.2.2`) + `Avalonia.Headless.XUnit` (`12.2.0`) test suite referencing `CampusMate`.

---

## 2. Actual Technology Stack & NuGet Dependencies Verified

### Production App (`CampusMate`)
- `Avalonia` `12.2.0`
- `Avalonia.Desktop` `12.2.0`
- `Avalonia.Themes.Fluent2` `12.2.0`
- `Avalonia.Fonts.Inter` `12.2.0`
- `AvaloniaUI.DiagnosticsSupport` `2.2.3` (`Debug`-only conditional include)
- `CommunityToolkit.Mvvm` `8.4.2`
- `Microsoft.EntityFrameworkCore.Design` `10.0.15` (`PrivateAssets=all`)
- `Microsoft.EntityFrameworkCore.Sqlite` `10.0.15`
- `Microsoft.Extensions.DependencyInjection` `10.0.15`

### Test Suite (`CampusMate.Tests`)
- `Avalonia.Headless.XUnit` `12.2.0`
- `coverlet.collector` `6.0.4`
- `Microsoft.Extensions.Logging.Abstractions` `10.0.15`
- `Microsoft.NET.Test.Sdk` `17.14.1`
- `xunit.runner.visualstudio` `3.1.4`
- `xunit.v3` `3.2.2`

### Dependency Vulnerability & Outdated Scan (`dotnet list`)
- **Vulnerabilities:** `0` known vulnerable packages across both `CampusMate` and `CampusMate.Tests` (transitive included).
- **Outdated packages note:** EF Core / DI `11.0.0` and xUnit `v4` exist on NuGet, whereas `10.0.15` stays aligned intentionally with `.NET 10.0` LTS.

---

## 3. Initial Build, Test & Packaging Baseline

Verified right before audit fixes:
- `dotnet format CampusMate.sln --verify-no-changes`: Exited `0`
- `dotnet build CampusMate.sln -c Debug` & `Release`: Succeeded (`0 Warning(s), 0 Error(s)`)
- `dotnet test CampusMate.sln -c Debug --no-build`: **`Passed: 82, Failed: 0, Skipped: 0, Total: 82`**
- Standalone `/Applications/CampusMate.app` (`117M`): Valid ad-hoc code signature, clean `Launch 1` & `Launch 2` (`LOG_BYTES=0`).

---

## 4. Existing Implemented Features Observed (Pending Deep Verification in Phases 2–6)

1. Offline Authentication & Lock Gate (`AuthViewModel` / `AuthService`) with `PBKDF2-SHA256`, anti-dummy validation, legacy passwordless upgrade, and Sign Out / Lock.
2. Live Cross-Module Header Global Search (`GlobalSearchService`, 7 SQLite tables, wildcard escaping, Bangla UTF-8).
3. Dashboard (`DashboardView` / `DashboardService`) reading live SQLite metrics & reminders.
4. Student Profile (`ProfileView` / `StudentService`) with device portrait avatar upload (`AvatarData` BLOB).
5. Courses (`CoursesView` / `CourseService`) CRUD, search/filter/sort, FK guardrails.
6. Class Routine (`RoutineView` / `ClassRoutineService`) Saturday–Friday grouping & slot overlap checks.
7. Attendance (`AttendanceView` / `AttendanceService`) weighted calculation & duplicate-per-date detection.
8. Assignments (`AssignmentsView` / `AssignmentService`) dynamic local-date overdue tracking.
9. Exams (`ExamsView` / `ExamService`) upcoming/completed split & countdowns.
10. Notes (`NotesView` / `NoteService`) pinning, reader pane, dirty-edit discard guard.
11. Study Planner (`StudyPlannerView` / `StudyPlannerService`) daily + Monday–Sunday weekly board.
12. Settings (`SettingsView` / `ThemeService`) Light / Dark / System live OS sync + `.prefs.json` persistence + DB/backup metadata.

---

## 5. Initial Issues Discovered During Phase 1 Discovery (Prioritized)

### Critical Issues
- None detected at initial build/startup baseline (`0` crashes, `0` schema loss, `0` vulnerable packages). Deep functional, concurrency, validation, security, and logic auditing will verify whether any hidden critical bugs exist in Phases 2–7.

### High-Priority Issues
1. **Stale & Inaccurate Claims in Top-Level Documentation (`README.md`, `docs/README.md`):**
   - `README.md` lines `61` & `95` falsely state `3 additive migrations` / `3 Migrations`, whereas the codebase actually has **`4` migrations** (`InitialCreate`, `AddNotePinning`, `AddStudentAuthentication`, `AddStudentAvatar`).
   - `README.md` feature summary #2 (`Student Profile`) omits device portrait avatar upload (`AvatarData`), whereas `Settings` / tech table only partially notes `Avatar`.
   - `docs/README.md` line `4` claims `All 121 detailed bilingual guides`, whereas `docs/` actually contains `122` `.md` files (`123` repo-wide), AND lines `32–33` contain duplicate numbering (`3.` twice).

### Medium-Priority Issues
1. **Confirmed Unused Icon Resource (`IconBrandCap`):**
   - `CampusMate/Styles/Icons.axaml:5` defines `<StreamGeometry x:Key="IconBrandCap">`, which has zero remaining XAML or C# references after adopting `CampusMate/Assets/brand-mark.png`.
2. **Design & Startup Areas Requiring Deep Review:**
   - `App.axaml.cs:59` blocks synchronously with `.GetAwaiter().GetResult()` during UI framework initialization (`InitializeDatabaseSafely`), and ViewModels/Services must be audited line-by-line for any subtle `.GetAwaiter().GetResult()`, nullable edge cases, race conditions, duplicate validators/helpers, or inconsistent error handling.

### Low-Priority / Polish Areas Flagged for Deeper Investigation
1. Verify all `171` `.cs` and `46` `.axaml` files one-by-one for dead methods, duplicate formatting logic, inconsistent date handling (`DateTime.Now` vs `DateTime.Today` vs UTC), magic strings, or missed UI edge states.
2. Inspect every one of all `123` `.md` files individually (Phase 9 & Phase 10) for outdated code snippets, inconsistent bug/test counts (`78` vs `81` vs `82`), inaccurate Viva answers, or thin beginner explanations.
3. Verify `.gitignore`, `DatabasePathProvider` macOS behavior under non-interactive launches, and `ProfileImagePickerService` lifetime safety.

---

## 6. Areas Scheduled Next (Systematic Phase 2–15 Execution)
1. **Phase 2:** Line-by-line inspection of all non-generated `.cs`, `.axaml`, `.csproj`, `.sln`, `.sh`, `.manifest`, `.gitignore`, and `.md` files (`ULTIMATE_FILE_BY_FILE_AUDIT.md`).
2. **Phases 3–8:** Deep C#/MVVM, Feature-by-Feature, UI/UX, Database/EF Core, Security, and Unused Code/Files audits (`ULTIMATE_UNUSED_FILES_AND_CODE_AUDIT.md`, plus targeted safe code fixes + regression tests).
3. **Phases 9–10:** Full audit & synchronization of all `123` Markdown docs and learning/Viva guides (`ULTIMATE_DOCUMENTATION_AUDIT.md`).
4. **Phases 11–15:** Complete post-fix build, formatting, test, package, GUI launch verification, audit report suite (`docs/audit/`), honest category-wise & final scores, and delivery report.
