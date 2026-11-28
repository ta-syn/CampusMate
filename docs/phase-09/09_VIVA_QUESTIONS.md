# 09 — University QA & Testing Viva Bank (97 Questions & Scenarios)

Comprehensive QA viva guide based strictly on CampusMate's real architecture and Phase 09 QA findings:
- **Part A:** **42** Core QA & Software Testing Viva Q&As
- **Part B:** **15** Practical Testing Coding Questions
- **Part C:** **10** Debugging Scenarios (Including Real Bugs Caught in Phase 09)
- **Part D:** **10** Questions on CampusMate Testing Architecture
- **Part E:** **10** Questions on SQLite & Database Testing
- **Part F:** **10** Questions on Test Automation

---

## Part A: 42 Core QA & Software Testing Viva Q&As

### 1. Why is software testing necessary even when the project compiles with 0 errors and 0 warnings?
A compiler checks syntax and type safety, not business math, SQL constraints, memory leaks, timezone drift, or UI truncation. `2 / 8 = 0` compiles cleanly while failing user requirements.

### 2. What is the difference between Quality Assurance (QA) and Testing / Quality Control (QC)?
QA focuses proactively on preventing defects through clean MVVM architecture, validation, static checks, and formatting standards; Testing/QC detects defects in built artifacts through unit, integration, UI, and manual checks.

### 3. What is the workflow followed in CampusMate Phase 09?
**INSPECT -> PLAN -> TEST -> IDENTIFY -> FIX -> RETEST -> DOCUMENT -> REPORT**.

### 4. What is Unit Testing?
Testing individual methods (`ProductivityCalculator`, `AttendanceCalculator`, `AcademicValidators`) in isolation without DB files or UI windows.

### 5. What is Integration Testing?
Testing collaborating layers together (`ViewModel -> Service -> EF Core -> real SQLite`) across isolated temporary databases.

### 6. What is End-to-End (E2E) Testing?
Testing a full student lifecycle across all modules (`Profile -> Courses -> Routine -> Attendance -> Assignments -> Exams -> Notes -> StudyPlanner -> Dashboard -> Restart`), verified both in `QualityAssuranceTests` (Session 1 -> SQLite -> Session 2) and via the manual checklist.

### 7. What is Regression Testing?
Re-running all `68` automated tests after every fix to ensure new changes never break previously verified Phases 01–08 functionality.

### 8. What is a Test Case vs a Test Scenario?
A **Test Scenario** describes a goal (*"Verify schedule overlap prevention"*); a **Test Case** defines exact concrete inputs, actions, and assertions (`CreateSchedule(9:00–10:30)` followed by `CreateSchedule(10:00–11:00)` throws `InputValidationException`).

### 9. What is an Assertion in xUnit?
An executable condition (`Assert.Equal`, `Assert.Single`, `Assert.ThrowsAsync`, `Assert.False`) that verifies expected outcomes programmatically.

### 10. What is Test Isolation and why does it matter?
Each test runs with its own unique temp SQLite path (`Guid.NewGuid():N.db`) and cleans up in `Dispose()`, preventing execution-order flakiness or cross-test contamination.

### 11. Why do we NEVER run destructive tests against `~/Library/Application Support/CampusMate/campusmate.db`?
Running tests on the real AppData file would wipe or corrupt the student's actual data (`campusmate.db` retained `0` test rows across all 68 tests!).

### 12. How does CampusMate configure isolated test databases cleanly?
`ServiceRegistration.ConfigureServices(services, tempDbPath)` accepts an optional `customDatabaseFilePath` injected into `DatabasePathProvider`, keeping test wiring identical to production DI.

### 13. Why is testing against EF Core `InMemory` insufficient for CampusMate?
EF Core `InMemory` ignores SQLite foreign keys (`Restrict` vs `SetNull`), `UNIQUE` constraints, `CHECK` constraints, transactions, and `EF.Functions.Like` behavior.

