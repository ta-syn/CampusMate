# 08 — MVVM Data Flow (Views -> ViewModels -> Services -> SQLite)

CampusMate enforces strict separation between Avalonia XAML presentation, reactive ViewModel state, asynchronous business services, and EF Core SQLite queries.

---

## 1. End-to-End Sequence Diagrams

### A. Saving or Updating a Note (`NotesViewModel` -> `NoteService` -> SQLite)

```mermaid
sequenceDiagram
    actor Student
    participant Editor as NoteEditor.axaml
    participant VM as NotesViewModel
    participant Val as AcademicValidators
    participant Svc as NoteService
    participant DB as SQLite (CampusMateDbContext)

    Student->>Editor: Edits Title / Content / Course / Pin
    Editor->>VM: Updates TitleInput, ContentInput, IsPinnedInput (TwoWay)
    Student->>Editor: Clicks Save Note
    Editor->>VM: Invokes SaveNoteCommand -> SaveNoteAsync()
    VM->>Val: ValidateNote(NoteInput)
    alt Validation fails
        Val-->>VM: Dictionary of field errors
        VM-->>Editor: Binds TitleError / ContentError / FeedbackMessage
    else Validation passes
        VM->>Svc: CreateNoteAsync / UpdateNoteAsync(NoteInput)
        Svc->>DB: EnsureOptionalCourseExistsAsync + SaveChangesAsync
        DB-->>Svc: Saved Note entity
        Svc-->>VM: Returns Note
        VM->>Svc: GetNotesOverviewAsync() + GetNotesAsync(activeFilters)
        Svc-->>VM: Updated metrics & filtered list
        VM-->>Editor: Closes editor & updates PinnedNotes + FilteredNotes
    end
```

### B. Clicking Complete / Reopen on a Study Task (`StudyPlannerViewModel`)

```mermaid
sequenceDiagram
    actor Student
    participant Card as StudyTaskCard.axaml
    participant VM as StudyPlannerViewModel
    participant Svc as StudyPlannerService
    participant Calc as ProductivityCalculator
    participant DB as SQLite

    Student->>Card: Clicks Complete / Reopen button
    Card->>VM: ToggleCompletionCommand(CommandItem)
    VM->>Svc: SetTaskCompletionAsync(id, !item.IsCompleted)
    Svc->>DB: Loads StudyTask -> flips IsCompleted + UpdatedAt -> SaveChangesAsync
    VM->>Svc: GetPlannerOverviewAsync(weekStartMonday)
    Svc->>DB: Queries StudyTasks AsNoTracking
    Svc->>Calc: SummarizeStudyTasks + ToStudyTaskListItem
    Calc-->>Svc: Updated completion % + overdue counts
    VM->>Calc: BuildWeeklyPlannerDays(...)
    VM-->>Card: Weekly columns, TodayTasks, KPI cards & ProgressBar refresh
```

---

## 2. Debounced / Cancellation-Safe Search Queries

Both `NotesViewModel` and `StudyPlannerViewModel` trigger `LoadFilteredNotesAsync` / `LoadFilteredTasksAsync` whenever `SearchText`, course/status/priority filters, or sort selections change.

Each filter change executes `TriggerQueryReload()`:
1. Cancels and disposes the previous `_queryCts` (`CancellationTokenSource`).
2. Creates a fresh token and assigns `PendingQueryTask` so headless/async UI tests can deterministically `await vm.PendingQueryTask` without flaky `Thread.Sleep` timing.
3. Wraps the service call cleanly so an outdated `OperationCanceledException` from rapid keystrokes never overwrites newer search results.

---

## 3. Dependency Injection Lifetimes

In [ServiceRegistration.cs](../CampusMate/Infrastructure/ServiceRegistration.cs):
- **Singletons (shared app lifetime):** `IDatabasePathProvider`, `IDbContextFactory<CampusMateDbContext>`, `INoteService`, `IStudyPlannerService`, `IDashboardService`, `IAppInfoService`, `IThemeService`, `INavigationService`, `MainViewModel`.
- **Transients (fresh instance per route navigation):** `NotesViewModel`, `StudyPlannerViewModel`, `DashboardViewModel`, plus all other page ViewModels.
- Using `Transient` guarantees that navigating from `Notes` or `StudyPlanner` back to `Dashboard` instantiates a clean `DashboardViewModel` which automatically queries SQLite with zero stale in-memory caches.
