# 01 — Project Setup & Source Code Explained

This document explains how the **CampusMate** project was created, why each template and dependency was selected, how the first desktop window works, and how every source and configuration file in Phase 01 operates line by line.

---

## 1. How CampusMate Was Created

All project scaffolding was performed inside the workspace root `/Users/nishan/CampusMate`:

### Step 1 — Create the Solution File
```bash
dotnet new sln -n CampusMate --format sln
```
- **What it does:** Creates `/Users/nishan/CampusMate/CampusMate.sln`.
- **Why `--format sln`:** In .NET 10, `dotnet new sln` defaults to `.slnx`. Passing `--format sln` produces the classic `CampusMate.sln` file widely recognized by all tools, tutorials, and VS Code C# Dev Kit.

### Step 2 — Create `.gitignore`
```bash
dotnet new gitignore
```
- **What it does:** Generates a standard Microsoft `.NET` `.gitignore` at `/Users/nishan/CampusMate/.gitignore`.
- **Why it matters:** Keeps generated build folders (`bin/`, `obj/`), IDE caches (`.vs/`, `.vscode/` user settings if ignored), and temporary artifacts out of Git history.

### Step 3 — Scaffold the Avalonia MVVM Project
```bash
dotnet new avalonia.mvvm -n CampusMate -o CampusMate -f net10.0 -m CommunityToolkit
```
- **Template choice (`avalonia.mvvm`):**
  - `avalonia.app` omits MVVM structure (`ViewModels/`, `ViewModelBase.cs`).
  - `avalonia.xplat` targets Android, iOS, and Browser, adding extra head projects unnecessary for a desktop-first beginner app.
  - `avalonia.mvvm` creates a clean single-project desktop MVVM foundation matching our Phase 01 scope.
