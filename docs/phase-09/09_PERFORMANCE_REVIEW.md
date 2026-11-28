# 09 — Performance & Resource Review

Measures CampusMate responsiveness and memory lifecycle hygiene on realistic large student datasets and across repeated route navigation.

---

## 1. Real Large-Dataset Measurement (`1,095+` Seeded Rows)

In [QualityAssuranceTests.LargeDatasetPerformance_HandlesOverOneThousandRecordsPromptly](../CampusMate.Tests/QualityAssuranceTests.cs):
- **Dataset Seeded into Isolated SQLite:** `15` courses, `250` attendance logs, `150` assignments, `80` exams, `300` notes (`10` pinned), and `300` study tasks (`1,095` total rows across 6 active tables).
- **Measured Execution:**
  - Filtering `300` notes with SQL `LIKE "Indexing"` (`NoteService.GetNotesAsync`) AND computing the full 8-table `DashboardService.GetDashboardSnapshotAsync` snapshot both completed well below the `2,000 ms` guardrail — **total end-to-end test execution (migrations + seeding 1,095 rows + search query + full 8-table Dashboard snapshot + verification) completed in `~1 s` (`1,000 ms` rounded VSTest duration)** in Release mode.

---

## 2. Resource & Memory Improvements Implemented in Phase 09

1. **`BUG-02` & `BUG-08` Fixed Memory Retention:**
   - Added `BaseViewModel.OnNavigatedFrom()` called cleanly by [NavigationService.cs](../CampusMate/Services/NavigationService.cs).
   - Unsubscribes `SettingsViewModel` from singleton `IThemeService.ThemeChanged` on leave AND cancels/disposes `CancellationTokenSource` across 6 filter/search ViewModels (`Courses`, `Attendance`, `Assignments`, `Exams`, `Notes`, `StudyPlanner`).
   - Avoided `IDisposable` on root-DI transient ViewModels so Microsoft DI's root `_disposables` list never keeps old visited pages pinned in memory (`WeakReference.TryGetTarget` verified `false` after GC!).
2. **`BUG-01` Fixed `DbConnection` Disposal Ownership:**
   - Removed incorrect `await using` around `context.Database.GetDbConnection()`.
3. **EF Core Read Optimization Already Verified:**
   - Read paths consistently use `.AsNoTracking()`, eager `.Include(...)`, and in-memory `GroupBy` dictionary lookups (`AttendanceCalculator`, `ProductivityCalculator`) avoiding N+1 queries.

---

## 3. Remaining Scalability Note
Current dataset sizes for an individual student (hundreds to low thousands of rows) render without pagination in single-screen lists. Should CampusMate later support multi-year archives of `10,000+` notes/tasks per user, adding UI virtualization / keyset pagination cleanly extends `NoteService` and `StudyPlannerService` without schema changes.
