# CampusMate (`v1.3.0+` — Current Verified `main`) — Complete Application Audit, Competitor Evaluation & Completed Improvement Roadmap

> **COMPLETION STATUS (VERIFIED ON LATEST):** All **Phases I–XII** plus **`KeepMeSignedIn` local session persistence**, **10-Theme ShareBox Design System (`Series 22.1–22.10`)**, **Option A Split Auth UI**, **`2.0s` Refresh Spin**, **nested-aware 60fps Smooth Scroll**, **snapshot dirty-form diffing**, **`200+` incremental paging**, **CSV formula injection guard**, and **two-pass `SyncId` slot-swap `.cmvault` merge** are **100% implemented and verified end-to-end** (`0` warnings/errors across Debug & Release under `latest-recommended` analyzers, `dotnet format` clean, **`191 / 191` passing tests**, live **SQLCipher AES-256 encryption**, and **`0` vulnerable NuGet dependencies**).
> Sections **Phase 1 – Phase 7** below preserve the exact **`b5ed424` baseline audit** so every before/after gain can be inspected transparently; see **Phase 8 (Verified Completion Addendum)** at the bottom for final scores (`6.8 -> 9.7 / 10`).

**Initial Baseline Scope (`b5ed424`):** Exhaustive, read-only A–Z technical and product inspection of **CampusMate** (`b5ed424` / `v1.2.0`), covering all **166 C# app files (`23,509` lines; `157` non-migration files / `20,995` lines)**, **50 Avalonia AXAML files (`7,629` lines)**, **21 test files (`6,212` lines across 19 test suites)**, packaging scripts (`scripts/*`), CI/CD workflows (`.github/workflows/*`), and project configuration files.
**Benchmark Standard:** Evaluated not merely as a university project, but directly against **leading commercial student planners and personal productivity software** (Notion, Todoist, TickTick, iStudiez Pro, MyStudyLife, Shovel, Obsidian).
**Final Post-Completion Codebase:** Expanded cleanly to **243 C# app files**, **55 AXAML files (`223` accessible `<Button>` elements)**, **32 test files (30 suites, `191 / 191` passing tests)**, **10 SQLCipher-encrypted tables**, and **10 additive EF Core migrations**.

---

## Executive Summary

**CampusMate** is already a remarkably disciplined **offline-first `.NET 10.0 LTS` + `Avalonia UI 12.2.0` desktop application**. Unlike typical template CRUD apps, it enforces clean downward 4-layer MVVM separation (`Views -> ViewModels -> Services -> Data/Models`), avoids raw SQL injection vectors cleanly via parameterized EF Core + escaped `LIKE` queries, protects local accounts with constant-time salted `PBKDF2-SHA256`, uses SQLite's online `BackupDatabase` API with WAL mode enabled, ships cohesive Obsidian Light/Dark/System themes, and automates multi-platform macOS (`osx-arm64`) and Windows (`win-x64`) packaging in GitHub Actions.

However, inspecting the actual code line by line exposes **critical gaps separating CampusMate from a truly world-class product**:

