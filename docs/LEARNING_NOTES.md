# Learning Notes — C#, .NET, Avalonia UI & MVVM (Phase 01)

Welcome to **CampusMate**! This guide teaches the core concepts introduced in Phase 01 from first principles, walks through how the desktop app starts up, and gives you exercises, troubleshooting examples, a glossary, and university viva answers.

---

## Part 1: Core Concepts Explained Simply

### 1. What Is a Desktop Application?
A **desktop application** is software installed and executed directly on your operating system (macOS, Windows, or Linux) with its own OS-managed window, menus, keyboard shortcuts, and local file access — rather than running inside a web browser tab.
- **Example:** Visual Studio Code, Finder, and **CampusMate**.

### 2. What Is C#?
**C#** (pronounced "C-Sharp") is a modern, strongly-typed, object-oriented programming language created by Microsoft.
- "Strongly-typed" means every variable and property has an explicit type (such as `string`, `int`, or `bool`), so the compiler catches type mistakes before the app ever runs.
- **Simple CampusMate example:**
  ```csharp
  public string Heading => "Welcome to CampusMate";
  ```
  Here, `Heading` is guaranteed to always return a `string`.

### 3. What Is .NET?
**.NET** is the software platform that compiles and executes C# programs. It includes:
- **The Base Class Library (BCL):** Built-in tools for text, dates, collections, files, networking, and math (`System.*`).
- **The Runtime (CLR):** Loads compiled code and executes it safely on your CPU (`arm64` on Apple Silicon).
- **The SDK & CLI (`dotnet`):** Developer tools (`dotnet new`, `dotnet build`, `dotnet run`) used to create, compile, and test apps.

### 4. What Is a UI Framework?
Writing raw macOS Cocoa graphics calls and drawing every pixel by hand would take thousands of lines of code just to show text inside a rounded box. A **UI framework** gives you ready-made building blocks (`Window`, `Grid`, `StackPanel`, `Border`, `TextBlock`, `Button`) and handles layout, fonts, themes, and user input across screens.
- **CampusMate's UI framework:** **Avalonia UI** (`12.2.0`), which lets one C#/XAML codebase render cleanly on macOS, Windows, and Linux.

### 5. What Is XAML? (And How Avalonia Uses It)
**XAML** (Extensible Application Markup Language, saved with `.axaml` in Avalonia) is an XML-style markup language for declaring *what* your interface looks like instead of constructing every UI control imperatively in C#.

Compare declaring a heading in XAML vs. C#:

**In `MainWindow.axaml` (XAML — clean & visual):**
```xml
<StackPanel Spacing="6">
    <TextBlock Classes="welcome-heading" Text="{Binding Heading}" />
    <TextBlock Classes="welcome-subtitle" Text="{Binding Subtitle}" />
</StackPanel>
```

**Equivalent in C# (verbose & harder to visualize):**
```csharp
var stack = new StackPanel { Spacing = 6 };
stack.Children.Add(new TextBlock { Text = viewModel.Heading });
stack.Children.Add(new TextBlock { Text = viewModel.Subtitle });
```

### 6. How Does C# Connect to the UI?
Three pieces work together cleanly in CampusMate:
1. **Code-behind (`MainWindow.axaml.cs`):** Calls `InitializeComponent()`, which instantiates the XAML controls defined in `MainWindow.axaml`.
2. **`DataContext` (`App.axaml.cs`):** Sets `desktop.MainWindow = new MainWindow { DataContext = new MainViewModel() };`. The `DataContext` is the data object the window binds against.
3. **Compiled Data Binding (`MainWindow.axaml`):** `x:DataType="vm:MainViewModel"` tells Avalonia the exact C# type of `DataContext`, so `Text="{Binding Heading}"` automatically reads `MainViewModel.Heading` with compile-time checking.

