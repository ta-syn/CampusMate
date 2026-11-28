# 08 — Complete File-by-File Code Explanation (Phase 08 Guide)

Following **Section 19 (Teach Me Everything)**, every key new or modified Phase 08 file is documented below across its path, purpose, classes, methods, properties, dependencies, file connections, line-by-line highlights, and C# / MVVM / Database concepts.

---

## 1. [Note.cs](../CampusMate/Models/Note.cs)
- **Why It Exists & Responsibility:** Domain entity mapping to SQLite's `Notes` table, extended in Phase 08 with persisted pinning.
- **Main Class:** `Note`
- **Important Properties:** `Id` (`int`), `CourseId` (`int?`), `Title`, `Content`, `IsPinned` (`bool`, added in Phase 08), `CreatedAt`, `UpdatedAt`, `Course` navigation property.
- **Dependencies & Connections:** Configured by [NoteConfiguration.cs](../CampusMate/Data/Configurations/NoteConfiguration.cs), persisted via [NoteService.cs](../CampusMate/Services/NoteService.cs), projected to `NoteListItem`.
- **Database Concept:** `int? CourseId` expresses a 0..1 optional foreign key in EF Core.

---

## 2. [NoteConfiguration.cs](../CampusMate/Data/Configurations/NoteConfiguration.cs) & [20261128164359_AddNotePinning.cs](../CampusMate/Data/Migrations/20261128164359_AddNotePinning.cs)
- **Why They Exist & Responsibility:** Configure SQLite constraints/indexes cleanly in Fluent API and add `IsPinned` non-destructively via migration `AddNotePinning`.
- **Important Code Line-by-Line:**
  ```csharp
  builder.Property(n => n.IsPinned).IsRequired().HasDefaultValue(false);
  builder.HasIndex(n => new { n.IsPinned, n.UpdatedAt });
  ```
  Line 1 ensures existing and new rows default to unpinned (`false` / `0`); Line 2 creates composite index `IX_Notes_IsPinned_UpdatedAt` for instant Pinned Showcase and Recently Updated reads.

---

## 3. [ProductivityModels.cs](../CampusMate/Models/ProductivityModels.cs)
- **Why It Exists & Responsibility:** Defines immutable inputs, filter/sort enums, formatted UI row DTOs, weekly calendar columns, and dashboard summary records without polluting DB entities.
- **Main Types:** `NoteInput`, `StudyTaskInput`, `NotePinFilter`, `NoteSortOption`, `StudyTaskStatusState`, `StudyTaskFilterOption`, `StudyTaskSortOption`, `NoteListItem`, `NoteSummaryMetrics`, `StudyTaskListItem`, `StudyPlannerDayColumn`, `StudyPlannerSummaryMetrics`.
- **C# Concept:** `public sealed record` provides concise immutable DTOs with value-based equality.

---

## 4. [ProductivityCalculator.cs](../CampusMate/Services/ProductivityCalculator.cs)
- **Why It Exists & Responsibility:** Single pure calculation engine shared across Study Planner UI, Notes Showcase, and Dashboard cards so zero formulas are duplicated.
- **Important Methods:**
  - `CalculateCompletionPercentage(completedCount, totalCount)` — Guards `totalCount <= 0` returning `null`, else `Math.Round((double)completedCount / totalCount * 100.0, 2)`.
  - `FormatPercentage(percentage)` — Returns `"N/A"` on `null`, `"70%"` / `"25%"` using invariant formatting.
  - `ClassifyStudyTaskStatus(dueDate, isCompleted, todayLocal)` — Checks `isCompleted` first (`Completed`), then overdue (`dueDate < todayLocal`), then today (`Due Today`), else `Pending`.
  - `GetMondayOfWeek(referenceDate)` — Uses `((int)referenceDate.DayOfWeek + 6) % 7` so Sunday (`0`) maps cleanly back 6 days to Monday.
  - `BuildWeeklyPlannerDays(...)` — Uses `GroupBy(t => t.DueDate!.Value)` dictionary lookup in $O(N)$ time.
  - `SummarizeStudyTasks(...)` & `SummarizeNotes(...)`.

---

