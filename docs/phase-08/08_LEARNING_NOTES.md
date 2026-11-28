# 08 — Learning Notes: Notes, Study Planner & Core Concepts (Section 19 Guide)

This complete study guide teaches every Phase 08 domain and technical concept from **Section 19** using real C#, XAML, LINQ, and SQLite code inside CampusMate.

---

## Part 1: Notes Management Concepts

1. **What is a `Note` entity?**
   A C# class ([Note.cs](../CampusMate/Models/Note.cs)) mapped by EF Core to SQLite's `Notes` table holding `Id`, optional `CourseId`, `Title`, `Content`, `IsPinned`, `CreatedAt`, and `UpdatedAt`.
2. **How does Note CRUD work?**
   [NoteService.cs](../CampusMate/Services/NoteService.cs) opens a short-lived `DbContext` via `IDbContextFactory` for **C**reate (`context.Notes.Add`), **R**ead (`AsNoTracking().Include(n => n.Course)`), **U**pdate (`existing.Title = ...; existing.UpdatedAt = DateTime.UtcNow;`), and **D**elete (`context.Notes.Remove`), saving changes with `await context.SaveChangesAsync()`.
3. **How is Note content stored?**
   As clean UTF-8 plain text (`max 10,000 chars`) in SQLite supporting readable Markdown-style headings and bullets (`# Heading`, `- Bullet`), edited in [NoteEditor.axaml](../CampusMate/Views/Components/NoteEditor.axaml) using `.TrimEnd()` so nested indentation survives cleanly.
4. **What is course-wise vs independent organization?**
   Because `Note.CourseId` is nullable (`int?` + `DeleteBehavior.SetNull`), users filter by **All Courses** (`null`), **Independent Notes** (`0` -> `CourseId == null`), or a specific course ID, and deleting a course never deletes personal notes.
5. **What is SQLite pinning?**
   `IsPinned` is stored directly in SQLite (via additive migration `AddNotePinning`) and toggled via `SetNotePinnedAsync`, surfacing pinned notes in both the dedicated **Pinned Study Notes** card and KPI summary.
6. **How does text search work?**
   `NoteService.GetNotesAsync` wraps the trimmed keyword as `%term%` using `EF.Functions.Like` across `Title`, `Content`, `Course.CourseCode`, and `Course.CourseName`.
7. **How does sorting work?**
   Five predictable `NoteSortOption` modes (`RecentlyUpdated`, `RecentlyCreated`, `OldestFirst`, `TitleAsc`, `TitleDesc`) with secondary tie-breakers (`UpdatedAt`, `Id`) and `StringComparer.OrdinalIgnoreCase` for A–Z alphabetical consistency.
8. **How are `CreatedAt` and `UpdatedAt` used?**
   Both initialize to `DateTime.UtcNow` on create; edits & pin changes preserve `CreatedAt` permanently while updating only `UpdatedAt` so sort-by-recency stays truthful.

---

## Part 2: Study Planner Concepts

1. **What is a `StudyTask`?**
   An independent goal record ([StudyTask.cs](../CampusMate/Models/StudyTask.cs)) with optional `DueDate`, `Description`, `Priority` (`Low`/`Medium`/`High`), `IsCompleted`, and timestamps.
2. **What is task priority?**
   Reuses `TaskPriority` (`Low`, `Medium`, `High`) stored as human-readable text in SQLite (`"High"`), validated via `Enum.IsDefined`, filterable in `StudyPlannerView`, and shown with both dot/tone badge and text label.
3. **What is task completion?**
   Clicking Complete/Reopen calls `SetTaskCompletionAsync(id, !item.IsCompleted)`, flipping `IsCompleted` in SQLite and immediately refreshing KPIs, weekly board counts, and daily lists.
4. **How is Overdue calculated (without storing it)?**
   `ProductivityCalculator.ClassifyStudyTaskStatus` evaluates `if (isCompleted) return Completed;` **first**, then checks `dueDate.HasValue && dueDate < todayLocal`. Because it computes on read from local dates, overdue labels update automatically every midnight and completed tasks never stay marked Overdue.
