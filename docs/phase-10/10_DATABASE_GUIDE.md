# 10 — Database Guide (SQLite + EF Core 10 — English + বাংলা)

> **English + বাংলা সম্পূর্ণ ডাটাবেস গাইড**  
> CampusMate persists every student, academic, and productivity record cleanly inside one local **SQLite** database controlled by **Entity Framework Core `10.0.15`**.

---

## 1. Database Location & Safety Rules (ডাটাবেসের অবস্থান ও নিরাপত্তা)

- **Exact macOS Path:** `~/Library/Application Support/CampusMate/campusmate.db` ([DatabasePathProvider.cs](../../CampusMate/Data/DatabasePathProvider.cs))
- **Fallback Path (other OS):** `%LOCALAPPDATA%/CampusMate/campusmate.db`
- **Connection Options:** `Mode=ReadWriteCreate`, `ForeignKeys=True`, `DefaultTimeout=5`
- **বাংলা ব্যাখ্যা:** ডাটাবেস ফাইল কখনোই সোর্স কোডের ভেতর বা `/Applications/CampusMate.app`-এর ভেতর রাখা হয় না — যাতে প্রজেক্ট ক্লিন (`dotnet clean`) করলে বা নতুন অ্যাপ ভার্সন কপি করলে শিক্ষার্থীর আসল ডাটা কখনো মুছে না যায়!

### Startup Lifecycle ([DatabaseInitializer.cs](../../CampusMate/Services/DatabaseInitializer.cs))
1. Creates `~/Library/Application Support/CampusMate/` cleanly if missing.
2. Runs `await context.Database.MigrateAsync()` — safely applies any pending migrations without deleting existing rows (**never calls `EnsureDeleted()`**).
3. Executes `PRAGMA journal_mode=WAL;` (Write-Ahead Logging) for fast reads and crash resilience.

---

## 2. Schema & Entity Relationships (`8` Tables, `4` Applied Migrations)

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
        string PasswordHash
        string PasswordSalt
        byte[] AvatarData
        datetime CreatedAt
        datetime UpdatedAt
    }
    Courses ||--o{ ClassSchedules : "Restrict"
    Courses ||--o{ Attendances : "Restrict"
    Courses ||--o{ Assignments : "Restrict"
    Courses ||--o{ Exams : "Restrict"
    Courses ||--o{ Notes : "SetNull (CourseId nullable)"
    StudyTasks {
        int Id PK
        string Title
        string Description
        datetime DueDate
        string Priority
        bool IsCompleted
        datetime CreatedAt
        datetime UpdatedAt
    }
```

### Detailed Table & Integrity Rules (বাংলা + ইংরেজি ব্যাখ্যা)

| Table Name | Primary Rules & Constraints | Delete Behavior (`OnDelete`) & Why |
|---|---|---|
| **`Students`** | `Unique` `StudentId` & `Email`; nullable `PasswordHash` (`256`), `PasswordSalt` (`128`), and `AvatarData` (`BLOB`); single active student rule in `StudentService` / `AuthService` | Independent authenticated root profile & offline photo table |
| **`Courses`** | `Unique` `CourseCode` (case-insensitive `COLLATE NOCASE`); SQLite `CHECK (CreditHours > 0 AND <= 10)` (app validator `0.5–10`) | Parent course referenced by academic children |
| **`ClassSchedules`** | `CHECK (EndTime > StartTime)`, `TimeOnly`/`DayOfWeek` storage | **`Restrict`** — কোর্সের ক্লাস রুটিন থাকলে ভুল করে কোর্স ডিলিট করা যাবে না |
| **`Attendances`** | Composite **`Unique` `(CourseId, ClassDate)`** preventing duplicate attendance per day | **`Restrict`** — অ্যাটেনডেন্স ইতিহাস সুরক্ষিত থাকে |
| **`Assignments`** | Enum strings (`Status`, `Priority`); local due date normalized cleanly | **`Restrict`** — অ্যাসাইনমেন্ট থাকলে কোর্স ডিলিট ব্লক হয় |
| **`Exams`** | Enum string `ExamType` (`Quiz`, `ClassTest`, `Midterm`, `Final`, `Practical`, `Presentation`, `Other`); calendar date storage | **`Restrict`** — পরীক্ষার রেকর্ড সুরক্ষিত থাকে |
| **`Notes`** | Nullable **`int? CourseId`** + **`IsPinned`** (`DEFAULT 0`) + `(IsPinned, UpdatedAt)` index | **`SetNull`** — খালি কোর্স ডিলিট করলেও শিক্ষার্থীর নোট `CourseId = null` হয়ে **Independent Note** হিসেবে টিকে থাকে! |
| **`StudyTasks`** | Nullable `DueDate`; `Priority`, `IsCompleted` | Independent personal goals table |

---

## 3. Code-First Migrations in `CampusMate/Data/Migrations/`

1. **`20261128153532_InitialCreate.cs`:** Builds all `8` tables, primary keys, foreign keys, `CHECK` constraints, and `UNIQUE` indexes.
2. **`20261128164359_AddNotePinning.cs`:** Additive migration upgrading existing databases cleanly with `Notes.IsPinned` (`DEFAULT 0`) and composite index `IX_Notes_IsPinned_UpdatedAt` without losing a single existing note!
3. **`20261128185430_AddStudentAuthentication.cs`:** Additive migration adding nullable `PasswordHash` (`MaxLength 256`) and `PasswordSalt` (`MaxLength 128`) to `Students` cleanly so existing profiles upgrade seamlessly without losing courses, routine, attendance, or notes! *(Theme preference is stored separately in `campusmate.db.prefs.json` beside the DB file.)*
4. **`20261128205739_AddStudentAvatar.cs`:** Additive migration adding nullable `AvatarData` (`BLOB`) to `Students` so uploaded device profile photos are persisted offline and portable inside `campusmate.db` backups cleanly without touching existing student records.
