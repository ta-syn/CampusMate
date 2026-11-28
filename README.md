# CampusMate — Student Life Manager

**CampusMate** is a cross-platform C# desktop application designed to help university students manage their academic life in one calm, organized workspace.

> **Current Status:** **Phase 03 — Premium UI/UX & Design System (Completed)**  
> CampusMate features a centralized Light & Dark Design System (`Tokens.axaml`, `Icons.axaml`, `AppStyles.axaml`), instant runtime theme switching (`IThemeService`), a grouped sidebar shell (`MAIN`, `ACADEMICS`, `PRODUCTIVITY`, `SYSTEM`), reusable UI components (`SummaryCard`, `SectionHeader`, `StatusBadge`, `SearchField`, `EmptyState`, `LoadingState`, `PageContainer`, `FormField`, `AppHeader`), a structured Dashboard preview using clearly labeled sample data, and **31 passing tests** including Skia-rendered headless UI verification.  
> **Note:** SQLite + Entity Framework Core persistence and live module CRUD (Profile, Courses, Routine, Attendance, Assignments, Exams, Notes, Study Planner) belong to **Phase 04+** and are **not implemented yet**.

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
| **Testing** | `xunit.v3` `3.2.2` + `Avalonia.Headless.XUnit` `12.2.0` | Unit tests + Skia headless UI & theme verification (31 tests) |
| **Database (Planned)** | SQLite + Entity Framework Core 10 | Reserved for **Phase 04+** |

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

# Run all unit & headless UI tests (31 tests)
dotnet test CampusMate.sln

# Launch the macOS desktop application
dotnet run --project CampusMate/CampusMate.csproj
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
| [`docs/ARCHITECTURE_DECISIONS.md`](docs/ARCHITECTURE_DECISIONS.md) | Architectural Decision Records (ADRs) with alternatives & trade-offs |
| [`docs/PROJECT_STRUCTURE.md`](docs/PROJECT_STRUCTURE.md) | Complete folder and file map across `CampusMate/`, `CampusMate.Tests/`, `docs/` |
| [`docs/TECHNOLOGY_STACK.md`](docs/TECHNOLOGY_STACK.md) | Beginner explanations of C#, .NET, Avalonia, XAML, MVVM, DI, xUnit, SQLite |
| [`docs/COMMAND_REFERENCE.md`](docs/COMMAND_REFERENCE.md) | Exact terminal commands, arguments, expected outputs, and troubleshooting |
| [`docs/LEARNING_NOTES.md`](docs/LEARNING_NOTES.md) | Full learning guide: 15 Q&As, 10 UI exercises, mistakes, and 12 Viva Q&As |

---

## Future Project Phases (Planned — Not Yet Implemented)

- **Phase 04:** SQLite + Entity Framework Core 10 integration (`Data/`), database schema & migrations
- **Module Phases:** Live Student Profile, Courses, Class Routine, Attendance, Assignments, Exams, Notes, Study Planner, and persistent Theme Settings
