# CampusMate — Student Life Manager (`v1.0.0`)

## Project Overview

**CampusMate** is an offline-first desktop application built with **C#**, **.NET 10.0 LTS**, **Avalonia UI (`12.2.0`)**, **MVVM**, **Entity Framework Core (`10.0.15`)**, and **SQLite** for **macOS (Apple Silicon `osx-arm64`)**.

- **Main Purpose:** Unifies student profile records, courses, conflict-checked timetables, weighted attendance, deadlines, exam countdowns, study notes, and weekly planning inside one calm workspace backed by local relational persistence.
- **Target Users:** University and college students who want reliable offline academic organization without cloud logins or fragile spreadsheets.
- **Key Benefits:** Zero internet dependency, single-file macOS `.app` packaging, relational foreign-key safety (`Restrict` & `SetNull`), dynamic Light/Dark theming, and beginner-friendly layered C# code.

---

## Visual Previews (Avalonia Headless Skia Captures)

![CampusMate Dashboard Light Theme](docs/screenshots/dashboard-light.png)
![CampusMate Dashboard Dark Theme](docs/screenshots/dashboard-dark.png)
![CampusMate Courses Dark Theme](docs/screenshots/courses-dark.png)
![CampusMate Notes Light Theme](docs/screenshots/notes-light.png)
![CampusMate Study Planner Dark Theme](docs/screenshots/study-planner-dark.png)
![CampusMate Settings Dark Theme](docs/screenshots/settings-patterns-dark.png)

---

## Features (10 Implemented Desktop Modules)

1. **Dashboard:** 8 live SQLite KPI cards, Urgent Deadline & Exam alerts (`Overdue`, `Due Today`, `Due Tomorrow`), Today's classes & study tasks, Attendance progress bars, Recent Study Notes, Enrolled Courses list, empty states, and manual refresh.
2. **Student Profile:** Single active profile creation/view/update/delete, email & ID uniqueness enforcement, confirmation dialog before deletion.
3. **Course Management:** Full CRUD, unique case-insensitive `CourseCode`, credit bounds (`0.5–10`), wildcard-escaped SQLite `LIKE` search, credit filters, 4 sorts, safe FK delete guards.
4. **Class Routine:** Weekly timetable grouped Saturday–Friday chronologically (`TimeOnly`), Today's running/upcoming/completed indicators, `EndTime > StartTime` check, interval conflict detection (`newStart < existingEnd && newEnd > existingStart`) with back-to-back allowance.
5. **Attendance:** `Present`, `Absent`, and `Late` marking, automatic duplicate `(CourseId, ClassDate)` Update detection, filtering/search, course-wise & weighted overall percentage `(Present / (Present + Absent + Late)) * 100` (`N/A` on zero records).
6. **Assignments:** Full CRUD, stored `Pending`/`InProgress`/`Submitted` states, automatic local-calendar `Overdue` derivation excluding submitted items, quick Submit toggle, priority badges, search/filter/sort & details pane.
7. **Exams:** Full CRUD across `Quiz`, `ClassTest`, `Midterm`, `Final`, `Practical`, `Presentation`, and `Other`, chronological Upcoming vs Historical Completed split without fabricated grades, calendar countdowns, search/filter/sort.
8. **Notes:** Full CRUD for optional course-linked (`SetNull` preserves note if empty course deletes) or standalone notes, SQLite-persisted `IsPinned` pinning, inline Reader, wildcard-escaped `Title/Content` search, 5 sorts, dirty-edit discard confirmation.
9. **Study Planner:** Full CRUD (`StudyTask`), nullable target dates, Immediate Complete/Reopen toggling, dynamic `Overdue`/`Pending`/`Completed`, Daily planner (`Today`, `Overdue`, `Upcoming`) + Monday–Sunday Weekly board across month/year boundaries, zero-safe completion `%` (`N/A` on `0`).
10. **Settings:** Instant session Light/Dark theme switching, live version (`1.0.0`), target runtime metadata, live SQLite path + migration status table, and reusable design-system component showcase.

---

## Technology Stack

