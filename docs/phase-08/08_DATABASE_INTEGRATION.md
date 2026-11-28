# 08 — Database Integration & Schema Migration Guide (Phase 08)

Phase 08 evolves CampusMate's SQLite schema **additively** to persist note pinning in SQLite without losing any Phase 04–07 user records.

---

## 1. Entity Relationship Diagram (Notes & StudyTasks)

```mermaid
erDiagram
    Courses {
        int Id PK
        string CourseCode "UNIQUE, max 24"
        string CourseName "max 140"
        double CreditHours
        string InstructorName "nullable"
        string Notes "nullable"
    }
    Notes {
        int Id PK
        int CourseId FK "nullable (SetNull)"
        string Title "required, max 160"
        string Content "required, max 10000"
        bool IsPinned "required, default false"
        datetime CreatedAt
        datetime UpdatedAt
    }
    StudyTasks {
        int Id PK
        string Title "required, max 160"
        string Description "nullable, max 1000"
        datetime DueDate "nullable"
        string Priority "Low | Medium | High"
        bool IsCompleted "required, default false"
        datetime CreatedAt
        datetime UpdatedAt
    }
    Courses ||--o{ Notes : "optional CourseId (SetNull)"
```

---

## 2. Additive Migration: `20261128164359_AddNotePinning`

In Phases 04–07, `Notes` had no `IsPinned` column. Rather than keeping pinning purely in RAM (which would vanish on app restart), Phase 08 added `public bool IsPinned { get; set; }` to [Note.cs](../CampusMate/Models/Note.cs), configured a default of `false` and composite index `(IsPinned, UpdatedAt)` in [NoteConfiguration.cs](../CampusMate/Data/Configurations/NoteConfiguration.cs), and generated an additive EF Core migration:

[20261128164359_AddNotePinning.cs](../CampusMate/Data/Migrations/20261128164359_AddNotePinning.cs):
- `Up`: adds column `IsPinned` (`INTEGER NOT NULL DEFAULT 0`) to `Notes` and creates index `IX_Notes_IsPinned_UpdatedAt` (`IsPinned`, `UpdatedAt`).
- `Down`: drops `IX_Notes_IsPinned_UpdatedAt` and drops `IsPinned`.

At startup, [DatabaseInitializer.cs](../CampusMate/Services/DatabaseInitializer.cs) executes `await context.Database.MigrateAsync()` automatically, upgrading any existing Phase 07 SQLite file cleanly to **`2 migration(s)`** (`InitialCreate` + `AddNotePinning`) with zero manual setup and zero data loss.

---

## 3. Foreign Key & Index Decisions

| Table | Constraint / Index | Purpose |
|---|---|---|
| `Notes` | FK `CourseId` -> `Courses(Id)` (`DeleteBehavior.SetNull`) | Deleting a course sets `Notes.CourseId = NULL` instead of deleting valuable personal notes. |
| `Notes` | Composite index `(IsPinned, UpdatedAt)` | Speeds up Pinned Showcase & Recently Updated note queries. |
| `Notes` | Index `(CourseId, UpdatedAt)` | Speeds up course-filtered and Dashboard recent notes queries. |
| `StudyTasks` | Composite index `(IsCompleted, DueDate)` | Speeds up active task lookup, overdue scanning, and daily/weekly planner queries. |

---

## 4. Short-Lived `DbContext` + Error Translation

Every method in [NoteService.cs](../CampusMate/Services/NoteService.cs) and [StudyPlannerService.cs](../CampusMate/Services/StudyPlannerService.cs):
1. Creates a fresh `CampusMateDbContext` via `_contextFactory.CreateDbContextAsync()`.
2. Uses `.AsNoTracking()` on read queries (`GetNotesAsync`, `GetNotesOverviewAsync`, `GetTasksAsync`, `GetPlannerOverviewAsync`) for fast read projection without change-tracker overhead.
3. Translates low-level SQLite / EF exceptions through `DatabaseErrorTranslator.Translate(...)` into user-friendly `DatabaseOperationException` messages.
