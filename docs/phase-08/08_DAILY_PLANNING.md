# 08 — Daily Planning Explained

Daily planning in CampusMate groups study goals cleanly around the student's **local calendar day** (`todayLocal`), ensuring overdue carry-overs, today's action list, and selected-day inspections remain accurate without timezone drift.

---

## 1. Local Calendar Date Normalization

All date comparisons use local `DateOnly` via `AcademicDeadlinesCalculator.NormalizeToLocalDate`:

- When `StudyTask.DueDate` is saved via `StudyPlannerService.CreateTaskAsync` or `UpdateTaskAsync`, the chosen `DateOnly` is stored as midnight `dueDate.ToDateTime(TimeOnly.MinValue)` (`Kind == Unspecified`).
- On read, `NormalizeToLocalDate` converts any `DateTimeKind.Utc` values via `.ToLocalTime()` first before extracting `DateOnly`.
- Comparing `DueDate.Value == todayLocal` or `< todayLocal` therefore compares pure calendar days cleanly (`Nov 28` vs `Nov 27`) with zero hour/minute bugs.

---

## 2. Three Daily Sections in `StudyPlannerView`

| Section | Backing Collection | Inclusion Rule | Ordering |
|---|---|---|---|
| **Tasks Scheduled For `<SelectedDay>`** | `SelectedDayTasks` | `t.DueDate == _selectedDayDate` (updated live when clicking any day card in the Weekly planner) | From Weekly day column (`IsCompleted`, `Priority DESC`, `Title ASC`) |
| **Today's Study Tasks** | `TodayTasks` | `t.DueDate == todayLocal` | `IsCompleted` (incomplete first) -> `Priority DESC` -> `Title ASC` |
| **Overdue & Upcoming Tasks** | `OverdueAndUpcomingTasks` | `!t.IsCompleted && (!t.DueDate.HasValue || t.DueDate.Value != todayLocal)` (includes overdue carry-overs, future tasks, and undated backlog) | `DueDate ?? DateOnly.MaxValue` -> `Priority DESC` -> `Title ASC` |

Notice how **Today's Study Tasks** keeps completed tasks visible underneath incomplete tasks for the same day rather than deleting them from today's view: a student checking off a morning task can still see their finished daily achievement (`Completed` badge) right below pending items.

---

## 3. Undated Tasks Are First-Class Study Items

A `StudyTask` with `DueDate == null`:
- Renders `DueDateDisplay = "No due date"`.
- Is **never** falsely classified as `Overdue` (`IsOverdue` requires `dueDate.HasValue && dueDate < todayLocal`).
- Surfaces in `OverdueAndUpcomingTasks` (at the end of dated tasks using `DateOnly.MaxValue`) and in `FilteredTasks`, and contributes honestly to overall `TotalCount`, `PendingCount`, `CompletedCount`, and `CompletionPercentage`.
- In `StudyTaskForm`, clicking **Clear Date** sets `DueDateInput = null`, allowing effortless conversion between scheduled and unscheduled goals.
