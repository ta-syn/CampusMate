# CampusMate — Student Life Manager

**CampusMate** is a cross-platform C# desktop application designed to help university students manage their academic life in one calm, organized workspace.

> **Current Status:** **Phase 09 — Testing, Quality Assurance & Hardening (Completed)**  
> CampusMate connects **Student Profile**, **Courses**, **Class Routine**, **Attendance Tracking**, **Assignments**, **Exams**, **Notes**, **Study Planner**, and the **Live 8-KPI Dashboard** directly to local SQLite (`~/Library/Application Support/CampusMate/campusmate.db`) using EF Core `10.0.15` across **2 migrations** (`InitialCreate` + `AddNotePinning`), audited clean across Phases 01–09:
> - **Class Routine (`RoutineView` / `RoutineViewModel` / `IClassRoutineService`):** Weekly Saturday–Friday grouped timetable sorted chronologically (`TimeOnly`), Today's running/upcoming/completed tracking, and exact overlap conflict detection (`newStart < existingEnd && newEnd > existingStart`).
> - **Attendance (`AttendanceView` / `AttendanceViewModel` / `IAttendanceService`):** Mark `Present`, `Absent`, or `Late`, auto-detect existing `(Course, ClassDate)` records into Update mode cleanly, filter & search history, calculate course-wise & **weighted overall percentage** (`AttendanceCalculator`), and protect parent courses.
> - **Assignments (`AssignmentsView` / `AssignmentsViewModel` / `IAssignmentService`):** Full CRUD, `Pending` / `In Progress` / `Submitted` workflow statuses, automatic local calendar-date `Overdue` calculation, search, multi-filtering, sorting, inline details, and non-mutating reminders.
> - **Exams (`ExamsView` / `ExamsViewModel` / `IExamService`):** Full CRUD across 7 categories (`Quiz`, `Class Test`, `Midterm`, `Final`, `Practical`, `Presentation`, `Other`), chronological upcoming vs historical completed separation without inferring pass/fail, and calendar-day countdowns.
> - **Notes (`NotesView` / `NotesViewModel` / `INoteService`):** Full CRUD for optional course-linked (`DeleteBehavior.SetNull`) and standalone study notes, clean multiline plain-text editor supporting Markdown-style headings/bullets with dirty-edit discard guard, SQLite-persisted pinning (`Notes.IsPinned`), inline Reader, wildcard-escaped `LIKE` search, and 5 sorts.
> - **Study Planner (`StudyPlannerView` / `StudyPlannerViewModel` / `IStudyPlannerService`):** Full CRUD (`StudyTask`) with nullable target dates & priorities, immediate Complete/Reopen toggling, dynamic Overdue/Pending/Completed calculation, Daily planning sections, Monday–Sunday Weekly board across month/year boundaries, and zero-safe completion progress `(Completed / Total) × 100` (`N/A` on 0).
> - **Live SQLite Dashboard (`DashboardView` / `IDashboardService`):** 8 live KPI cards, Today's classes, weighted overall attendance (`80%` threshold), active/overdue assignment & upcoming exam lists, deadline alerts, Recent Study Notes, Study Planner Overview + progress bar, and honest empty states.
> - **68 Passing Automated Tests + QA Hardening:** Verified EF connection ownership (`BUG-01`), lifecycle memory cleanup via `OnNavigatedFrom` (`BUG-02` & `BUG-08`), concurrent delete notices (`BUG-03`), literal SQL `LIKE` escaping (`BUG-04`), clean `dotnet format` (`BUG-06`), 0 vulnerable NuGet packages, `110/110` accessible AXAML buttons, Bengali/Unicode persistence, 1,095-row latency checks, full E2E restart simulation, and Skia Light & Dark visual renders.
> **Note:** Phase 10 (Final Production & University Submission) remains scoped for the final milestone.

---

## Visual Previews (Captured via Avalonia Headless Skia)

