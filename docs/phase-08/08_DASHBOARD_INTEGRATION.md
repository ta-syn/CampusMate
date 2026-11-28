# 08 — Dashboard Integration (Notes & Study Planner)

Phase 08 upgrades the Dashboard ([DashboardService.cs](../CampusMate/Services/DashboardService.cs), [DashboardViewModel.cs](../CampusMate/ViewModels/DashboardViewModel.cs), and [DashboardView.axaml](../CampusMate/Views/Dashboard/DashboardView.axaml)) into an 8-module live SQLite hub integrating Student Profile, Courses, Class Routine, Attendance, Assignments, Exams, Notes, and Study Planner.

> **Rendered UI:** [dashboard-light.png](./screenshots/dashboard-light.png) · [dashboard-dark.png](./screenshots/dashboard-dark.png)

---

## 1. Single-Pass Query Strategy in `DashboardService`

Navigating back to the Dashboard loads `DashboardViewModel` cleanly (`Transient` DI registration) and invokes `IDashboardService.GetDashboardSnapshotAsync`.

In a single async method using short-lived `IDbContextFactory<CampusMateDbContext>` queries (`AsNoTracking`):
- Queries `Students`, `Courses`, `ClassSchedules`, `AttendanceRecords`, `Assignments`, `Exams`, **`Notes`** (with `.Include(n => n.Course)`), and **`StudyTasks`**.
- Converts rows via `ProductivityCalculator`:
  - `NoteSummaryMetrics` (Total, Pinned, Course-linked, Independent, top 5 `RecentNotes`)
  - `StudyPlannerSummaryMetrics` (Total, Pending, Completed, Overdue, Completion %, Weekly progress)
  - `TodayStudyTasks` (all tasks with `DueDate == todayLocal`, incomplete first)
  - `UpcomingStudyTasks` (up to 5 incomplete tasks sorted by `DueDate ?? DateOnly.MaxValue`, then `Priority DESC`)

---

## 2. Upgraded 8-KPI Metric Grid

To accommodate Notes & Study Progress without cramping cards, the Dashboard metric `ItemsControl` expanded cleanly from 3 columns (6 KPIs) to **`UniformGrid Columns="4"`** (8 KPIs):

| Index | Label | Live SQLite Source | Supporting Caption |
|---|---|---|---|
| `0` | Enrolled Courses | `courses.Count` | Sum of credit hours |
| `1` | Today's Classes | `todaysClasses.Count` | Next ongoing/upcoming class or finished state |
| `2` | Overall Attendance | Weighted `%` (`"N/A"` if 0) | Present / Absent / Late breakdown |
| `3` | Pending Assignments | `Pending + InProgress` | Nearest upcoming assignment |
| `4` | Overdue Assignments | `!IsSubmitted && DueDate < Today` | Submitted count of total |
| `5` | Upcoming Exams | `ExamDate >= Today` | Next scheduled exam |
| **`6`** | **Study Notes** | **`noteSummary.TotalCount`** | **`"{Pinned} pinned · {CourseLinked} course notes"`** |
| **`7`** | **Study Progress** | **`studySummary.CompletionPercentageDisplay`** (`N/A` if 0) | **`"{Completed}/{Total} done · {Overdue} overdue"`** |

---

## 3. Two New Dashboard Overview Cards

Below Assignments & Exams on [DashboardView.axaml](../CampusMate/Views/Dashboard/DashboardView.axaml), a 2-column grid adds:

1. **Recent Study Notes:**
   - Displays up to 5 most recently updated notes with Course badge (or `Independent`), optional `Pinned` amber badge, note title, 1-line preview, and timestamp.
   - Empty state: *"No Notes Created"* (`HasNoRecentNotes`).
2. **Study Planner Overview:**
   - Shows overall completion badge (`40%` or `N/A`), themed `ProgressBar` (`Minimum="0" Maximum="100"` bound to `StudyCompletionProgressValue`), Today's tasks section, and Overdue/Upcoming tasks section.
   - Empty state: *"No Study Tasks Added"* (`HasNoStudyOverviewTasks`).

---

## 4. Automatic Refresh Between Modules

Because every page ViewModel (`DashboardViewModel`, `NotesViewModel`, `StudyPlannerViewModel`) is registered as **`Transient`** in [ServiceRegistration.cs](../CampusMate/Infrastructure/ServiceRegistration.cs):
- Creating, pinning, completing, or deleting a Note or Study Task persists straight to SQLite.
- Navigating back to Dashboard instantiates a fresh `DashboardViewModel`, which immediately runs `LoadDashboardAsync()` against SQLite and reflects every change cleanly (`ThemeAndDashboardTests.cs` verifies this live refresh!).
