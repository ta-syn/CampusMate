# 09 — Data Integrity Audit Report

This report certifies how CampusMate enforces structural, temporal, and relational data integrity from SQLite constraints up through UI validation.

---

## 1. Foreign Key & Delete Behavior Matrix

| Child Table | FK Column | Parent Table | SQLite `OnDelete` Behavior | Business Guarantee |
|---|---|---|---|---|
| `ClassSchedules` | `CourseId` (Required) | `Courses` | **`Restrict`** | Cannot delete course with weekly classes |
| `Attendances` | `CourseId` (Required) | `Courses` | **`Restrict`** | Cannot delete course with recorded attendance |
| `Assignments` | `CourseId` (Required) | `Courses` | **`Restrict`** | Cannot delete course with active/submitted coursework |
| `Exams` | `CourseId` (Required) | `Courses` | **`Restrict`** | Cannot delete course with scheduled exams |
| `Notes` | `CourseId` (`int?` Optional) | `Courses` | **`SetNull`** | Deleting an empty course keeps Notes intact with `CourseId = null` (`Independent Note`) |
| `StudyTasks` | *None* | — | Independent | Personal study goals survive independently |

`ForeignKeys = True` is forced explicitly in [DatabasePathProvider.cs](../CampusMate/Data/DatabasePathProvider.cs#L47) on every connection string, verified by [DatabaseTests.cs](../CampusMate.Tests/DatabaseTests.cs) and [QualityAssuranceTests.cs](../CampusMate.Tests/QualityAssuranceTests.cs).

---

## 2. Temporal & Derived State Integrity (No Stale DB Flags)

| Computed Concept | Never Stored In SQLite | Derived Dynamically From |
|---|---|---|
| Attendance % & Safety Tone | Attendance % | `Attendances` rows via `AttendanceCalculator` |
| Assignment `Overdue` / Countdown | `"Overdue"` string | `!IsSubmitted && DueDate < todayLocal` via `AcademicDeadlinesCalculator` |
| Exam `Upcoming` vs `Completed` | Pass/Fail or status | `ExamDate >= todayLocal` vs `< todayLocal` |
| StudyTask `Overdue` / Progress % | Overdue flag / `%` | `!IsCompleted && DueDate < todayLocal` & `(Completed / Total) * 100` |

---

## 3. Destructive Migration Guard
`DatabaseInitializer` executes strictly `context.Database.MigrateAsync()` + `PRAGMA journal_mode=WAL;`. `EnsureDeleted()` is strictly banned and confirmed absent (`rg EnsureDeleted` -> 0 occurrences).