## 5. [AcademicValidators.cs](../CampusMate/Services/AcademicValidators.cs)
- **Why It Exists & Responsibility:** Central input validation and trimming normalization shared identically by UI ViewModels and DB services.
- **Important Methods:** `ValidateNote`, `NormalizeNote`, `ValidateStudyTask`, `NormalizeStudyTask`.
- **Important Constants:** `NoteTitleMaxLength = 160`, `NoteContentMaxLength = 10000`, `StudyTaskTitleMaxLength = 160`, `StudyTaskDescriptionMaxLength = 1000`.
- **C# Concept:** Returning `IReadOnlyDictionary<string, string>` keyed by property name (`Title`, `Content`, `CourseId`) maps cleanly into inline `FormField.ErrorMessage`.

---

## 6. [INoteService.cs](../CampusMate/Services/INoteService.cs) & [NoteService.cs](../CampusMate/Services/NoteService.cs)
- **Why They Exist & Responsibility:** Execute all asynchronous SQLite CRUD, pinning, filtering, SQL `LIKE` search, and sorting for `Note`.
- **Important Methods:** `GetNotesAsync(searchText, courseFilter, pinFilter, sortBy)`, `GetNoteByIdAsync`, `GetNotesOverviewAsync`, `CreateNoteAsync`, `UpdateNoteAsync`, `SetNotePinnedAsync`, `DeleteNoteAsync`.
- **Line-by-Line Connection:** Short-lived `await using var context = await _contextFactory.CreateDbContextAsync()` ensures thread-safe Avalonia queries without long-lived `DbContext` leaks; exceptions translate safely via `DatabaseErrorTranslator`.

---

## 7. [IStudyPlannerService.cs](../CampusMate/Services/IStudyPlannerService.cs) & [StudyPlannerService.cs](../CampusMate/Services/StudyPlannerService.cs)
- **Why They Exist & Responsibility:** Execute asynchronous SQLite CRUD, status projection, completion state toggling (`SetTaskCompletionAsync`), filtering, and sorting for `StudyTask`.
- **Important Methods:** `GetTasksAsync`, `GetTaskByIdAsync`, `GetPlannerOverviewAsync`, `CreateTaskAsync`, `UpdateTaskAsync`, `SetTaskCompletionAsync`, `DeleteTaskAsync`.

---

## 8. [NotesViewModel.cs](../CampusMate/ViewModels/NotesViewModel.cs) & [NotesView.axaml](../CampusMate/Views/Notes/NotesView.axaml)
- **Why They Exist & Responsibility:** Manage Notes workspace state, KPIs, course/pin filters, search cancellation, inline Reader (`SelectedNoteReader`), Note Editor, dirty-edit confirmation (`_pendingDiscardAction`), and Delete confirmation.
- **Important Commands:** `RefreshCommand`, `BeginCreateNoteCommand`, `ReadNoteCommand`, `BeginEditNoteCommand`, `TogglePinCommand`, `SaveNoteCommand`, `CancelEditorCommand`, `ConfirmDiscardCommand`, `RequestDeleteNoteCommand`, `ConfirmDeleteCommand`, `ClearFiltersCommand`.

---

## 9. [StudyPlannerViewModel.cs](../CampusMate/ViewModels/StudyPlannerViewModel.cs) & [StudyPlannerView.axaml](../CampusMate/Views/StudyPlanner/StudyPlannerView.axaml)
- **Why They Exist & Responsibility:** Orchestrate Daily planning (`TodayTasks`, `OverdueAndUpcomingTasks`), Monday–Sunday Weekly planning (`WeeklyDays`, `SelectedDayTasks`, `PreviousWeekCommand`, `NextWeekCommand`, `CurrentWeekCommand`), Complete/Reopen toggles, KPI progress bar, and CRUD form state.

---

## 10. [DashboardService.cs](../CampusMate/Services/DashboardService.cs), [DashboardViewModel.cs](../CampusMate/ViewModels/DashboardViewModel.cs) & [DashboardView.axaml](../CampusMate/Views/Dashboard/DashboardView.axaml)
- **Why They Exist & Responsibility:** Aggregate all 8 SQLite tables into one `DashboardSummarySnapshot`, rendering `8` KPI cards (`UniformGrid Columns="4"`), Recent Study Notes, Study Planner Overview + `ProgressBar`, and live refreshes when returning from Notes or Study Planner.
