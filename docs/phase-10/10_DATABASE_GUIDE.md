# 10 — Database Guide (SQLite + EF Core 10)

CampusMate persists all application data locally inside a **single SQLite database file** managed via **Entity Framework Core `10.0.15`**.

---

## 1. Storage Location & Initialization

- **macOS Path:** `~/Library/Application Support/CampusMate/campusmate.db` ([DatabasePathProvider.cs](../CampusMate/Data/DatabasePathProvider.cs))
- **Fallback (Windows/Linux if compiled there):** `%LOCALAPPDATA%/CampusMate/campusmate.db`
- **Connection Settings:** `Mode=ReadWriteCreate`, `ForeignKeys=True`, `DefaultTimeout=5`
- **Startup Initialization ([DatabaseInitializer.cs](../CampusMate/Services/DatabaseInitializer.cs)):** Creates the directory safely, runs `context.Database.MigrateAsync()` (zero `EnsureDeleted()` calls ever!), and executes `PRAGMA journal_mode=WAL;`.

---

## 2. Schema & Relational Blueprint (`8` Tables, `2` Migrations)

- **Applied Migrations:**
  1. `20261128153532_InitialCreate` — Creates all 8 tables, primary keys, unique indexes, check constraints, and foreign keys.
  2. `20261128164359_AddNotePinning` — Additively adds `Notes.IsPinned` (`INTEGER NOT NULL DEFAULT 0`) and composite index `(IsPinned, UpdatedAt)`.

```mermaid
erDiagram
    Students {
        int Id PK
        string FullName
        string StudentId UK
        string Email UK
        string Department
        string University
        string Semester
    }
    Courses ||--o{ ClassSchedules : "Restrict"
    Courses ||--o{ Attendances : "Restrict"
    Courses ||--o{ Assignments : "Restrict"
    Courses ||--o{ Exams : "Restrict"
    Courses ||--o{ Notes : "SetNull (CourseId nullable)"
    StudyTasks {
        int Id PK
        string Title
        datetime DueDate
        string Priority
        bool IsCompleted
    }
```

### Integrity Rules
- **Course Delete Protection (`Restrict`):** Deleting a Course owning `ClassSchedules`, `Attendances`, `Assignments`, or `Exams` is blocked cleanly with `DatabaseErrorKind.ForeignKeyConstraint` -> user-friendly error message.
- **Note Preservation (`SetNull`):** Deleting an unlinked Course sets linked `Note.CourseId = NULL`, preserving student study notes as `Independent Notes`.
- **SQLite Check & Unique Constraints:** Unique `StudentId`, `Email`, `CourseCode` (nocase), `(CourseId, ClassDate)` on `Attendances`; CHECK guards `CreditHours > 0 AND CreditHours <= 10` and `EndTime > StartTime`.