| Layer | Technology & Verified Version | Role in CampusMate |
|---|---|---|
| **Language** | C# (`<Nullable>enable</Nullable>`) | Entities, calculators, validators, services, ViewModels |
| **Platform** | `.NET 10.0` LTS (SDK `10.0.404` / Runtime `10.0.15`) | Compilation & self-contained `osx-arm64` runtime |
| **Desktop UI** | Avalonia UI `12.2.0` (`Desktop`, `Fluent2`, `Fonts.Inter`) | Native macOS rendering, Light/Dark dynamic tokens, vector `PathIcon`s |
| **UI Markup** | XAML (`.axaml`, `x:DataType` compiled bindings) | Layouts, templates, accessibility (`110/110` accessible buttons) |
| **MVVM** | `CommunityToolkit.Mvvm` `8.4.2` | `ObservableObject`, `RelayCommand`, `AsyncRelayCommand` |
| **DI Container** | `Microsoft.Extensions.DependencyInjection` `10.0.15` | Composition root (`Singleton` services/shell, `Transient` pages) |
| **ORM & Database** | EF Core `10.0.15` (`Sqlite` + `Design`) + SQLite (`WAL` + `ForeignKeys=True`) | Relational persistence across 8 tables & 2 additive migrations |
| **Testing** | `xunit.v3` `3.2.2` + `Avalonia.Headless.XUnit` `12.2.0` | `68` passing Unit, SQLite Integration, Skia UI, GC Leak, E2E & Perf tests |

---

## Architecture

CampusMate follows strict **4-Layer MVVM** separation (`Views -> ViewModels -> Services -> Data / Models`), ensuring `.axaml` UI code never calls SQLite directly and math/validation live in pure testable static helpers (`AttendanceCalculator`, `AcademicDeadlinesCalculator`, `ProductivityCalculator`, `AcademicValidators`).

```mermaid
flowchart LR
    Views["Views (AXAML + Compiled Bindings)"] --> VMs["ViewModels (State, Commands & OnNavigatedFrom)"]
    VMs --> Services["Services (Business Rules, Escaped LIKE Search & IDbContextFactory)"]
    Services --> SQLite[("SQLite DB (~Library/Application Support/CampusMate/campusmate.db)")]
```

---

## Project Structure

```text
CampusMate/
├── CampusMate.sln
├── README.md
├── .gitignore
├── scripts/
│   └── package-macos.sh              # Publishes self-contained osx-arm64 .app + .zip + .dmg
├── CampusMate/                       # Main Avalonia desktop app (v1.0.0)
│   ├── CampusMate.csproj             # net10.0, Version 1.0.0, RuntimeIdentifiers osx-arm64
│   ├── Program.cs / App.axaml(.cs)   # Entry point, Composition Root & safe DB init
│   ├── Assets/                       # Branded CampusMate.icns, campusmate.ico & PNG
│   ├── Data/                         # DbContext, 8 Entity Configs, 2 Migrations, Error Translator
│   ├── Infrastructure/               # ServiceRegistration, ViewLocator, IconResourceConverter
│   ├── Models/                       # Entities, Enums, Input DTOs, Schedule/Productivity Models
│   ├── Services/                     # 11 Services + 3 Pure Calculators + AcademicValidators
│   ├── Styles/                       # Tokens.axaml (Light/Dark), Icons.axaml, AppStyles.axaml
│   ├── ViewModels/                   # BaseViewModel, PageViewModelBase, MainViewModel, 10 Pages
│   └── Views/                        # MainWindow, 28 reusable UI Components, 10 Page Views
├── CampusMate.Tests/                 # 16 test files (68 passing automated tests)
├── docs/                             # Phase 01–10 bilingual guides, QA reports, Viva bank & PNGs
└── releases/                         # Git-ignored macOS .app, .zip & .dmg release artifacts
```

---

## Prerequisites