### Light & Dark Theme — Live Dashboard, Notes, Study Planner, Assignments & Exams Previews
![CampusMate Dashboard Light Theme](docs/screenshots/dashboard-light.png)
![CampusMate Dashboard Dark Theme](docs/screenshots/dashboard-dark.png)
![CampusMate Notes Light Theme](docs/screenshots/notes-light.png)
![CampusMate Study Planner Dark Theme](docs/screenshots/study-planner-dark.png)
![CampusMate Assignments Light Theme](docs/screenshots/assignments-light.png)
![CampusMate Exams Dark Theme](docs/screenshots/exams-dark.png)

---

## Technology Stack (Verified through Phase 09)

| Technology | Version / Choice | Role in CampusMate |
|---|---|---|
| **Language** | C# (`Nullable` enabled) | Application logic, ViewModels, Services, Models |
| **Framework** | `.NET 10.0` LTS (`10.0.404` SDK / `10.0.15` Runtime) | Cross-platform compilation & execution runtime |
| **Desktop UI** | Avalonia UI `12.2.0` (`Avalonia.Desktop`, `Avalonia.Themes.Fluent2`, `Avalonia.Fonts.Inter`) | Cross-platform UI rendering, vector `PathIcon`s, Light/Dark themes |
| **UI Markup** | XAML (`.axaml`) | Centralized Design Tokens, ControlTemplates, compiled bindings |
| **MVVM** | `CommunityToolkit.Mvvm` `8.4.2` | `ObservableObject`, `INotifyPropertyChanged`, `RelayCommand` |
| **Dependency Injection** | `Microsoft.Extensions.DependencyInjection` `10.0.15` | Composition Root wiring (`Singleton` & `Transient`) |
| **Testing** | `xunit.v3` `3.2.2` + `Avalonia.Headless.XUnit` `12.2.0` | Unit tests, Skia headless UI verification, QA regressions, E2E restart, and isolated SQLite integration tests (68 tests) |
| **Database** | SQLite + `Microsoft.EntityFrameworkCore.Sqlite` `10.0.15` (+ `Design` `10.0.15` & `dotnet-ef` `10.0.15`) | Local relational persistence (`~/Library/Application Support/CampusMate/campusmate.db`), WAL mode, Code-First migrations |

---

## macOS Setup Requirements

Verified on:
- **OS & Architecture:** macOS `27.2.1` (Build `26B131`), `arm64` (Apple Silicon)
- **SDK:** [.NET 10.0 SDK (LTS)](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) for macOS Arm64
- **VS Code Extensions:** `ms-dotnettools.csharp`, `ms-dotnettools.csdevkit`, `ms-dotnettools.vscode-dotnet-runtime`, `AvaloniaTeam.vscode-avalonia`

---

## Build, Test & Run Commands

```bash
cd /Users/nishan/CampusMate

# Restore NuGet dependencies
dotnet restore CampusMate.sln

# Build the entire solution (App + Tests)
dotnet build CampusMate.sln

# Run all unit, headless UI, database, CRUD, regression, E2E & perf tests (68 tests)
dotnet test CampusMate.sln

# Launch the macOS desktop application
dotnet run --project CampusMate/CampusMate.csproj

# Check applied/pending EF Core database migrations
dotnet ef migrations list --project CampusMate/CampusMate.csproj --startup-project CampusMate/CampusMate.csproj
```

---

## Documentation Directory Overview

All guides live inside [`docs/`](docs/) and are written in an accessible **English + বাংলা (Bilingual)** format for easy learning and university viva preparation:

