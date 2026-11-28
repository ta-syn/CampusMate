# CampusMate — Student Life Manager

**CampusMate** is a cross-platform C# desktop application designed to help university students manage their academic life in one calm, organized workspace.

> **Current Status:** **Phase 02 — Architecture & Navigation Shell (Completed)**  
> CampusMate now includes a full **MVVM + Dependency Injection (`Microsoft.Extensions.DependencyInjection`)** architecture, a sidebar navigation shell (`MainWindow`), `INavigationService`, an explicit `ViewLocator`, 10 connected navigation destinations, and 27 passing xUnit tests.  
> **Note:** Individual feature modules (full Dashboard analytics, Student CRUD, Courses CRUD, Attendance, Assignments, Exams, Notes, Study Planner, and SQLite/EF Core persistence) are **planned for future phases and are not implemented yet**.

---

## Main Objective

Build a practical, beginner-friendly desktop application that enables university students to manage:

- Dashboard overview
- Student academic profile
- Courses and semester details
- Class routines and weekly schedules
- Attendance tracking
- Assignments and deadlines
- Exams and preparation checklists
- Course notes and study planner

---

## Technology Stack (Verified for Phase 02)

| Technology | Version / Choice | Role in CampusMate |
|---|---|---|
| **Language** | C# (`Nullable` enabled) | Application logic, ViewModels, Services, and domain models |
| **Framework** | `.NET 10.0` LTS (`10.0.404` SDK / `10.0.15` Runtime) | Cross-platform compilation, execution runtime, and base libraries |
| **Desktop UI** | Avalonia UI `12.2.0` (`Avalonia.Desktop`, `Avalonia.Themes.Fluent2`, `Avalonia.Fonts.Inter`) | Cross-platform desktop UI rendering on macOS, Windows, and Linux |
| **UI Markup** | XAML (`.axaml`) | Declarative shell layout, compiled bindings (`x:DataType`), Light/Dark styles |
| **MVVM** | `CommunityToolkit.Mvvm` `8.4.2` | `ObservableObject`, `INotifyPropertyChanged` (`SetProperty`), and `RelayCommand<T>` |
| **Dependency Injection** | `Microsoft.Extensions.DependencyInjection` `10.0.15` | Composition Root wiring with `Singleton` and `Transient` lifetimes |
| **Testing** | xUnit `2.9.3` (`CampusMate.Tests`) | Unit verification for `BaseViewModel`, DI, `NavigationService`, `MainViewModel`, and `ViewLocator` |
| **Database (Planned)** | SQLite + Entity Framework Core 10 | Local data persistence (reserved for a future phase) |
| **IDE & VCS** | VS Code `1.147.0` (`arm64`) + Git `2.56.0` | Primary IDE (C#, C# Dev Kit, Avalonia extensions) and version control |

---

## Architecture & Navigation Destinations (Phase 02)

`App.axaml.cs` acts as the Composition Root using `Infrastructure/ServiceRegistration.cs`, creating `MainViewModel` with `INavigationService` and `IAppInfoService`. Clicking any sidebar button executes `MainViewModel.NavigateCommand`, updates `CurrentPage` via `NavigationService`, and renders the corresponding View through `Infrastructure/ViewLocator.cs`.

Implemented initial shell destinations:
1. **Dashboard** *(displays `"Welcome to CampusMate — Your Personal University Life Manager"`)*
2. **Student Profile**
3. **Courses**
4. **Class Routine**
5. **Attendance**
6. **Assignments**
7. **Exams**
8. **Notes**
9. **Study Planner**
10. **Settings** *(displays live read-only runtime info from `IAppInfoService`)*

---

## macOS Setup Requirements

Verified on:
- **Operating System:** macOS `27.2.1` (Build `26B131`)
- **CPU Architecture:** `arm64` (Apple Silicon)
- **Required SDK:** [.NET 10.0 SDK (LTS)](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) for macOS Arm64
- **VS Code Extensions:** `ms-dotnettools.csharp`, `ms-dotnettools.csdevkit`, `ms-dotnettools.vscode-dotnet-runtime`, `AvaloniaTeam.vscode-avalonia`

---

## Build, Test & Run Commands

```bash
cd /Users/nishan/CampusMate

# Restore NuGet dependencies
dotnet restore CampusMate.sln

# Build the entire solution (App + Tests)
dotnet build CampusMate.sln

# Run automated unit tests (27 tests)
dotnet test CampusMate.sln

# Launch the desktop application
dotnet run --project CampusMate/CampusMate.csproj
```

---

## Documentation Directory Overview

All guides live inside [`docs/`](docs/) and are written in an accessible **English + বাংলা (Bilingual)** format for easy understanding and university viva preparation:

| Document | Description |
|---|---|
| [`docs/01_ENVIRONMENT_SETUP.md`](docs/01_ENVIRONMENT_SETUP.md) | macOS Apple Silicon setup, SDK vs Runtime, Avalonia templates, and VS Code config |
| [`docs/01_PROJECT_SETUP_EXPLAINED.md`](docs/01_PROJECT_SETUP_EXPLAINED.md) | Phase 01 scaffolding, NuGet packages, and baseline file walkthroughs |
| [`docs/02_PROJECT_ARCHITECTURE.md`](docs/02_PROJECT_ARCHITECTURE.md) | MVVM architecture, application layers, Mermaid diagram, benefits, and limitations |
| [`docs/02_MVVM_EXPLAINED.md`](docs/02_MVVM_EXPLAINED.md) | Model, View, ViewModel, `INotifyPropertyChanged`, `ICommand`, and data binding |
| [`docs/NAVIGATION_SYSTEM.md`](docs/NAVIGATION_SYSTEM.md) | `NavigationService`, `ViewLocator`, sidebar buttons, and how to add new pages |
| [`docs/DEPENDENCY_INJECTION_GUIDE.md`](docs/DEPENDENCY_INJECTION_GUIDE.md) | Service registration, Singleton vs Transient lifetimes, and constructor injection |
| [`docs/CODE_EXPLANATION.md`](docs/CODE_EXPLANATION.md) | Phase 02 code explanations across models, services, ViewModels, DI, and Views |
| [`docs/ARCHITECTURE_DECISIONS.md`](docs/ARCHITECTURE_DECISIONS.md) | Architectural Decision Records (ADRs) with alternatives and trade-offs |
| [`docs/PROJECT_STRUCTURE.md`](docs/PROJECT_STRUCTURE.md) | Complete folder and file map across `CampusMate/`, `CampusMate.Tests/`, and `docs/` |
| [`docs/TECHNOLOGY_STACK.md`](docs/TECHNOLOGY_STACK.md) | Beginner explanations of C#, .NET, Avalonia, XAML, MVVM, NuGet, Git, and SQLite |
| [`docs/COMMAND_REFERENCE.md`](docs/COMMAND_REFERENCE.md) | Exact terminal commands, flags, expected results, and troubleshooting |
| [`docs/LEARNING_NOTES.md`](docs/LEARNING_NOTES.md) | Core concepts, SOLID basics, 12 Q&As, 8 exercises, common mistakes, and 10 viva Q&As |

---

## Future Project Phases (Planned — Not Yet Implemented)

- **Phase 03:** Full Dashboard overview UI
- **Subsequent Phases:** SQLite + Entity Framework Core 10 integration (`Data/`), Student Profile, Courses, Class Routine, Attendance, Assignments, Exams, Notes, and Study Planner implementations
