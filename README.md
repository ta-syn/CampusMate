# CampusMate — Student Life Manager

**CampusMate** is a cross-platform C# desktop application designed to help university students manage their academic life in one calm, organized workspace.

> **Current Status:** **Phase 04 — SQLite & Entity Framework Core 10 Database Engineering (Completed)**  
> CampusMate now combines the Phase 03 Light & Dark Design System (`Tokens.axaml`, `Icons.axaml`, `AppStyles.axaml`, instant `IThemeService` switching, grouped sidebar, 10 destinations, and reusable UI kit) with a complete **local SQLite + Entity Framework Core `10.0.15` database foundation**:
> - **8 Relational Entities + Fluent API Configurations:** `Students`, `Courses`, `ClassSchedules`, `Attendances`, `Assignments`, `Exams`, `Notes`, and `StudyTasks` configured via `IEntityTypeConfiguration<T>`.
> - **Safe macOS Local Storage (`DatabasePathProvider`):** Stored outside source & build folders at `~/Library/Application Support/CampusMate/campusmate.db` with `ForeignKeys=True` and `PRAGMA journal_mode=WAL;`.
> - **Safe Migrations & Error Handling:** Initial `InitialCreate` migration, idempotent startup `MigrateAsync()` via `IDatabaseInitializer` (never calling `EnsureDeleted()`), explicit transactions (`IDatabaseService`), and user-safe error translation (`DatabaseErrorTranslator` -> `DatabaseOperationException`).
> - **37 Passing Automated Tests:** 31 UI/MVVM/DI/Headless tests + 6 isolated SQLite persistence, constraint, delete-behavior, rollback, and error-translation tests.  
> **Note:** Full interactive CRUD UI workflows (Profile, Courses, Routine, Attendance, Assignments, Exams, Notes, Study Planner) remain reserved for **Phase 05+**; Phase 04 exposes live SQLite path & connection health cleanly inside **Settings**.

---

## Visual Previews (Captured via Avalonia Headless Skia)

### Light Theme — Dashboard Preview
![CampusMate Dashboard Light Theme](docs/screenshots/dashboard-light.png)

### Dark Theme — Dashboard Preview
![CampusMate Dashboard Dark Theme](docs/screenshots/dashboard-dark.png)

---

## Technology Stack (Verified for Phase 03)

| Technology | Version / Choice | Role in CampusMate |
|---|---|---|
| **Language** | C# (`Nullable` enabled) | Application logic, ViewModels, Services, Models |
| **Framework** | `.NET 10.0` LTS (`10.0.404` SDK / `10.0.15` Runtime) | Cross-platform compilation & execution runtime |
| **Desktop UI** | Avalonia UI `12.2.0` (`Avalonia.Desktop`, `Avalonia.Themes.Fluent2`, `Avalonia.Fonts.Inter`) | Cross-platform UI rendering, vector `PathIcon`s, Light/Dark themes |
| **UI Markup** | XAML (`.axaml`) | Centralized Design Tokens, ControlTemplates, compiled bindings |
| **MVVM** | `CommunityToolkit.Mvvm` `8.4.2` | `ObservableObject`, `INotifyPropertyChanged`, `RelayCommand` |
| **Dependency Injection** | `Microsoft.Extensions.DependencyInjection` `10.0.15` | Composition Root wiring (`Singleton` & `Transient`) |
| **Testing** | `xunit.v3` `3.2.2` + `Avalonia.Headless.XUnit` `12.2.0` | Unit tests, Skia headless UI verification, and isolated SQLite integration tests (37 tests) |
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

# Run all unit, headless UI, and database tests (37 tests)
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
| [`docs/ARCHITECTURE_DECISIONS.md`](docs/ARCHITECTURE_DECISIONS.md) | Architectural Decision Records (ADRs) across Phases 02–04 |
| [`docs/PROJECT_STRUCTURE.md`](docs/PROJECT_STRUCTURE.md) | Complete folder and file map across `CampusMate/`, `CampusMate.Tests/`, `docs/` |
| [`docs/TECHNOLOGY_STACK.md`](docs/TECHNOLOGY_STACK.md) | Beginner explanations of C#, .NET, Avalonia, XAML, MVVM, DI, xUnit, SQLite & EF Core |
| [`docs/COMMAND_REFERENCE.md`](docs/COMMAND_REFERENCE.md) | Exact terminal commands (`dotnet`, `dotnet ef`, `sqlite3`) and troubleshooting |
| [`docs/LEARNING_NOTES.md`](docs/LEARNING_NOTES.md) | Phase 01–03 UI/MVVM learning guide: Q&As, exercises, mistakes & Viva Q&As |

---

## Future Project Phases (Planned — Not Yet Implemented)

- **Module CRUD Phases (Phase 05+):** Live Student Profile, Courses, Class Routine, Attendance, Assignments, Exams, Notes, Study Planner, and persistent Theme Settings backed by the Phase 04 SQLite database.