| Document | Description |
|---|---|
| [`docs/01_ENVIRONMENT_SETUP.md`](docs/01_ENVIRONMENT_SETUP.md) | macOS Apple Silicon setup, SDK vs Runtime, `.NET 10 LTS`, VS Code config |
| [`docs/01_PROJECT_SETUP_EXPLAINED.md`](docs/01_PROJECT_SETUP_EXPLAINED.md) | Phase 01 scaffolding, NuGet packages, and baseline entry files |
| [`docs/02_PROJECT_ARCHITECTURE.md`](docs/02_PROJECT_ARCHITECTURE.md) | MVVM architecture, application layers, Mermaid diagram, benefits & limits |
| [`docs/02_MVVM_EXPLAINED.md`](docs/02_MVVM_EXPLAINED.md) | Model, View, ViewModel, `INotifyPropertyChanged`, `ICommand`, data binding |
| [`docs/03_UI_UX_DESIGN_SYSTEM.md`](docs/03_UI_UX_DESIGN_SYSTEM.md) | Color tokens (`Dark`/`Light`), typography, 4px spacing, shape & surface hierarchy |
| [`docs/03_XAML_GUIDE.md`](docs/03_XAML_GUIDE.md) | Practical XAML layouts, `StaticResource` vs `DynamicResource`, styles |
| [`docs/THEME_SYSTEM.md`](docs/THEME_SYSTEM.md) | Theme dictionaries, live switching (`IThemeService`), adding new tokens |
| [`docs/REUSABLE_COMPONENTS.md`](docs/REUSABLE_COMPONENTS.md) | Usage & property guide for all 10 reusable UI components & styles |
| [`docs/DASHBOARD_EXPLAINED.md`](docs/DASHBOARD_EXPLAINED.md) | Dashboard layout, sample preview service, and Phase 04 SQLite transition |
| [`docs/ACCESSIBILITY_GUIDE.md`](docs/ACCESSIBILITY_GUIDE.md) | Contrast, non-color status indicators, focus visibility, and limitations |
| [`docs/NAVIGATION_SYSTEM.md`](docs/NAVIGATION_SYSTEM.md) | `NavigationService`, `ViewLocator`, sidebar navigation, adding new pages |
| [`docs/DEPENDENCY_INJECTION_GUIDE.md`](docs/DEPENDENCY_INJECTION_GUIDE.md) | Service registration, Singleton vs Transient lifetimes, constructor injection |
| [`docs/CODE_EXPLANATION.md`](docs/CODE_EXPLANATION.md) | Code walkthroughs & C# concept summaries across Phases 02–03 |
| [`docs/04_DATABASE_ARCHITECTURE.md`](docs/04_DATABASE_ARCHITECTURE.md) | Phase 04 database layers, `IDbContextFactory`, startup lifecycle & DI wiring |
| [`docs/04_SQLITE_SETUP.md`](docs/04_SQLITE_SETUP.md) | SQLite selection, macOS `Application Support` path, WAL mode & `sqlite3` CLI |
| [`docs/04_EF_CORE_EXPLAINED.md`](docs/04_EF_CORE_EXPLAINED.md) | ORM concepts, `DbContext`, `DbSet<T>`, Fluent API, enums & parameterized LINQ |
| [`docs/DATABASE_SCHEMA.md`](docs/DATABASE_SCHEMA.md) | Complete 8-table schema blueprint, column types, constraints & ER diagram |
| [`docs/DATABASE_RELATIONSHIPS.md`](docs/DATABASE_RELATIONSHIPS.md) | Foreign keys, `Restrict` vs `SetNull` rules, unique/check constraints & indexes |
| [`docs/MIGRATIONS_GUIDE.md`](docs/MIGRATIONS_GUIDE.md) | `InitialCreate`, `__EFMigrationsHistory`, `MigrateAsync` & adding new migrations |
| [`docs/DATA_PERSISTENCE_GUIDE.md`](docs/DATA_PERSISTENCE_GUIDE.md) | Persistence across restarts, UTC timestamps, transactions, backups & reset |
| [`docs/DATABASE_ERROR_HANDLING.md`](docs/DATABASE_ERROR_HANDLING.md) | `DatabaseErrorTranslator`, `DatabaseOperationException` & safe startup handling |
| [`docs/DATABASE_TESTING_GUIDE.md`](docs/DATABASE_TESTING_GUIDE.md) | Isolated temp SQLite tests, constraint/rollback checks & `xunit.v3` tips |
| [`docs/04_CODE_EXPLANATION.md`](docs/04_CODE_EXPLANATION.md) | Section-by-section Phase 04 code walkthrough & impact analysis |
| [`docs/04_LEARNING_NOTES.md`](docs/04_LEARNING_NOTES.md) | 18 foundational database concepts with CampusMate examples (`English + বাংলা`) |
| [`docs/04_VIVA_QUESTIONS.md`](docs/04_VIVA_QUESTIONS.md) | 20+ DB viva Q&As (`English + বাংলা`), SQL/LINQ examples & common mistakes |
| [`docs/05_STUDENT_MANAGEMENT.md`](docs/05_STUDENT_MANAGEMENT.md) | Active Student Profile module design, UI states & single-profile rules |
| [`docs/05_COURSE_MANAGEMENT.md`](docs/05_COURSE_MANAGEMENT.md) | Courses CRUD, credit tracking, FK safety & Light/Dark previews |
| [`docs/05_CRUD_OPERATIONS_EXPLAINED.md`](docs/05_CRUD_OPERATIONS_EXPLAINED.md) | Step-by-step Create, Read, Update & Delete EF Core guide |
| [`docs/05_FORM_VALIDATION_GUIDE.md`](docs/05_FORM_VALIDATION_GUIDE.md) | Shared `AcademicValidators`, UI + Service validation & data preservation |
| [`docs/05_MVVM_DATA_FLOW.md`](docs/05_MVVM_DATA_FLOW.md) | View -> ViewModel -> Service -> EF Core execution sequence |
| [`docs/05_DATABASE_INTEGRATION.md`](docs/05_DATABASE_INTEGRATION.md) | Phase 05 SQLite reuse, tracking vs `AsNoTracking` & persistence across restarts |
| [`docs/05_SEARCH_FILTER_SORT.md`](docs/05_SEARCH_FILTER_SORT.md) | Case-insensitive `LIKE` search, credit filter, 4 sorts & query cancellation |
| [`docs/05_UI_COMPONENTS_EXPLAINED.md`](docs/05_UI_COMPONENTS_EXPLAINED.md) | Reusable cards, forms, `FeedbackBanner`, `ConfirmationDialog` & styling |
| [`docs/05_CODE_EXPLANATION.md`](docs/05_CODE_EXPLANATION.md) | Section-by-section Phase 05 code walkthrough & thread-safety fix |
| [`docs/05_LEARNING_NOTES.md`](docs/05_LEARNING_NOTES.md) | 18 MVVM/CRUD beginner concepts & complete "Add Course" flow (`English + বাংলা`) |
| [`docs/05_TESTING_REPORT.md`](docs/05_TESTING_REPORT.md) | Automated (44 tests), headless visual & Section 17 manual checklists |
| [`docs/05_VIVA_QUESTIONS.md`](docs/05_VIVA_QUESTIONS.md) | 25 Viva Q&As, 10 practicals, 10 code explanations & 5 debugging scenarios |
| [`docs/06_CLASS_ROUTINE_MANAGEMENT.md`](docs/06_CLASS_ROUTINE_MANAGEMENT.md) | Weekly routine (Sat–Fri), `TimeOnly`, Today tracking & schedule CRUD |
| [`docs/06_ATTENDANCE_MANAGEMENT.md`](docs/06_ATTENDANCE_MANAGEMENT.md) | Attendance marking, auto-update duplicate guard, history filters & delete |
| [`docs/06_ATTENDANCE_CALCULATION.md`](docs/06_ATTENDANCE_CALCULATION.md) | Course-wise & weighted overall attendance formulas (`AttendanceCalculator`) |
| [`docs/06_SCHEDULE_CONFLICT_DETECTION.md`](docs/06_SCHEDULE_CONFLICT_DETECTION.md) | Overlap interval check (`newStart < existingEnd && newEnd > existingStart`) |
| [`docs/06_MVVM_DATA_FLOW.md`](docs/06_MVVM_DATA_FLOW.md) | Phase 06 View -> ViewModel -> Service -> SQLite data flows |
| [`docs/06_DATABASE_INTEGRATION.md`](docs/06_DATABASE_INTEGRATION.md) | Phase 06 schema reuse, FKs, composite index & tracking modes |
| [`docs/06_DASHBOARD_INTEGRATION.md`](docs/06_DASHBOARD_INTEGRATION.md) | Live SQLite Dashboard integration & refresh workflow |
| [`docs/06_UI_COMPONENTS_EXPLAINED.md`](docs/06_UI_COMPONENTS_EXPLAINED.md) | `ScheduleCard`, `ScheduleForm`, `AttendanceSummaryCard`, `AttendanceForm` |
| [`docs/06_CODE_EXPLANATION.md`](docs/06_CODE_EXPLANATION.md) | Complete per-file Phase 06 reference & Viva takeaways |
| [`docs/06_LEARNING_NOTES.md`](docs/06_LEARNING_NOTES.md) | All Phase 06 Routine, Attendance & LINQ concepts (`English + বাংলা`) |
| [`docs/06_TESTING_REPORT.md`](docs/06_TESTING_REPORT.md) | Automated (51 tests), formula proofs & headless visual UI report |
| [`docs/06_VIVA_QUESTIONS.md`](docs/06_VIVA_QUESTIONS.md) | 30 Viva Q&As, 10 practicals, 10 code explanations & 8 debugging cases |
| [`docs/07_ASSIGNMENT_MANAGEMENT.md`](docs/07_ASSIGNMENT_MANAGEMENT.md) | Assignment CRUD, SQLite `Courses` FK integration, details panel & workflow |
| [`docs/07_EXAM_MANAGEMENT.md`](docs/07_EXAM_MANAGEMENT.md) | Exam CRUD, 7 categories, calendar dates & upcoming/completed tracking |
| [`docs/07_ASSIGNMENT_STATUS_SYSTEM.md`](docs/07_ASSIGNMENT_STATUS_SYSTEM.md) | Stored workflow (`Pending`/`InProgress`/`Submitted`) vs calculated `Overdue` |
| [`docs/07_DEADLINE_TRACKING.md`](docs/07_DEADLINE_TRACKING.md) | Local date normalization, `Due Today`/`Tomorrow`/`Soon` & non-mutating alerts |
| [`docs/07_EXAM_SCHEDULING.md`](docs/07_EXAM_SCHEDULING.md) | Calendar-day exam countdowns (`DayNumber`) & chronological sorting |
| [`docs/07_DASHBOARD_INTEGRATION.md`](docs/07_DASHBOARD_INTEGRATION.md) | 6 live KPIs, single-pass overview queries & automatic refresh |
| [`docs/07_MVVM_DATA_FLOW.md`](docs/07_MVVM_DATA_FLOW.md) | End-to-end Phase 07 UI -> ViewModel -> Validator -> Service -> SQLite flow |
| [`docs/07_DATABASE_INTEGRATION.md`](docs/07_DATABASE_INTEGRATION.md) | Phase 04 schema reuse, enum conversions, `LIKE` search & error safety |
| [`docs/07_UI_COMPONENTS_EXPLAINED.md`](docs/07_UI_COMPONENTS_EXPLAINED.md) | `DeadlineAlertBanner`, `AssignmentCard`/`Form`, `ExamCard`/`Form` |
| [`docs/07_CODE_EXPLANATION.md`](docs/07_CODE_EXPLANATION.md) | Complete per-file Phase 07 reference & Viva takeaways |
| [`docs/07_LEARNING_NOTES.md`](docs/07_LEARNING_NOTES.md) | All Phase 07 Assignment, Exam, LINQ & EF Core concepts (`English + বাংলা`) |
| [`docs/07_TESTING_REPORT.md`](docs/07_TESTING_REPORT.md) | Automated (`57` tests), Skia screenshot audit & Section 19 status |
| [`docs/07_VIVA_QUESTIONS.md`](docs/07_VIVA_QUESTIONS.md) | 30 Viva Q&As, 10 practicals, 10 code explanations & 8 debugging cases |
| [`docs/08_NOTES_MANAGEMENT.md`](docs/08_NOTES_MANAGEMENT.md) | Notes CRUD, optional `Course` link (`SetNull`), pinning & reader overview |
| [`docs/08_NOTE_EDITOR_EXPLAINED.md`](docs/08_NOTE_EDITOR_EXPLAINED.md) | Clean multiline editor, `AcademicValidators.ValidateNote` & dirty-edit guard |
| [`docs/08_NOTES_ORGANIZATION.md`](docs/08_NOTES_ORGANIZATION.md) | Course/Independent filtering, SQLite pinning, `LIKE` search & 5 sort modes |
| [`docs/08_STUDY_PLANNER.md`](docs/08_STUDY_PLANNER.md) | StudyTask CRUD, dynamic Overdue/Pending/Completed status & Complete/Reopen |
| [`docs/08_DAILY_PLANNING.md`](docs/08_DAILY_PLANNING.md) | TodayTasks, Overdue & Upcoming backlog, SelectedDayTasks & undated goals |
| [`docs/08_WEEKLY_PLANNING.md`](docs/08_WEEKLY_PLANNING.md) | Monday–Sunday week anchoring (`GetMondayOfWeek`) across month/year boundaries |
| [`docs/08_STUDY_PROGRESS_CALCULATION.md`](docs/08_STUDY_PROGRESS_CALCULATION.md) | `(Completed / Total) × 100`, zero-safe `"N/A"` & honest progress boundaries |
| [`docs/08_DASHBOARD_INTEGRATION.md`](docs/08_DASHBOARD_INTEGRATION.md) | 8 live KPI cards, Recent Study Notes & Study Planner Overview integration |
| [`docs/08_MVVM_DATA_FLOW.md`](docs/08_MVVM_DATA_FLOW.md) | End-to-end Phase 08 UI -> ViewModel -> Service -> SQLite flows |
| [`docs/08_DATABASE_INTEGRATION.md`](docs/08_DATABASE_INTEGRATION.md) | `AddNotePinning` additive migration, `(IsPinned, UpdatedAt)` index & FKs |
| [`docs/08_UI_COMPONENTS_EXPLAINED.md`](docs/08_UI_COMPONENTS_EXPLAINED.md) | `NoteCard`, `NoteEditor`, `StudyTaskCard`, `StudyTaskForm` components |
| [`docs/08_CODE_EXPLANATION.md`](docs/08_CODE_EXPLANATION.md) | Line-by-line Phase 08 services, calculator & ViewModel walkthrough |
| [`docs/08_LEARNING_NOTES.md`](docs/08_LEARNING_NOTES.md) | Phase 08 C#, EF Core, calendar arithmetic & dirty-edit learning takeaways |
| [`docs/08_TESTING_REPORT.md`](docs/08_TESTING_REPORT.md) | Automated (`62` tests), Skia screenshot inspection & Section 23 status |
| [`docs/08_VIVA_QUESTIONS.md`](docs/08_VIVA_QUESTIONS.md) | 36 Viva Q&As, 12 practicals, 10 code explanations & 8 debugging scenarios |
| [`docs/09_QA_MASTER_REPORT.md`](docs/09_QA_MASTER_REPORT.md) | Complete Phase 09 Quality Assurance audit across Phases 01–09 |
| [`docs/09_TESTING_STRATEGY.md`](docs/09_TESTING_STRATEGY.md) | Five-tier Unit, Integration, UI, Regression & Manual testing pyramid |
| [`docs/09_UNIT_TESTING_GUIDE.md`](docs/09_UNIT_TESTING_GUIDE.md) | Pure domain math & validator unit testing suite |
| [`docs/09_INTEGRATION_TESTING_GUIDE.md`](docs/09_INTEGRATION_TESTING_GUIDE.md) | Multi-layer ViewModel -> Service -> EF Core SQLite integration tests |
| [`docs/09_UI_TESTING_GUIDE.md`](docs/09_UI_TESTING_GUIDE.md) | Headless Skia pixel rendering, resize (`920×600`) & visual fixes |
| [`docs/09_DATABASE_TESTING.md`](docs/09_DATABASE_TESTING.md) | Real SQLite constraints, migrations, FKs, rollback & `BUG-01` fix |
| [`docs/09_DATA_INTEGRITY_REPORT.md`](docs/09_DATA_INTEGRITY_REPORT.md) | `Restrict` vs `SetNull` referential integrity & temporal state guarantees |
| [`docs/09_EDGE_CASE_TESTING.md`](docs/09_EDGE_CASE_TESTING.md) | Bengali/Unicode, length limits, `LIKE` escaping & concurrent deletes |
| [`docs/09_ERROR_HANDLING_AUDIT.md`](docs/09_ERROR_HANDLING_AUDIT.md) | Exception translation, cancellation safety & non-fake delete banners |
| [`docs/09_SECURITY_REVIEW.md`](docs/09_SECURITY_REVIEW.md) | NuGet vulnerability scan (`0` issues), parameterized SQL & local privacy |
| [`docs/09_PERFORMANCE_REVIEW.md`](docs/09_PERFORMANCE_REVIEW.md) | `1,095+` row benchmark, `AsNoTracking` & GC `WeakReference` verification |
| [`docs/09_ACCESSIBILITY_REVIEW.md`](docs/09_ACCESSIBILITY_REVIEW.md) | `110/110` accessible AXAML buttons, non-color badges & Light/Dark contrast |
| [`docs/09_REGRESSION_TEST_REPORT.md`](docs/09_REGRESSION_TEST_REPORT.md) | Full `68`-test passing regression verification across Phases 01–09 |
| [`docs/09_BUG_FIX_LOG.md`](docs/09_BUG_FIX_LOG.md) | Complete `BUG-01`–`BUG-09` defect log, root causes, fixes & proof |
| [`docs/09_CODE_QUALITY_REPORT.md`](docs/09_CODE_QUALITY_REPORT.md) | `dotnet format` verification, zero-warning build & dead code removal |
| [`docs/09_MANUAL_TEST_CHECKLIST.md`](docs/09_MANUAL_TEST_CHECKLIST.md) | Reproducible hands-on macOS desktop E2E walkthrough checklist |
| [`docs/09_CODE_EXPLANATION.md`](docs/09_CODE_EXPLANATION.md) | Line-by-line Phase 09 QA fix & `QualityAssuranceTests.cs` explanations |
| [`docs/09_LEARNING_NOTES.md`](docs/09_LEARNING_NOTES.md) | All 25 Software Testing & QA concepts taught with CampusMate code |
| [`docs/09_VIVA_QUESTIONS.md`](docs/09_VIVA_QUESTIONS.md) | `97` QA Viva questions, practicals, debugging cases, DB & automation Qs |
| [`docs/ARCHITECTURE_DECISIONS.md`](docs/ARCHITECTURE_DECISIONS.md) | Architectural Decision Records (ADRs 01–20 across Phases 02–09) |
| [`docs/PROJECT_STRUCTURE.md`](docs/PROJECT_STRUCTURE.md) | Complete folder and file map across `CampusMate/`, `CampusMate.Tests/`, `docs/` |
| [`docs/TECHNOLOGY_STACK.md`](docs/TECHNOLOGY_STACK.md) | Beginner explanations of C#, .NET, Avalonia, XAML, MVVM, DI, xUnit, SQLite & EF Core |
| [`docs/COMMAND_REFERENCE.md`](docs/COMMAND_REFERENCE.md) | Exact terminal commands (`dotnet`, `dotnet ef`, `sqlite3`) and troubleshooting |
| [`docs/LEARNING_NOTES.md`](docs/LEARNING_NOTES.md) | Phase 01–09 learning guide index: Q&As, exercises, mistakes & Viva Q&As |

---

## Future Project Phases (Planned — Not Yet Implemented)

- **Upcoming Submission Phase (Phase 10):** Final Production Packaging & University Submission Preparation.
