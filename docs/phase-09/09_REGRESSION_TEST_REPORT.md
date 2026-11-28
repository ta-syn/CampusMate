# 09 — Regression Test Report (Phases 01–09)

Following all Phase 09 bug fixes (`BUG-01` through `BUG-09`), the entire `CampusMate.Tests` regression suite executed cleanly on `.NET 10.0` (`osx-arm64`).

---

## 1. Build & Formatting Verification

- `dotnet format CampusMate.sln --verify-no-changes` -> **Clean (`Exit Code 0`)**
- `dotnet build CampusMate.sln` (Debug) -> **`0 Warning(s), 0 Error(s)`**
- `dotnet build CampusMate.sln -c Release --no-restore --no-incremental` -> **`0 Warning(s), 0 Error(s)`**

---

## 2. Complete Regression Results Across All Modules (`68 Tests`)

- **Command:** `dotnet test CampusMate.sln --no-build`
- **Outcome:** **`Passed! - Failed: 0, Passed: 68, Skipped: 0, Total: 68`**

| Suite File | Covered Phases / Scope | Tests | Result |
|---|---|---|---|
| [BaseViewModelTests.cs](../CampusMate.Tests/BaseViewModelTests.cs) | Property change notification baseline | `1` | Passed |
| [NavigationServiceTests.cs](../CampusMate.Tests/NavigationServiceTests.cs) | `AppSection` routing (`10` theories) + error check | `11` | Passed |
| [MainViewModelTests.cs](../CampusMate.Tests/MainViewModelTests.cs) | Sidebar groups, theme button, Profile shortcut | `2` | Passed |
| [ViewLocatorAndDiTests.cs](../CampusMate.Tests/ViewLocatorAndDiTests.cs) | View mapping (`10` theories), fallback UI, DI lifetimes | `13` | Passed |
| [ThemeAndDashboardTests.cs](../CampusMate.Tests/ThemeAndDashboardTests.cs) | Live Theme toggle + 8-KPI live SQLite Dashboard | `3` | Passed |
| [HeadlessUiRenderTests.cs](../CampusMate.Tests/HeadlessUiRenderTests.cs) | Full Skia Light/Dark render, forms, `920×600` resize & PNGs | `1` | Passed |
| [DatabaseTests.cs](../CampusMate.Tests/DatabaseTests.cs) | SQLite path, idempotent migrations, 8-table CRUD, FKs, tx rollback | `6` | Passed |
| [StudentProfileManagementTests.cs](../CampusMate.Tests/StudentProfileManagementTests.cs) | Student CRUD, single-profile guard, duplicate checks, VM confirmation | `4` | Passed |
| [CourseManagementTests.cs](../CampusMate.Tests/CourseManagementTests.cs) | Course CRUD, search, filter, sort, FK deletion restriction | `4` | Passed |
| [ClassRoutineTests.cs](../CampusMate.Tests/ClassRoutineTests.cs) | Overlap formula `newStart < existingEnd && newEnd > existingStart`, grouping | `3` | Passed |
| [AttendanceManagementTests.cs](../CampusMate.Tests/AttendanceManagementTests.cs) | Weighted attendance `(Present / (P+A+L))*100`, duplicate auto-update | `3` | Passed |
| [AssignmentManagementTests.cs](../CampusMate.Tests/AssignmentManagementTests.cs) | Dynamic Overdue vs Submitted, filters, sorts, alerts, VM flows | `3` | Passed |
| [ExamManagementTests.cs](../CampusMate.Tests/ExamManagementTests.cs) | Exam types, upcoming/completed dates, calendar countdowns | `3` | Passed |
| [NotesManagementTests.cs](../CampusMate.Tests/NotesManagementTests.cs) | Note CRUD, `SetNull` preservation, pinning, search, 5 sorts, dirty guard | `2` | Passed |
| [StudyPlannerTests.cs](../CampusMate.Tests/StudyPlannerTests.cs) | Zero-safe completion `%` (Examples A–D), Mon-Sun month/year nav, CRUD | `3` | Passed |
| [QualityAssuranceTests.cs](../CampusMate.Tests/QualityAssuranceTests.cs) | `BUG-01..08` regressions, Unicode/Bengali, E2E restart, 1,095-row perf, negative edits | `6` | Passed |

*(Note: Individual `[Fact]` methods and parameterized `[Theory]` rows across all 16 suites sum cleanly to **`68` passed cases** in `dotnet test --list-tests` and VSTest execution output.)*
