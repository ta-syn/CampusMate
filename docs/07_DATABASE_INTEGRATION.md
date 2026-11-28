# 07 — Database & EF Core Integration Guide (Assignments & Exams)

This document explains how **Phase 07** integrates both Assignment Management and Exam Management into the existing Phase 04 SQLite database (`~/Library/Application Support/CampusMate/campusmate.db`) via `CampusMateDbContext` and `IDbContextFactory<CampusMateDbContext>`.

*(সহজ বাংলা সারাংশ: Phase 07-এ আলাদা কোনো ডাটাবেস বা অপ্রয়োজনীয় মাইগ্রেশন ছাড়াই বিদ্যমান `Assignments` এবং `Exams` টেবিল ও `Restrict` Foreign Key নীতি ব্যবহার করে সম্পূর্ণ CRUD করা হয়েছে।)*

---

## 1. Reused Foreign Keys & Schema Decisions

| Parent Table | Child Table | Foreign Key | Delete Behavior | Indexes & Storage Notes |
|---|---|---|---|---|
| `Courses` | `Assignments` | `CourseId` (`int`) | `DeleteBehavior.Restrict` | Composite index `(CourseId, DueDate)`; `Status` & `Priority` saved as human-readable `TEXT` enums |
| `Courses` | `Exams` | `CourseId` (`int`) | `DeleteBehavior.Restrict` | Composite index `(CourseId, ExamDate)`; `ExamType` saved as human-readable `TEXT` (`Quiz`, `ClassTest`, `Midterm`, `Final`, `Practical`, `Presentation`, `Other`) |

### Why No New EF Core Migration Was Needed
1. Phase 04 (`20261128153532_InitialCreate`) already created all columns needed for `Assignments` and `Exams`.
2. Enum values (`AssignmentStatus` `MaxLength(20)` and `ExamType` `MaxLength(24)`) map via `.HasConversion<string>()` to SQLite `TEXT`, so adding `Submitted`, `ClassTest`, and `Practical` works cleanly with **zero schema drift** and **zero risk to existing user rows**.
3. As documented in Master Prompt 07 Section 6.1 & 7.3, adding speculative clock-time columns to `Exams` was intentionally avoided; calendar-day comparisons (`DateOnly`) handle local vs UTC dates consistently without fake clock times.

---

## 2. Async EF Core Patterns & Tracking Discipline

| Pattern Used | Where Applied | Why It Matters |
|---|---|---|
| `await using var context = await _contextFactory.CreateDbContextAsync(ct)` | All `AssignmentService` & `ExamService` methods | Thread-safe short-lived contexts prevent stale change-tracker caches across ViewModels |
| `.AsNoTracking().Include(a => a.Course)` | Read, Filter, Details, Summary queries | Joins `Courses` in SQL without tracking read-only list rows |
| `await context.Courses.AnyAsync(c => c.Id == normalized.CourseId, ct)` | `CreateAssignmentAsync`, `UpdateAssignmentAsync`, `CreateExamAsync`, `UpdateExamAsync` | Validates parent `Course` existence cleanly before insert/update |
| `await context.Assignments.FirstOrDefaultAsync(a => a.Id == id, ct)` (Tracked) | `UpdateAssignmentAsync`, `UpdateAssignmentStatusAsync`, `DeleteAssignmentAsync` | Loads attached entity so EF Core updates only changed columns or removes only that child row |
| `EF.Functions.Like(..., pattern)` | Search in `GetAssignmentsAsync` & `GetExamsAsync` | Executes fast case-insensitive SQLite pattern search across Title, Description/Notes, Location, CourseCode, and CourseName |
| `DatabaseErrorTranslator.Translate(ex, context)` | Service `catch` blocks | Translates SQLite errors (`FK`, `Busy`, `Locked`, `Check`, file I/O) into clean `DatabaseOperationException` messages |