5. **What is Daily Planning?**
   Organizes tasks around `todayLocal`: **Today's Study Tasks**, **Overdue & Upcoming Queue**, and **Selected Day Tasks** (updated when clicking any Mon–Sun day column). Undated goals (`DueDate == null`) remain valid `Pending` items.
6. **What is Weekly Planning & Week Navigation?**
   A fixed **Monday–Sunday** 7-day board anchored via `GetMondayOfWeek(referenceDate)` (`referenceDate.AddDays(-(((int)referenceDate.DayOfWeek + 6) % 7))`). `PreviousWeekCommand` (`AddDays(-7)`) and `NextWeekCommand` (`AddDays(+7)`) cross month and year boundaries (Dec 28, 2026 – Jan 3, 2027) seamlessly using `DateOnly`.
7. **How is Completion Percentage calculated & why zero-safe?**
   `(Completed / Total) × 100` rounded cleanly; when `Total == 0`, returns `null` displayed as `"N/A"` — avoiding both `DivideByZeroException` and misleading `"0%"` scores on an empty planner.
8. **Why avoid storing calculated values unnecessarily?**
   Storing `CompletionPercentage` or `"Overdue"` rows in SQLite risks stale data when tasks expire at midnight or another service modifies rows; computing dynamically from source rows guarantees single-source truth.

---

## Part 3: Core Technical Concepts (Explained With CampusMate Code)

1. **What is LINQ?**
   Language-Integrated Query lets C# express SQL-translatable queries cleanly on `IQueryable<T>` (executed inside SQLite) and in-memory collections (`IEnumerable<T>`).
2. **What is `.Where(...)`?**
   Filters sequences by predicate — e.g. `query.Where(st => st.Priority == priorityFilter.Value)` filters inside SQLite before rows enter memory.
3. **What is `.OrderBy(...)` / `.ThenByDescending(...)`?**
   Applies deterministic sorting + tie-breaking — e.g. `OrderBy(t => t.IsCompleted).ThenBy(t => t.DueDate ?? DateOnly.MaxValue)`.
4. **What is `.GroupBy(...)`?**
   Buckets records sharing a key — e.g. `BuildWeeklyPlannerDays` groups `allTasks.Where(t => t.DueDate.HasValue)` by `t.DueDate!.Value` into a dictionary so all 7 weekday columns populate in a single pass.
5. **What is `ObservableCollection<T>`?**
   A reactive list raising `CollectionChanged` whenever items are added/cleared so Avalonia `ItemsControl` automatically updates UI cards (`FilteredNotes`, `WeeklyDays`, `TodayTasks`).
6. **What is Data Binding (`x:DataType`)?**
   Connects XAML properties like `Text="{Binding Title}"` directly to ViewModel properties with compile-time checking so typos fail at build time instead of runtime.
7. **What is `ICommand` / `RelayCommand` / `AsyncRelayCommand`?**
   Binds button clicks (`SaveNoteCommand`, `ToggleCompletionCommand`) cleanly to testable ViewModel methods, managing `CanExecute` disable states automatically during `IsSaving`.
8. **What is `async/await`?**
   Runs SQLite I/O asynchronously without freezing the macOS UI thread while writing readable sequential C# (`await _noteService.GetNotesAsync(...)`).
9. **What is Dependency Injection (DI)?**
   Configured centrally in [ServiceRegistration.cs](../CampusMate/Infrastructure/ServiceRegistration.cs): injects interfaces (`INoteService`, `IStudyPlannerService`) into constructors, enabling `Singleton` stateless services + `Transient` per-navigation ViewModels + isolated temp SQLite tests.
10. **What is a Service Layer?**
    Isolates EF Core database operations and business integrity rules inside `Services/` so ViewModels never hold SQL logic or `DbContext` instances directly.
11. **What is Database Persistence?**
    Durably storing entities inside SQLite (`~/Library/Application Support/CampusMate/campusmate.db` in WAL mode) across application restarts using EF Core Code-First migrations (`MigrateAsync()`).
12. **What is Form Validation?**
    [AcademicValidators.cs](../CampusMate/Services/AcademicValidators.cs) validates inputs in both ViewModels (instant inline field errors preserving user input) and Services (preventing corrupt SQLite writes).
