# Project Structure — CampusMate

This document maps every folder and file inside `/Users/nishan/CampusMate` in Phase 01, explains why it exists, what depends on it, and which folders are reserved for future phases.

---

## Directory Tree (Phase 01)

```text
CampusMate/                                 # Workspace & Git repository root (/Users/nishan/CampusMate)
├── .gitignore                              # Excludes bin/, obj/, and IDE/OS artifacts from Git
├── CampusMate.sln                          # .NET solution file linking projects together
├── README.md                               # Project overview, setup, build/run instructions
├── docs/                                   # Beginner-friendly technical & learning documentation
│   ├── 01_ENVIRONMENT_SETUP.md
│   ├── 01_PROJECT_SETUP_EXPLAINED.md
│   ├── PROJECT_STRUCTURE.md
│   ├── TECHNOLOGY_STACK.md
│   ├── COMMAND_REFERENCE.md
│   └── LEARNING_NOTES.md
└── CampusMate/                             # Main Avalonia C# Desktop Application project
    ├── CampusMate.csproj                   # Project manifest, .NET 10 target, NuGet packages
    ├── Program.cs                          # Entry point (Main) & AppBuilder startup config
    ├── App.axaml                           # Global Application XAML (theme, ViewLocator, styles)
    ├── App.axaml.cs                        # Application lifecycle & MainWindow creation
    ├── ViewLocator.cs                      # Automatic ViewModel -> View convention resolver
    ├── app.manifest                        # Windows compatibility manifest (cross-platform)
    ├── Assets/
    │   └── avalonia-logo.ico               # Application window icon embedded as AvaloniaResource
    ├── Models/                             # Reserved (empty) for future domain entities
    ├── Styles/
    │   └── AppStyles.axaml                 # Light/Dark theme brushes & Welcome UI styles
    ├── ViewModels/
    │   ├── ViewModelBase.cs                # Shared base class inheriting ObservableObject
    │   └── MainViewModel.cs                # Presentation properties for Welcome screen
    └── Views/
        ├── MainWindow.axaml                # Main desktop window & Welcome screen UI
        └── MainWindow.axaml.cs             # Window code-behind (InitializeComponent)
```

*(Note: `CampusMate/bin/` and `CampusMate/obj/` are created automatically when running `dotnet restore` or `dotnet build`. They are generated build outputs and ignored by `.gitignore`.)*

---

## Detailed File & Folder Inventory

### Root Level (`/Users/nishan/CampusMate`)

| Path | Purpose & Contents | Dependencies / Dependents | Phase Status |
|---|---|---|---|
| `.gitignore` | Prevents compiled binaries (`bin/`, `obj/`), NuGet caches, and OS files (`.DS_Store`) from being committed to Git. | Used by `git`. | Current (Phase 01) |
| `CampusMate.sln` | Solution container referencing `CampusMate/CampusMate.csproj`. Allows `dotnet build` and VS Code C# Dev Kit to manage the codebase as one unit. | References `CampusMate/CampusMate.csproj`. | Current (Phase 01) |
| `README.md` | High-level project guide, verified tech stack, install/build/run commands, and documentation index. | Links to `docs/*.md`. | Current (Phase 01) |
| `docs/` | Contains the 6 mandatory Markdown documentation and learning guides. | Standalone documentation synchronized with source code. | Current (Phase 01) |

### Application Project (`CampusMate/`)