### 7. What Is a NuGet Package?
A **NuGet package** is a reusable, versioned library bundle (like `Avalonia` or `CommunityToolkit.Mvvm`) published on [nuget.org](https://www.nuget.org). You declare packages in `.csproj` using `<PackageReference Include="..." Version="..." />`, and `dotnet restore` downloads them into `~/.nuget/packages`.

### 8. What Is MVVM? (Model – View – ViewModel)
**MVVM** is an architectural pattern that splits a desktop application into three clear responsibilities:

| Layer | Responsibility | In CampusMate (Phase 01) |
|---|---|---|
| **Model** | Pure business data & rules (e.g., a `Course` or `Assignment` record) | Reserved in `CampusMate/Models/` for future phases |
| **View** | Visual appearance, layout, and controls (XAML + minimal code-behind) | `Views/MainWindow.axaml` & `Views/MainWindow.axaml.cs` |
| **ViewModel** | Presentation state & actions prepared for the View, with zero UI control references | `ViewModels/MainViewModel.cs` & `ViewModels/ViewModelBase.cs` |

**Why MVVM is useful:**
- You can redesign the XAML layout without rewriting application logic.
- You can unit-test ViewModels in plain C# without launching a graphical window.
- `MainViewModel` never needs to know whether `Heading` is displayed in a `TextBlock`, `Label`, or macOS vs. Windows window.

### 9. What Is Compilation?
**Compilation** translates human-readable C# source files (`.cs`) and XAML files (`.axaml`) into Intermediate Language (`.dll`) and a native launcher executable inside `bin/Debug/net10.0/`. During compilation, the compiler checks syntax, types, nullability, and `x:DataType` bindings.

### 10. What Is a Runtime?
The **Runtime** (`Microsoft.NETCore.App 10.0.15`) is the execution engine running in memory when your app launches. It executes compiled `.dll` code (using Just-In-Time compilation to Apple Silicon `arm64` machine instructions), manages memory automatically (Garbage Collection), and handles OS threads.

### 11. Difference Between `build` and `run`
- **`dotnet build`:** Compiles the project and verifies there are no errors, producing binaries in `bin/` — **does NOT open the app**.
- **`dotnet run`:** Checks if files changed, compiles if needed, and **launches the application process** so the desktop window opens on screen.

---

## Part 2: Complete Application Startup Process (Step by Step)

When you run `dotnet run --project CampusMate/CampusMate.csproj`:

1. **OS / .NET Host Launch:** macOS starts the compiled `CampusMate` AppHost executable using the `.NET 10.0.15` runtime.
2. **`Program.Main(string[] args)` (`Program.cs`):** The C# entry point executes on the main UI thread (`[STAThread]`).
3. **`BuildAvaloniaApp()` (`Program.cs`):** Configures Avalonia with `.UsePlatformDetect()` (selecting macOS Cocoa/Skia), `.WithDeveloperTools()` (in Debug mode), `.WithInterFont()`, and `.LogToTrace()`.
4. **`.StartWithClassicDesktopLifetime(args)`:** Starts the macOS application message loop and instantiates `CampusMate.App`.
5. **`App.Initialize()` (`App.axaml.cs`):** Calls `AvaloniaXamlLoader.Load(this)`, loading `App.axaml` (`Fluent2Theme`, `ViewLocator`, and `Styles/AppStyles.axaml`).
6. **`App.OnFrameworkInitializationCompleted()` (`App.axaml.cs`):** Creates `new MainWindow()` (whose constructor runs `InitializeComponent()` to build the XAML tree) and sets its `DataContext = new MainViewModel()`.
7. **Window Display & Event Loop:** Avalonia resolves `{Binding ...}` properties from `MainViewModel`, applies `AppStyles.axaml` brushes based on macOS Light/Dark appearance, centers the `860 × 540` window on screen, and waits for user events until the window closes.

---

## Part 3: 10 Important Beginner Questions & Answers

1. **Why does `App.axaml` have both `.axaml` and `.axaml.cs` files?**  
   `.axaml` holds the declarative XML UI/theme setup, while `.axaml.cs` holds the paired C# `partial class` with lifecycle methods (`Initialize`, `OnFrameworkInitializationCompleted`). The compiler merges both halves into one `App` class.
2. **What does `partial class` mean in C#?**  
   It allows one C# class to be split across multiple files (e.g., your handwritten `.cs` file plus auto-generated code from XAML or `CommunityToolkit.Mvvm`).
3. **Why is `x:DataType="vm:MainViewModel"` important on `MainWindow.axaml`?**  
   It enables compiled bindings, so misspelling `{Binding Heading}` as `{Binding Headng}` fails immediately at build time instead of showing blank text at runtime.
4. **Why do we put styles in `Styles/AppStyles.axaml` instead of repeating `FontSize` and colors everywhere?**  
   Centralizing styles keeps `MainWindow.axaml` readable, avoids duplicated colors, and lets Light/Dark theme switching happen cleanly in one file.
5. **What is the difference between `bin/` and `obj/`?**  
   `obj/` holds intermediate build files and NuGet restore metadata; `bin/` holds the final runnable output (`CampusMate.dll` and executable). Both can always be deleted safely and regenerated via `dotnet build`.
6. **Why did we use `TextBlock` instead of `TextBox` on the welcome screen?**  
   `TextBlock` displays read-only formatted text (ideal for headings and descriptions), whereas `TextBox` is an editable text input field.
7. **What happens if `DataContext` is not assigned in `App.axaml.cs`?**  
   `MainWindow` opens, `Title` and bound `TextBlock` controls receive `null` (`DataContext` is null), and the welcome text appears blank at runtime (while `<Design.DataContext>` only works in the IDE previewer!).
8. **Why does `ViewModelBase` inherit `ObservableObject`?**  
   `ObservableObject` implements `INotifyPropertyChanged`, which notifies the UI automatically whenever a property changes later (such as updating an assignment count or student name).
9. **Can CampusMate run on Windows or Linux without rewriting the UI?**  
   Yes — because Avalonia UI and `.NET 10` are cross-platform, the same C# and XAML project builds and runs on macOS, Windows, and Linux.
10. **Why shouldn't we commit `bin/` and `obj/` to Git?**  
    They are huge, machine-specific generated files that change on every build. `.gitignore` keeps the repository clean and focused on source code and documentation.

---

## Part 4: 5 Practical Beginner Exercises

1. **Change Welcome Copy via MVVM:**  
   Open `CampusMate/ViewModels/MainViewModel.cs`, edit `FooterNote` or `Description`, rebuild with `dotnet run --project CampusMate/CampusMate.csproj`, and observe the updated window without touching `MainWindow.axaml`.
2. **Test Compiled Binding Safety:**  
   Temporarily change `{Binding Subtitle}` in `MainWindow.axaml` to `{Binding WrongName}` and run `dotnet build`. Read the compiler error to see how `x:DataType` catches binding bugs early, then restore `{Binding Subtitle}`.
3. **Inspect Light & Dark Mode:**  
   Run CampusMate, then toggle macOS **System Settings -> Appearance** between **Light** and **Dark**. Watch how `RequestedThemeVariant="Default"` + `ThemeDictionaries` automatically adapt colors.
4. **Experiment with Window Minimum Sizing:**  
   Try resizing the CampusMate window as small as possible and observe how `MinWidth="640"` and `MinHeight="420"` prevent text from collapsing awkwardly.
5. **Inspect the Visual Tree with Developer Tools:**  
   Run the Debug build (`dotnet run --project CampusMate/CampusMate.csproj`), press **`F12`** (or `Fn + F12` on MacBook keyboards), and explore how Avalonia arranges `Window -> Grid -> Border -> StackPanel -> TextBlock`.

---

## Part 5: 5 Common Setup Mistakes & Solutions

1. **Running `dotnet run` in `/Users/nishan/CampusMate` without `--project`**  
   - *Error:* `Couldn't find a project to run.`  
   - *Fix:* Run `dotnet run --project CampusMate/CampusMate.csproj` from the root folder (`.sln` files cannot be run directly without specifying the startup project).
2. **Creating the project without `-f net10.0`**  
   - *Mistake:* `Avalonia.Templates 12.2.0` defaults to `net11.0`, which fails if only `.NET 10` SDK is installed.  
   - *Fix:* Always verify `<TargetFramework>net10.0</TargetFramework>` inside `.csproj`.
3. **Installing only the .NET Runtime instead of the .NET SDK**  
   - *Mistake:* `dotnet build` fails or reports missing SDKs.  
   - *Fix:* Install the **SDK** package (`dotnet-sdk-10.0.xxx-osx-arm64.pkg`), which includes both compiler tools and runtime.
4. **Forgetting to build before inspecting IntelliSense in VS Code**  
   - *Mistake:* Opening `.axaml` immediately after creation shows missing type squiggles.  
   - *Fix:* Run `dotnet build CampusMate.sln` once so source generators and `obj/` assets exist.
5. **Putting business data inside `MainWindow.axaml.cs` instead of a ViewModel**  
   - *Mistake:* Hardcoding strings or manipulating UI elements (`MyTextBlock.Text = ...`) in code-behind breaks MVVM separation.  
   - *Fix:* Expose properties on `MainViewModel` and bind to them in XAML.

---

## Part 6: Short C# & Avalonia Terminology Glossary

- **Assembly (`.dll`):** Compiled unit of .NET code produced by `dotnet build`.
- **Code-Behind:** The `.cs` file paired with a `.axaml` file (`MainWindow.axaml.cs`).
- **Compiled Binding:** XAML `{Binding ...}` verified at compile time via `x:DataType`.
- **`DataContext`:** The object (usually a ViewModel) from which a View reads bound properties.
- **IDE (Integrated Development Environment):** Editor + build/debug tools (here, Visual Studio Code).
- **LTS (Long-Term Support):** A `.NET` release supported with patches for 3 years (even-numbered versions like `.NET 8`, `.NET 10`).
- **Namespace:** Logical grouping of C# types (e.g., `CampusMate.ViewModels`) preventing name clashes.
- **Nullable Reference Types (`<Nullable>enable</Nullable>`):** Compiler feature requiring explicit `?` on variables allowed to be `null`.
- **NuGet:** The package manager that downloads external `.NET` libraries (`Avalonia`, `CommunityToolkit.Mvvm`).
- **Solution (`.sln`):** A container grouping one or more `.csproj` projects together.

---

## Part 7: University Viva Preparation

### 1. Why did you choose C#?
C# is a modern, strongly-typed, object-oriented language with clean syntax, strong memory safety, compile-time null checking, and first-class tooling for desktop applications and databases (LINQ and Entity Framework Core).

### 2. What is .NET?
.NET is Microsoft's cross-platform development platform providing the Common Language Runtime (CLR), standard libraries, C# compiler, and `dotnet` CLI. CampusMate uses **.NET 10 LTS**, which runs natively on Apple Silicon (`osx-arm64`) and receives support until November 2028.

### 3. What is Avalonia?
Avalonia UI is an open-source, cross-platform .NET UI framework that lets developers build desktop apps using XAML and C#/MVVM across **macOS, Windows, and Linux** from a single codebase.

### 4. Why did you use Avalonia instead of Windows Forms?
**Windows Forms** is a legacy Windows-only technology tightly coupled to Win32 APIs and does not run natively on macOS. It also lacks modern XAML data binding and clean MVVM support. **Avalonia** runs natively on our Apple Silicon MacBook, supports modern Fluent 2 themes with macOS Light/Dark adaptation, and enforces clean MVVM separation.

### 5. What is XAML?
XAML (Extensible Application Markup Language, `.axaml` in Avalonia) is a declarative XML-based language for describing UI layouts, controls, and styles separately from C# logic.

### 6. What is MVVM?
MVVM stands for **Model–View–ViewModel**. The **Model** represents domain data, the **View** (`MainWindow.axaml`) displays the UI, and the **ViewModel** (`MainViewModel.cs`) exposes state and commands via data binding (`DataContext`). This keeps UI design cleanly separated from logic and makes code maintainable and testable.

### 7. What is the purpose of `Program.cs`?
`Program.cs` is the application's entry point (`Main`). It configures Avalonia via `BuildAvaloniaApp()` (platform detection, fonts, debug tools) and launches the desktop event loop with `.StartWithClassicDesktopLifetime(args)`.

### 8. What is the difference between SDK and Runtime?
The **Runtime** (`Microsoft.NETCore.App 10.0.15`) executes already-compiled `.NET` applications. The **SDK** (`10.0.404`) includes the Runtime **plus** developer tools needed to create, restore, and compile code (`dotnet` CLI, C# compiler, MSBuild, and templates).

### 9. How does a desktop application start?
`Program.Main` builds the `AppBuilder`, starts the OS desktop lifetime loop, instantiates `App`, loads `App.axaml` styles and resources in `Initialize()`, and then creates `MainWindow` paired with `MainViewModel` inside `OnFrameworkInitializationCompleted()` before entering the UI event loop.

### 10. How do you run CampusMate on macOS?
Open Terminal inside `/Users/nishan/CampusMate`, verify `.NET 10` is active (`dotnet --version`), restore/build if needed (`dotnet build CampusMate.sln`), and launch the app with:
```bash
dotnet run --project CampusMate/CampusMate.csproj
```