- **Flag breakdown:**
  - `-n CampusMate` sets the project name and default C# namespace (`CampusMate`).
  - `-o CampusMate` places the project inside `/Users/nishan/CampusMate/CampusMate/`.
  - `-f net10.0` explicitly targets **.NET 10 LTS** (overriding the template's `net11.0` default).
  - `-m CommunityToolkit` configures `CommunityToolkit.Mvvm` instead of `ReactiveUI`, which is much simpler and easier for beginners to learn.

### Step 4 — Link the Project to the Solution
```bash
dotnet sln CampusMate.sln add CampusMate/CampusMate.csproj
```
- **What it does:** Registers `CampusMate/CampusMate.csproj` inside `CampusMate.sln` so `dotnet restore CampusMate.sln`, `dotnet build CampusMate.sln`, and VS Code Solution Explorer manage the whole solution cleanly.

---

## 2. Build & Run Instructions

```bash
cd /Users/nishan/CampusMate

# 1. Restore NuGet packages (downloaded into ~/.nuget/packages)
dotnet restore CampusMate.sln

# 2. Compile C# code and XAML into bin/Debug/net10.0/
dotnet build CampusMate.sln

# 3. Build (if needed) and launch the macOS desktop application
dotnet run --project CampusMate/CampusMate.csproj
```

---

## 3. Complete Explanation of Every Phase 01 Source & Config File

### File 1: `CampusMate/CampusMate.csproj`
- **File path:** `CampusMate/CampusMate.csproj`
- **Purpose:** MSBuild project definition that tells .NET how to compile CampusMate, which framework it targets, which assets to embed, and which NuGet packages to restore.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ApplicationManifest>app.manifest</ApplicationManifest>
  </PropertyGroup>

  <ItemGroup>
    <Folder Include="Models\" />
    <AvaloniaResource Include="Assets\**" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="Avalonia" Version="12.2.0" />
    <PackageReference Include="Avalonia.Desktop" Version="12.2.0" />
    <PackageReference Include="Avalonia.Themes.Fluent2" Version="12.2.0" />
    <PackageReference Include="Avalonia.Fonts.Inter" Version="12.2.0" />
    <PackageReference Include="AvaloniaUI.DiagnosticsSupport" Version="2.2.3">
      <IncludeAssets Condition="'$(Configuration)' != 'Debug'">None</IncludeAssets>
      <PrivateAssets Condition="'$(Configuration)' != 'Debug'">All</PrivateAssets>
    </PackageReference>
    <PackageReference Include="CommunityToolkit.Mvvm" Version="8.4.2" />
  </ItemGroup>
</Project>
```

- **Important section breakdown:**
  - `Sdk="Microsoft.NET.Sdk"`: Uses the standard .NET SDK build rules for C# projects.
  - `<OutputType>WinExe</OutputType>`: Marks the compiled output as a GUI desktop application (on Windows, suppresses a console window; on macOS, creates the native desktop host executable).
  - `<TargetFramework>net10.0</TargetFramework>`: Compiles against `.NET 10 LTS`.
  - `<Nullable>enable</Nullable>`: Enables C# nullable reference type checks so potential `null` bugs are caught at compile time.
  - `<ApplicationManifest>app.manifest</ApplicationManifest>`: Applies Windows compatibility metadata (`app.manifest`); ignored gracefully on macOS.
  - `<Folder Include="Models\" />`: Keeps the `Models` directory visible in IDE Solution Explorers even while empty in Phase 01.
  - `<AvaloniaResource Include="Assets\**" />`: Bundles files inside `Assets/` into the compiled assembly so `avares://CampusMate/Assets/...` or `/Assets/...` URIs can load icons and images.
  - **Package references:**
    - `Avalonia` (`12.2.0`): Core Avalonia UI controls, layout engine, styling, and XAML compiler.
    - `Avalonia.Desktop` (`12.2.0`): Desktop platform backends (macOS Cocoa/Skia, Windows Win32, Linux X11/Wayland).
    - `Avalonia.Themes.Fluent2` (`12.2.0`): Modern Fluent 2 visual theme (`Fluent2Theme`) with automatic Light/Dark theme support.
    - `Avalonia.Fonts.Inter` (`12.2.0`): Bundles the clean **Inter** sans-serif font across all platforms so typography stays consistent on macOS, Windows, and Linux.
    - `AvaloniaUI.DiagnosticsSupport` (`2.2.3`): Enables Avalonia Developer Tools (`F12` visual tree inspector) in `Debug` builds only; `IncludeAssets`/`PrivateAssets` conditions exclude it from `Release` builds.
    - `CommunityToolkit.Mvvm` (`8.4.2`): Lightweight MVVM helpers (`ObservableObject`, `[ObservableProperty]`, `[RelayCommand]`).
- **Interactions:** Drives `dotnet restore`, `dotnet build`, and IDE IntelliSense for every `.cs` and `.axaml` file in `CampusMate/`.
- **Practical example:** When you later install SQLite + Entity Framework Core, its `<PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" ... />` will be added inside the second `<ItemGroup>`.

---

### File 2: `CampusMate/Program.cs`
- **File path:** `CampusMate/Program.cs`
- **Purpose:** The C# entry point (`Main`) that configures Avalonia and starts the desktop application lifetime loop.

```csharp
using Avalonia;
using System;

namespace CampusMate;

sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp()
        .StartWithClassicDesktopLifetime(args);

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
```

- **Line-by-line explanation:**
  - Lines 1–2: Import `Avalonia` (`AppBuilder`, `AppBuilderDesktopExtensions`) and `System` (`[STAThread]`).
  - Line 4: Declares the root namespace `CampusMate`.
  - Line 6: `sealed class Program` prevents inheritance of the startup class.
  - Line 11: `[STAThread]` marks the main thread as Single-Threaded Apartment (required by desktop GUI systems, especially Windows OLE/clipboard/dialogs, and harmless on macOS).
  - Lines 12–13: `Main(string[] args)` calls `BuildAvaloniaApp()` to build the configuration, then calls `.StartWithClassicDesktopLifetime(args)` to launch the OS event loop and create `App`.
  - Lines 16–23: `BuildAvaloniaApp()` returns an `AppBuilder` (kept as a separate `public static` method because the VS Code XAML previewer also invokes it!):
    - `AppBuilder.Configure<App>()` tells Avalonia which `Application` subclass (`CampusMate.App`) manages the app.
    - `.UsePlatformDetect()` detects macOS (`osx-arm64`), Windows, or Linux automatically and loads the right native windowing backend.
    - `#if DEBUG .WithDeveloperTools() #endif` attaches Avalonia's inspector in `Debug` builds while stripping it from `Release` builds.
    - `.WithInterFont()` registers the bundled `Inter` font family.
    - `.LogToTrace()` sends Avalonia framework diagnostics to `System.Diagnostics.Trace`.
- **Interactions:** Instantiates `App` (`App.axaml` / `App.axaml.cs`).
- **Practical example:** If you start the app from Terminal (`dotnet run`), the OS invokes `Program.Main`, which builds `App` and keeps the process alive until `MainWindow` closes.

---

### File 3: `CampusMate/App.axaml`
- **File path:** `CampusMate/App.axaml`
- **Purpose:** Application-level XAML file defining global theme behavior, ViewLocator template matching, and shared styles.

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             x:Class="CampusMate.App"
             xmlns:local="using:CampusMate"
             RequestedThemeVariant="Default">
             <!-- "Default" ThemeVariant follows system theme variant. "Dark" or "Light" are other available options. -->

    <Application.DataTemplates>
        <local:ViewLocator />
    </Application.DataTemplates>

    <Application.Styles>
        <Fluent2Theme />
        <StyleInclude Source="avares://CampusMate/Styles/AppStyles.axaml" />
    </Application.Styles>
</Application>
```

- **Line-by-line explanation:**
  - Lines 1–2: Standard XML namespaces for Avalonia controls (`avaloniaui`) and XAML directives (`x:Class`).
  - Line 3: `x:Class="CampusMate.App"` connects this XAML markup to the C# partial class `CampusMate.App` in `App.axaml.cs`.
  - Line 4: `xmlns:local="using:CampusMate"` maps the C# `CampusMate` namespace to prefix `local:` so XAML can reference `ViewLocator`.
  - Line 5: `RequestedThemeVariant="Default"` automatically follows macOS Light or Dark appearance.
  - Lines 8–10: Registers `ViewLocator` globally so future ViewModels placed in content controls automatically resolve to matching Views.
  - Lines 12–15: Loads `Fluent2Theme` first (providing base control appearance) and then includes our custom `Styles/AppStyles.axaml` via an `avares://` resource URI.
- **Interactions:** Compiled into `App.axaml.cs` via `AvaloniaXamlLoader.Load(this);` and supplies styles/theme brushes to `MainWindow.axaml`.
- **Practical example:** Switching macOS between Light Mode and Dark Mode immediately updates `RequestedThemeVariant="Default"` and flips the colors defined in `AppStyles.axaml`.

---

### File 4: `CampusMate/App.axaml.cs`
- **File path:** `CampusMate/App.axaml.cs`
- **Purpose:** C# code-behind for `App.axaml` that initializes application XAML resources and creates the main window with its ViewModel.

```csharp
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using CampusMate.ViewModels;
using CampusMate.Views;

namespace CampusMate;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel(),
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
```

- **Line-by-line explanation:**
  - Line 9: `public partial class App : Application` merges with the XAML-generated half of `App.axaml`.
  - Lines 11–14: `Initialize()` loads the styles and resources declared in `App.axaml`.
  - Lines 16–27: `OnFrameworkInitializationCompleted()` runs once Avalonia finishes platform initialization:
    - Line 18 checks if the app is running in desktop mode (`IClassicDesktopStyleApplicationLifetime`).
    - Lines 20–23 instantiate `MainWindow` and assign `new MainViewModel()` to its `DataContext` property — this single line is the bridge connecting our View (`MainWindow`) to our ViewModel (`MainViewModel`).
    - Line 26 calls `base.OnFrameworkInitializationCompleted()` to finalize startup.
- **Interactions:** Connects `App.axaml`, `MainWindow`, and `MainViewModel`.
- **Practical example:** Later, when CampusMate adds services (like a database service), `App.axaml.cs` is where the root dependencies can be created and passed into `MainViewModel`.

---

### File 5: `CampusMate/ViewModels/ViewModelBase.cs`
- **File path:** `CampusMate/ViewModels/ViewModelBase.cs`
- **Purpose:** Common base class shared by all ViewModels in CampusMate.

```csharp
using CommunityToolkit.Mvvm.ComponentModel;

namespace CampusMate.ViewModels;

public abstract class ViewModelBase : ObservableObject
{
}
```

- **Line-by-line explanation:**
  - Line 1: Imports `CommunityToolkit.Mvvm.ComponentModel`, which provides `ObservableObject`.
  - Line 3: Namespace `CampusMate.ViewModels`.
  - Line 5: `public abstract class ViewModelBase : ObservableObject` defines an abstract base class (cannot be instantiated directly, only inherited) that gives every CampusMate ViewModel built-in `INotifyPropertyChanged` support.
- **Interactions:** Inherited by `MainViewModel` and checked by `ViewLocator.Match`.
- **Practical example:** Any future ViewModel (e.g., `CourseListViewModel : ViewModelBase`) automatically inherits `INotifyPropertyChanged` and works with `ViewLocator`.

---

### File 6: `CampusMate/ViewModels/MainViewModel.cs`
- **File path:** `CampusMate/ViewModels/MainViewModel.cs`
- **Purpose:** Provides presentation data (`Title`, `Heading`, `Subtitle`, `Description`, `FooterNote`) bound to the welcome screen in `MainWindow.axaml`.

```csharp
namespace CampusMate.ViewModels;

/// <summary>
/// ViewModel for the initial CampusMate welcome window.
/// </summary>
public partial class MainViewModel : ViewModelBase
{
    public string WindowTitle => "CampusMate";

    public string BadgeText => "PHASE 01  ·  INITIAL FOUNDATION";

    public string Heading => "Welcome to CampusMate";

    public string Subtitle => "Your Personal University Life Manager";

    public string Description =>
        "CampusMate is a desktop workspace built to help university students organize " +
        "their academic profile, courses, class routines, attendance, assignments, exams, " +
        "notes, and study activities.";

    public string FooterNote => "Built with C#, .NET 10 LTS, and Avalonia UI (MVVM)";
}
```

- **Line-by-line explanation:**
  - Line 1: Places the class in `CampusMate.ViewModels`.
  - Lines 3–5: XML doc comment explaining the class role.
  - Line 6: `public partial class MainViewModel : ViewModelBase` inherits from `ViewModelBase` (`partial` prepares it for CommunityToolkit source generators like `[ObservableProperty]` in future phases).
  - Lines 8–20: Six read-only computed properties (`=> "..."`) exposing clean UI strings without hardcoding text inside the View's XAML.
- **Interactions:** Assigned to `MainWindow.DataContext` in `App.axaml.cs` and referenced via `x:DataType="vm:MainViewModel"` in `MainWindow.axaml`.
- **Practical example:** Changing `Subtitle => "Your Personal University Life Manager";` in C# immediately updates the subtitle displayed in `MainWindow.axaml` without touching XAML layout code.

---

### File 7: `CampusMate/Views/MainWindow.axaml`
- **File path:** `CampusMate/Views/MainWindow.axaml`
- **Purpose:** Defines the main desktop window size, startup placement, title, and welcome screen layout in XAML.

```xml
<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:vm="using:CampusMate.ViewModels"
        xmlns:d="http://schemas.microsoft.com/expression/blend/2008"
        xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006"
        mc:Ignorable="d" d:DesignWidth="860" d:DesignHeight="540"
        x:Class="CampusMate.Views.MainWindow"
        x:DataType="vm:MainViewModel"
        Icon="/Assets/avalonia-logo.ico"
        Title="{Binding WindowTitle}"
        Width="860"
        Height="540"
        MinWidth="640"
        MinHeight="420"
        WindowStartupLocation="CenterScreen"
        Background="{DynamicResource PageBackgroundBrush}">

    <Design.DataContext>
        <!-- This only sets the DataContext for the previewer in an IDE,
             to set the actual DataContext for runtime, set the DataContext property in code (look at App.axaml.cs) -->
        <vm:MainViewModel />
    </Design.DataContext>

    <Grid Margin="32">
        <Border Classes="welcome-card"
                MaxWidth="620"
                HorizontalAlignment="Center"
                VerticalAlignment="Center">
            <StackPanel Spacing="16">
                <Border Classes="phase-badge" HorizontalAlignment="Left">
                    <TextBlock Classes="phase-badge-text"
                               Text="{Binding BadgeText}" />
                </Border>

                <StackPanel Spacing="6">
                    <TextBlock Classes="welcome-heading"
                               Text="{Binding Heading}" />
                    <TextBlock Classes="welcome-subtitle"
                               Text="{Binding Subtitle}" />
                </StackPanel>

                <Border Classes="welcome-divider" />

                <TextBlock Classes="welcome-body"
                           Text="{Binding Description}" />

                <TextBlock Classes="welcome-footer"
                           Text="{Binding FooterNote}" />
            </StackPanel>
        </Border>
    </Grid>

</Window>
```

- **Section-by-section explanation:**
  - **Window Header (lines 1–16):**
    - `xmlns:vm="using:CampusMate.ViewModels"` lets XAML reference `MainViewModel`.
    - `x:Class="CampusMate.Views.MainWindow"` links to `MainWindow.axaml.cs`.
    - `x:DataType="vm:MainViewModel"` enables **compiled bindings**, catching typos in `{Binding ...}` at compile time instead of failing silently at runtime.
    - `Title="{Binding WindowTitle}"` sets the macOS title bar to `"CampusMate"`.
    - `Width="860" Height="540"` with `MinWidth="640" MinHeight="420"` gives a clean, balanced window that cannot shrink too small to read.
    - `WindowStartupLocation="CenterScreen"` centers the window on the user's screen on startup.
    - `Background="{DynamicResource PageBackgroundBrush}"` binds the background dynamically to our `Light`/`Dark` theme dictionary in `AppStyles.axaml`.
  - **`<Design.DataContext>` (lines 18–22):** Supplies a preview `MainViewModel` inside VS Code's Avalonia XAML previewer without affecting runtime.
  - **Layout Body (lines 24–50):**
    - `<Grid Margin="32">` creates outer window spacing around the card.
    - `<Border Classes="welcome-card" ...>` renders the centered surface (`MaxWidth="620"`).
    - `<StackPanel Spacing="16">` stacks the phase pill badge, title+subtitle group, horizontal divider line, description text, and footer note vertically with consistent `16px` gaps.
    - `Classes="..."` applies styling rules from `Styles/AppStyles.axaml`.
- **Interactions:** Uses styles/brushes from `AppStyles.axaml`, binds properties from `MainViewModel`, and is instantiated by `App.axaml.cs`.
- **Practical example:** Resizing the window on macOS keeps the welcome card centered inside the `Grid` while wrapping description text cleanly within `MaxWidth="620"`.

---

### File 8: `CampusMate/Views/MainWindow.axaml.cs`
- **File path:** `CampusMate/Views/MainWindow.axaml.cs`
- **Purpose:** C# code-behind for `MainWindow.axaml` that constructs the window and parses its compiled XAML tree.

```csharp
using Avalonia.Controls;

namespace CampusMate.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }
}
```

- **Line-by-line explanation:**
  - Line 1: Imports `Avalonia.Controls` (which defines `Window`).
  - Line 3: Namespace `CampusMate.Views`.
  - Line 5: `public partial class MainWindow : Window` pairs with the compiled XAML partial class from `MainWindow.axaml`.
  - Lines 7–10: Constructor calls `InitializeComponent()`, which initializes all controls (`Grid`, `Border`, `StackPanel`, `TextBlock`) defined in `MainWindow.axaml`.
- **Interactions:** Instantiated by `App.axaml.cs`. Notice there is no UI business logic here — following MVVM, state lives in `MainViewModel` rather than in code-behind.
- **Practical example:** If you instantiate `new MainWindow()` without calling `InitializeComponent()`, the window opens completely blank because none of the XAML controls are attached.

---

### File 9: `CampusMate/Styles/AppStyles.axaml`
- **File path:** `CampusMate/Styles/AppStyles.axaml`
- **Purpose:** Centralizes theme-aware colors (`Light` and `Dark`) and reusable typography/card `Style` classes (`Classes="..."`) for the welcome screen.

```xml
<Styles xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

    <Styles.Resources>
        <ResourceDictionary>
            <ResourceDictionary.ThemeDictionaries>
                <ResourceDictionary x:Key="Light">
                    <SolidColorBrush x:Key="PageBackgroundBrush" Color="#F5F7FA" />
                    <SolidColorBrush x:Key="CardBackgroundBrush" Color="#FFFFFF" />
                    <SolidColorBrush x:Key="CardBorderBrush" Color="#E2E8F0" />
                    <SolidColorBrush x:Key="BadgeBackgroundBrush" Color="#EEF2FF" />
                    <SolidColorBrush x:Key="BadgeForegroundBrush" Color="#3730A3" />
                    <SolidColorBrush x:Key="HeadingForegroundBrush" Color="#0F172A" />
                    <SolidColorBrush x:Key="SubtitleForegroundBrush" Color="#334155" />
                    <SolidColorBrush x:Key="BodyForegroundBrush" Color="#475569" />
                    <SolidColorBrush x:Key="MutedForegroundBrush" Color="#64748B" />
                    <SolidColorBrush x:Key="DividerBrush" Color="#E2E8F0" />
                </ResourceDictionary>
                <ResourceDictionary x:Key="Dark">
                    <SolidColorBrush x:Key="PageBackgroundBrush" Color="#0F172A" />
                    <SolidColorBrush x:Key="CardBackgroundBrush" Color="#1E293B" />
                    <SolidColorBrush x:Key="CardBorderBrush" Color="#334155" />
                    <SolidColorBrush x:Key="BadgeBackgroundBrush" Color="#1E1B4B" />
                    <SolidColorBrush x:Key="BadgeForegroundBrush" Color="#C7D2FE" />
                    <SolidColorBrush x:Key="HeadingForegroundBrush" Color="#F8FAFC" />
                    <SolidColorBrush x:Key="SubtitleForegroundBrush" Color="#CBD5E1" />
                    <SolidColorBrush x:Key="BodyForegroundBrush" Color="#94A3B8" />
                    <SolidColorBrush x:Key="MutedForegroundBrush" Color="#94A3B8" />
                    <SolidColorBrush x:Key="DividerBrush" Color="#334155" />
                </ResourceDictionary>
            </ResourceDictionary.ThemeDictionaries>
        </ResourceDictionary>
    </Styles.Resources>

    <Style Selector="Border.welcome-card">
        <Setter Property="Background" Value="{DynamicResource CardBackgroundBrush}" />
        <Setter Property="BorderBrush" Value="{DynamicResource CardBorderBrush}" />
        <Setter Property="BorderThickness" Value="1" />
        <Setter Property="CornerRadius" Value="16" />
        <Setter Property="Padding" Value="40,36" />
        <Setter Property="BoxShadow" Value="0 10 30 0 #140F172A" />
    </Style>

    <Style Selector="Border.phase-badge">
        <Setter Property="Background" Value="{DynamicResource BadgeBackgroundBrush}" />
        <Setter Property="CornerRadius" Value="999" />
        <Setter Property="Padding" Value="12,5" />
    </Style>

    <Style Selector="TextBlock.phase-badge-text">
        <Setter Property="Foreground" Value="{DynamicResource BadgeForegroundBrush}" />
        <Setter Property="FontSize" Value="11" />
        <Setter Property="FontWeight" Value="SemiBold" />
        <Setter Property="LetterSpacing" Value="0.8" />
    </Style>

    <Style Selector="TextBlock.welcome-heading">
        <Setter Property="Foreground" Value="{DynamicResource HeadingForegroundBrush}" />
        <Setter Property="FontSize" Value="32" />
        <Setter Property="FontWeight" Value="Bold" />
        <Setter Property="TextWrapping" Value="Wrap" />
    </Style>

    <Style Selector="TextBlock.welcome-subtitle">
        <Setter Property="Foreground" Value="{DynamicResource SubtitleForegroundBrush}" />
        <Setter Property="FontSize" Value="18" />
        <Setter Property="FontWeight" Value="Medium" />
        <Setter Property="TextWrapping" Value="Wrap" />
    </Style>

    <Style Selector="Border.welcome-divider">
        <Setter Property="Height" Value="1" />
        <Setter Property="Background" Value="{DynamicResource DividerBrush}" />
        <Setter Property="Margin" Value="0,4" />
    </Style>

    <Style Selector="TextBlock.welcome-body">
        <Setter Property="Foreground" Value="{DynamicResource BodyForegroundBrush}" />
        <Setter Property="FontSize" Value="15" />
        <Setter Property="LineHeight" Value="24" />
        <Setter Property="TextWrapping" Value="Wrap" />
    </Style>

    <Style Selector="TextBlock.welcome-footer">
        <Setter Property="Foreground" Value="{DynamicResource MutedForegroundBrush}" />
        <Setter Property="FontSize" Value="12" />
        <Setter Property="Margin" Value="0,8,0,0" />
    </Style>

</Styles>
```

- **Important section breakdown (classes, resources & properties):**
  - `<Styles.Resources>` -> `<ResourceDictionary.ThemeDictionaries>` (lines 4–33): Defines matching `SolidColorBrush` keys for both `x:Key="Light"` and `x:Key="Dark"` themes so Avalonia selects the matching palette automatically.
  - `Selector="Border.welcome-card"` (lines 35–42): Applies card background, `1px` border, `CornerRadius="16"`, `Padding="40,36"`, and a subtle `BoxShadow`.
  - `Selector="Border.phase-badge"` & `Selector="TextBlock.phase-badge-text"` (lines 44–55): Creates the pill badge container (`CornerRadius="999"`) and small uppercase badge typography.
  - `Selector="TextBlock.welcome-heading"`, `welcome-subtitle`, `welcome-body`, `welcome-footer` (lines 57–86): Sets typographic hierarchy (`32px` bold heading, `18px` medium subtitle, `15px` body with `LineHeight="24"`, `12px` muted footer) and enables `TextWrapping="Wrap"` so text never clips on narrower windows.
  - `Selector="Border.welcome-divider"` (lines 70–74): Draws a `1px` horizontal separator line between the title header and description.
- **Interactions:** Loaded globally in `App.axaml` via `<StyleInclude Source="avares://CampusMate/Styles/AppStyles.axaml" />` and consumed by `MainWindow.axaml`.
- **Practical example:** Because brushes are referenced via `{DynamicResource ...}`, toggling macOS Dark Mode updates all card surfaces and text colors live without restarting the app.

---

### File 10: `CampusMate/ViewLocator.cs`
- **File path:** `CampusMate/ViewLocator.cs`
- **Purpose:** Convention-based helper generated by `avalonia.mvvm` that maps a `*ViewModel` object to its matching `*View` control automatically.

```csharp
using System;
using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using CampusMate.ViewModels;

namespace CampusMate;

/// <summary>
/// Given a view model, returns the corresponding view if possible.
/// </summary>
[RequiresUnreferencedCode(
    "Default implementation of ViewLocator involves reflection which may be trimmed away.",
    Url = "https://docs.avaloniaui.net/docs/concepts/view-locator")]
public class ViewLocator : IDataTemplate
{
    public Control? Build(object? param)
    {
        if (param is null)
            return null;
        
        var name = param.GetType().FullName!.Replace("ViewModel", "View", StringComparison.Ordinal);
        var type = Type.GetType(name);

        if (type != null)
        {
            return (Control)Activator.CreateInstance(type)!;
        }
        
        return new TextBlock { Text = "Not Found: " + name };
    }

    public bool Match(object? data)
    {
        return data is ViewModelBase;
    }
}
```

- **Line-by-line explanation (classes, methods & attributes):**
  - Lines 1–5: Import `System`, `RequiresUnreferencedCode` attribute, Avalonia `Control` / `IDataTemplate`, and `CampusMate.ViewModels`.
  - Lines 12–14: `[RequiresUnreferencedCode(...)]` documents that reflection (`Type.GetType` / `Activator.CreateInstance`) requires keeping View classes if IL trimming is ever enabled later.
  - Line 15: `public class ViewLocator : IDataTemplate` implements Avalonia's template interface (`Build` and `Match`).
  - Lines 17–31 (`Build` method): Returns `null` if `param` is `null`; otherwise computes the View type name by replacing `"ViewModel"` with `"View"` (e.g., `CampusMate.ViewModels.CoursesViewModel` -> `CampusMate.Views.CoursesView`), resolves the C# `Type`, creates an instance with `Activator.CreateInstance(type)`, or displays `"Not Found: ..."` in a fallback `TextBlock`.
  - Lines 33–36 (`Match` method): Returns `true` whenever `data` inherits `ViewModelBase`.
- **Interactions:** Registered in `App.axaml` under `<Application.DataTemplates>`.
- **Practical example:** In Phase 02, placing a `CurrentPage` ViewModel property inside a `<ContentControl Content="{Binding CurrentPage}" />` will automatically display its matching View via `ViewLocator`.

---

### File 11: `CampusMate/app.manifest`
- **File path:** `CampusMate/app.manifest`
- **Purpose:** Standard Windows application manifest generated by the Avalonia template declaring Windows 10 compatibility metadata.

```xml
<?xml version="1.0" encoding="utf-8"?>
<assembly manifestVersion="1.0" xmlns="urn:schemas-microsoft-com:asm.v1">
  <!-- This manifest is used on Windows only.
       Don't remove it as it might cause problems with window transparency and embedded controls.
       For more details visit https://learn.microsoft.com/en-us/windows/win32/sbscs/application-manifests -->
  <assemblyIdentity version="1.0.0.0" name="CampusMate.Desktop"/>

  <compatibility xmlns="urn:schemas-microsoft-com:compatibility.v1">
    <application>
      <!-- A list of the Windows versions that this application has been tested on
           and is designed to work with. Uncomment the appropriate elements
           and Windows will automatically select the most compatible environment. -->

      <!-- Windows 10 -->
      <supportedOS Id="{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}" />
    </application>
  </compatibility>
</assembly>
```

- **Line-by-line explanation:**
  - Line 1–2: XML declaration and root `<assembly>` manifest element (`manifestVersion="1.0"`).
  - Line 6: `<assemblyIdentity>` specifies the application version (`1.0.0.0`) and name (`CampusMate.Desktop`) for Windows builds.
  - Lines 8–17: `<compatibility>` -> `<supportedOS Id="{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}" />` registers Windows 10+ OS compatibility GUID.
- **Interactions:** Referenced by `<ApplicationManifest>app.manifest</ApplicationManifest>` in `CampusMate.csproj`. Ignored on macOS; kept so the project also works cleanly when opened or built on Windows.
- **Practical example:** If you share your CampusMate repo with a teammate on Windows, this manifest ensures Windows scaling and transparency behave properly without extra configuration.