- **Running Prebuilt App (`CampusMate.app`):** Apple Silicon Mac (`M1/M2/M3/M4`) running macOS `12.0` or newer (verified on macOS `27.2.1`). No `.NET SDK` needed because `CampusMate.app` is self-contained.
- **Building from Source / Running Tests:** [.NET 10.0 SDK (LTS)](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) (`arm64`), macOS Command Line Tools (`codesign`, `hdiutil`, `sips`, `iconutil` for `.app`/`.dmg` packaging).

---

## Setup Instructions

```bash
git clone <your-repo-url> /Users/nishan/CampusMate
cd /Users/nishan/CampusMate

# Restore dependencies cleanly
dotnet restore CampusMate.sln

# Verify formatting
dotnet format CampusMate.sln --verify-no-changes
```

---

## Running the Application

```bash
# Run directly from C# source
dotnet run --project /Users/nishan/CampusMate/CampusMate/CampusMate.csproj
```

To launch the packaged bundle on macOS: right-click `releases/CampusMate.app` (or `/Applications/CampusMate.app`) -> **Open** -> confirm **Open** cleanly on first run.

---

## Running Tests

```bash
cd /Users/nishan/CampusMate
dotnet build CampusMate.sln --no-restore
dotnet test CampusMate.sln --no-build
```

Verified result: **`Passed: 68, Failed: 0, Skipped: 0, Total: 68`** across Unit Calculators, Isolated Temp SQLite Integration, Headless Skia Light/Dark Rendering (`25` PNGs), GC `WeakReference` Memory Leak Regression, Bengali/Unicode Search, `1,095`-Row Performance, and Multi-Session Container Restart E2E.

---

## Release Build & macOS Packaging

```bash
cd /Users/nishan/CampusMate
./scripts/package-macos.sh
```

Builds a self-contained single-file `osx-arm64` executable and generates verified deliverables inside `releases/` (git-ignored):
- `releases/CampusMate.app` (`115 MB`, `codesign --verify --deep --strict` valid via local ad-hoc signature)
- `releases/CampusMate-1.0.0-osx-arm64.zip` (`44 MB`, verified via `unzip -tqq`)
- `releases/CampusMate-1.0.0-osx-arm64.dmg` (`50 MB`, verified via `hdiutil verify`)

---

## Database & Backup

- **Location:** `~/Library/Application Support/CampusMate/campusmate.db`
- **Initialization & Safety:** `DatabaseInitializer` automatically creates missing directories, runs EF Core migrations (`InitialCreate`, `AddNotePinning`) cleanly without `EnsureDeleted()`, enables `ForeignKeys=True`, and turns on `PRAGMA journal_mode=WAL;`.
- **Manual Backup (`Cmd + Q` to quit first):**
  ```bash
  sqlite3 "$HOME/Library/Application Support/CampusMate/campusmate.db" ".backup '$HOME/Desktop/campusmate-backup.db'"
  ```

---

## Key Documentation (Phases 01–10)