### 14. Why does `dotnet test --no-build` require care when mixed with `dotnet build -c Release`?
`--no-build` defaults to `-c Debug`; running `dotnet build -c Release` without rebuilding Debug executes stale Debug DLLs! Phase 09 caught and documented that exact verification safeguard.

### 15. What does `[Collection("AvaloniaUiState")]` prevent in xUnit?
Serializes UI/Application tests that touch global `Application.Current` so parallel xUnit workers never race on `RequestedThemeVariant`.

### 16. How do we test Attendance calculations accurately?
Checking `Present / (Present + Absent + Late) * 100` confirms Late increases the denominator (lowering attendance) without counting as Present, weighted across total records rather than unweighted course averages, and returns `N/A` on zero classes.

### 17. How do we test Class Routine time conflicts?
Using half-open interval logic `newStart < existingEnd && newEnd > existingStart`, verifying adjacent back-to-back slots (`10:30` end & `10:30` start) succeed while intersecting ranges throw conflicts — except same-record edits (`excludeScheduleId`) and different weekdays.

### 18. Why are past deadlines allowed when creating Assignments and Study Tasks?
Students legitimately log missed work or previously assigned coursework; dynamically computing `Overdue` at read time preserves historical accuracy without fake dates.

### 19. How do we test that Completed study tasks or Submitted assignments are never marked Overdue?
Seed past-due records with `IsCompleted = true` / `AssignmentStatus.Submitted` and verify `IsOverdue == false` and `OverdueCount` excludes them.

### 20. What boundary cases are tested in Weekly Study Planner navigation?
Dec 2026 -> Jan 2027 cross-year weeks (`2026-12-28`..`2027-01-03`), Nov/Dec cross-month transitions, Sunday wrap-around (`((int)day + 6) % 7`), `Previous`/`Next`/`Today` buttons, and empty days.

### 21. What is Boundary Value Analysis (BVA) with examples from CampusMate?
Testing edge boundaries like `CreditHours = 0` vs `0.5` vs `10` vs `10.1`, `Note.Title` length `160` vs `161`, and completion denominator `0` vs non-zero.

### 22. What is Negative Testing with examples?
Passing whitespace titles, invalid email formats, punctuation-only notes (`"---..."`), equal start/end times, nonexistent IDs (`999`), and verifying safe `InputValidationException` rejection without crash or DB corruption.

### 23. What happens when editing a record already deleted in SQLite (`BUG-07`)?
Services throw user-friendly `InputValidationException("...could not be found")` rather than `NullReferenceException`; `ConfirmDeleteAsync` checks the returned `bool` (`BUG-03`) and refreshes the list with an error banner.

### 24. How were Bengali & Unicode characters verified?
`QualityAssuranceTests.UnicodeAndBengaliText_AndBoundaryLimits_PersistSearchAndDisplayCleanly` saved Bengali student names, course descriptions, notes, and study tasks (`"অধ্যায় ৩ নরমালাইজেশন"`) and verified exact `LIKE` search retrieval.

### 25. What was `BUG-01` found during Phase 09 inspection?
`DatabaseInitializer.CountUserTablesAsync` and `DatabaseService.GetTableNamesInternalAsync` wrapped `context.Database.GetDbConnection()` in `await using`, prematurely disposing the EF-owned connection while callers still reused `context`.

### 26. What were `BUG-02` and `BUG-08` found during Phase 09 memory testing?
`SettingsViewModel` subscribed to singleton `IThemeService.ThemeChanged` without cleanup (`BUG-02`), and adding `IDisposable` directly caused root `ServiceProvider` to pin transient ViewModels (`BUG-08`). Moving cleanup to `BaseViewModel.OnNavigatedFrom()` fixed both cleanly!

### 27. How does `QualityAssuranceTests` prove `BUG-02` and `BUG-08` do not leak memory?
By navigating to Settings -> returning to Dashboard -> invoking `ToggleTheme()` (`0` property notifications) -> `GC.Collect(); GC.WaitForPendingFinalizers();` -> asserting `settingsWeakRef.TryGetTarget(out _) == false`.