| Path | Purpose & Contents | Dependencies / Dependents | Phase Status |
|---|---|---|---|
| `CampusMate/CampusMate.csproj` | Defines `net10.0`, `WinExe`, nullable checks, `Assets/**` resource embedding, and NuGet packages (`Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent2`, `Avalonia.Fonts.Inter`, `AvaloniaUI.DiagnosticsSupport`, `CommunityToolkit.Mvvm`). | Depended on by `CampusMate.sln`, `dotnet` CLI, and all `.cs`/`.axaml` files. | Current (Phase 01) |
| `CampusMate/Program.cs` | Contains `Main(string[] args)` and `BuildAvaloniaApp()`. Configures platform detection, Inter font, debug tools, and starts the desktop lifetime loop. | Depends on `App`; invoked by the .NET runtime at startup. | Current (Phase 01) |
| `CampusMate/App.axaml` | Declares global `<Application>` settings (`RequestedThemeVariant="Default"`), registers `ViewLocator`, loads `Fluent2Theme`, and includes `Styles/AppStyles.axaml`. | Depends on `ViewLocator` and `Styles/AppStyles.axaml`; loaded by `App.axaml.cs`. | Current (Phase 01) |
| `CampusMate/App.axaml.cs` | Partial C# class for `App`. Loads `App.axaml` in `Initialize()` and creates `MainWindow` with `DataContext = new MainViewModel()` in `OnFrameworkInitializationCompleted()`. | Depends on `MainWindow` and `MainViewModel`; invoked by `Program.cs`. | Current (Phase 01) |
| `CampusMate/ViewLocator.cs` | Implements `IDataTemplate` to automatically resolve a `*ViewModel` class to a `*View` UI control by naming convention. | Depends on `ViewModelBase`; registered in `App.axaml`. | Current (Phase 01) — active in Phase 02+ navigation |
| `CampusMate/app.manifest` | Windows-only XML assembly manifest for DPI and OS compatibility. | Referenced by `CampusMate.csproj`. | Current (Phase 01) |
| `CampusMate/Assets/` | Holds static app media (`avalonia-logo.ico`) packaged into the binary via `<AvaloniaResource Include="Assets\**" />`. | Referenced by `MainWindow.axaml` (`Icon="/Assets/avalonia-logo.ico"`). | Current (Phase 01) |
| `CampusMate/Styles/AppStyles.axaml` | Defines Light/Dark `ThemeDictionaries` brushes and CSS-like Avalonia `Style` selectors for the welcome card, badge, headings, body text, and footer. | Included by `App.axaml`; consumed by `MainWindow.axaml`. | Current (Phase 01) |
| `CampusMate/ViewModels/ViewModelBase.cs` | Abstract base class inheriting `CommunityToolkit.Mvvm.ComponentModel.ObservableObject`. | Inherited by `MainViewModel` and checked by `ViewLocator`. | Current (Phase 01) |
| `CampusMate/ViewModels/MainViewModel.cs` | Exposes welcome screen properties (`WindowTitle`, `BadgeText`, `Heading`, `Subtitle`, `Description`, `FooterNote`). | Inherits `ViewModelBase`; bound by `MainWindow.axaml`; instantiated in `App.axaml.cs`. | Current (Phase 01) |
| `CampusMate/Views/MainWindow.axaml` | XAML markup for the `860 × 540` centered macOS/desktop window and welcome card UI. | Uses `MainViewModel` (`x:DataType`) and `AppStyles.axaml` classes. | Current (Phase 01) |
| `CampusMate/Views/MainWindow.axaml.cs` | Window code-behind calling `InitializeComponent()`. | Paired with `MainWindow.axaml`; instantiated by `App.axaml.cs`. | Current (Phase 01) |
| `CampusMate/Models/` | Created by `avalonia.mvvm` template and tracked in `.csproj`. Intentionally kept empty in Phase 01 (no fake placeholder models). | Reserved for future domain classes (`Student`, `Course`, `Assignment`, etc.). | Reserved (Future Phases) |

---

## Reserved Folders Not Created Yet (`Data/`, `Services/`)

In the overall project roadmap, `CampusMate/` will also include:
- `CampusMate/Data/` — Entity Framework Core `DbContext`, SQLite configuration, and database migrations.
- `CampusMate/Services/` — Application services (e.g., navigation, notifications, file/data services).

Per Phase 01 scope discipline ("create files only when they have a meaningful purpose" and "do not create fake functionality or unnecessary placeholder classes"), empty `Data/` and `Services/` folders and stub `.cs` files were **intentionally omitted** until Phase 02+ introduces real database and service code.
