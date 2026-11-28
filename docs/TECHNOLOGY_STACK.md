# Technology Stack — CampusMate

This guide explains every technology selected for **CampusMate** in beginner-friendly language, why it was chosen, and the exact role it plays in the project.

---

## Stack Summary (Phase 01 Verified)

| Layer | Technology | Version | Status |
|---|---|---|---|
| Programming Language | C# (`Nullable` enabled) | .NET 10 SDK (`10.0.404`) | Active |
| Application Platform | .NET 10 LTS | SDK `10.0.404` / Runtime `10.0.15` | Active |
| Desktop UI Framework | Avalonia UI | `12.2.0` | Active |
| UI Markup Language | Avalonia XAML (`.axaml`) | `12.2.0` | Active |
| Architecture Pattern | MVVM (`CommunityToolkit.Mvvm`) | `8.4.2` | Active |
| Package Manager | NuGet (integrated into `dotnet`) | Built-in | Active |
| Version Control | Git | `2.56.0` | Active |
| Local Database (Planned) | SQLite + Entity Framework Core 10 | Reserved for future phase | Planned |

---

## 1. C#

- **What it is:** A modern, strongly-typed, object-oriented programming language created by Microsoft.
- **Why selected:** C# catches common mistakes (like typos and null-reference risks when `<Nullable>enable</Nullable>` is turned on) at compile time instead of crashing unexpectedly when a student uses the app. It has clear syntax, strong IDE tooling in VS Code, and deep support for desktop apps and databases.
- **Role in CampusMate:** Powers startup (`Program.cs`, `App.axaml.cs`), presentation logic (`MainViewModel.cs`), and future domain models (`Models/`), database contexts (`Data/`), and business logic (`Services/`).

---

## 2. .NET (`.NET 10 LTS`)

- **What it is:** A free, open-source, cross-platform developer platform created by Microsoft that provides the runtime (CLR), standard libraries (`System.*`), C# compiler, and `dotnet` CLI.
- **Why selected:**
  - Runs natively on **Apple Silicon (`osx-arm64`)**, Intel Macs, Windows, and Linux.
  - **.NET 10 is a Long-Term Support (LTS) release**, receiving official security and stability updates through **November 14, 2028** (whereas .NET 8 LTS reached End of Support on November 10, 2026).
  - Compatible with both **Avalonia 12** and **Entity Framework Core 10**.
- **Role in CampusMate:** Compiles, restores dependencies, and executes the desktop application cleanly on macOS.

---

## 3. Avalonia UI (`12.2.0`)

- **What it is:** An open-source, cross-platform .NET desktop UI framework inspired by WPF.
- **Why selected:**
  - **Windows Forms** and **WPF** only run on Windows and cannot run natively on macOS.
  - **Avalonia UI** renders directly on **macOS (Apple Silicon & Intel)**, **Windows**, and **Linux** using Skia and native platform backends (`Avalonia.Desktop`).
  - Uses modern **Fluent 2** styling (`Avalonia.Themes.Fluent2`) and bundled **Inter** fonts (`Avalonia.Fonts.Inter`) so the UI looks consistent and sharp on macOS Light and Dark mode.
- **Role in CampusMate:** Creates the native desktop window (`MainWindow`), renders text/cards/layouts, and handles keyboard, mouse, and window lifecycle events.

---

## 4. XAML (`.axaml`)

- **What it is:** **Extensible Application Markup Language** — an XML-based declarative language used to describe user interface layouts visually and structurally.
- **Why selected:** Separating layout (`MainWindow.axaml`) and styling (`AppStyles.axaml`) from C# logic (`MainViewModel.cs`) makes UI code cleaner, easier to read, and compatible with IDE previewers (`AvaloniaTeam.vscode-avalonia`).
- **Role in CampusMate:** Defines the window size, welcome card border, spacing (`StackPanel`, `Grid`), typography classes, and Light/Dark color themes.

---

## 5. MVVM (`CommunityToolkit.Mvvm` `8.4.2`)

- **What it is:** **Model–View–ViewModel** is an architectural pattern for UI applications, supported by Microsoft's official `CommunityToolkit.Mvvm` library.
- **Why selected:**
  - Keeps UI markup (`Views/`) separate from presentation logic (`ViewModels/`) and data structures (`Models/`).
  - `CommunityToolkit.Mvvm` is much simpler for beginners than heavier reactive frameworks (like ReactiveUI) because it relies on clean standard C# classes (`ObservableObject`) and optional attributes (`[ObservableProperty]`, `[RelayCommand]`).
- **Role in CampusMate:** `MainViewModel` holds the welcome window's display strings and connects to `MainWindow.axaml` via `DataContext` and compiled `{Binding ...}` expressions.

---

## 6. NuGet

- **What it is:** The official package manager for .NET libraries and templates.
- **Why selected:** Instead of manually downloading `.dll` files, NuGet resolves compatible versions and caches them locally in `~/.nuget/packages`.
- **Role in CampusMate:** Downloads and manages `Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent2`, `Avalonia.Fonts.Inter`, `AvaloniaUI.DiagnosticsSupport`, `CommunityToolkit.Mvvm`, and `Avalonia.Templates`.

---

## 7. Git (`2.56.0`)

- **What it is:** The standard version control system for tracking file changes over time.
- **Why selected:** Allows safe experimentation at each project milestone, letting students inspect diffs, revert mistakes, and organize work cleanly across phases.
- **Role in CampusMate:** Paired with a `.NET` `.gitignore` (`dotnet new gitignore`) so source code and docs are tracked while temporary `bin/` and `obj/` build artifacts are excluded.

---

## 8. Future SQLite Integration (Planned for Later Phases)

- **What it is:** **SQLite** is a lightweight, serverless, single-file relational database engine; **Entity Framework Core 10** (`Microsoft.EntityFrameworkCore.Sqlite`) is .NET's official Object-Relational Mapper (ORM).
- **Why selected:**
  - Requires zero external database server installation — student data stays safely in a local `.db` file inside the user's app data directory.
  - EF Core 10 aligns directly with `.NET 10 LTS` (`net10.0`) so C# classes in `Models/` (like `Course`, `Assignment`, `Exam`) map cleanly to SQLite tables.
- **Role in CampusMate:** **Not implemented in Phase 01.** Will be added in a later phase inside `Data/` and `Services/` once the core data models are designed.