### 28. What was `BUG-04` in search filtering across all 6 modules?
Passing unescaped `%` or `_` to SQLite `LIKE` let queries like `"100%"` or `"CSE_3101"` act as wildcards. `AcademicValidators.BuildContainsLikePattern` escapes `\`, `%`, `_` with `ESCAPE '\'`.

### 29. Why must `BuildContainsLikePattern` escape `\` BEFORE `%` and `_`?
Otherwise escaping `%` to `\%` first and then doubling `\` turns `\%` into `\\%`, un-escaping the percent wildcard!

### 30. What dead code and UI copy issues did Phase 09 eliminate (`BUG-05`, `BUG-09`)?
Removed unused legacy `IDashboardPreviewService` / `DashboardPreviewService` from DI (while preserving `DashboardMetric`), updated stale `AppHeader` search tooltip, updated `AppInfoService.PhaseStatus`, and fixed `SettingsView` showcase subtitle caught via `settings-patterns-dark.png`.

### 31. What formatting check verified code style (`BUG-06`)?
`dotnet format CampusMate.sln --verify-no-changes` caught 5 alignment whitespace files, formatted them cleanly, verified diffs, and re-passed with exit code `0`.

### 32. What security checks were run against CampusMate in Phase 09?
NuGet advisory scan (`dotnet list package --vulnerable --include-transitive` -> `0` vulnerable packages), static scan confirming zero unsafe raw SQL (`FromSqlRaw`), secrets, external HTTP clients, or `Process.Start` calls, plus parameterized EF queries & `LIKE` escaping.

### 33. Can an unauthenticated offline desktop app still have security bugs?
Yes — SQL `LIKE` wildcard injection (`BUG-04`), unvalidated paths, raw exception leaks exposing filesystem details, or vulnerable NuGet dependencies.

### 34. How is performance tested in Phase 09?
Seeding `1,095+` rows across 6 SQLite tables in isolated storage and running Note search + 8-table Dashboard aggregation inside `< 2000 ms` thresholds (`~1 s` total measured run including bulk seeding).

### 35. Why did `AttendanceService` and `ProductivityCalculator` avoid N+1 SQL queries?
By loading course rows + related child rows via eager `.Include(...)` / single queries and grouping in memory via `.GroupBy(...)` dictionary lookups instead of querying SQLite inside loops.

### 36. How are UI and visual quality tested automatically on headless macOS?
`Avalonia.Headless.XUnit` with Skia renders live `MainWindow` XAML across Light/Dark themes and `920 × 600` minimum width, exporting real PNG screenshots inspected visually.

### 37. How did visual inspection prove different from `dotnet build`?
In Phase 07, clipping of `"Sort: Due Date"` only appeared in rendered PNG pixels; in Phase 09, reading `settings-patterns-dark.png` spotted stale Phase 03 caption text (`BUG-09`). Neither defect caused compile errors.

### 38. How was accessibility audited across AXAML views?
Automated inspection verified **`110 / 110` `<Button>` elements** expose either `AutomationProperties.Name` or visible text content, alongside dot + text non-color badges and sequential `TabIndex` attributes.

### 39. Why does CampusMate explicitly label manual GUI walkthrough items as "Not Manually Tested" in reports?
Because honest engineering never conflates automated Skia pixel renders or headless binary launches with actual interactive mouse/keyboard user testing in the macOS window.

### 40. What prevents duplicate accidental database writes on rapid button clicks?
ViewModels set `IsSaving = true` at the start of async saves/deletes, raising `NotifyCanExecuteChanged()` on `AsyncRelayCommand`s and guarding `if (IsSaving) return false;` until `finally { IsSaving = false; }`.

### 41. What is Root Cause Analysis (RCA)?
Digging beneath surface symptoms to eliminate underlying architectural causes — such as diagnosing why `WeakReference` stayed alive (`IDisposable` tracking inside root `ServiceProvider`) instead of merely removing a failing assertion.

### 42. When does an EF Core `DbContext` lifetime bug manifest in desktop apps?
Keeping one `Singleton` `DbContext` across a long desktop session accumulates stale tracked entities and throws concurrency exceptions; CampusMate prevents this cleanly via short-lived `IDbContextFactory<CampusMateDbContext>` scopes per operation.

---

## Part B: 15 Practical Testing Questions

### P1. Write an xUnit test verifying zero-denominator division safety for Attendance & Study Progress.
```csharp
[Fact]
public void Calculators_ReturnNullAndNa_OnZeroDenominator()
{
    Assert.Null(AttendanceCalculator.CalculatePercentage(0, 0, 0));
    Assert.Equal("N/A", AttendanceCalculator.FormatPercentage(null));
    Assert.Null(ProductivityCalculator.CalculateCompletionPercentage(0, 0));
    Assert.Equal("N/A", ProductivityCalculator.FormatPercentage(null));
}
```

### P2. Write a `[Theory]` test validating back-to-back vs overlapping Class Routine schedules.
```csharp
[Theory]
[InlineData(9, 0, 10, 30, 10, 30, 12, 0, false)]
[InlineData(9, 0, 10, 30, 10, 0, 11, 30, true)]
public void OverlapCheck_MatchesHalfOpenRule(int s1H, int s1M, int e1H, int e1M, int s2H, int s2M, int e2H, int e2M, bool expected)
{
    var actual = AttendanceCalculator.HasTimeOverlap(new TimeOnly(s2H, s2M), new TimeOnly(e2H, e2M), new TimeOnly(s1H, s1M), new TimeOnly(e1H, e1M));
    Assert.Equal(expected, actual);
}
```

### P3. Write a unit test proving `BuildContainsLikePattern` escapes `%`, `_`, and `\`.
```csharp
[Fact]
public void BuildContainsLikePattern_EscapesWildcardCharacters()
{
    Assert.Equal("%100\\%%", AcademicValidators.BuildContainsLikePattern("100%"));
    Assert.Equal("%CSE\\_3101%", AcademicValidators.BuildContainsLikePattern("CSE_3101"));
    Assert.Equal("%a\\\\b%", AcademicValidators.BuildContainsLikePattern("a\\b"));
}
```

### P4. Write a test verifying `DeleteBehavior.Restrict` blocks deleting a Course with Assignments.
Create Course + Assignment in temp SQLite DB, then execute `await Assert.ThrowsAsync<DatabaseOperationException>(() => courseSvc.DeleteCourseAsync(course.Id, ct));` checking `ex.ErrorKind == DatabaseErrorKind.ForeignKeyConstraint`.

### P5. Write a test proving `DeleteBehavior.SetNull` preserves a Course-linked Note when an empty Course is deleted.
Create Course + linked Note, call `await courseSvc.DeleteCourseAsync(course.Id, ct)`, assert `await noteSvc.GetNoteByIdAsync(note.Id, ct)` has `CourseId == null` cleanly.

### P6. Write a test simulating full application restart persistence across two `ServiceProvider` instances.
Session 1 initializes DB path `tempDbPath`, inserts Student/Note/StudyTask, and disposes `session1`; Session 2 builds fresh `ServiceProvider` with the exact same `tempDbPath` and asserts records exist.

### P7. Write a memory-leak test using `WeakReference` and `[MethodImpl(MethodImplOptions.NoInlining)]` after `NavigationService.NavigateTo`.
Call helper navigating `Settings` -> `Dashboard`, return `WeakReference<SettingsViewModel>`, run `GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();`, assert `!weakRef.TryGetTarget(out _)`.

### P8. Write a negative validation test rejecting blank, whitespace-only, and over-limit strings.
Call `ValidateNote(new NoteInput(null, new string('A', 161), "---", false))` and assert errors exist on both `nameof(Note.Title)` and `nameof(Note.Content)`.

### P9. Write an integration test verifying ViewModel deletion when the row was deleted concurrently elsewhere.
Call `vm.RequestDeleteNote(item)`, call `await noteSvc.DeleteNoteAsync(item.Id)` directly behind the scenes, then call `var ok = await vm.ConfirmDeleteAsync()` and assert `!ok && vm.FeedbackTone == SemanticTone.Danger`.

### P10. Write a calendar-boundary `[Theory]` test for `GetMondayOfWeek` across year end.
Verify `2026-12-28`..`2027-01-03` all map to Monday `2026-12-28`, and `2026-12-03` maps to `2026-11-30`.

### P11. Write a test ensuring editing a deleted record throws `InputValidationException`, never `NullReferenceException`.
Pass `id: 999` to `UpdateAssignmentAsync`, `UpdateExamAsync`, `UpdateNoteAsync`, `UpdateTaskAsync` inside `Assert.ThrowsAsync<InputValidationException>(...)`.

### P12. Write a bulk-data latency check seeding `300+` rows cleanly with `Stopwatch` verification.
Add `300` rows using single `AddRange` + `SaveChangesAsync`, measure query call via `Stopwatch.StartNew()`, assert row count and clean sub-threshold completion.

### P13. Write a test proving `MainViewModel.NavigateCommand` toggles `IsSelected` exclusively on one nav item.
Iterate `Enum.GetValues<AppSection>()`, execute `mainVm.NavigateCommand.Execute(section)`, and assert `Assert.Single(mainVm.NavigationItems, i => i.IsSelected)` matches `section`.

### P14. Write an integration test confirming `DashboardViewModel` updates completion % immediately after reopening a StudyTask.
Complete a task (`50%` -> reload -> `75%`), reopen it (`50%`), reload Dashboard and verify exact string match.

### P15. Write an Avalonia Headless test confirming `ViewLocator.Build` returns an error `Border` for unmapped ViewModels.
Instantiate `ViewLocator`, pass an anonymous test `BaseViewModel`, assert returned `Control` is `Border` containing `"Missing View Mapping"`.

---

## Part C: 10 Debugging Scenarios (Including Real Bugs Fixed)

1. **`WeakReference.TryGetTarget` returns `true` even after navigating away (`BUG-08`):** Transient ViewModel implemented `IDisposable`, causing Microsoft root `ServiceProvider` to hold `_disposables` strongly until app exit. **Fix:** Replace `IDisposable` with `BaseViewModel.OnNavigatedFrom()` called by `NavigationService`.
2. **`CanConnectAsync()` / follow-up queries risk `ObjectDisposedException` after helper (`BUG-01`):** `await using var connection = context.Database.GetDbConnection()` prematurely disposed EF Core's owned connection. **Fix:** Remove `await using` from `GetDbConnection()`.
3. **Deleted note still shows green *"Deleted"* toast in concurrent session (`BUG-03`):** ViewModel discarded `bool` from `Delete*Async()`. **Fix:** Check returned `bool` before selecting `ShowSuccess` vs `ShowError`.
4. **Searching `"CSE_3101"` returns `"CSE-3101"` and `"100%"` returns `"100 Points"` (`BUG-04`):** SQLite `LIKE` treated `_` and `%` as wildcards. **Fix:** `BuildContainsLikePattern` + `EF.Functions.Like(..., "\\")`.
5. **Passing Release tests run after C# edit fails because Debug DLL is stale:** Running `dotnet test --no-build` after `dotnet build -c Release` runs old Debug binaries! **Fix:** Always run `dotnet build` matching target config before `--no-build`.
6. **`IsLoading` / filter queries fail silently on rapid typing:** Concurrent queries race when user types quickly. **Fix:** Cancel previous `CancellationTokenSource` before issuing next query and catch `OperationCanceledException` cleanly.
7. **`settings-patterns-dark.png` reveals stale *"no persistence yet"* text (`BUG-09`):** Skia visual check caught outdated subtitle missed during refactoring. **Fix:** Update Settings card copy honestly.
8. **`dotnet format --verify-no-changes` exits non-zero across switch arms (`BUG-06`):** Switch expression formatting drifted across Phase 07/08 files. **Fix:** Run `dotnet format` and audit `git diff --stat`.
9. **Completed StudyTask from yesterday wrongly counted as Overdue:** Checking `DueDate < Today` before `IsCompleted`. **Fix:** Evaluate `if (isCompleted) return Completed;` first inside `ClassifyStudyTaskStatus`.
10. **Settings switches theme, then throws or stays muted on old page instances (`BUG-02`):** Dead transient `SettingsViewModel` stays subscribed to Singleton `ThemeChanged`. **Fix:** Unsubscribe inside `OnNavigatedFrom()`.

---

## Part D: 10 Questions on CampusMate Testing Architecture

1. **Where do all automated tests live?** Inside `/Users/nishan/CampusMate/CampusMate.Tests/` cleanly separated from runtime app assemblies.
2. **What test runner and UI test library does CampusMate use?** `xunit.v3` (`3.2.2`), `xunit.runner.visualstudio` (`3.1.4`), and `Avalonia.Headless.XUnit` (`12.2.0`).
3. **Why is `TestAppBuilder.cs` configured with `UseHeadlessDrawing = false`?** Enabling Skia rendering allows pixel-accurate `CaptureRenderedFrame()` PNG generation (`docs/screenshots/*.png`) instead of null drawing stubs.
4. **How does DI test wiring mirror production startup cleanly?** Every test calls the exact same `ServiceRegistration.ConfigureServices(services, tempDbPath)` production extension method!
5. **Why is `Microsoft.Extensions.Logging.Abstractions` (`10.0.15`) pinned explicitly in `CampusMate.Tests.csproj`?** Prevents transitive `8.0.0` vs EF Core 10 `10.0.15` `MSB3277` version mismatch warnings.
6. **How do async ViewModel search tests stay fast and non-flaky without `Thread.Sleep`?** `CoursesViewModel`, `AssignmentsViewModel`, `ExamsViewModel`, `NotesViewModel`, and `StudyPlannerViewModel` expose `PendingQueryTask` so tests deterministically `await vm.PendingQueryTask`.
7. **How are time-sensitive date rules tested reliably regardless of what day tests run?** Service & ViewModel methods accept optional `DateTime? nowOverride` (`LoadDashboardAsync(simulatedNow)`, `LoadPlannerAsync(dec30)`), eliminating flaky clock races.
8. **How is code formatting enforced across both `.csproj` files?** `dotnet format CampusMate.sln --verify-no-changes`.
9. **Where are headless UI screenshots exported and why?** `docs/screenshots/`, letting automated headless renders double cleanly as visual QA artifacts & user documentation!
10. **Does closing any test delete the user's AppData SQLite file?** Never — `Dispose()` deletes only temporary files matching `${_tempDbPath}*` under `Path.GetTempPath()/CampusMateTests/`.

---

## Part E: 10 Questions on Database Testing

1. **How does CampusMate create a test DB without mocking SQLite?** `IDatabaseInitializer.InitializeAsync()` runs real EF Core migrations + `PRAGMA journal_mode=WAL;` against unique GUID files in OS temp storage.
2. **How are `ForeignKeys = True` rules tested?** Attempting `DeleteCourseAsync` on a course owning an Assignment checks `DatabaseErrorKind.ForeignKeyConstraint` (`Restrict`), while verifying a Course owning only Notes succeeds and sets `Note.CourseId = null` (`SetNull`).
3. **How are SQLite `UNIQUE` indexes verified cleanly?** Re-inserting duplicate `StudentId`, `Email`, `CourseCode`, or `(CourseId, ClassDate)` attendance rows asserts `DatabaseOperationException` with `DatabaseErrorKind.DuplicateRecord`.
4. **How are `CHECK` constraints verified beyond C# validators?** `DatabaseTests` inserts negative `CreditHours` or invalid `EndTime <= StartTime` directly through `DbContext`, proving SQLite itself enforces constraints (`DatabaseErrorKind.ConstraintViolation`).
5. **How is transaction rollback verified?** `DatabaseService.ExecuteInTransactionAsync` throws mid-transaction after adding a valid entity and asserts row count reverted cleanly to `0`.
6. **How do we prove entities persist across restarts rather than staying inside EF ChangeTracker?** Closing/disposing the first `DbContext` (or entire `ServiceProvider` in `QualityAssuranceTests`) and querying via a brand-new `DbContext` / `ServiceProvider`.
7. **What happens during startup if an unwriteable/invalid DB path is configured?** `DatabaseTests.InvalidDatabasePath_ThrowsUserFriendlyDatabaseOperationException` verifies `DatabaseInitializer` sets `LastErrorMessage` and throws clean `DatabaseOperationException` instead of silently hanging or corrupting paths.
8. **Why do migration tests run `InitializeAsync()` twice (`idempotency`)?** Verifying that running `MigrateAsync()` on an already-migrated populated DB completes cleanly (`0` pending migrations) without dropping user records.
9. **How is AppData SQLite cleanliness checked after test runs?** Querying `sqlite3 "$HOME/Library/Application Support/CampusMate/campusmate.db"` verifies `Migrations:2` and `0` rows across all 8 user tables.
10. **What SQLite-specific behavior caught `BUG-04` that LINQ-to-Objects or `InMemory` missed?** SQLite `LIKE` matches `%` and `_` as wildcards natively unless escaped with explicit `ESCAPE '\'`.

---

## Part F: 10 Questions on Test Automation

1. **What CLI command builds cleanly without incremental caches or restore shortcuts?** `dotnet build CampusMate.sln --no-restore --no-incremental` (tested in both Debug and Release).
2. **What CLI command executes all 68 tests cleanly in verbose detail?** `dotnet test CampusMate.sln --no-build --verbosity normal`.
3. **Why run `dotnet test --filter "FullyQualifiedName~..."` during targeted debugging?** Iterates cleanly in `< 2 s` on the isolated failing fixture before re-running the full regression suite.
4. **What does xUnit analyzer warning `xUnit1051` enforce?** Passing `TestContext.Current.CancellationToken` to async calls so hung tests abort gracefully.
5. **How are multi-case boundary tests written concisely without duplicate test methods?** Using `[Theory]` with `[InlineData(...)]` rows (`NavigationServiceTests`, `ViewLocatorAndDiTests`).
6. **What automates NuGet security vulnerability checks?** `dotnet list CampusMate.sln package --vulnerable --include-transitive`.
7. **How can documentation broken-link and balanced-fence checks be automated cleanly?** Using a lightweight Python CI script scanning `README.md` + `docs/*.md` for balanced code blocks and existing relative target paths (`102` Markdown files verified `0` broken links).
8. **How is AXAML accessibility coverage checked systematically in automation?** Inspecting all `38` `.axaml` files to confirm every interactive `<Button>` defines `AutomationProperties.Name` or visible text content (`110/110`).
9. **How can release desktop startup crashes be caught automatically in macOS CI?** Launching the Release binary cleanly for a brief smoke window redirecting stdout/stderr to a log (`LOG_BYTES=0`), then terminating cleanly and confirming zero stray processes.
10. **What belongs strictly in Automated Tests vs Manual Checklists?** Deterministic math, schema constraints, DI lifetimes, navigation states, search/sort rules, and headless pixel captures belong in automation; interactive mouse responsiveness, trackpad scrolling, VoiceOver narration, and OS window lifecycle checks remain in [09_MANUAL_TEST_CHECKLIST.md](./09_MANUAL_TEST_CHECKLIST.md).
