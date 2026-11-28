# 09 — Complete Testing Strategy (CampusMate QA)

CampusMate follows a **five-tier testing pyramid** tailored for desktop MVVM + EF Core SQLite applications, prioritizing real SQLite behavior over fake mocks.

---

## 1. Testing Pyramid Overview

```mermaid
flowchart TB
    E2E["End-to-End Restart & Manual Checklists (Session 1 -> SQLite -> Session 2)"]
    UI["Headless Skia UI & Accessibility Tests (10 Routes, Dark/Light, Resize)"]
    INT["SQLite Integration Tests (ViewModel -> Service -> EF Core -> Temp SQLite)"]
    UNIT["Pure Unit Tests (Calculators, Validators, Conflict Overlap, Week Math)"]
    UNIT --> INT --> UI --> E2E
```

---

## 2. Five Testing Levels & Responsibilities

### A. Unit Testing (`CampusMate.Tests`)
- **Targets:** Pure static domain calculators and validators with zero DB/UI side effects:
  - `AttendanceCalculator` (`Present / (Present + Absent + Late) * 100`, conflict overlap `newStart < existingEnd && newEnd > existingStart`)
  - `AcademicDeadlinesCalculator` (local calendar normalization, `Overdue` vs `Submitted`, exam countdowns)
  - `ProductivityCalculator` (`(Completed / Total) * 100`, `"N/A"` on `0`, `GetMondayOfWeek`)
  - `AcademicValidators` (Student, Course, Routine, Attendance, Assignment, Exam, Note, StudyTask rules + `BuildContainsLikePattern`)

### B. Integration Testing (Real Temp SQLite Files)
- **Targets:** Multi-layer workflows `ViewModel -> Service -> IDbContextFactory -> EF Core Sqlite`.
- **Golden Rule:** Uses unique temporary SQLite files (`Path.GetTempPath()/CampusMateTests/*.db`) deleted on `Dispose()`, NEVER mock in-memory EF providers (`UseInMemoryDatabase`) which skip foreign keys, check constraints, and SQLite `LIKE`.

### C. UI & Visual Testing (`Avalonia.Headless.XUnit` + Skia)
- Renders real XAML windows (`MainWindow`), navigates all `10` `AppSection` routes, switches Light/Dark themes at runtime, tests forms & `ConfirmationDialog` overlays, checks resize down to `920 × 600`, and captures PNG screenshots in `docs/screenshots/`.

### D. Regression Testing
- Every fixed bug (`BUG-01` through `BUG-09`) has deterministic automated tests (`QualityAssuranceTests.cs`) executed together with all Phase 01–08 tests in a single `dotnet test` pass.

### E. Reproducible Manual End-to-End Testing
- Physical mouse/keyboard flows, retina clarity checks, macOS window closing/reopening persistence, and Screen Reader cues live cleanly in [09_MANUAL_TEST_CHECKLIST.md](./09_MANUAL_TEST_CHECKLIST.md) — never falsely marked "passed" by automated runs alone.