| Document | Purpose |
|---|---|
| [`docs/10_FINAL_PROJECT_OVERVIEW.md`](docs/10_FINAL_PROJECT_OVERVIEW.md) | Executive summary across Phases 01–10 |
| [`docs/10_SYSTEM_ARCHITECTURE.md`](docs/10_SYSTEM_ARCHITECTURE.md) | 4-layer MVVM diagram, DI lifetimes & navigation hooks |
| [`docs/10_TECHNOLOGY_STACK.md`](docs/10_TECHNOLOGY_STACK.md) | Verified package versions & technology choices |
| [`docs/10_COMPLETE_FEATURE_GUIDE.md`](docs/10_COMPLETE_FEATURE_GUIDE.md) | Feature inventory across all 10 sidebar modules |
| [`docs/10_DATABASE_GUIDE.md`](docs/10_DATABASE_GUIDE.md) | 8-table schema, ER diagram, `Restrict`/`SetNull` & migrations |
| [`docs/10_BUILD_AND_RUN_GUIDE.md`](docs/10_BUILD_AND_RUN_GUIDE.md) | Verified Debug, Test, EF & Release terminal commands |
| [`docs/10_RELEASE_AND_PACKAGING.md`](docs/10_RELEASE_AND_PACKAGING.md) | `osx-arm64` single-file packaging, checksums & signing details |
| [`docs/10_INSTALLATION_GUIDE.md`](docs/10_INSTALLATION_GUIDE.md) | Beginner macOS DMG/ZIP installation & Gatekeeper steps |
| [`docs/10_USER_MANUAL.md`](docs/10_USER_MANUAL.md) | End-user guide for every CampusMate workflow |
| [`docs/10_TROUBLESHOOTING.md`](docs/10_TROUBLESHOOTING.md) | Solutions for common macOS, DB, build & UI questions |
| [`docs/10_BACKUP_AND_DATA_SAFETY.md`](docs/10_BACKUP_AND_DATA_SAFETY.md) | Safe manual SQLite backup & restore procedures |
| [`docs/10_FINAL_TEST_REPORT.md`](docs/10_FINAL_TEST_REPORT.md) | Full build, `68`-test suite, security & Launch 1/2 evidence |
| [`docs/10_FINAL_QA_REPORT.md`](docs/10_FINAL_QA_REPORT.md) | Consolidated `BUG-01`–`BUG-12` fixes & QA ledger |
| [`docs/10_KNOWN_LIMITATIONS.md`](docs/10_KNOWN_LIMITATIONS.md) | Honest engineering disclosure of current constraints |
| [`docs/10_CODE_EXPLANATION.md`](docs/10_CODE_EXPLANATION.md) | Production file walkthroughs for students |
| [`docs/10_PROJECT_LEARNING_SUMMARY.md`](docs/10_PROJECT_LEARNING_SUMMARY.md) | Complete 20-topic beginner-to-intermediate C# guide |
| [`docs/10_VIVA_PREPARATION.md`](docs/10_VIVA_PREPARATION.md) | **`225` Viva Q&As, practical coding problems & debugging scenarios** |
| [`docs/10_UNIVERSITY_SUBMISSION_CHECKLIST.md`](docs/10_UNIVERSITY_SUBMISSION_CHECKLIST.md) | Pre-submission checklist separating repo vs professor items |
| [`docs/10_FINAL_PROJECT_REPORT.md`](docs/10_FINAL_PROJECT_REPORT.md) | 20-section academic report structure + 16-step live demo script |
| [`docs/09_MANUAL_TEST_CHECKLIST.md`](docs/09_MANUAL_TEST_CHECKLIST.md) | Hands-on interactive desktop walkthrough checklist |
| [`docs/ARCHITECTURE_DECISIONS.md`](docs/ARCHITECTURE_DECISIONS.md) | Complete ADR log (`ADR-01`–`ADR-22`) |
| [`docs/PROJECT_STRUCTURE.md`](docs/PROJECT_STRUCTURE.md) | Exact workspace file inventory |
| [`docs/LEARNING_NOTES.md`](docs/LEARNING_NOTES.md) | Index of bilingual C# / MVVM / DB learning guides (`01`–`10`) |

---

## Known Limitations

- Designed and tested exclusively for **macOS Apple Silicon (`osx-arm64`)**; no Windows `.exe` was built or tested here.
- Bundled `.app` carries local **ad-hoc** signing (`codesign --sign -`), not commercial Apple Developer ID notarization (**Right-click -> Open** cleanly bypasses Gatekeeper per macOS standard practice).
- Selected Light/Dark theme applies immediately in-session and resets to Light on restart (`1.0.0` baseline); global header search is marked **Planned** (`module search` handles each page independently).
- No in-app database backup UI or SQLCipher encryption yet (rely on macOS account permissions + manual `sqlite3 .backup` command).
- Interactive mouse/keyboard desktop click-through and live macOS VoiceOver testing remain pending hands-on user execution (`09_MANUAL_TEST_CHECKLIST.md`).

---

## Credits & Open-Source Dependencies

Built for academic learning on `.NET 10.0 LTS` using official MIT/Apache-licensed open-source packages: **Avalonia UI**, **CommunityToolkit.Mvvm**, **Microsoft.EntityFrameworkCore.Sqlite**, **Microsoft.Extensions.DependencyInjection**, **SQLite**, **SkiaSharp**, and **xUnit v3**.
