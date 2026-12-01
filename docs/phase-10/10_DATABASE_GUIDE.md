# 10 — Encrypted SQLCipher Database Guide (EF Core 10 + SQLCipher `2.1.11` — English + বাংলা)

> **English + বাংলা সম্পূর্ণ ডাটাবেস ও এনক্রিপশন গাইড (`1105976`)**
> CampusMate persists all student, academic, productivity, and sync-tombstone records inside a live **SQLCipher AES-256** encrypted SQLite database managed by **Entity Framework Core `10.0.15`** (`Microsoft.EntityFrameworkCore.Sqlite.Core`) + **`SQLitePCLRaw.bundle_e_sqlcipher` (`2.1.11`)**.

---

## 1. Encrypted Storage, Key Management & Hardening

- **macOS Path:** `~/Library/Application Support/CampusMate/campusmate.db` (+ `<db>.dbkey`, `.prefs.json`, `profiles.json`)
- **Windows Path:** `%LocalAppData%\CampusMate\campusmate.db` (+ `<db>.dbkey`, `.prefs.json`, `profiles.json`)
- **Per-Workspace `.dbkey` & `0600` ACLs ([FileSecurityHelper.cs](../../CampusMate/Infrastructure/FileSecurityHelper.cs)):** Every student workspace creates a cryptographic 256-bit keyfile locked strictly to owner-only (`0600` POSIX / Windows user ACLs). Legacy plaintext SQLite files upgrade losslessly in place via [SqliteCipherHelper.cs](../../CampusMate/Data/SqliteCipherHelper.cs).
- **Hardening Pragmas ([SqliteHardeningInterceptor.cs](../../CampusMate/Data/SqliteHardeningInterceptor.cs)):** Executes `PRAGMA foreign_keys = ON;`, `PRAGMA busy_timeout = 5000;`, `PRAGMA synchronous = NORMAL;`, `PRAGMA temp_store = MEMORY;`, and `PRAGMA secure_delete = ON;`, alongside `WAL` journaling in [DatabaseInitializer.cs](../../CampusMate/Services/DatabaseInitializer.cs) (`MigrateAsync()` only — `EnsureDeleted()` is banned).

---

## 2. Schema Architecture (`10` Relational Tables, `12` DB `CHECK` Constraints)

| Table Name | Core Role & Constraints (`1105976`) | Delete Behavior / Sync |
|---|---|---|
| **`Students`** | Profile (`StudentId`, `Email` `COLLATE NOCASE` unique), `AvatarData BLOB`, `v2$` `600k` PBKDF2 password/recovery hashes | Authenticated workspace root |
| **`Semesters`** | Academic terms & active/archived scoping + GPA/CGPA scale metadata (`SyncId` indexed) | Organizes courses by semester |
| **`Courses`** | `COLLATE NOCASE` unique `CourseCode`, `SemesterId`, credits (`0` or `0.5–10`), `SyncId` | Parent course (`Restrict` on children; `SetNull` on `Notes`) |
| **`ClassSchedules`** | Weekly timetable slots (`EndTime > StartTime` `CHECK`), `DayOfWeek`, Room, `SyncId` | **`Restrict`** on `CourseId` |
| **`Attendances`** | Multi-session unique `(CourseId, ClassDate, SessionType)`, `Present`/`Absent`/`Late`/`Excused`, `SyncId` | **`Restrict`** on `CourseId` |
| **`Assignments`** | Workflows (`Pending`/`InProgress`/`Submitted`), local-calendar dynamic `Overdue`, Priority, `SyncId` | **`Restrict`** on `CourseId` |
| **`Exams`** | `7` exam categories, calendar date, venue & notes, `SyncId` | **`Restrict`** on `CourseId` |
| **`Notes`** | Markdown notes, `#tags`, Flashcards, `IsPinned`, `IX_Notes_CourseId_UpdatedAt`, optional `CourseId?`, `SyncId` | **`SetNull`** on `CourseId` |
| **`StudyTasks`** | Linked `Course`/`Assignment`/`Exam` tasks, `DueDate?`, `IsCompleted`, Pomodoro logs, `SyncId` | `SyncId` tracked |
| **`SyncTombstones`** | Tracks deleted/renamed entity `SyncId`s across devices (`90`-day retention via `CompactAndOptimizeAsync`) | Powers E2EE `.cmvault` merge sync |

---

## 3. All `9` Additive Migrations (`CampusMate/Data/Migrations/`)

1. `20261128153532_InitialCreate.cs`
2. `20261128164359_AddNotePinning.cs`
3. `20261128185430_AddStudentAuthentication.cs`
4. `20261128205739_AddStudentAvatar.cs`
5. `20261201140837_AddPhaseTwoPerfAndSecurity.cs`
6. `20261201145439_AddPhaseThreeAcademicIntelligence.cs`
7. `20261201152757_AddPhaseFourRichWorkspace.cs`
8. `20261201173355_AddPhaseTenCheckConstraintsAndIndexes.cs` (`12` DB `CHECK` constraints + composite Notes index)
9. `20261201180314_AddPhaseTwelveSyncIdsAndTombstones.cs` (`Guid SyncId` backfill + `SyncTombstones`)

---

## 4. Query Performance, Paging & Maintenance

- **Compiled Queries:** `CampusMateCompiledQueries` pre-compiles frequent startup/profile/semester queries via `EF.CompileAsyncQuery`.
- **True SQL Pagination:** `SqliteQueryExtensions` (`ExecutePagedAsync` / `SlicePaged`) + `<components:PagerBar />` bound memory usage across Assignments, Exams, Study Planner, Notes, and Attendance History.
- **Maintenance:** Settings -> **Compact & Optimize** executes `DatabaseService.CompactAndOptimizeAsync` (`wal_checkpoint(TRUNCATE)` + `optimize` + `VACUUM` + 90-day tombstone pruning).
