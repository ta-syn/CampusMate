# 09 — Learning Notes: Software Testing & QA (All 25 Section 17 Topics)

Every QA and software testing concept from **Section 17** explained clearly with real examples straight from **CampusMate**.

---

## 1. What is Software Testing?
Executing a program or component intentionally to check whether actual behavior matches expected requirements and to uncover defects.
- *CampusMate Example:* Running `dotnet test CampusMate.sln` (`68` tests checking formulas, SQLite constraints, UI renders, and crashes).

## 2. What is Quality Assurance (QA)?
The proactive engineering process spanning architecture, coding conventions, validation design, static analysis, automated gates, and documentation that prevents defects from reaching users.
- *CampusMate Example:* Designing shared `AcademicValidators`, forcing `ForeignKeys = True`, and enforcing `dotnet format --verify-no-changes`.

## 3. What is the difference between QA and QC?
**QA (Quality Assurance)** is process-oriented (*preventing* defects through design rules, code review, DI hygiene), whereas **QC (Quality Control)** is product-oriented (*detecting* defects in finished code through tests, Skia pixel audits, and manual inspection).

## 4. What is Unit Testing?
Testing a small, isolated unit of logic (like a static calculator or validator) in milliseconds without databases, UI threads, or files.
- *CampusMate Example:* [StudyPlannerTests.cs](../CampusMate.Tests/StudyPlannerTests.cs) asserting `ProductivityCalculator.CalculateCompletionPercentage(7, 10) == 70.0`.

## 5. What is Integration Testing?
Verifying that multiple layers (`ViewModel -> Service -> EF Core -> SQLite`) collaborate accurately across boundaries.
- *CampusMate Example:* [NotesManagementTests.cs](../CampusMate.Tests/NotesManagementTests.cs) saving via `NoteService` and reading back through a separate `DbContext`.

## 6. What is UI Testing?
Verifying rendered XAML Views, `DataContext` bindings, themes, resizing, dialogs, and user interactions.
- *CampusMate Example:* [HeadlessUiRenderTests.cs](../CampusMate.Tests/HeadlessUiRenderTests.cs) capturing Skia PNGs across Light/Dark themes and `920 × 600` minimum sizes.

## 7. What is End-to-End (E2E) Testing?
Testing a realistic multi-step user journey across the entire system from start to persistence after restart.
- *CampusMate Example:* `EndToEndStudentSemesterWorkflow_SurvivesFullContainerRestartWithoutDataLoss` creating Profile -> Courses -> Routine -> Attendance -> Assignments -> Exams -> Notes -> StudyTasks -> disposing the entire `ServiceProvider` -> restarting Session 2 and asserting live Dashboard metrics match!

## 8. What is Regression Testing?
Re-running the full existing test suite after any edit or bug fix to prove working features did not break accidentally.
- *CampusMate Example:* Re-running all 68 tests after refactoring `NavigationService` and `DatabaseInitializer`.

## 9. What is a Test Case?
A specific executable check with clear inputs, preconditions, action steps, and expected assertion output (`CalculateCompletionPercentage(0, 0) == null`).

## 10. What is a Test Scenario?
A high-level user story or condition to test (e.g., *"Verify deleting a Course preserves linked Notes while blocking deletion if Exams still exist"*).

## 11. What is an Assertion?
A boolean verification statement (`Assert.Equal`, `Assert.ThrowsAsync`, `Assert.False`) that fails the test immediately if reality differs from expectation.

## 12. What is a Mock (and When Not to Overuse It)?
A lightweight test double replacing a real dependency cleanly (`ThemeService(mode => applied = mode)` callback). Unlike DB repositories, SQLite queries should **not** be mocked away with fake arrays when SQL translation matters!

## 13. What is a Test Fixture?
Shared setup and teardown scaffolding giving each test a repeatable clean environment — e.g. `IDisposable` constructors creating unique temp `.db` paths and deleting `.db/.db-wal/.db-shm` in `Dispose()`.

## 14. What is Test Isolation?
Guaranteeing each test runs independently of other tests in any execution order — implemented in CampusMate via per-test GUID temp SQLite paths and `[Collection("AvaloniaUiState")]` serialization where global `Application.Current` is shared.

## 15. What is a Test Database?
A dedicated temporary database (`Path.GetTempPath()/CampusMateTests/*.db`) created solely for test runs so `~/Library/Application Support/CampusMate/campusmate.db` retains `0` test rows.

## 16. What is Edge Case Testing?
Testing unusual, non-average inputs that break naive code (`"100%"` search, `"নিশান রহমান"` Bengali text, `"---..."` punctuation-only note content, or deleting an already-deleted item).

## 17. What is Boundary Value Analysis (BVA)?
Testing values right on and immediately past limits:
- `Course.CreditHours`: `0` (invalid) vs `0.5` (valid) vs `10.0` (valid) vs `10.1` (invalid).
- `Note.Title`: `160` characters (valid) vs `161` characters (invalid).
- Week transitions: Dec 28, 2026 .. Jan 3, 2027 crossing month & year boundaries.

## 18. What is Negative Testing?
Supplying invalid inputs intentionally (blank titles, `EndTime <= StartTime`, missing course ID `99999`, malformed email `"bad-email"`) to prove the app rejects them gracefully instead of crashing or corrupting SQLite.

## 19. What is a Bug Report?
A structured defect record containing Bug ID, Severity, Affected File(s), Reproduction / Root Cause, Minimal Fix, and Verification Evidence (see [09_BUG_FIX_LOG.md](./09_BUG_FIX_LOG.md)).

## 20. What is Root Cause Analysis (RCA)?
Tracing past symptoms down to *why* something broke — e.g. discovering `BUG-08` wasn't just a missing `-= OnThemeChanged`, it was also Microsoft root DI pinning any Transient class implementing `IDisposable`!

## 21. What is Code Coverage?
Measuring which methods, branches, and exception paths automated tests exercise (`coverlet.collector` is included in `CampusMate.Tests.csproj`). High coverage is meaningful only paired with strong assertions.

## 22. What does a Failed Test Mean?
Either a real bug exists in production code (`BUG-08` caught by our WeakReference test!) or the test setup/assumption drifted (`dotnet test --no-build` reading stale Debug binaries). Either way, investigate the failure honestly — **never delete assertions just to turn builds green**.

## 23. Why can a Successful Build Still Contain Bugs?
`dotnet build` checks only syntax, types, and references (`CSC` + XAML compiler). Logic errors (`2 / 8 == 0` integer division), missing `-=` unsubscriptions, SQLite FK errors, `LIKE` wildcards, and clipped UI buttons compile with **0 errors and 0 warnings**!

## 24. Why Test Real SQLite Instead of EF Core `InMemory`?
`Microsoft.EntityFrameworkCore.InMemory` is NOT a relational database: it ignores `CHECK` constraints, `UNIQUE` constraints, `DeleteBehavior.Restrict`/`SetNull`, SQLite `LIKE` wildcard matching (`ESCAPE '\'`), and migrations! Real temp SQLite files catch genuine DB bugs cleanly.

## 25. What is a Regression Test?
A targeted automated test written specifically around a fixed defect (`Bug01_And_Bug02...`, `Bug03_And_Bug04...`) so that bug can never silently return in future phases (`Phase 10+`).
