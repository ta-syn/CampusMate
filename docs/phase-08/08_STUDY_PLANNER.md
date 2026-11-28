# 08 — Study Planner Architecture

The **Study Planner** module replaces static goal checklists with a live SQLite-backed daily and Monday–Sunday weekly task planner (`StudyTask`), supporting priorities, optional due dates, instant Complete/Reopen toggling, computed overdue evaluation, search, filtering, and sorting.

> **Rendered UI:** [study-planner-light.png](./screenshots/study-planner-light.png) · [study-task-form-light.png](./screenshots/study-task-form-light.png) · [study-planner-dark.png](./screenshots/study-planner-dark.png)

---

## 1. Domain Model & Database Rules

In [StudyTask.cs](../CampusMate/Models/StudyTask.cs) and [StudyTaskConfiguration.cs](../CampusMate/Data/Configurations/StudyTaskConfiguration.cs):

- **Table:** `StudyTasks` (independent table; no `CourseId` foreign key required, allowing broad academic, revision, and life-management study goals).
- **Columns:**
  - `Id` (`int` PK)
  - `Title` (`string`, required, max `160` characters)
  - `Description` (`string?`, optional, max `1000` characters)
  - `DueDate` (`DateTime?`, nullable — tasks without a date are valid unscheduled study items)
  - `Priority` (`TaskPriority`: `Low`, `Medium`, `High` stored via `.HasConversion<string>()`)
  - `IsCompleted` (`bool`, default `false`)
  - `CreatedAt` / `UpdatedAt` (UTC `DateTime` timestamps)

---

## 2. Dynamic Status Evaluation (`Pending` / `Overdue` / `Completed`)

Just like `Assignment` status in Phase 07, **"Overdue" is never overwritten into the database**. Instead, [ProductivityCalculator.cs](../CampusMate/Services/ProductivityCalculator.cs) computes `StudyTaskStatusState` on read using local calendar `DateOnly`:

1. If `IsCompleted == true` -> **`Completed`** (badge: `"Completed"`, `SemanticTone.Success`). Completed tasks are **never** treated as overdue even when their `DueDate` was in the past.
2. Else if `DueDate.HasValue && DueDate.Value < todayLocal` -> **`Overdue`** (badge: `"Overdue · X days"`, `SemanticTone.Danger`).
3. Else if `DueDate.HasValue && DueDate.Value == todayLocal` -> **`Pending`** (badge: `"Due Today"`, `SemanticTone.Warning`).
4. Else -> **`Pending`** (badge: `"Pending"`, `SemanticTone.Primary`).

---

## 3. Complete / Reopen Lifecycle

In [StudyPlannerViewModel.cs](../CampusMate/ViewModels/StudyPlannerViewModel.cs):

- Each [StudyTaskCard](../CampusMate/Views/Components/StudyTaskCard.axaml) shows either **Complete** (for incomplete tasks) or **Reopen** (for completed tasks).
- Clicking the button calls `StudyPlannerService.SetTaskCompletionAsync(item.Id, !item.IsCompleted)`:
  - Persists `IsCompleted` and `UpdatedAt = DateTime.UtcNow` directly in SQLite.
  - Reloads KPI counters (`Total`, `Pending`, `Completed`, `Overdue`, `Completion %`), the `ProgressBar`, Weekly column counts (`completed/total done`), Daily panels, and filtered task list immediately.

---

## 4. Search, Filter & Five Sort Options

`IStudyPlannerService.GetTasksAsync` supports combining all three filters at once:
- **Search (`searchText`):** SQLite `EF.Functions.Like` across `Title` and nullable `Description`.
- **Status (`StudyTaskFilterOption`):** `All`, `Pending` (`!IsCompleted`), `Completed` (`IsCompleted`), `Overdue` (`IsOverdue`).
- **Priority (`TaskPriority?`):** `null` (All) or `Low`, `Medium`, `High`.
- **Sort (`StudyTaskSortOption`):**
  - `DueDate` (default: incomplete first -> earliest date -> undated `DateOnly.MaxValue` -> priority DESC -> title A–Z)
  - `Priority` (incomplete first -> High to Low -> earliest date)
  - `RecentlyUpdated` (`UpdatedAt DESC`)
  - `RecentlyCreated` (`CreatedAt DESC`)
  - `Title` (`Title A–Z` `OrdinalIgnoreCase`)
