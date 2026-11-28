# CampusMate — Student Life Manager

**CampusMate** is a cross-platform C# desktop application designed to help university students manage their academic life in one calm, organized workspace.

> **Current Status:** **Phase 01 — Environment & Initial Desktop Foundation (Completed)**  
> This phase establishes the development environment, solution structure, MVVM foundation, and the first verified working desktop welcome window on macOS (Apple Silicon). Future student-management modules are listed below as planned phases and are **not implemented yet**.

---

## Main Objective

Build a practical, beginner-friendly desktop application that enables university students to manage:

- Student academic profile
- Courses and semester details
- Class routines and weekly schedules
- Attendance tracking
- Assignments and deadlines
- Exams and study schedules
- Study notes and daily activities

---

## Technology Stack (Verified for Phase 01)

| Technology | Version / Choice | Role in CampusMate |
|---|---|---|
| **Language** | C# (with `Nullable` enabled) | Application logic, ViewModels, and future domain models |
| **Framework** | `.NET 10.0` LTS (`10.0.404` SDK / `10.0.15` Runtime) | Cross-platform compilation, runtime, and base libraries |
| **Desktop UI** | Avalonia UI `12.2.0` (`Avalonia.Desktop`, `Avalonia.Themes.Fluent2`, `Avalonia.Fonts.Inter`) | Cross-platform desktop rendering on macOS, Windows, and Linux |
| **UI Markup** | XAML (`.axaml`) | Declarative window layout, controls, and styling |
| **Architecture** | MVVM (`CommunityToolkit.Mvvm` `8.4.2`) | Clean separation between UI (`Views`) and presentation state (`ViewModels`) |
| **Database (Planned)** | SQLite + Entity Framework Core 10 | Local data persistence (reserved for a future phase) |
| **IDE** | Visual Studio Code `1.147.0` (`arm64`) | Primary editor with C#, C# Dev Kit, and Avalonia extensions |
| **Version Control** | Git `2.56.0` | Source tracking with `.NET` `.gitignore` |

---

## macOS Setup Requirements

Verified on:
- **Operating System:** macOS `27.2.1` (Build `26B131`)
- **CPU Architecture:** `arm64` (Apple Silicon)
- **Required SDK:** [.NET 10.0 SDK (LTS)](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) for macOS Arm64
- **IDE & Extensions (Visual Studio Code):**
  - `ms-dotnettools.csharp`
  - `ms-dotnettools.csdevkit`
  - `ms-dotnettools.vscode-dotnet-runtime`
  - `AvaloniaTeam.vscode-avalonia` (Avalonia for Visual Studio Code)

---

## Installation & Setup Instructions

1. **Verify .NET 10 SDK is installed:**
   ```bash
   dotnet --list-sdks
   ```
   Confirm a `10.0.xxx` SDK appears (verified with `10.0.404`).

2. **Install Avalonia templates (required only if creating new Avalonia projects/items):**
   ```bash
   dotnet new install Avalonia.Templates
   ```

3. **Restore NuGet dependencies:**
   ```bash
   cd /Users/nishan/CampusMate
   dotnet restore CampusMate.sln
   ```

---

## Build & Run Commands

### Build the Solution
```bash
dotnet build CampusMate.sln
```

### Run the Desktop Application
```bash
dotnet run --project CampusMate/CampusMate.csproj
```

When launched, CampusMate opens a centered `860 × 540` desktop window titled **CampusMate** displaying the **Welcome to CampusMate** screen.

---

## Documentation Directory Overview

All beginner-friendly guides and architectural notes for Phase 01 live inside [`docs/`](docs/):

| Document | Description |
|---|---|
| [`docs/01_ENVIRONMENT_SETUP.md`](docs/01_ENVIRONMENT_SETUP.md) | Required software, SDK vs Runtime, macOS Apple Silicon verification, and VS Code setup |
| [`docs/01_PROJECT_SETUP_EXPLAINED.md`](docs/01_PROJECT_SETUP_EXPLAINED.md) | Step-by-step explanation of project creation, dependencies, and line-by-line code walkthroughs |
| [`docs/PROJECT_STRUCTURE.md`](docs/PROJECT_STRUCTURE.md) | Folder and file inventory, purpose, dependencies, and reserved future folders |
| [`docs/TECHNOLOGY_STACK.md`](docs/TECHNOLOGY_STACK.md) | Beginner-friendly explanation of C#, .NET, Avalonia, XAML, MVVM, NuGet, Git, and SQLite |
| [`docs/COMMAND_REFERENCE.md`](docs/COMMAND_REFERENCE.md) | Exact CLI commands used in Phase 01, flag meanings, expected output, and troubleshooting |
| [`docs/LEARNING_NOTES.md`](docs/LEARNING_NOTES.md) | Core desktop/C# concepts, startup lifecycle, 10 Q&As, 5 exercises, glossary, and viva prep |

---

## Future Project Modules (Planned — Not Yet Implemented)

The following modules belong to future development phases:
- Student Profile Management
- Course Management
- Class Routine / Timetable
- Attendance Tracker
- Assignment & Deadline Manager
- Exam Schedule & Preparation Tracker
- Course Notes System
- Study Planner
- Local SQLite Database Integration with Entity Framework Core 10
