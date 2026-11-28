# 07 — Testing & Verification Report (Assignments, Exams & Dashboard)

This report presents the automated build, test, Skia headless screenshot, live macOS launch, and manual Section 19 verification summary for **Phase 07**.

---

## 1. Build & Automated Test Summary

- **Debug & Release Builds (`dotnet build CampusMate.sln`):** **`0 Warning(s), 0 Error(s)`**
- **Automated Test Suite (`dotnet test CampusMate.sln`):** **`57 Passed, 0 Failed, 0 Skipped`** (`CampusMate.Tests.dll`, `.NET 10.0`):
  - **31 Tests** (Phases 01–03 UI shell, navigation, DI, ViewLocator, Skia rendering)
  - **6 Tests** (Phase 04 [DatabaseTests.cs](../CampusMate.Tests/DatabaseTests.cs))
  - **8 Tests** (Phase 05 [StudentProfileManagementTests.cs](../CampusMate.Tests/StudentProfileManagementTests.cs) & [CourseManagementTests.cs](../CampusMate.Tests/CourseManagementTests.cs))
  - **6 Tests** (Phase 06 [ClassRoutineTests.cs](../CampusMate.Tests/ClassRoutineTests.cs) & [AttendanceManagementTests.cs](../CampusMate.Tests/AttendanceManagementTests.cs))
  - **3 New Assignment Tests** ([AssignmentManagementTests.cs](../CampusMate.Tests/AssignmentManagementTests.cs)) — CRUD, validation (including allowing past due dates & rejecting manual `Overdue`), calculated Overdue preservation of `Pending`/`InProgress`, excluding `Submitted` from overdue counts, search/status/priority/course filters, sorting, `DbContext` persistence, quick-submit, detail card toggle, alerts, and confirmation delete.
  - **3 New Exam Tests** ([ExamManagementTests.cs](../CampusMate.Tests/ExamManagementTests.cs)) — calendar-day countdowns (`Exam today`, `Exam tomorrow`, `Exam in 3 days`, `Exam in 7 days`, `Exam date passed`), upcoming vs completed separation, chronological sorting, CRUD, search/type/course filters, `DbContext` persistence, validation, and VM delete confirmation.
  - **Updated Live Dashboard Integration Tests** ([ThemeAndDashboardTests.cs](../CampusMate.Tests/ThemeAndDashboardTests.cs)) — verifies all 6 live KPI cards, empty states, excluding submitted past-due assignments from overdue count, excluding past exams from `UpcomingExams`, active reminders, and dashboard refresh after deletion.

---

## 2. Visual Verification & Fixes Caught ([HeadlessUiRenderTests.cs](../CampusMate.Tests/HeadlessUiRenderTests.cs))

Rendered isolated temp-SQLite data across Light & Dark themes and inspected generated PNGs:
- [assignments-light.png](./screenshots/assignments-light.png) · [assignment-form-light.png](./screenshots/assignment-form-light.png) · [assignments-dark.png](./screenshots/assignments-dark.png)
- [exams-light.png](./screenshots/exams-light.png) · [exam-form-light.png](./screenshots/exam-form-light.png) · [exams-dark.png](./screenshots/exams-dark.png)
- [dashboard-light.png](./screenshots/dashboard-light.png) · [dashboard-dark.png](./screenshots/dashboard-dark.png)

**UI Bug Caught & Fixed During Visual Inspection:**
- In the first render of `AssignmentsView` and `ExamsView`, 6 filter/sort controls in a single horizontal row truncated `"Sort: Due Date"`, `"Sort: Nearest First"`, and `"All Exam Types"`. Splitting the discovery bar into 2 rows (Row 1: Search + Sort + Clear; Row 2: 3 equal filter dropdowns) removed all text clipping.

---

## 3. Verification Classification Table (Honest Section 19 Status)

| Feature Area | Implemented | Build Verified | Automated Test Verified | Headless Skia Visual Verified | Manual Interactive Window Click Verified |
|---|---|---|---|---|---|
| Assignment CRUD, Overdue Logic, Search, Filters, Sort & Details | Yes | Yes | Yes | Yes | Pending user hands-on click-through |
| Exam CRUD, Calendar Countdown, Upcoming/Completed Split & Discovery | Yes | Yes | Yes | Yes | Pending user hands-on click-through |
| Dashboard 6-KPI Live Snapshot & Non-Mutating Alerts | Yes | Yes | Yes | Yes | Pending user hands-on click-through |
| Clean User App-Data DB Isolation (`0` test pollution) | Yes | — | Yes | Yes | Checked via `sqlite3` |