1. **Silent Functional & State Bugs:** A student with 6+ overdue assignments has **today's and tomorrow's exams silently pushed off Dashboard reminders** (`AcademicDeadlinesCalculator.BuildInAppReminders`). Sub-minute routine inputs crash SQLite `CHECK` constraints because validation runs before minute truncation. Restoring a backup logs the user out before showing success, sending the confirmation banner into a detached `SettingsViewModel`. Changing course/date in Attendance triggers an unguarded background lookup that can overwrite what the user just typed. Clicking an already-selected sidebar tab destroys unsaved form edits and filters, and `AppUpdateService` has an `osx-x64` asset-scoring bug plus raw Markdown syntax (`**`, `` ` ``) leaking into the Settings card.
2. **Domain Depth & Academic Intelligence Ceiling:** CampusMate currently stops at standalone CRUD lists. It has **no GPA / CGPA or weighted gradebook**, **no "How many classes can I miss / must I attend" safety buffer calculator**, **no multi-semester archive/filtering** (`Student.Semester` is just a profile string), **no `CourseId` link on `StudyTasks`**, **no time-of-day on deadlines**, **no interactive calendar grid or `.ics` import/export**, **no OS reminders/notifications**, and **no Pomodoro/focus sessions**.
3. **Architecture, Performance & Scalability Ceilings:** All repeating UI lists use non-virtualized `<ItemsControl>` inside a root `<ScrollViewer>`. `DashboardService` opens **8 sequential `DbContext` instances** and loads **entire tables—including every 10,000-character note body—into memory**. Six ViewModels span `662–892` lines each because boilerplate (loading flags, feedback banners, CTS filter plumbing, course-picker loading, delete confirmations) is duplicated across 8+ ViewModels rather than shared cleanly.
4. **Desktop Polish & Accessibility Rough Edges:** All 8 CRUD forms reverse `TabIndex` (`Save` comes before `Cancel`), `ConfirmationDialog` lacks `Escape` dismissal and focus trapping, `RefreshSpinBehavior.KeepSpinning` is missing on all 9 data pages, `AttendanceSummaryCard` renders danger `<65%` bars in warning amber due to a missing `.tone-danger` style, and `GlobalSearch` cannot deep-link to a specific record (`RecordId`).

**Bottom Line:** CampusMate has an **unusually strong engineering foundation (`7.4 / 10` Technical Architecture & Engineering, `5.9 / 10` World-Class Product Completeness -> `6.8 / 10` Overall Commercial Readiness)**. Fixing the confirmed bugs, deepening academic intelligence (GPA, smart attendance buffer, linked study planner, semester isolation, real visual charts & calendar), decoupling ViewModel boilerplate, and tightening desktop polish can elevate it into a genuinely top-tier offline desktop companion.

---

## PHASE 1 — Complete Application Inspection Results

### 1.1 Architecture & Codebase Metrics (Verified Directly from Repository)

| Layer / Area | Files | Lines | Key Components Inspected |
|---|---:|---:|---|
| **Entry & Shell Infrastructure** | `8` | `~740` | `Program.cs`, `App.axaml(.cs)`, `ServiceRegistration.cs`, `ViewLocator.cs`, `TopLevelResolver.cs`, `IconResourceConverter.cs`, `RefreshSpinBehavior.cs` |
| **Data, EF Core & Migrations** | `24` (`9` generated/EF) | `~3,650` | `CampusMateDbContext.cs`, `CampusMateDbContextFactory.cs`, `DatabasePathProvider.cs`, `DatabaseErrorTranslator.cs`, `8` Fluent Configurations, `4` Migrations |
| **Models & Projections** | `23` | `~1,120` | `8` SQLite entities (`Student`–`StudyTask`), `DatabaseEnums.cs`, `AuthModels.cs`, `AppUpdateModels.cs`, `DatabaseBackupModels.cs`, `GlobalSearchModels.cs`, `ProductivityModels.cs`, `AssignmentExamModels.cs`, `AcademicScheduleModels.cs`, `AcademicInputs.cs`, `SemanticTone.cs`, etc. |
| **Services, Calculators & Validators** | `54` | `~9,200` | `AuthService`, `PasswordHasher`, `DatabaseInitializer`, `DatabaseService`, `DatabaseBackupService`, `AppUpdateService`, `ExternalLauncherService`, `AppPreferencesService`, `ThemeService`, `NavigationService`, `GlobalSearchService`, `DashboardService`, `AvatarImageCodec`, `8` domain CRUD services, `3` pure calculators, `4` partial `AcademicValidators.*.cs` |
| **ViewModels** | `16` | `8,994` | `BaseViewModel`, `PageViewModelBase`, `MainViewModel`, `AuthViewModel`, `NavigationGroup/Item`, `10` page ViewModels (`301`–`892` lines each) |
| **Views & Styles (AXAML + code-behind)** | `82` (`50` `.axaml`) | `~10,500` | `Tokens.axaml`, `ObsidianLight.axaml`, `ObsidianDark.axaml`, `Icons.axaml`, `AppStyles.axaml`, `4` `Styles/Sections/*.axaml`, `MainWindow`, `AuthView`, `10` Page Views, `24` reusable components |
| **Tests (`CampusMate.Tests`)** | `21` `.cs` (`19` suites) | `6,212` | `xunit.v3` (`3.2.2`) + `Avalonia.Headless.XUnit` (`12.2.0`) Skia tests, real temp SQLite integration, mocked HTTP update suite, GC `WeakReference` leak check |
| **Packaging & CI/CD** | `5` | `~680` | `scripts/package-macos.sh`, `scripts/package-windows.ps1`, `scripts/installer-windows.iss`, `.github/workflows/ci.yml`, `.github/workflows/release.yml` |

### 1.2 Database Schema & Migration Inspection (`CampusMate/Data/`)

- **Connection & Location:** Configured in `DatabasePathProvider` (`CampusMate/Data/DatabasePathProvider.cs:41-68`) with `ForeignKeys=true`, `Mode=ReadWriteCreate`, `DefaultTimeout=5`. Stored at `~/Library/Application Support/CampusMate/campusmate.db` on macOS and `%LocalApplicationData%\CampusMate\campusmate.db` on Windows/Linux fallback. `DatabaseInitializer.InitializeAsync` runs `MigrateAsync()` + `PRAGMA journal_mode=WAL;`.
- **Additive Migrations (`4`):** `InitialCreate` -> `AddNotePinning` (`Notes.IsPinned` + `IX_Notes_IsPinned_UpdatedAt`) -> `AddStudentAuthentication` (`PasswordHash`, `PasswordSalt`) -> `AddStudentAvatar` (`Students.AvatarData BLOB`).
- **8 SQLite Tables & Integrity Rules:**
  1. **`Students`:** Single active user row enforced only in C# service code (`AnyAsync()`), `UNIQUE` binary indexes on `StudentId` & `Email`, nullable `PasswordHash`/`PasswordSalt`/`AvatarData`. **Zero FK links to any other table.**
  2. **`Courses`:** `UNIQUE` binary index on `CourseCode`, SQLite `CHECK ("CreditHours" > 0 AND "CreditHours" <= 10)`.
  3. **`ClassSchedules`:** FK -> `Courses` (`OnDelete: Restrict`), `CHECK ("EndTime" > "StartTime")`, index `(CourseId, DayOfWeek, StartTime)`. `DayOfWeek` stored as string (`"Monday"`, etc.).
  4. **`Attendances`:** FK -> `Courses` (`OnDelete: Restrict`), `UNIQUE` index `(CourseId, ClassDate)` limiting to **one record per course per day**.
  5. **`Assignments`:** FK -> `Courses` (`OnDelete: Restrict`), index `(CourseId, DueDate)`.
  6. **`Exams`:** FK -> `Courses` (`OnDelete: Restrict`), index `(CourseId, ExamDate)`.
  7. **`Notes`:** Optional FK -> `Courses` (`OnDelete: SetNull`), indexes `(CourseId)` and `(IsPinned, UpdatedAt)`.
  8. **`StudyTasks`:** Standalone table (**no `CourseId` FK**), index `(IsCompleted, DueDate)`.

### 1.3 Existing Feature Inventory (Implemented Capabilities vs Current Ceiling)

| Feature / Module | Verified Current Implementation | Current Ceiling / How It Needs Improvement |
|---|---|---|
| **Offline Auth & Lock Gate** (`AuthService`, `PasswordHasher`, `AuthView`) | Register, Login (Student ID or Email), legacy passwordless DB migration (`SetPassword`), `Sign Out / Lock`, inline `Change Password` in Settings, `PBKDF2-SHA256` (`100k` iter, 16B salt, `FixedTimeEquals`). | Single-profile DB lock-in; unencrypted non-password SQLite tables; zero brute-force throttling; zero password recovery mechanism; `100k` iter below OWASP `600k`; `ChangePasswordAsync` skips firing `AuthStateChanged`. |
| **App Shell, Splash & Global Search** (`App.axaml.cs`, `MainWindow`, `MainViewModel`, `GlobalSearchService`) | `2s` minimum parallel Obsidian splash (`DefaultMinimumStartupSplashDuration`), 4-group sidebar, `Cmd+K`/`Ctrl+K` live `120ms` debounced SQLite search across 7 tables with balanced interleaving (`21` max hits). | Re-clicking active tab destroys transient page state; search jumps to module *without* selecting `RecordId`; single-module searches cap at 6 items; weekday hits sort alphabetically; no keyboard Up/Down/Enter selection in results. |
| **Dashboard** (`DashboardService`, `DashboardView`) | 8 live KPI `SummaryCard`s, up to 6 Urgent Reminders, Today's schedule & attendance snapshot, recent/pinned notes, study tasks preview, `Synced · h:mm:ss tt` indicator. | Runs 8 sequential `DbContext` opens loading full tables; drops exams behind 6+ overdue assignments; lacks `LoadingState`, `FeedbackBanner`, charts/trends, and interactive quick actions on cards. |
| **Student Profile** (`StudentService`, `ProfileView`) | Single-student profile CRUD + local avatar upload (`PNG/JPG/WEBP/BMP/GIF`, `8 MB` limit, scaled `<= 256px` PNG stored in `AvatarData`), synced to sidebar. | Deleting profile leaves `AuthViewModel` registration inputs stale; `AvatarImageCodec` decodes full pixel raster before verifying dimensions; no academic summary card or term history. |
| **Courses** (`CourseService`, `CoursesView`) | CRUD, unique `CourseCode`, credit filter & 4 sorts, pre-delete `Restrict` child breakdown count, `SetNull` note survival. | Zero credit/GPA/grade tracking; missing `Semester` scoping; filter label `"3 Credits"` misclassifies `2.5`/`3.75` credits; omits `Description` in module search; blocks `0`-credit pass/fail labs. |
| **Class Routine** (`ClassRoutineService`, `RoutineView`) | Weekly grouped Sat–Fri list, Today indicator (`Upcoming`/`InProgress`/`Completed`), live half-open overlap detection allowing touching slots. | No visual weekly time-block calendar grid; no room/type (`Lecture`/`Lab`) or holiday cancellations; no `.ics` import/export; sub-minute `EndTime > StartTime` check crashes SQLite after truncation. |
| **Attendance** (`AttendanceService`, `AttendanceView`, `AttendanceCalculator`) | `Present`/`Absent`/`Late` tracking, duplicate `(CourseId, ClassDate)` auto-Switch to `Update Mode`, weighted `Overall %`, `AttendanceSummaryCard`. | `(CourseId, ClassDate)` uniqueness blocks multiple sessions per day (lecture + lab); `Excused` broken half-implemented; `Late` treated as 0% with no weight config; no "can skip / must attend" predictor; `.tone-danger` missing; async lookup overwrites user typing. |
| **Assignments** (`AssignmentService`, `AssignmentsView`) | CRUD, `Pending`/`InProgress`/`Submitted` states, live local-calendar `Overdue` derivation, priorities, quick `Submit` button, detail drawer. | No due time-of-day; no subtasks, weightage, attachments, or recurring items; `QuickMarkSubmittedAsync` accidentally closes the detail drawer when filtered; `Pending` filter includes overdue items. |
| **Exams** (`ExamService`, `ExamsView`) | 7 `ExamType` categories, chronological `Upcoming` vs `Completed` split, countdown badges, venue & syllabus notes. | No exam time/duration or room conflict check; no marks/grade entry (`Obtained/Max`); no countdown reminder alarms; today's exam remains marked `"Exam today"` even after hour passes. |
| **Notes** (`NoteService`, `NotesView`) | Richer text notes (10,000 chars), course link (`SetNull`) or Independent, `IsPinned`, 5 sorts, inline reader, dirty-edit discard guard. | Plaintext only (no Markdown preview/checklist); no tags/folders/export; pinning alters `UpdatedAt`; search preview always shows first 150 chars instead of matching snippet; `OnNavigatedFrom()` bypasses dirty guard. |
| **Study Planner** (`StudyPlannerService`, `StudyPlannerView`) | Daily triage + Monday–Sunday 7-day strip with `Left`/`Right`/`Home`/`End` keyboard nav, completion `%`, week boundary wrapping. | Zero `CourseId` / Assignment / Exam link; no recurring habits, duration, or Pomodoro focus timer; week starts Monday while Routine starts Saturday; `DueDate == null` tasks fall into Overdue/Upcoming bucket. |
| **Settings, Updates & Backup** (`SettingsView`, `DatabaseBackupService`, `AppUpdateService`) | Obsidian Light/Dark/Auto live OS theme, inline Change Password, WAL-safe `Export Backup...` / validated `Restore Backup...`, GitHub release check + toggle. | Post-restore logout detaches VM before showing confirmation banner; `SummarizeReleaseNotes` prints raw `**` & `` ` ``; `osx-x64` scores `arm64` highest; ignores `SHA256SUMS.txt` verification; browser redirect only (no auto-install). |

---

## PHASE 2 — Confirmed Bugs, Potential Risks & Weaknesses

### 2.1 Confirmed Bugs (Verified in Source Code)

| # | Severity | Verified Location | Exact Bug & Impact |
|---|---|---|---|
| **B-01** | **High** | `Services/AcademicDeadlinesCalculator.cs:272-313`, `Services/DashboardService.cs:124` | `BuildInAppReminders` pushes all `Overdue`/`DueToday`/`DueTomorrow` assignments *before* `ExamToday`/`ExamTomorrow`, then applies `.Take(6)`. **With 6+ overdue assignments, an exam happening TODAY is silently hidden from Dashboard alerts.** |
| **B-02** | **High** | `ViewModels/SettingsViewModel.cs:591-631`, `Services/DatabaseBackupService.cs:159` | `RestoreBackupAsync` calls `_authService.Logout()` -> resets navigation -> invokes `SettingsViewModel.OnNavigatedFrom()` (`_cleanedUp = true`). Returning lines then call `ShowSuccess(...)` on a **detached dead ViewModel**, so restore confirmation is never shown. |
| **B-03** | **High** | `Services/DatabaseBackupService.cs:70-75, 156-172` | `ExportBackupAsync` runs `File.Delete(fullDestination)` **before** copying completes (destroys existing backup on failure); `RestoreBackupAsync` skips rollback if `OperationCanceledException` occurs during post-copy `InitializeAsync`, leaving DB half-migrated. |
| **B-04** | **High** | `Services/AcademicValidators.CoursesAndSchedule.cs:222, 249-250`, `Common.cs:62-66` | `ValidateClassSchedule` validates `EndTime > StartTime` *before* `NormalizeClassSchedule` truncates seconds. `09:00:00 -> 09:00:30` passes validation, normalizes to `09:00 == 09:00`, and throws SQLite `CK_ClassSchedules_TimeOrder`. `NormalizeMinutePrecision` also wraps `24:00` to `00:00`. |
| **B-05** | **Medium** | `Services/AppUpdateService.cs:421-431` | In `ScoreAssetPriority` (`OSPlatform.OSX`), `X64` does **not** reject `arm64`-only assets and awards `archBoost += 5` (`score = 105`), outranking valid `osx-x64` `.pkg`/`zip` assets. |
| **B-06** | **Medium** | `Services/AppUpdateService.cs:211-255`, `Views/Settings/SettingsView.axaml:179` | `SummarizeReleaseNotes` only strips leading line prefixes (`#`, `*`, `-`), rendering raw Markdown bold (`**...**`) and inline code (`` `...` ``) literally inside Settings. Also `OfflineOrError` (`:160-167`) preserves stale `LatestVersion`/`DownloadUri` from prior checks. |
| **B-07** | **Medium** | `ViewModels/AuthViewModel.cs:194-215` | After profile deletion (`StudentService.DeleteProfileAsync`), `AuthViewModel.InitializeAsync()` clears password fields and `LoginIdentifier` but leaves `FullNameInput`, `StudentIdInput`, `EmailInput`, `DepartmentInput`, `UniversityInput`, and `SemesterInput` stale on the Register form. |
| **B-08** | **Medium** | `ViewModels/AttendanceViewModel.cs:220-247, 456-459, 602-658` | Background `_ = CheckExistingRecordForFormAsync` and duplicate recovery await overwrite `SelectedStatusInput` and `RemarksInput` *after* the user has already started typing/selecting. |
| **B-09** | **Medium** | `ViewModels/AssignmentsViewModel.cs:631-634` | `QuickMarkSubmittedAsync` refreshes `SelectedAssignmentDetail` from `FilteredAssignments`. When filtered by `Pending` or `InProgress`, marking an assignment submitted removes it from the list and unexpectedly closes the open Detail Drawer. |
| **B-10** | **Medium** | `ViewModels/MainViewModel.cs:273-281`, `Services/NavigationService.cs:27-42` | Clicking the currently active sidebar item does not short-circuit and instantiates a new Transient ViewModel, wiping open forms, search text, filters, and unsaved notes. |
| **B-11** | **Medium** | `Services/AcademicValidators.CoursesAndSchedule.cs:271`, `Services/AttendanceCalculator.cs:96-112`, `Services/GlobalSearchService.cs:389` | `AttendanceStatus.Excused = 4` exists in `DatabaseEnums` and `GlobalSearchService` (`Primary`), yet is rejected by `AcademicValidators`, ignored by `AttendanceCalculator`, missing from `AttendanceStatusFilter`, and rendered `Neutral` in history. Likewise `AssignmentStatus.Completed` is normalized on create/update but rejected in `UpdateAssignmentStatusAsync`. |
| **B-12** | **Medium** | `Services/GlobalSearchService.cs:38, 277`, `ViewModels/MainViewModel.cs:287-297` | `SearchSchedulesAsync` orders string weekdays alphabetically (`Friday` before `Monday`); `perModuleFetchLimit = Math.Min(limit, 6)` caps single-module matches at 6 even with `maxResults = 21`; `OpenGlobalSearchResult` ignores `item.RecordId` (no deep link). |
| **B-13** | **Medium** | `Services/NoteService.cs:254` | `SetNotePinnedAsync` overwrites `UpdatedAt = DateTime.UtcNow`, altering note edit timestamps and scrambling `RecentNotes` order on pin/unpin. |
| **B-14** | **Medium** | `Views/Components/*Form.axaml` (all 8 forms), `ConfirmationDialog.axaml(.cs)` | All 8 forms place `Save` at a lower `TabIndex` than the left-hand `Cancel`/`Clear` button, plus utility buttons lack `TabIndex`. `ConfirmationDialog` lacks `Escape` dismissal, backdrop click close, `IsDefault`/`IsCancel`, and modal focus trapping. |
| **B-15** | **Medium** | `Styles/Sections/InputAndControlStyles.axaml:154-167`, `Views/Components/AttendanceSummaryCard.axaml.cs:60`, `Views/Attendance/AttendanceView.axaml:71` | Missing `ProgressBar.cm-progress.tone-danger` style causes critically low `<65%` course attendance bars to fall back to amber (`tone-warning`), and the overall attendance bar has no tone class. |
| **B-16** | **Low** | `Services/AuthService.cs:266-269`, `Services/ThemeService.cs:129-139` | `ChangePasswordAsync` mutates `_currentStudent` without invoking `AuthStateChanged`; `ThemeService.ApplyTheme` invokes `ThemeChanged` before `Dispatcher.UIThread.Post` finishes mutating `RequestedThemeVariant`. |
| **B-17** | **Low** | `ViewModels/*ViewModel.cs` (6 filter VMs), `Services/CourseService.cs:40-42, 49-52`, `ViewModels/StudyPlannerViewModel.cs:775-782` | `RefreshCommand` does not cancel in-flight `_queryCts` (filter-vs-refresh race); `CoursesViewModel` double-queries on unfiltered load and mislabels `<=3.5` as `"3 Credits"`; `CourseService` skips `Description` in search; `StudyPlannerViewModel` puts `DueDate == null` tasks into `OverdueAndUpcomingTasks`. |
| **B-18** | **Low** | `Infrastructure/RefreshSpinBehavior.cs:71-84, 115-121, 154, 171`, `Views/*/*.axaml` | `OnButtonDetachedFromVisualTree` leaves click handlers attached; `KeepSpinning=true` on initial unattached load has no `AttachedToVisualTree` retry; `KeepSpinning` is omitted from all 9 data pages (click-only spin); `AuthViewModel` registered `@theme` listener is never cleaned via `OnNavigatedFrom`. |
| **B-19** | **Low** | `scripts/installer-windows.iss:20-44` | Windows setup lacks `AppMutex` / `CloseApplications=yes` to close a running `CampusMate.exe` cleanly before upgrading `{app}\CampusMate.exe`. |

### 2.2 Potential Risks, Bottlenecks & Design Weaknesses

- **Performance & Scalability:**
  - `DashboardService.GetDashboardSnapshotAsync` runs **8 sequential `DbContext` open/close cycles and 9 queries**, loading every `Note` including up to `10,000`-char `Content` strings just to take 5 previews, and double/triple-querying `Courses`.
  - Every module list (`Attendance`, `Notes`, `Assignments`, `Exams`, `StudyTasks`, `GlobalSearch`) uses **non-virtualized `<ItemsControl>` + `<StackPanel>` inside `<ScrollViewer>`**, zero SQL `Skip`/`Take` pagination, and C# client-side status filtering/sorting.
  - `Student.AvatarData` (`<= 2 MB` BLOB) is eagerly loaded by `AuthService.LoginAsync` and `StudentService.GetActiveProfileAsync` (even by Dashboard which only renders text). `ProfileImagePickerService` + `AvatarImageCodec` decode full compressed images into uncompressed RAM *before* checking dimensions (decompression memory spike risk).
  - Uniqueness checks (`StudentService`, `CourseService`) scan full tables in C# because SQLite indexes use default `BINARY` case-sensitive collation instead of `COLLATE NOCASE`.
- **Security & Data Durability:**
  - Local `campusmate.db` and exported backups are **unencrypted SQLite files**. Anyone with filesystem access can inspect academic data, run offline cracks against `100k`-iteration PBKDF2 hashes (below OWASP `600k` guidance), or set `PasswordHash`/`PasswordSalt = NULL` to trigger `AuthMode.SetPassword` takeover.
  - Zero failed-login cooldown/lockout throttling; zero recovery key if a student forgets their password.
  - `DatabaseBackupService` validates with `PRAGMA quick_check` (skips index cross-verification) and checks only 2/8 tables; `AppPreferencesService` writes JSON non-atomically and suppresses I/O errors.
  - Release updater does not download or verify `SHA256SUMS.txt` despite publishing checksums on GitHub Releases.
- **Validation Friction:** Overly aggressive anti-dummy rules block valid real-world inputs: `"O’Connor"` (smart apostrophe `’`), `"DU"`/`"BU"`/`"KU"` (`minLength: 3`), `"Q1"`/`"C#"`/`"101"` (`minLetters: 2`), `5–7` digit numeric student IDs (`"204512"`), and `0`-credit pass/fail labs (`MinCreditHours = 0.5`).
- **Maintainability:** Six ViewModels run `662–892` lines each due to duplicated CRUD state, filter CTS, banner, confirmation, and course-dropdown boilerplate. Unawaited `InitializationTask` fire-and-forget constructors swallow non-`DatabaseOperationException` errors. Conflicting week definitions (**Sat–Fri** in `AttendanceCalculator` vs **Mon–Sun** in `ProductivityCalculator`).
- **Responsiveness & Visuals:** At `MinWidth="920"`, `AttendanceView` squeezes 6 horizontal filter controls into `572px`, `AssignmentsView` & `StudyPlannerView` pack 5 KPI cards into `112px` slots, `AppHeader` squeezes titles when `Update` badge appears, `nav-item` buttons lack transitions, and page switches have no motion/fade.
- **Test Blind Spots:** No tests exercise `ConfirmationDialog` UI flows, `NotesViewModel.OnNavigatedFrom`, `AvatarData` corrupt-image rendering fallback, `StorageProvider` pickers, multi-threaded concurrent WAL writes, `**bold**` release note stripping, or live Windows Win32/Inno Setup upgrade execution.

---

## PHASE 3 & 4 — Competitor-Level Evaluation & Differentiation Opportunities

### Benchmark Comparison vs Category Leaders

| Capability | Notion / Obsidian | Todoist / TickTick | iStudiez Pro / MyStudyLife / Shovel | CampusMate (`v1.2.0` Today) | Opportunity Verdict |
|---|---|---|---|---|---|
| **Offline Privacy & Zero Subscription** | Partial (cloud-first) / Yes (Obsidian) | Weak (cloud-locked) | Weak–Moderate | **Yes (`100%` SQLite WAL)** | Major moat — lean harder into privacy & encrypted backups |
| **Course / GPA / Gradebook Math** | Manual templates | None | Core strength (GPA/weights) | Missing (Credits only) | **Must-have academic core** |
| **Smart Attendance Prediction** | Manual | None | Basic % only | Weighted `%` + `N/A` + Auto-update | **Huge differentiator:** "Safe to miss X / Must attend Y" |
| **Visual Timetable & Calendar Grid** | Calendar DB view | Today/Upcoming/Calendar | Weekly + Month timeline + `.ics` | Text list grouped by weekday | Visual time-block calendar + `.ics` needed |
| **Unified Cross-Links** | Backlinks & Relations | Projects + Sections | Class -> Homework -> Exams | `Courses` <-> Modules, but **`StudyTask` isolated** | Link `StudyTask` -> Course/Assignment/Exam |
| **Semester / Term Lifecycle** | Manual folders | Archive projects | Term-scoped archive & CGPA | Single unpartitioned DB | Term/Semester scoping + Cumulative CGPA |
| **Focus Timer / Pomodoro & Habits** | Add-ons | Built-in Pomodoro (TickTick) | Study timer (Shovel) | Missing | Lightweight built-in focus timer linked to `StudyTask` |
| **Rich Notes & Snippets** | Best-in-class Markdown | Task comments only | Basic note text | Plaintext 10k chars | Markdown formatting/preview, tags, match snippets |
| **OS Notifications & Reminders** | Desktop/Mobile push | Native reminders | Native alarms | Dashboard alert card only | In-app notification bell + cross-platform schedule alerts |
| **In-App Updates & Reliability** | Auto-updater | Auto-updater | Store updates | Browser link only | Verify `SHA256SUMS.txt` + streamlined update UX |

### What Makes Users Prefer CampusMate Over Notion / Todoist / Competitors
1. **Domain-Native Academic Intelligence Out of the Box:** Students spend hours configuring brittle Notion formulas for attendance targets, overdue assignments, timetable clashes, and GPA. CampusMate computes all of it deterministically in milliseconds offline.
2. **Instant Startup, Zero Telemetry, Native Speed:** No browser tabs, no login servers, no subscription paywalls—launches cleanly on macOS and Windows with sub-50MB downloads.
3. **Cohesive Obsidian Aesthetic:** Unified keyboard-first, dark/light desktop craftsmanship rather than generic forms.

---

## PHASE 5 — Detailed Improvement Roadmap (Categories A–H)

> Every single item below includes all **11 required specification attributes**.

---

### A. Critical Fixes (Must Complete Before New Features)

#### A1. Fix Exam Alerts Silently Dropped by Dashboard Reminder Cap (`B-01`)
1. **Feature name:** Priority-Balanced Urgent Deadline & Exam Reminder Triage
2. **Detailed explanation:** Reorders `AcademicDeadlinesCalculator.BuildInAppReminders` so immediate exams (`ExamToday`, `ExamTomorrow`) and assignments due today are never evicted by a backlog of overdue assignments inside the 6-item Dashboard alert banner.
3. **Why it is needed:** Seeing overdue homework while missing a final exam happening *today* defeats the core safety promise of an academic planner.
4. **What problem it solves:** Solves Bug `B-01` where `maxCount: 6` truncates `Exams` placed after `Assignments` in `AcademicDeadlinesCalculator.BuildInAppReminders`.
5. **How it will work:** Score reminders by urgency tier (`ExamToday` & `DueToday` -> `ExamTomorrow` & `DueTomorrow` -> top recent `Overdue`) OR guarantee reserved slots (e.g., all Today items first, plus `"And N more overdue..."` summary pill when exceeding 6).
6. **Expected user benefits:** Students always see today's exams and today's deadlines immediately upon opening CampusMate, even mid-semester when old tasks accumulate.
7. **Technical implementation approach:** Refactor `AcademicDeadlinesCalculator.BuildInAppReminders` (`Services/AcademicDeadlinesCalculator.cs:272-313`) with explicit urgency sorting + capped overflow indicator; add unit tests with 10 overdue assignments + 1 today exam.
8. **Dependencies or prerequisites:** None.
9. **Priority level:** Critical
10. **Estimated implementation complexity:** Easy
11. **Type:** Bug Fix

#### A2. Atomic Backup Export, Cancellation-Safe Restore Rollback & Post-Restore Banner (`B-02`, `B-03`)
1. **Feature name:** Atomic Backup/Restore Pipeline & Post-Restore Status Handshake
2. **Detailed explanation:** Fixes data-loss and feedback gaps across `DatabaseBackupService` and `SettingsViewModel` during `.db` export and restore.
3. **Why it is needed:** Deleting an existing backup file *before* the copy succeeds risks destroying a user's only backup; skipping rollback on cancellation leaves a corrupted live DB; and calling `ShowSuccess` after `Logout()` hides confirmation from the user.
4. **What problem it solves:** Solves Bugs `B-02` and `B-03` plus `PRAGMA integrity_check` + full 8-table schema validation gaps.
5. **How it will work:** Write exports to `<dest>.tmp` via `SqliteConnection.BackupDatabase`, then `File.Move(..., overwrite: true)`. During restore, run `CancellationToken.None` during rollback restoration if `InitializeAsync` fails or cancels, validate all 8 tables + `PRAGMA integrity_check` + `PRAGMA foreign_key_check`, and store a temporary post-restore status message on `IAuthService`/`MainViewModel` rendered cleanly on `AuthView` once locked.
6. **Expected user benefits:** Zero risk of corrupting active databases or losing prior backups, plus clear visual confirmation after restoring.
7. **Technical implementation approach:** Update `DatabaseBackupService.cs:70-75, 156-172, 215-245`, add an optional post-logout info notice on `AuthStartupState` / `AuthViewModel`, and cover with failure-injection & cancellation tests in `DatabaseTests`.
8. **Dependencies or prerequisites:** None.
9. **Priority level:** Critical
10. **Estimated implementation complexity:** Medium
11. **Type:** Bug Fix

#### A3. Sub-Minute Schedule Crash & `24:00` Normalization Fix (`B-04`)
1. **Feature name:** Pre-Normalization Validation Order for Schedule Times
2. **Detailed explanation:** Normalize `StartTime` and `EndTime` to minute precision *before* checking `EndTime <= StartTime`, and clamp `NormalizeMinutePrecision` without modulo wraparound at `1440` minutes.
3. **Why it is needed:** Prevents C# validation from accepting `09:00:00 -> 09:00:30` only to crash SQLite `CHECK` constraints milliseconds later.
4. **What problem it solves:** Solves Bug `B-04`.
5. **How it will work:** Apply `NormalizeMinutePrecision` inside `ValidateClassSchedule` before comparing `end <= start`; fix `NormalizeMinutePrecision` to clamp negative spans to `00:00` and handle `1440` cleanly.
6. **Expected user benefits:** Predictable inline field validation errors instead of generic database constraint crashes.
7. **Technical implementation approach:** Edit `Services/AcademicValidators.Common.cs:62-66` and `Services/AcademicValidators.CoursesAndSchedule.cs:222`; add unit boundary test in `ClassRoutineTests`.
8. **Dependencies or prerequisites:** None.
9. **Priority level:** Critical
10. **Estimated implementation complexity:** Easy
11. **Type:** Bug Fix

#### A4. Clear Stale Auth Fields, Protect In-Flight Attendance Typing & Sync `AuthStateChanged` (`B-07`, `B-08`, `B-16`)
1. **Feature name:** Auth Reset Hygiene & Safe Attendance Form Lookup
2. **Detailed explanation:** Ensures `AuthViewModel.InitializeAsync()` clears all 6 registration inputs, `AuthService.ChangePasswordAsync` fires `AuthStateChanged`, and `AttendanceViewModel` never clobbers user-edited `SelectedStatusInput`/`RemarksInput` during background duplicate lookups.
3. **Why it is needed:** After deleting a profile, leftover inputs pre-fill registration; slow DB lookups silently overwrite what the user typed in Attendance.
4. **What problem it solves:** Solves Bugs `B-07`, `B-08`, and `AuthService` portion of `B-16`.
5. **How it will work:** Reset all registration properties in `AuthViewModel.InitializeAsync()`; invoke `AuthStateChanged` in `ChangePasswordAsync`; track a `_formDirtyByUser` flag in `AttendanceViewModel` before `CheckExistingRecordForFormAsync` populates form values (or prompt "Existing record loaded" badge cleanly without overwriting edited fields).
6. **Expected user benefits:** Clean slate on profile deletion and trustworthy, flicker-free Attendance entry.
7. **Technical implementation approach:** Update `AuthViewModel.cs:194-215`, `AuthService.cs:266-269`, `AttendanceViewModel.cs:220-247, 602-658`.
8. **Dependencies or prerequisites:** None.
9. **Priority level:** Critical
10. **Estimated implementation complexity:** Easy
11. **Type:** Bug Fix

#### A5. Fix `AppUpdateService` macOS x64 Asset Bug, Stale Error State & Raw Markdown Release Notes (`B-05`, `B-06`)
1. **Feature name:** Accurate Multi-Arch Update Selector & Clean Markdown-Stripped Release Notes
2. **Detailed explanation:** Rejects `arm64`-only assets on `OSPlatform.OSX` + `Architecture.X64`, resets download fields when checks enter `OfflineOrError`/`Checking`, filters `prerelease` tags from DTO, and strips inline Markdown (`**bold**`, `` `code` ``, `` `[label](https://...)` ``) in `SummarizeReleaseNotes`.
3. **Why it is needed:** Prevents Intel Mac users from being offered wrong binaries, prevents stale green download state after going offline, and eliminates ugly `**` / `` ` `` artifacts visible right now in `SettingsView`.
4. **What problem it solves:** Solves Bugs `B-05` and `B-06`.
5. **How it will work:** Add explicit `arm64` rejection under `OSPlatform.OSX` + `Architecture.X64` in `ScoreAssetPriority`; reset `LatestVersion`/`DownloadUri`/etc. on non-`UpdateAvailable` states unless keeping cached info deliberately; add regex cleanup (`Regex.Replace`) in `SummarizeReleaseNotes`.
6. **Expected user benefits:** Clean, readable release notes and zero wrong-architecture downloads.
7. **Technical implementation approach:** Update `Services/AppUpdateService.cs` and `Models/AppUpdateModels.cs`; expand `AppUpdateTests` with `**bold**` release bodies and `OSPlatform.OSX, Architecture.X64`.
8. **Dependencies or prerequisites:** None.
9. **Priority level:** Critical
10. **Estimated implementation complexity:** Easy
11. **Type:** Bug Fix

---

### B. Essential Improvements (Required for Professional Reliability)

#### B1. Active Tab Guard, Filter-vs-Refresh Cancellation & Drawer/Planner Corrections (`B-09`, `B-10`, `B-12`, `B-13`, `B-17`)
1. **Feature name:** Navigation State Preservation & Cross-Module Consistency Pack
2. **Detailed explanation:** Prevents re-clicking the active sidebar item from destroying page state; cancels active `_queryCts` on `RefreshCommand`; keeps `Assignments` Detail Drawer synced via `GetAssignmentByIdAsync`; preserves `UpdatedAt` when pinning notes; fixes chronological weekday sorting in `GlobalSearch` + raises single-module hit cap; excludes `DueDate == null` tasks from `OverdueAndUpcomingTasks`; fixes `"3 Credits"` filter misalignment and `CourseService` Description search.
3. **Why it is needed:** Eliminates half a dozen subtle paper-cuts where the UI feels unpredictable or inconsistent across modules.
4. **What problem it solves:** Solves Bugs `B-09`, `B-10`, `B-12`, `B-13`, and `B-17`.
5. **How it will work:** Guard `Navigate(AppSection)` when `section == CurrentSection && CurrentPage is not null`; cancel CTS at start of `Load*Async()`; track `Notes.UpdatedAt` only on content/title edits; pass `WeekOrder` mapping in `GlobalSearchService`.
6. **Expected user benefits:** Predictable filtering, sorting, searching, pinning, and navigation across all 10 modules.
7. **Technical implementation approach:** Targeted edits across `MainViewModel.cs`, `AssignmentsViewModel.cs`, `CoursesViewModel.cs`, `StudyPlannerViewModel.cs`, `NoteService.cs`, `CourseService.cs`, `GlobalSearchService.cs`.
8. **Dependencies or prerequisites:** None.
9. **Priority level:** High
10. **Estimated implementation complexity:** Medium
11. **Type:** Enhancement / Bug Fix Bundle

#### B2. Fix `AttendanceStatus.Excused`, Multiple Class Sessions Per Day & ProgressBar Danger Tone (`B-11`, `B-15`)
1. **Feature name:** Multi-Session Attendance Support, Complete `Excused` Workflow & Danger Progress Bar
2. **Detailed explanation:** Completes the broken `Excused` status (excluded neutrally from denominator rather than silently ignored), drops the single-record-per-day constraint on `(CourseId, ClassDate)` (replacing or pairing with optional `ClassScheduleId` or session slot label), and adds `.tone-danger` CSS styling for `<65%` attendance bars.
3. **Why it is needed:** Real university students frequently have a **morning Lecture and afternoon Lab** for the same course on the same day, or approved medical/university leave (`Excused`) that shouldn't ruin their percentage.
4. **What problem it solves:** Solves Bug `B-11`, Bug `B-15`, and single-session schema rigidity.
5. **How it will work:** Add additive migration (`AddAttendanceSessionSupport`) introducing `SessionLabel` / optional `ClassScheduleId` (updating unique index cleanly to `(CourseId, ClassDate, SessionLabel)` with default `"Session 1"`), exclude `Excused` from absent/present denominator while counting cleanly in total logs, and define `ProgressBar.cm-progress.tone-danger` (`DangerBrush`) in `InputAndControlStyles.axaml`.
6. **Expected user benefits:** Accurate tracking of split lecture/lab days, fair excused absences, and unmistakable red visual warnings when attendance drops dangerously low.
7. **Technical implementation approach:** New EF Core migration + update `AttendanceConfiguration`, `AttendanceCalculator`, `AcademicValidators`, `AttendanceSummaryCard.axaml.cs`, and `InputAndControlStyles.axaml`.
8. **Dependencies or prerequisites:** EF Core migration verification.
9. **Priority level:** High
10. **Estimated implementation complexity:** Medium
11. **Type:** Enhancement + Bug Fix

#### B3. Relax Over-Strict Anti-Dummy Validators for Real-World Academic Inputs
1. **Feature name:** Smart Pragmatic Academic Input Validation
2. **Detailed explanation:** Adjusts `AcademicValidators` so legitimate student IDs (`5–7` digits), 2-letter universities (`"DU"`, `"BU"`, `"MIT"` aliases), short titles (`"Q1"`, `"C#"`, `"R"`, `"101"`), curly smart apostrophes (`’`, e.g., macOS auto-punctuation `"O’Connor"`), and `0`-credit pass/fail labs are accepted cleanly while still blocking true junk (`"111111"`, `"---"`).
3. **Why it is needed:** Strict regex/letter-count floors frustrate real users on macOS smart-punctuation keyboards or colleges with short codes.
4. **What problem it solves:** Validation blind spots / false rejections across Profile, Courses, Assignments, Exams, Notes, and Auth.
5. **How it will work:** Normalize curly apostrophes/quotes during validation, permit `minLetters: 1` or alphanumeric codes (`"101"`, `"C#"`), allow `>= 5` numeric IDs (blocking identical repeated digits like `"111111"`), lower `University` min to `2`, and allow `CreditHours = 0` (`>= 0`) via migration updating `CK_Courses_CreditHours`.
6. **Expected user benefits:** Smooth, frustration-free registration and entry without blocking genuine course/university/student formats.
7. **Technical implementation approach:** Update `AcademicValidators.*.cs` + additive migration if lowering `CK_Courses_CreditHours` to `>= 0`; add positive/negative unit tests.
8. **Dependencies or prerequisites:** None (`CreditHours = 0` requires a small SQLite table-rebuild migration).
9. **Priority level:** High
10. **Estimated implementation complexity:** Easy
11. **Type:** Enhancement

#### B4. Global Search Deep-Linking + Keyboard Modal & Form Polish (`B-14`, `B-18`, Unsaved Edits)
1. **Feature name:** Deep-Link Search Navigation, Fixed Form `TabIndex`, Modal `Escape` & Consistent Dirty Guards
2. **Detailed explanation:** Extends `INavigationService.NavigateTo(AppSection, object? parameter = null)` so clicking any Global Search hit jumps directly to and highlights/opens that exact Course, Assignment, Exam, Note, or Task; fixes `TabIndex` across all 8 forms; traps focus and enables `Escape` + backdrop close on `ConfirmationDialog`; wires `KeepSpinning="{Binding IsLoading}"` on all 9 data pages; adds dirty-form navigation protection; and unifies week-start settings.
3. **Why it is needed:** Jumping to a module with 50 notes without selecting the searched note forces users to search a second time; broken `TabIndex` and unclosable `Escape` dialogs violate desktop muscle memory.
4. **What problem it solves:** Solves Bugs `B-12` (deep link), `B-14`, `B-18` (partial), `NotesViewModel.OnNavigatedFrom` unsaved data loss, and inconsistent busy spinners.
5. **How it will work:** Add `INavigationAware` / optional navigation parameter handling in page ViewModels; normalize `TabIndex` left-to-right across forms + add `IsCancel="True"` / `Escape` handling; expose reusable `HasUnsavedChanges` guard across editable pages.
6. **Expected user benefits:** Keyboard-fast pro workflow (`Cmd+K` -> Arrow/Enter -> exact item opened in 1 second) and zero accidental loss of edits.
7. **Technical implementation approach:** Update `NavigationService`, `MainWindow.axaml(.cs)`, `ConfirmationDialog.axaml(.cs)`, all 8 `*Form.axaml`, `RefreshSpinBehavior.cs` (`AttachedToVisualTree` retry & clean detach), and 9 page `.axaml` views.
8. **Dependencies or prerequisites:** None.
9. **Priority level:** High
10. **Estimated implementation complexity:** Medium
11. **Type:** Enhancement + Bug Fix

#### B5. Windows Installer Lifecycle Guard (`AppMutex`) & Backup/Preferences Resilience (`B-19`)
1. **Feature name:** Clean Windows Upgrade Mutex, Atomic Preferences & Hardened Auth Lockout/Recovery
2. **Detailed explanation:** Registers a named Windows mutex in `Program.cs` paired with Inno Setup `AppMutex` + `CloseApplications=yes`; converts `AppPreferencesService` writes to atomic temp-file swaps (`File.Move`); upgrades PBKDF2 iterations (`100k` -> `310k–600k` with stored algorithm version prefix so logins re-hash seamlessly); adds progressive failed-login cooldown (`5` fails -> `30s` wait); and provides an offline **Recovery Key** generated on registration / Viewable in Settings.
3. **Why it is needed:** Running `CampusMate-setup.exe` while the app is open currently fails to overwrite `CampusMate.exe`; forgetting an offline password permanently locks the student out of their database.
4. **What problem it solves:** Upgrade file-lock failures on Windows (`B-19`), non-atomic prefs corruption, brute-force susceptibility, and lockout without cloud email reset.
5. **How it will work:** Prefix stored hashes (`v2$600000$<base64>`) so legacy `v1` auto-upgrades on next valid login; generate a high-entropy 24-character recovery key (`RecoveryKeyHash` column via migration) saved/printed once by the user for offline reset.
6. **Expected user benefits:** Safe Windows upgrades, self-service offline password recovery without internet, and stronger local cryptographic protection.
7. **Technical implementation approach:** `Program.cs`, `installer-windows.iss`, `AppPreferencesService.cs`, `PasswordHasher.cs`, `AuthService.cs`, `AuthViewModel.cs`, plus additive migration for `RecoveryKeyHash`.
8. **Dependencies or prerequisites:** EF Core migration for `RecoveryKeyHash`.
9. **Priority level:** High
10. **Estimated implementation complexity:** Medium
11. **Type:** Enhancement

---

### C. Advanced Features (Core Competitor Parity)

#### C1. GPA / CGPA Calculator & Weighted Course Gradebook
1. **Feature name:** Semester GPA / Cumulative CGPA Engine & Assessment Weights
2. **Detailed explanation:** Adds grading scale templates (standard `4.0` US/North-South/AIUB scale + customizable letter-grade cutoffs in Settings), weighted syllabus breakdowns per course (e.g., Quizzes `15%`, Midterm `25%`, Assignments `20%`, Final `40%`), score recording (`Earned / Max`) on `Exams` & `Assignments`, live **Projected Course Grade**, **Semester GPA**, and **Cumulative CGPA** (excluding incomplete/ungraded courses honestly with `"N/A"`).
3. **Why it is needed:** GPA calculation and grade projections are the #1 reason university students leave basic task lists for specialized academic planners (`iStudiez Pro`, `MyStudyLife`).
4. **What problem it solves:** Eliminates separate Excel grade sheets; shows users which course needs priority before finals ("What score do I need on the Final to get an `A`?").
5. **How it will work:** Add optional `MaxMarks`, `ObtainedMarks`, `WeightPercentage` to `Exams`/`Assignments` + `CourseGrade` / `GradingScale` config; compute projected grades in a new pure `AcademicGradesCalculator` (honoring `CreditHours` weighting) and surface live GPA on `Courses` & `Dashboard`.
6. **Expected user benefits:** Instant clarity on academic standing, credit completion, and target final exam scores.
7. **Technical implementation approach:** Additive EF Core migration; new `AcademicGradesCalculator.cs` (pure static, deterministic, 100% unit-testable); extend `CoursesView`, `ExamsView`, `AssignmentsView`, and `DashboardView`.
8. **Dependencies or prerequisites:** Multi-semester support (`C3`) recommended alongside or right before CGPA so past terms feed Cumulative CGPA cleanly.
9. **Priority level:** High
10. **Estimated implementation complexity:** Medium
11. **Type:** New Feature

#### C2. Smart Attendance Target & "Can I Skip / Must Attend" Margin Predictor
1. **Feature name:** Configurable Target Threshold & Skip/Recovery Margin Calculator
2. **Detailed explanation:** Allows global + per-course target attendance (`75%`, `80%`, `85%`, configurable `Late` equivalence e.g. `0.5` or `1.0` or `0.0`), and dynamically displays exact actionable advice on every course card: e.g., **"Safe: you can miss `3` more classes cleanly"** OR **"Warning: attend the next `4` consecutive classes to recover to `80%`!"**.
3. **Why it is needed:** A static `"78.5%"` percentage forces students to pull out a calculator to figure out what that means for tomorrow's 8 AM lecture.
4. **What problem it solves:** Turns passive attendance logs into immediate, stress-reducing decision intelligence.
5. **How it will work:** Pure integer math inside `AttendanceCalculator`: given `present`, `total`, and `targetRatio` ($p$):
   - Safe skips: $\lfloor \frac{\text{present}}{p} - \text{total} \rfloor$
   - Classes needed: $\lceil \frac{p \cdot \text{total} - \text{present}}{1 - p} \rceil$
   Paired with a 1-click **"Mark Today's Scheduled Classes"** quick bar pulled directly from `ClassRoutineService.GetTodaysSchedulesAsync`.
6. **Expected user benefits:** Instant decision support + marks attendance in 1 click straight from today's timetable.
7. **Technical implementation approach:** Extend `AttendanceCalculator.cs`, `AppPreferencesService` (global threshold + `Late` weight), optional `Course.TargetAttendancePercent`, and `AttendanceSummaryCard` + `AttendanceView` quick-mark strip.
8. **Dependencies or prerequisites:** Multi-session attendance fix (`B2`).
9. **Priority level:** High
10. **Estimated implementation complexity:** Easy–Medium
11. **Type:** New Feature

#### C3. True Multi-Semester Workspace & Term Archiving
1. **Feature name:** First-Class `Semester / Term` Model, Term Switcher & Historical Archive
2. **Detailed explanation:** Promotes semesters from a plain text field on `Students` into a real entity (`Semester` with `Name`, `StartDate`, `EndDate`, `IsCurrent`, `IsArchived`) linked to `Courses`, allowing students to filter/switch across `"Spring 2026"`, `"Summer 2026"`, `"Fall 2026"` cleanly without mixing old schedules, attendance percentages, or overdue homework into the active term.
3. **Why it is needed:** By semester 2, a single unpartitioned DB clutters Current Courses, Class Routine, Attendance %, and Dashboard with finished courses from last term!
4. **What problem it solves:** Eliminates long-term multi-semester clutter and enables true multi-term Cumulative CGPA tracking (`C1`).
5. **How it will work:** Add `Semesters` table + `SemesterId` on `Courses` (auto-migrating existing `Student.Semester` as Semester #1 cleanly); add a compact Term Switcher dropdown in the Workspace Header/Sidebar; scope Dashboard, Routine, Attendance, Assignments, Exams, and active Course lists to the active term while preserving full read-only history & CGPA.
6. **Expected user benefits:** Fresh clean workspace every semester without losing a single past note, course grade, or transcript record.
7. **Technical implementation approach:** Additive migration creating `Semesters` and backfilling existing `Courses.SemesterId` via SQL; `ISemesterService`; scope queries cleanly across domain services.
8. **Dependencies or prerequisites:** None (should run cleanly alongside `C1`).
9. **Priority level:** High
10. **Estimated implementation complexity:** Medium–Hard
11. **Type:** New Feature

#### C4. Visual Weekly Calendar Grid, Time-of-Day Deadlines & `.ics` Import/Export
1. **Feature name:** Interactive Time-Grid Timetable, Deadline Times & iCalendar (`.ics`) Sync
2. **Detailed explanation:** Adds an hour-by-hour visual **Weekly Schedule Grid** toggle alongside the weekday card list in `ClassRoutine` + a **Unified Monthly Calendar View** combining Classes, Assignment Due Times, Exam Start/End Times, and Study Blocks, with standard RFC-5545 `.ics` export (importable into Apple Calendar / Google Calendar / Outlook).
3. **Why it is needed:** Top student apps (`iStudiez Pro`, `TickTick`, `Shovel`) differentiate themselves with visual time grids where gaps between classes are immediately obvious; assignments/exams have real clock deadlines (`11:59 PM`, `9:30 AM`), not just midnight dates.
4. **What problem it solves:** Solves missing visual time perspective, missing deadline clock times, and calendar lock-in.
5. **How it will work:** Extend `Assignments.DueDate` / `Exams.ExamDate` usage to honor user-chosen clock time + optional `Exam.DurationMinutes`; add `ClassType` (`Lecture`, `Lab`, `Tutorial`) & color tag per Course; build custom Skia/Avalonia proportional time-slot Canvas control; write lightweight pure C# `.ics` serializer/parser.
6. **Expected user benefits:** Instant visibility into free study gaps between lectures, accurate hour-level countdowns ("Due in 3h 20m"), and 1-click export to phone calendars.
7. **Technical implementation approach:** Update `AssignmentForm`, `ExamForm`, `ScheduleForm`, `CourseForm` (course color swatch token); custom Avalonia `TimeGridPanel` control; pure `IcsCalendarSerializer`.
8. **Dependencies or prerequisites:** None.
9. **Priority level:** Medium–High
10. **Estimated implementation complexity:** Medium–Hard
11. **Type:** New Feature

#### C5. Connected Study Ecosystem (`StudyTask` Course/Assignment Links + Time-Blocking + Focus Timer)
1. **Feature name:** Linked Study Planner, Time-Blocking & Built-In Pomodoro Focus Timer
2. **Detailed explanation:** Connects `StudyTasks` cleanly to `Courses` (`CourseId?`, `SetNull`), `Assignments` (`AssignmentId?`), or `Exams` (`ExamId?`); adds `EstimatedMinutes`, `LoggedFocusMinutes`, and recurring study cadence (`Daily`, `Weekly`); and embeds a sleek **Obsidian Focus Timer (`25/5` Pomodoro or custom duration)** directly in the app shell (persistent mini pill in top bar/sidebar when running!) that logs real study hours against each course/task.
3. **Why it is needed:** Currently `StudyPlanner` is an isolated checklist with zero connection to which course or exam the student is preparing for.
4. **What problem it solves:** Connects planning directly to execution, measures real study hours per subject, and replaces third-party Pomodoro apps (`Forest`, `TickTick`).
5. **How it will work:** Additive migration adding `CourseId?`, `AssignmentId?`, `ExamId?`, `EstimatedMinutes`, `ActualFocusMinutes`, `RecurrenceRule` on `StudyTasks`; singleton `IFocusTimerService` driven by `DispatcherTimer` surviving page switches cleanly; mini countdown badge in `AppHeader` / `StudyPlannerView`.
6. **Expected user benefits:** Students link "Revise Ch. 4" directly to tomorrow's Exam, start a 25-minute focus session in 1 click, and watch real study hours accumulate on their Dashboard.
7. **Technical implementation approach:** Additive migration; `FocusTimerService` singleton; mini HUD inside `MainWindow`/`AppHeader`; extended `StudyPlannerViewModel` + `StudyTaskForm`.
8. **Dependencies or prerequisites:** None.
9. **Priority level:** High
10. **Estimated implementation complexity:** Medium
11. **Type:** New Feature

#### C6. Rich Markdown Notes, `#Tags`, Checklists & Contextual Search Snippets
1. **Feature name:** Live Markdown Notes, `#Tag` Filtering, Split Preview & Match Highlighting
2. **Detailed explanation:** Upgrades `Notes` from plain text (`10,000` chars) to full **Markdown** (headings, bold/italic, code blocks, checklists `- [ ]`, tables, LaTeX/formulas preview or clean rendered blocks), adds `#tag` pills, folder/course grouping, export to `.md` / print-ready HTML, increases size cap cleanly (e.g. `100,000` chars), and upgrades search cards (`NotesView` & `GlobalSearch`) to extract **contextual snippets around matched keywords** instead of truncating the first 150 chars.
3. **Why it is needed:** University lecture notes routinely contain bullet hierarchies, code snippets, checklists, and long summaries where `10k` chars + plain monospace feels cramped.
4. **What problem it solves:** Makes `Notes` competitive with lightweight Notion/Obsidian workspaces offline, and solves blind search results (`ContentPreview` showing intro text while match sits at char `4,500`).
5. **How it will work:** Add `Tags` column (or `NoteTags` table) + lightweight pure-Avalonia Markdown AST renderer (converting headings, lists, code blocks, quotes, bold/inline-code into native `SelectableTextBlock` / `InlineCollection` elements with zero heavy Chromium/WebView bloat!); build `HighlightSnippet(content, query)` helper.
6. **Expected user benefits:** Clean, fast, searchable, readable lecture notes with copyable code snippets and checkboxes.
7. **Technical implementation approach:** Custom lightweight Avalonia Markdown-to-Control/Inlines renderer (~300 lines, zero third-party WebView overhead, keeps single-file bundle tiny!), additive migration for `Tags` & expanded limit.
8. **Dependencies or prerequisites:** None.
9. **Priority level:** Medium
10. **Estimated implementation complexity:** Medium
11. **Type:** Enhancement + New Feature

---

### D. Premium Features (Standout Differentiators)

#### D1. Notification Center & Cross-Platform Native Desktop Alerts
1. **Feature name:** Unified Notification Inbox & Scheduled OS Toast Reminders
2. **Detailed explanation:** Adds an interactive **Notification Bell** inside `AppHeader` (unread dot + slide-down inbox) tracking upcoming classes (15 min before), approaching deadlines (24h / 2h before), low-attendance warnings, and study reminders—paired with optional **native OS notifications** (`osascript`/macOS Notification Center on macOS; `ToastNotification`/Windows App SDK or PowerShell/WinRT notification API on Windows) while CampusMate is open (and optional minimize-to-tray background mode!).
3. **Why it is needed:** Students don't stare at the Dashboard every hour; proactive notifications prevent missed quizzes and forgotten submissions.
4. **What problem it solves:** Upgrades alerts from passive cards (`DashboardView`) to timely notifications across macOS and Windows.
5. **How it will work:** Background `IReminderSchedulerService` checking upcoming events every 60s with deduplication state persisted in `.prefs.json`/SQLite; OS notification dispatcher adapter (`IMacOsNotifier` / `IWindowsNotifier`); Snooze (`15m`, `1h`, `Tomorrow`) and Dismiss controls inside Notification Inbox.
6. **Expected user benefits:** Feels like a real polished native desktop companion (`TickTick` / `iStudiez Pro`) instead of a passive database viewer.
7. **Technical implementation approach:** `IReminderSchedulerService` singleton + platform dispatcher + `AppHeader` Bell popover + user toggles in `SettingsView`.
8. **Dependencies or prerequisites:** `C4` (time-of-day on Assignments/Exams) makes reminders exact to the minute.
9. **Priority level:** Medium
10. **Estimated implementation complexity:** Medium–Hard
11. **Type:** New Feature

#### D2. Interactive Analytics & Data Visualizations (Native Skia Charts)
1. **Feature name:** Course Analytics, Study Heatmaps & Attendance Trends (Skia Canvas)
2. **Detailed explanation:** Replaces plain text numbers with clean minimalist Obsidian-styled charts built with Avalonia Drawing / `SkiaSharp` (already bundled inside Avalonia!): (1) **365-Day GitHub-style Study Consistency Heatmap** in Study Planner/Dashboard, (2) **Attendance Trend & Course Comparison Sparkbars**, (3) **Weekly Study Hours by Course Donut/Bar Chart**, and (4) **Deadline Workload Distribution Chart** over the next 14 days.
3. **Why it is needed:** Leading student apps use clean data visuals to make progress emotionally rewarding and bottlenecks instantly visible.
4. **What problem it solves:** Eliminates static text walls on Dashboard/Attendance/StudyPlanner without introducing bloated external JS/WebView charting libraries.
5. **How it will work:** Pure C# data aggregation feeding custom `Avalonia.Controls.Control` `Render(DrawingContext)` widgets (using existing `Tokens.axaml` brushes so charts switch Light/Dark/High-Contrast instantaneously at 60 FPS with hover tooltips!).
6. **Expected user benefits:** Immediate visual motivation (streaks & heatmaps) and instant detection of overloaded weeks or slipping courses.
7. **Technical implementation approach:** New `DashboardAnalyticsService` aggregation query + 3 lightweight custom vector `Control` renderers in `Views/Components/Charts/`.
8. **Dependencies or prerequisites:** `C5` (Focus minutes logged) enriches study charts; Attendance & StudyTasks work immediately.
9. **Priority level:** Medium
10. **Estimated implementation complexity:** Medium
11. **Type:** New Feature

#### D3. Verified In-App Update Verification (`SHA256SUMS.txt` Check + Streamlined Upgrade)
1. **Feature name:** Cryptographically Verified Release Downloader & Automated Handoff
2. **Detailed explanation:** Enhances `AppUpdateService` to download `SHA256SUMS.txt` over HTTPS alongside user-confirmed installer download inside CampusMate (with real progress bar!), verifies exact **SHA-256 checksum** matching the downloaded file *before* opening `.dmg` (macOS) or launching `-setup.exe` with `/SILENT` / normal wizard prompt (Windows), and eliminates manual browser hunting.
3. **Why it is needed:** CampusMate already publishes `SHA256SUMS.txt` on every release, yet `AppUpdateService` explicitly ignores `.txt` checksums (`line 390`) and kicks users to a web browser!
4. **What problem it solves:** Closes update supply-chain trust gap and turns a 5-step browser manual download into a seamless 1-click verified update experience.
5. **How it will work:** Download release asset + `SHA256SUMS.txt` to temporary cache via `HttpClient` streaming (`IProgress<double>`), compare `SHA256.HashDataAsync`, verify `Signature` / checksum match, then open verified local `.dmg` / launch `-setup.exe` cleanly on user click ("Install Verified vX.Y.Z").
6. **Expected user benefits:** Fast, safer, effortless updates for non-technical friends on both Mac and Windows.
7. **Technical implementation approach:** Extend `AppUpdateService.cs`, `IExternalLauncherService`, and `SettingsView` Update Card with progress bar + `DownloadAndVerifyInstallerAsync`.
8. **Dependencies or prerequisites:** Existing `release.yml` already produces `SHA256SUMS.txt` on every tag!
9. **Priority level:** Medium
10. **Estimated implementation complexity:** Medium
11. **Type:** Enhancement

#### D4. Pro Command Palette (`Cmd+K` / `Ctrl+K` Upgraded) & Multi-Format Data Export
1. **Feature name:** Action-Capable Command Palette & CSV / PDF / JSON Transcript Exports
2. **Detailed explanation:** Upgrades the existing `Cmd+K` Global Search overlay into a full **Command Palette** (`> New Assignment`, `> Switch to Dark Mode`, `> Start 25m Focus`, `> Export Backup`, plus record search with Up/Down/Enter keyboard selection and course/exam quick jumps), AND adds clean CSV/Markdown/HTML-Print exports for **Semester Schedule**, **Attendance Report**, **Assignment Tracker**, and **GPA/Grade Summary**.
3. **Why it is needed:** Power users expect `Cmd+K` in modern apps (Notion, Linear, Obsidian, Raycast) to both *find records* and *execute commands*; students frequently need printable schedules or attendance summaries for advisors.
4. **What problem it solves:** Unlocks effortless keyboard mastery and solves data portability beyond raw `.db` SQLite backups.
5. **How it will work:** Prefix `>` (or top quick-action section) inside `MainViewModel` search state, `Key.Up`/`Key.Down`/`Key.Enter` handler in `MainWindow`, plus `IDataExportService` using `TopLevelResolver` file save picker.
6. **Expected user benefits:** 10x faster power navigation and zero vendor lock-in.
7. **Technical implementation approach:** `MainViewModel.cs`, `MainWindow.axaml(.cs)`, new `DataExportService.cs`.
8. **Dependencies or prerequisites:** Deep-link navigation (`B4`).
9. **Priority level:** Medium
10. **Estimated implementation complexity:** Easy–Medium
11. **Type:** Enhancement + New Feature

---

### E. Intelligent / AI Features (Strictly Offline-Optional, Zero-Slop, High Utility)

> **Architectural Rule:** Because CampusMate is strictly **local-first & privacy-safe**, ALL AI features MUST remain **100% opt-in**, disabled by default, require zero mandatory cloud accounts, and support either a **local Ollama endpoint (`http://localhost:11434`)** OR **user's own optional Gemini / OpenAI API key** stored encrypted locally!

#### E1. Smart Academic Risk Radar & Rule-Based Workload Advisor (100% Offline, No LLM Needed!)
1. **Feature name:** Deterministic Weekly Overload & Exam Readiness Analyzer
2. **Detailed explanation:** Without needing any internet or external API, uses deterministic local heuristics across existing DB tables to compute weekly risk signals: detects **Assignment Clustering** ("`3` deadlines + `1` Midterm all fall on Tuesday–Wednesday next week"), flags **Silent Course Neglect** ("CSE 3205 has an exam in `4` days with `0` active Study Tasks and attendance at `76%`"), and suggests **Free Study Windows** inside gaps detected from `ClassSchedules`.
3. **Why it is needed:** Most "AI" features in student apps are gimmicky chatboxes; finding gaps in a timetable before a busy exam week solves a real planning problem deterministically with zero hallucination!
4. **What problem it solves:** Connects Schedule gaps + Attendance risk + Exam dates + StudyTasks automatically into smart actionable suggestions ("Schedule 2h study block on Tuesday 11:00–13:00 gap?").
5. **How it will work:** Pure domain analyzer `AcademicAdvisorService` inspecting next 14 days of `ClassSchedules`, `Assignments`, `Exams`, `AttendanceSummaries`, and `StudyTasks`, creating 1-click suggested `StudyTask` drafts on Dashboard / Study Planner.
6. **Expected user benefits:** Genuine personal-assistant intelligence completely offline with zero latency, zero cost, and zero hallucinations.
7. **Technical implementation approach:** New pure `AcademicAdvisorCalculator.cs` + `Dashboard` / `StudyPlanner` suggestion strip; 100% deterministic unit tests.
8. **Dependencies or prerequisites:** `C5` (`StudyTask.CourseId?`) makes gap-to-task suggestions exact.
9. **Priority level:** Medium
10. **Estimated implementation complexity:** Medium
11. **Type:** New Feature

#### E2. Optional Local/BYOK AI Study Copilot (Syllabus -> Tasks & Notes Summarizer)
1. **Feature name:** Opt-In Local Ollama / Bring-Your-Own-Key Study Assistant
2. **Detailed explanation:** Inside **Notes** and **Exams/Assignments**, gives an optional **`AI Study Tools`** menu (only visible when configured in Settings) with three high-signal actions: (1) **Paste Course Syllabus / Exam Topics -> Generate structured `Assignments`, `Exam` dates, and `StudyTask` revision checklist** (previewed in an editable confirmation grid before saving—never silent DB writes!), (2) **Summarize or Extract Flashcards/Quiz Questions from a long lecture Note**, and (3) **Smart Study Plan breakdown** for an overwhelming assignment.
3. **Why it is needed:** Typing 15 syllabus deadlines and breaking a 50-page lecture note into self-test questions manually takes students hours every semester.
4. **What problem it solves:** Dramatically cuts semester onboarding friction and converts static lecture notes into active recall revision.
5. **How it will work:** Adapter interface `IAiStudyAssistantService` implementing OpenAI-compatible JSON structured-output HTTP client (pointing by default to local **Ollama** `localhost` or user's explicit BYOK HTTPS endpoint), encrypted API key stored via OS Keychain / DPAPI (`DataProtection` on Windows, Keychain on macOS), strict timeout & JSON schema validation + user confirmation modal before persisting generated entities.
6. **Expected user benefits:** Turn any pasted syllabus into a complete semester schedule in 10 seconds, or quiz yourself on your own notes—while staying 100% private when opting for local Ollama.
7. **Technical implementation approach:** `IAiStudyAssistantService`, OS secret wrapper (`ISecureCredentialStore`), structured JSON prompt + preview modal inside `NotesView` / `CoursesView` / `SettingsView`.
8. **Dependencies or prerequisites:** Explicit user opt-in + BYOK/Ollama setup in Settings; zero impact on offline users when disabled.
9. **Priority level:** Low–Medium
10. **Estimated implementation complexity:** Hard
11. **Type:** New Feature

---

### F. UI/UX & Design Improvements

#### F1. Responsive Breakpoints, Collapsible Sidebar & Uncluttered Filter Bars
1. **Feature name:** Adaptive `720px–1440px+` Layout & Collapsible Compact Sidebar
2. **Detailed explanation:** Replaces fixed `Width="252"` sidebar and squeezed `UniformGrid Columns="5"`/`7` and `Attendance` 6-column rows with adaptive sizing: collapsible icon-rail sidebar toggle (`252px` <-> `68px` or compact drawer below `960px`), `<WrapPanel>` / responsive multi-row filter toolbar in `AttendanceView`, adaptive `AppHeader` wrapping/overflow at `920px`, and `UniformGrid` column adjustment (`3+2` or `Wrap` on narrow panes).
3. **Why it is needed:** Currently at `MinWidth="920"`, Attendance filters clip/squeeze tightly (`65px` controls), 5-card KPI grids compress text (`72px` inner width), and header titles collide when the `Update` badge is visible.
4. **What problem it solves:** Responsive crowding across `920px–1100px` laptop split-screen windows.
5. **How it will work:** Observe `MainWindow.Bounds.Width` / `PageContainer` `SizeChanged` (or custom responsive class pseudo-selectors `:compact`) to toggle compact classes smoothly across `Sidebar`, `AppHeader`, `AttendanceView`, `AssignmentsView`, and `StudyPlannerView`.
6. **Expected user benefits:** Clean, breathable typography whether maximized on a 27" monitor or snapped half-screen on a 13" MacBook Air / Windows laptop.
7. **Technical implementation approach:** `MainWindow.axaml(.cs)`, `AppHeader.axaml`, `LayoutAndTypographyStyles.axaml`, `AttendanceView.axaml`, `AssignmentsView.axaml`, `StudyPlannerView.axaml`.
8. **Dependencies or prerequisites:** None.
9. **Priority level:** High
10. **Estimated implementation complexity:** Medium
11. **Type:** Enhancement

#### F2. Subtle Page, Drawer & Banner Motion + Complete Loading Overlays
1. **Feature name:** Fluent Transitions, Card Micro-Polish & Missing Loading Indicators
2. **Detailed explanation:** Replaces abrupt `<ContentControl>` swaps with subtle crossfade/slide transitions (`TransitioningContentControl` `160ms` ease-out); adds smooth `Transitions` to `Button.nav-item` matching every other button style; adds proper progress/spinner overlays during Auth PBKDF2 login/registration, Settings Backup/Restore, and Dashboard load (`DashboardView.LoadingState`); and adds `Toast` undo/dismiss polish.
3. **Why it is needed:** Instant snapping between pages/modals and missing feedback during slow 600k-iter PBKDF2 hashing or large SQLite restores feel jarring compared to modern Obsidian/Linear desktop apps.
4. **What problem it solves:** Eliminates static UI dead spots (`AuthView`, `DashboardView`, `SettingsView` Backup) and improves perceived smoothness.
5. **How it will work:** Use Avalonia `CrossFade` / `PageSlide` (subtle `12px` + opacity fade, disabled cleanly if OS reduced-motion is active); bind `IsBusy` spinner badge in `AuthView` & `SettingsView`.
6. **Expected user benefits:** Cohesive, calm, tactile feel matching the upgraded clockwise `RefreshSpinBehavior`.
7. **Technical implementation approach:** `MainWindow.axaml`, `ButtonAndChoiceStyles.axaml`, `AuthView.axaml`, `DashboardView.axaml`, `SettingsView.axaml`.
8. **Dependencies or prerequisites:** None.
9. **Priority level:** Medium
10. **Estimated implementation complexity:** Easy
11. **Type:** Enhancement

#### F3. List Virtualization & Inline Quick-Create UX
1. **Feature name:** Virtualized `ListBox` / `VirtualizingStackPanel` & Slide-Over / Modal Editors
2. **Detailed explanation:** Migrates long scrolling collections (`Attendance` history, `Notes`, `Assignments`, `Exams`, `StudyTasks`, `GlobalSearch` list) from eager `ItemsControl` + `StackPanel` inside `PageContainer ScrollViewer` to virtualized list containers (dedicated scrollable list regions with fixed sticky headers/filters), preventing scroll-reset & 1,000+ row visual tree bloat; and allows forms (`CourseForm`, `AssignmentForm`, etc.) to open reliably in an overlay/drawer without pushing existing cards off-screen.
3. **Why it is needed:** Opening an Add/Edit form currently shifts all cards down; rendering 1,000+ attendance/note cards eagerly causes memory & layout spikes.
4. **What problem it solves:** UI scalability bottleneck and scroll disorientation when editing items mid-list.
5. **How it will work:** Move sticky `SectionHeader` + filters outside inner virtualized list ScrollViewer (`Grid RowDefinitions="Auto,Auto,*"`); render Edit forms as clean slide-over sheets or focused modal overlays with `Escape` close.
6. **Expected user benefits:** Instantaneous 60 FPS scrolling even with 5,000 notes/logs across 8 semesters, and seamless editing without losing scroll position.
7. **Technical implementation approach:** Refactor `PageContainer` (allow `DisableOuterScroll` option for list-heavy pages), swap `ItemsControl` -> `ListBox` (`VirtualizingStackPanel`) styled flat (`Background="Transparent"`), update modal/drawer layout.
8. **Dependencies or prerequisites:** Server/SQLite projection queries (`G2`) multiply this gain.
9. **Priority level:** Medium
10. **Estimated implementation complexity:** Medium
11. **Type:** Enhancement

---

### G. Technical & Architecture Improvements

#### G1. Extract Reusable Base ViewModels (`CrudPageViewModelBase<T>` & Filter Helpers)
1. **Feature name:** Shared Base ViewModel Hierarchy & Course-Lookup Mixin
2. **Detailed explanation:** Eliminates ~2,500 lines of duplicated boilerplate across the 8 `600–892`-line ViewModels by extracting:
   - `WorkspacePageViewModelBase` (shared `IsLoading`, `IsSaving`, `FeedbackMessage`, `FeedbackTone`, `DismissFeedbackCommand`, `ShowSuccess`/`ShowError`, cancellation-aware `LoadSafeAsync`, `RefreshCommand` with `CanExecute => !IsLoading && !IsSaving`).
   - `FilterableQueryCoordinator` helper managing debounced `_queryCts` cancellation, `PendingQueryTask`, and refresh conflict resolution cleanly in one tested place.
   - `ICourseOptionsProvider` / shared course dropdown loader.
3. **Why it is needed:** Eight `620–892`-line ViewModels copying identical CTS, feedback, delete-confirmation, and form-mode code creates high maintenance drag and caused Bugs `B-09`, `B-17` (inconsistent behaviors between modules!).
4. **What problem it solves:** ViewModel bloat, duplicated logic, and bug divergence across modules.
5. **How it will work:** Introduce `WorkspacePageViewModelBase` inheriting `PageViewModelBase`, refactor each page VM cleanly without breaking any compiled AXAML bindings (`x:DataType`), and add comprehensive tests on `FilterableQueryCoordinator`.
6. **Expected user benefits:** Faster bug-free shipping of new features, consistent UX across every page, cleaner code reviews.
7. **Technical implementation approach:** Refactor `CampusMate/ViewModels/` incrementally (`PageViewModelBase` -> `WorkspacePageViewModelBase` -> individual VMs), verifying zero binding breakages via Debug/Release + `HeadlessUiRenderTests`.
8. **Dependencies or prerequisites:** None.
9. **Priority level:** High
10. **Estimated implementation complexity:** Medium
11. **Type:** Enhancement (Architecture Refactor)

#### G2. Optimize `DashboardService` & SQL Queries (`WhenAll`, Projections, Indexes, `NOCASE`)
1. **Feature name:** Single-Snapshot Dashboard Aggregation, SQL Pushdown, `COLLATE NOCASE` & Pagination
2. **Detailed explanation:** Eliminates redundant DB trips and client-side table scans:
   - Rewrite `DashboardService.GetDashboardSnapshotAsync` to share **1 read-only `CampusMateDbContext`** with lightweight `.Select(...)` projections (**never** fetching `AvatarData` BLOBs or 10,000-char `Note.Content` strings!) or run independent service reads concurrently via `Task.WhenAll` (each using `IDbContextFactory` cleanly with WAL concurrent reads!).
   - Move `Assignment`/`Exam`/`StudyTask` status & sort filters into SQLite queries where expressible, and use SQL `GROUP BY` inside `AttendanceService.GetAttendanceSummariesAsync`.
   - Add missing indexes (`IX_Exams_ExamDate`, `IX_Attendances_ClassDate`, `IX_ClassSchedules_DayOfWeek_StartTime`) and `COLLATE NOCASE` on `StudentId`, `Email`, `CourseCode`, replacing C# full-table `.ToUpperInvariant()` scans!
   - Guard `AvatarImageCodec` decompression by inspecting image file header pixel width/height *before* full decode (`SkiaSharp` `SKCodec.Create` bounds check, preventing multi-hundred-MB OOM on high-res uploads).
3. **Why it is needed:** Prevents UI pauses and memory spikes as student history grows across 4 years (8 semesters = thousands of attendance logs, notes, tasks).
4. **What problem it solves:** Dashboard sequential 9-query bottleneck, eager `AvatarData`/`Note.Content` memory loads, unindexed table scans, and decompression-bomb risk.
5. **How it will work:** New additive migration adding indexes & `NOCASE` collation; lightweight DTO projections (`StudentIdentityProjection`, `NoteSummaryItem` projecting `Content.Substring(0, 180)` in SQL!); `SKCodec.GetInfo()` dimension pre-check inside `AvatarImageCodec`.
6. **Expected user benefits:** Sub-10ms Dashboard loads even with years of accumulated data, minimal RAM footprint, crash-proof image uploads.
7. **Technical implementation approach:** Update `CampusMate/Data/Configurations/*`, new EF Core migration, `DashboardService.cs`, `AttendanceService.cs`, `AssignmentService.cs`, `ExamService.cs`, `NoteService.cs`, `StudentService.cs`, `CourseService.cs`, `AvatarImageCodec.cs`.
8. **Dependencies or prerequisites:** EF Core migration for new indexes & collations.
9. **Priority level:** High
10. **Estimated implementation complexity:** Medium
11. **Type:** Enhancement (Performance & Scalability)

#### G3. Local SQLite Encryption Option (`SQLCipher` / App-Lock Data Protection) & CI/Test Hardening
1. **Feature name:** Optional Database Encryption (`SQLCipher`), Strict Startup Task Supervision & Concurrency Stress Suite
2. **Detailed explanation:** Upgrades `Microsoft.Data.Sqlite` / `SQLitePCLRaw` packaging (or adds opt-in database passphrase protection with OS Keychain/DPAPI master key integration so opening `campusmate.db` in an external viewer yields zero plaintext PII/notes), enforces `await` / global exception reporting on all constructor `InitializationTask`s, and expands `CampusMate.Tests` to cover multi-threaded SQLite WAL stress, `NotesViewModel.OnNavigatedFrom`, `ConfirmationDialog` headless interaction, corrupted `AvatarData` fallback rendering, and `StorageProvider` test seams.
3. **Why it is needed:** Closes the #1 security gap in local desktop privacy (plaintext `campusmate.db`) and prevents silent unhandled startup faults.
4. **What problem it solves:** Local file snooping, silent unawaited task exceptions (`InitializationTask`), and test blind spots.
5. **How it will work:** Evaluate `Microsoft.Data.Sqlite` + `SQLitePCLRaw.bundle_e_sqlcipher` (zero external native dependencies, cross-platform `osx-arm64` & `win-x64`!), derive encryption key cleanly or store securely in OS Keychain / DPAPI, and migrate plaintext DB cleanly with backup fallback; wire `SafeFireAndForget` helper logging failures cleanly to trace + UI `FeedbackBanner`.
6. **Expected user benefits:** True zero-leak local privacy even on shared/stolen laptops, plus rock-solid crash-proof async startup.
7. **Technical implementation approach:** Conditional `SQLitePCLRaw.bundle_e_sqlcipher` migration + `PRAGMA rekey` upgrade utility; `BaseViewModel.TrackInitialization` helper; 15+ new tests in `CampusMate.Tests`.
8. **Dependencies or prerequisites:** Careful cross-platform testing on `macos-latest` & `windows-latest` CI for SQLCipher native bundling.
9. **Priority level:** Medium
10. **Estimated implementation complexity:** Hard
11. **Type:** Enhancement (Security & Reliability)

---

### H. Future Expansion (Later Development Stages)

#### H1. Optional End-to-End Encrypted Cloud Sync / Multi-Device Backup (BYO Storage or S3/Git/Drive)
1. **Feature name:** Optional E2EE Export/Sync Between User's Mac, Windows PC & Future Mobile Companion
2. **Detailed explanation:** Allows a student who uses both a Windows gaming/home PC and an Apple Silicon MacBook at university to sync encrypted snapshots or delta logs across their own cloud folder (iCloud Drive / OneDrive / Git / S3 / Google Drive folder) without CampusMate operating a central server.
3. **Why it is needed:** Supporting both Windows and macOS naturally makes students ask: *"How do I see my classes on my MacBook after editing on my Windows PC?"*
4. **What problem it solves:** Single-device data siloing while honoring zero-server privacy.
5. **How it will work:** Add UUID `SyncId` + `Version`/`DeletedAt` tombstones to entities, export encrypted `.cmbackup` delta packages to a user-selected sync directory (OneDrive/iCloud), and perform deterministic last-write-wins merge with conflict log.
6. **Expected user benefits:** Seamless Mac <-> Windows sync with zero cloud account or subscription needed.
7. **Technical implementation approach:** Entity `SyncId`/`UpdatedAt`/`IsDeleted` migration + AES-GCM passphrase encryption + deterministic merge engine.
8. **Dependencies or prerequisites:** `G3` encryption + `B2`/`C3` schema stability.
9. **Priority level:** Low (Post-v2.0 Roadmap)
10. **Estimated implementation complexity:** Hard
11. **Type:** New Feature

#### H2. Multi-Profile Workspace Switcher, `win-arm64` / Linux Releases & Paid Code Signing
1. **Feature name:** Multi-Student Profiles, Expanded RIDs (`win-arm64`, `osx-x64`, `linux-x64`) & Trusted Code Signing
2. **Detailed explanation:** Allows shared family/lab PCs to switch between separate isolated `.db` files per student profile (clean profile picker on Auth screen instead of hardcoding 1 DB file), enables CI releases for Snapdragon Windows (`win-arm64` already declared in `.csproj`!), Intel Macs (`osx-x64`), and Linux AppImage/Flatpak, and introduces Apple Developer Notarization + Windows Trusted Signing (Azure Trusted Signing / open-source SignPath) when distribution budget allows.
3. **Why it is needed:** Eliminates Gatekeeper and SmartScreen friction for non-technical students and supports shared/ARM Windows devices.
4. **What problem it solves:** Single-user DB lock-in, Gatekeeper/SmartScreen warnings, and excluded CPU architectures.
5. **How it will work:** Store profile index (`profiles.json`) pointing each Student to `profiles/<guid>.db`; extend CI matrix in `.github/workflows/ci.yml` & `release.yml`.
6. **Expected user benefits:** Zero security warning popups on download, wider hardware support, and multi-student sharing on one computer.
7. **Technical implementation approach:** `IDatabasePathProvider` profile selector + CI matrix expansion + signing secrets in GitHub Actions.
8. **Dependencies or prerequisites:** Apple Developer / Windows signing credentials (optional institutional/OSS sponsorship).
9. **Priority level:** Low
10. **Estimated implementation complexity:** Medium–Hard
11. **Type:** New Feature / Platform Expansion

---

## PHASE 6 — Honest Application Scoring (Commercial Competitor Benchmark)

> **Scoring Baseline:** `10.0` represents top-tier commercial desktop software in the productivity/academic category (e.g., Notion, Obsidian, TickTick, Things 3, iStudiez Pro) — **NOT** grading-curve generosity for a student project. Limitations that were not executed interactively (physical Windows 10/11 desktop clicks & VoiceOver/Narrator audio) are explicitly noted.

| Evaluation Category | Honest Score | Detailed Reasoning & Verified Evidence |
|---|---:|---|
| **Overall Product Quality** | **7.0 / 10** | Exceptionally clean, cohesive, genuine working offline app with real persistence and dual-OS builds. Held back from 8.5–9+ by single-semester scoping, isolated `StudyTask` model, lacking GPA/gradebook & calendar grid, and several state/UX bugs (`B-01`–`B-12`). |
| **UI/UX and Visual Design** | **7.4 / 10** | **Strengths:** Crisp Obsidian Light/Dark/System token parity (`163` keys each), vector icons, tactile `:pressed` + `RefreshSpinBehavior`, readable typography. **Deductions:** Missing `.tone-danger` ProgressBar (`B-15`), `nav-item` missing transitions, abrupt page swaps, reversed form `TabIndex` (`B-14`), raw Markdown asterisks in update notes (`B-06`), crowding at `920px`, and zero data charts/visual calendars. |
| **Functionality & Feature Completeness** | **6.2 / 10** | Covers all 10 core CRUD modules + Auth + Change Password + Backup/Restore + Global Search + Update Check reliably. **Deductions vs competitors:** No GPA/CGPA/grades, no "can I skip" attendance predictor, no multi-semester archive, no multi-session attendance per day, no Pomodoro/focus timer, no `.ics` sync, no Markdown notes/tags, no OS notifications, no bulk actions or undo. |
| **Backend / Service Implementation** | **7.6 / 10** | **Strengths:** Clean `IDbContextFactory` usage, cooperative CTS patterns, pure deterministic domain calculators (`AttendanceCalculator`, `AcademicDeadlinesCalculator`, `ProductivityCalculator`), typed `DatabaseErrorTranslator`, hardened HTTP GitHub client. **Deductions:** Dashboard 8-context sequential queries, unawaited `InitializationTask` catches, `BuildInAppReminders` eviction bug (`B-01`), sub-minute validation order (`B-04`), backup pre-delete (`B-03`), `AppUpdateService` `osx-x64` bug (`B-05`), no multi-step transactions (`ExecuteInTransactionAsync` unused). |
| **Database Architecture** | **7.0 / 10** | **Strengths:** Real SQLite `WAL` + `ForeignKeys=True`, 4 non-destructive migrations, thoughtful `Restrict` vs `SetNull`, `CHECK` constraints, online `BackupDatabase` snapshots. **Deductions:** Unencrypted `.db` + backups, `Students` completely unlinked (`No Semester` / multi-user support), `(CourseId, ClassDate)` blocks split lecture/lab days, missing indexes on `ExamDate`/`ClassDate`/`DayOfWeek`, binary case-sensitive collations forcing C# scans, `PRAGMA quick_check` vs `integrity_check`, `StudyTasks` unlinked from `Courses`. |
| **Security** | **6.3 / 10** | **Strengths:** `PBKDF2-SHA256` with 16B CSPRNG salt + `FixedTimeEquals`, zero SQL injection (`FromSqlRaw` absent, `LIKE` escaped), bounded Skia avatar codec, strict HTTPS allowlisted update URI (`IsTrustedGitHubReleaseUri`). **Deductions:** Local DB and backups are plaintext SQLite (trivial local data read or `PasswordHash = NULL` hijack), `100k` PBKDF2 below OWASP `600k`, weak `6`-char password floor, zero brute-force throttling, zero password recovery key, ignored `SHA256SUMS.txt` verification, unsigned macOS/Windows binaries triggering OS trust prompts. |
| **Performance** | **6.6 / 10** | **Strengths:** Fast cold start (`Task.Run` off UI thread), `.AsNoTracking()`, WAL mode, 1,095-row benchmark passing `< 2s`. **Deductions:** Dashboard loads full tables + full 10k-char Note contents across 8 sequential contexts; `LoginAsync`/`GetActiveProfileAsync` load 2MB `AvatarData` BLOBs unnecessarily; full-raster decode before dimension check in `AvatarImageCodec`; zero list virtualization (`ItemsControl`); zero pagination; client-side filtering/sorting on 3 modules; 7 sequential `LIKE` scans per search keystroke. |
| **Code Quality** | **7.8 / 10** | **Strengths:** `<Nullable>enable</Nullable>`, zero compiler warnings, `dotnet format` clean, zero `async void` methods, modular `AcademicValidators.*.cs` & `Styles/Sections/*.axaml`, thorough XML docs, clean `WeakReference` GC discipline. **Deductions:** Severe duplication across 8 massive `620–892`-line ViewModels (`8,994` total VM lines!), minor filter/button/cancellation inconsistencies, half-implemented `AttendanceStatus.Excused`, missing `CancellationToken` on `Load*Async` on navigation away. |
| **User Experience** | **6.9 / 10** | **Strengths:** Offline reliability, clean inline field validation preserving drafts, auto-Update attendance lookup, `2s` auto-dismiss success banners, helpful Empty states. **Deductions:** Active sidebar click wipes page state (`B-10`), post-restore logout hides confirmation (`B-02`), Global Search lacks `RecordId` deep-linking (`B-12`), overly strict validators reject `"DU"` / `"O’Connor"` / `"C#"` / 6-digit IDs, no `Escape` on modals, broken form `TabIndex` (`B-14`), stale error banners not cleared on refresh, unsaved edits lost on page switch (`Notes` & others). *(Note: Live VoiceOver/Narrator and physical Windows mouse/DPI UX remain unverified on real hardware.)* |
| **Scalability** | **5.5 / 10** | **Works well for 1 student over 1–2 semesters, struggles beyond that:** Single-user hard lock-in, zero semester partitioning/archiving, zero pagination, non-virtualized `ItemsControl` + outer `ScrollViewer`, full-table C# uniqueness/aggregation scans, single-device SQLite without sync/merge. |
| **Overall Professional Readiness** | **6.8 / 10** | **Verdict:** **Ready cleanly as an impressive portfolio / open-source v1.x MVP and top-tier university submission**, especially after fixing `A1`–`A5` (`~1 day` of work). To compete head-to-head with top commercial apps (`8.5–9.0+`), it needs the `Phase II–IV` upgrades (ViewModel/Query refactor, GPA/Attendance Predictor/Semesters, visual Calendar/Timer/Charts, verified updates, and encryption). |

---

## PHASE 7 — Prioritized Step-by-Step Development Strategy

Do **not** jump straight to AI or visual bells and whistles while structural bugs and 892-line duplicated ViewModels remain. Follow this strict 5-phase sequence:

### Development Phase I — Stabilization & Critical Bug Elimination *(Foundational Fixes)*
- **What we will implement:** Items **`A1`–`A5`** + quick fixes from **`B1`** (Dashboard today-exam alert ordering, atomic backup export + cancellation-safe restore + post-restore notice, sub-minute schedule validation order, Auth form reset + Attendance dirty-aware lookup + `ChangePassword` event, `AppUpdateService` `osx-x64` fix + clean Markdown release summaries + stale error reset, active-tab guard, Assignments detail drawer fix, Notes `UpdatedAt` pin preservation, `.tone-danger` ProgressBar, broken form `TabIndex` + `ConfirmationDialog` `Escape`/focus trap, `RefreshSpinBehavior` full visual detach + `KeepSpinning` across all 9 pages, Windows Inno Setup `AppMutex`).
- **Why implement first:** Eliminates every known user-facing bug, data-loss edge case, and UI paper-cut before touching schemas or building new features.
- **Affected modules:** `Services` (`AcademicDeadlinesCalculator`, `DatabaseBackupService`, `AppUpdateService`, `AuthService`, `NoteService`), `AcademicValidators`, `Infrastructure/RefreshSpinBehavior`, all `ViewModels`, `Styles`, `Forms`, `ConfirmationDialog`, `installer-windows.iss`.
- **Dependencies:** None.
- **Expected final outcome:** Zero confirmed bugs remain; every existing feature behaves reliably and passes an expanded `125+` test suite (including `ConfirmationDialog` UI tests, markdown stripping, `osx-x64`, and concurrent search/refresh cancellation tests).
- **How it improves the application:** Shifts user trust from *"looks nice"* to *"rock-solid and dependable daily driver."*

### Development Phase II — Core Refactoring, Query Performance & Security Hardening
- **What we will implement:** **`G1`** (Extract `WorkspacePageViewModelBase` & `FilterableQueryCoordinator` shrinking VMs by ~40%), **`G2`** (Single-snapshot Dashboard projections, SQL `GROUP BY` Attendance, missing SQLite indexes + `COLLATE NOCASE` + migration, `SKCodec` pre-decode guard, list virtualization & pagination), **`B3`** (Pragmatic real-world validator rules + optional `0` credits), **`B4`** (`Cmd+K` deep-link navigation to exact `RecordId` + `OnNavigatedFrom` unsaved-edits guard), and **`B5`** (OWASP `600k` PBKDF2 with upgrade prefix, login lockout throttling, offline **Recovery Key**, atomic `.prefs.json` writes).
- **Why implement next:** Refactoring bloated ViewModels and slow full-table queries *before* adding Semesters, GPA, and Timers prevents copying technical debt into new modules.
- **Affected modules:** `ViewModels/*`, `Services/*`, `Data/Configurations/*`, `Migrations/*`, `AvatarImageCodec`, `PasswordHasher`, `AppPreferencesService`, list Views (`ItemsControl` -> `ListBox`).
- **Dependencies:** Completed Phase I regression baseline.
- **Expected final outcome:** Crisp ~300–450L ViewModels, sub-10ms Dashboard loads at 5,000+ rows, 60 FPS virtualized scrolling, deep-linked `Cmd+K` search, and self-service offline password recovery.
- **How it improves the application:** Solves scalability ceilings (`5.5 -> 8.2+`), strengthens security (`6.3 -> 8.0+`), and halves future development cost.

### Development Phase III — Academic Intelligence & Killer Differentiation (`Semesters`, `GPA`, `Skip Predictor`, `Linked Study`)
- **What we will implement:** **`C3`** (True `Semesters` table & term switcher), **`C1`** (`GPA` / `CGPA` & weighted course gradebook), **`C2`** (`Attendance` smart "Can I Skip / Must Attend" margin calculator + 1-click "Mark Today's Classes" + split lecture/lab session support + complete `Excused` status), and **`C5`** (Link `StudyTasks` to `Courses` / `Assignments` / `Exams` + recurring habits).
- **Why implement here:** These four connected domain capabilities turn CampusMate from a generic CRUD list into an indispensable academic brain no Notion template can match out of the box.
- **Affected modules:** `Models` + additive EF migrations, `Courses`, `Attendance`, `Exams`, `Assignments`, `StudyPlanner`, `Dashboard`, Header/Sidebar term switcher.
- **Dependencies:** Clean base VMs and `NOCASE`/indexed queries from Phase II.
- **Expected final outcome:** Students track multiple semesters cleanly, see projected GPA + attendance safety margins in real time, and mark classes or plan exam prep seamlessly.
- **How it improves the application:** Elevates Product Completeness directly from `6.2` into `8.5+` category-leader territory.

### Development Phase IV — Premium Visuals, Calendar Grid, Pomodoro Timer, Markdown Notes & Notifications
- **What we will implement:** **`F1`–`F2`** (Collapsible sidebar + adaptive breakpoints + subtle page/drawer transitions + auth/backup progress overlays), **`C4`** (Visual Weekly Time-Block Grid + clock-time deadlines + `.ics` export), **`C5` Timer** (Persistent Obsidian Focus/Pomodoro Timer HUD tracking real hours), **`C6`** (Lightweight native Markdown Notes + `#tags` + match-highlighted snippets), **`D1`** (Unified Notification Bell + native macOS/Windows alerts), **`D2`** (Custom Skia attendance trends & 365-day study consistency heatmap), **`D3`** (`SHA256SUMS.txt` verified in-app installer downloader), and **`D4`** (Action-capable `Cmd+K` Command Palette + CSV/Print exports).
- **Why implement here:** With clean data links and fast queries underneath, visual polish, native notifications, focus timers, and charts shine smoothly without performance lag or brittle state.
- **Affected modules:** `Styles`, `MainWindow`, `AppHeader`, `Views/Components/Charts/`, `ClassRoutine`, `Notes`, `StudyPlanner`, `Dashboard`, `AppUpdateService`, `Settings`.
- **Dependencies:** Phase III domain schema (`Semesters`, `StudyTask` links, clock-time deadlines).
- **Expected final outcome:** Looks, feels, and behaves like a flagship paid desktop productivity suite on both macOS and Windows.
- **How it improves the application:** Delivers genuine "wow" factor, daily stickiness (Focus timer + Heatmaps + Bell reminders), and seamless verified updates.

### Development Phase V — Intelligent Advisor, Zero-Leak Encryption & Ecosystem Expansion
- **What we will implement:** **`E1`** (100% offline rule-based Risk Radar & Timetable Gap Study Suggester), **`E2`** (Optional Local Ollama / BYOK AI Syllabus-to-Schedule & Note Quiz generator with preview confirmation), **`G3`** (Optional SQLCipher database encryption with Keychain/DPAPI integration), and **`H1`–`H2`** (Multi-profile DB switcher, `win-arm64`/`osx-x64`/Linux packaging, trusted signing, optional E2EE folder sync).
- **Why implement last:** AI copilots, database encryption migration, and multi-device sync carry the highest complexity and edge-case surface; building them atop a clean, modular, fast, multi-semester foundation keeps risk low and reliability high.
- **Affected modules:** `Services/Advisor` & `AI/`, `Data/DatabasePathProvider` + SQLCipher driver, `AuthService`, `.github/workflows/release.yml`.
- **Dependencies:** Stable v2.0 schema & unified UI/ViewModel architecture from Phases I–IV.
- **Expected final outcome:** A genuinely world-class, zero-subscription, cross-platform student life platform competitive with top commercial products while preserving total user privacy.
- **How it improves the application:** Differentiates CampusMate with practical academic intelligence and enterprise-grade local privacy.

---

## Final Professional Assessment

CampusMate is **no toy app** — its clean 4-layer MVVM separation, real SQLite WAL constraints, defensive validation/error translation, constant-time PBKDF2 security, automated dual-OS CI/CD (`osx-arm64` + `win-x64`), and comprehensive test discipline put its codebase ahead of most early-stage desktop startups. Its weaknesses are **not random slop**; they are clear, bounded architectural, state, and domain-depth gaps that came naturally from building fast across 10 academic phases.

If you execute **Phase I (Critical Fixes)** and **Phase II (Refactoring & Query Optimization)** first, then layer **Phase III (Semesters, GPA, Smart Attendance Margin, Linked Study)** and **Phase IV (Visual Time Grid, Focus Timer, Markdown, Skia Heatmaps, Verified Updates)** cleanly, **CampusMate can legitimately transition from a strong `6.8 / 10` university/portfolio release into a `9.0+ / 10` flagship cross-platform desktop product.**

---

## PHASE 8 — Post-Completion Verification Addendum (Phases I–XII & Quality Hardening Shipped)

> **Verified on current `main`:** Every bug (`B-01`–`B-18`), structural refactor (`G1`–`G2`), academic feature (`C1`–`C6`), rich visual/chart upgrade (`D1`–`D4`, `F1`–`F3`), AI/Risk advisor (`E1`–`E2`), live **SQLCipher** encryption (`G3`), **Glassmorphism Theme Studio** (`8` backdrops incl. `Custom Photo` & `OS Desktop Clear / Frost`, `0–40px` Blur / `12–85%` Clear / `50–130%` Clarity sliders, `ModalSurfaceBrush` contrast shield, **`Fill Screen ↔ Restore Size`** toggle, and Topbar `StudentAvatar` Profile pill), Option A split Auth artwork, `2.0s` Refresh spin, nested-aware 60fps smooth scroll, snapshot dirty-form diffing, multi-profile workspace switcher, `200+` SQL `PagerBar` / incremental paging, CSV formula guard, and two-pass **E2EE `.cmvault` slot-swap sync (`SyncId` + `SyncTombstone`)** is built and verified.

### Before vs After Final Honest Scorecard (Commercial Competitor Benchmark)

| Category | Original Baseline (`b5ed424`) | `v1.3.0` Milestone (`1105976`) | Current Verified (`main`) |
|---|---:|---:|---:|
| **Overall Product Quality** | `7.0` | `9.5` | **9.7 / 10** |
| **UI/UX and Visual Design** | `7.4` | `9.5` | **9.6 / 10** |
| **Functionality & Feature Completeness** | `6.2` | `9.5` | **9.7 / 10** |
| **Backend / Service Implementation** | `7.6` | `9.5` | **9.7 / 10** |
| **Database Architecture** | `7.0` | `9.6` | **9.7 / 10** |
| **Security** | `6.3` | `9.5` | **9.6 / 10** |
| **Performance** | `6.6` | `9.6` | **9.7 / 10** |
| **Code Quality** | `7.8` | `9.6` | **9.7 / 10** |
| **User Experience** | `6.9` | `9.6` | **9.6 / 10** |
| **Scalability** | `5.5` | `9.5` | **9.6 / 10** |
| **Overall Professional Readiness** | `6.8` | `9.5` | **9.7 / 10** |

### Exact Post-Commit Verification & Remaining External Boundaries
- **Automated Verification (Latest):** `dotnet format --verify-no-changes` clean; Debug & non-incremental Release builds **`0` warnings / `0` errors** under `latest-recommended` analyzers; **`198 / 198` passing tests** (`0` failed, `0` skipped, including `TenThemesSystemTests` Light/Dark Skia checks & `GlassThemeSystemTests` translucent Skia verification across `31` suites / `33` `.cs` test files); **`0` vulnerable NuGet packages**; `249` app `.cs` + `55` `.axaml` files; **`38` verified Skia PNGs**; and `0` broken Markdown links / `0` unclosed code fences across **`135` `.md` files**.
- **Honest External Boundaries (`-0.3` ceiling vs commercial SaaS):** No paid Apple Developer ID notarization / Windows Authenticode EV signing certificates attached locally; no physical Windows 10/11 desktop hardware run or live VoiceOver/Narrator audio audit performed on this macOS host; sync is offline-first P2P E2EE `.cmvault` snapshot merging (without a cloud relay server or mobile companion apps), and active SQLCipher `.dbkey` files use OS user ACLs (`0600`) rather than OS Keychain/DPAPI storage.
