# 10 — Final Project Overview (CampusMate v1.0.0)

**CampusMate — Student Life Manager** is a cross-platform, local-first desktop application built with **C#**, **.NET 10.0 LTS**, **Avalonia UI `12.2.0`**, **CommunityToolkit.Mvvm `8.4.2`**, **Entity Framework Core `10.0.15`**, and **SQLite** using strict **MVVM** architecture.

Developed progressively across **10 structured engineering phases**, CampusMate gives university students a single calm, offline workspace to manage their academic profile, courses, class timetable, attendance records, assignments, exams, study notes, and daily/weekly study plan without relying on cloud accounts or fragile spreadsheets.

---

## 1. Phase 01–10 Engineering Journey

| Phase | Milestone Delivered |
|---|---|
| **Phase 01** | macOS Apple Silicon (`.NET 10` + VS Code) setup, Avalonia baseline & solution structure |
| **Phase 02** | Strict 4-layer MVVM architecture, `NavigationService`, explicit `ViewLocator` & DI wiring |
| **Phase 03** | Light & Dark `Fluent2` design token system, vector `PathIcon`s & reusable component library |
| **Phase 04** | EF Core 10 + SQLite `WAL` database layer, `InitialCreate` migration & semantic error translation |
| **Phase 05** | Student Profile (single-profile rules) & Courses Management CRUD, search, filter, sort & FK guards |
| **Phase 06** | Class Routine (overlap interval detection) & Weighted Attendance Tracker + live Dashboard integration |
| **Phase 07** | Assignment Management (dynamic `Overdue`), Exam Countdowns & non-mutating Deadline Alerts |
| **Phase 08** | Notes Management (`IsPinned`, `SetNull`, dirty guard), Study Planner (`Mon–Sun` board, `N/A`-safe `%`), `AddNotePinning` migration & 8-KPI Dashboard |
| **Phase 09** | Full QA audit, `BUG-01`–`BUG-09` fixes, GC `WeakReference` verification, `LIKE` wildcard escaping & 68-test regression suite |
| **Phase 10** | Release metadata (`1.0.0`), custom app icons, `BUG-10`–`BUG-12` fixes, self-contained `osx-arm64` `.app`/`.zip`/`.dmg` packaging, standalone restart verification & university submission suite |

---

## 2. Core Design Pillars

- **Offline-First & Private:** All 8 relational tables (`Students`, `Courses`, `ClassSchedules`, `Attendances`, `Assignments`, `Exams`, `Notes`, `StudyTasks`) persist inside local SQLite outside the source directory.
- **Honest Derived State:** Attendance `%`, Study Completion `%`, `Overdue` status, and Exam days remaining are computed dynamically in pure calculators — never stored as stale flags or fabricated placeholder numbers.
- **Beginner-Friendly & Maintainable:** Explicit interfaces, compiled XAML bindings (`x:DataType`), readable services using short-lived `IDbContextFactory<CampusMateDbContext>` scopes, and zero overengineering.
