# 01 — Project Setup & Baseline Source Explained

এই ডকুমেন্টে **Phase 01**-এ কীভাবে **CampusMate** প্রজেক্ট তৈরি করা হয়েছিল, প্রতিটি কমান্ড ও NuGet package কেন দরকার, এবং Phase 01-এর প্রথম desktop window-র কোডগুলো কীভাবে কাজ করে তা **English + বাংলা**-তে ধাপে ধাপে বোঝানো হয়েছে। *(Phase 02-তে যুক্ত নতুন architecture ও ফাইলগুলোর ব্যাখ্যা [`CODE_EXPLANATION.md`](../reference/CODE_EXPLANATION.md)-এ পাবে।)*

---

## 1. How CampusMate Was Created (প্রজেক্ট তৈরির কমান্ডসমূহ)

সব কমান্ড `/Users/nishan/CampusMate` ফোল্ডারে চালানো হয়েছিল:

### Step 1 — Solution ফাইল তৈরি (`CampusMate.sln`)
```bash
dotnet new sln -n CampusMate --format sln
```
- **কাজ:** রুট ফোল্ডারে `CampusMate.sln` তৈরি করে।
- **কেন `--format sln`:** `.NET 10`-এ ডিফল্ট `.slnx` ফরম্যাট হয়; `--format sln` দিলে চিরাচরিত `.sln` তৈরি হয় যা VS Code ও সব .NET টুলে সহজে কাজ করে।

### Step 2 — `.gitignore` তৈরি
```bash
dotnet new gitignore
```
- **কাজ:** স্ট্যান্ডার্ড Microsoft `.NET` `.gitignore` তৈরি করে, যাতে `bin/`, `obj/`, এবং OS temporary ফাইল (`.DS_Store`) Git-এ না ওঠে।

### Step 3 — Avalonia MVVM প্রজেক্ট তৈরি
```bash
dotnet new avalonia.mvvm -n CampusMate -o CampusMate -f net10.0 -m CommunityToolkit
```
- **কেন `avalonia.mvvm`:**
  - `avalonia.app`-এ `ViewModels/` ফোল্ডার থাকে না।
  - `avalonia.xplat` মোবাইল/ব্রাউজার প্রজেক্ট যোগ করে, যা আমাদের ডেস্কটপ-ফার্স্ট কাজের জন্য অপ্রয়োজনীয়।
  - `avalonia.mvvm` পরিষ্কারভাবে ডেস্কটপ MVVM কাঠামো দেয়।
- **Flag-গুলোর মানে:**
  - `-n CampusMate`: প্রজেক্ট ও root C# `namespace`-এর নাম `CampusMate`।
  - `-o CampusMate`: আউটপুট ফোল্ডার `/Users/nishan/CampusMate/CampusMate/`।
  - `-f net10.0`: স্পষ্টভাবে `.NET 10 LTS` টার্গেট করা (কারণ টেমপ্লেট ডিফল্টভাবে `net11.0` নেয়)।
  - `-m CommunityToolkit`: `ReactiveUI`-এর বদলে সহজ ও beginner-friendly `CommunityToolkit.Mvvm` নেওয়া।

### Step 4 — Solution-এ Project যুক্ত করা
```bash
dotnet sln CampusMate.sln add CampusMate/CampusMate.csproj
```
- **কাজ:** `CampusMate.sln`-এর সাথে `CampusMate/CampusMate.csproj`-কে লিংক করে যাতে একসাথে build ও restore করা যায়।

---

## 2. Build & Run Commands (বিল্ড ও রান করার নিয়ম)

```bash
cd /Users/nishan/CampusMate

# ১. NuGet packages ডাউনলোড/রিস্টোর করা
dotnet restore CampusMate.sln

# ২. C# ও XAML কম্পাইল করে bin/ ফোল্ডারে তৈরি করা
dotnet build CampusMate.sln

# ৩. ডেস্কটপ অ্যাপটি রান করা
dotnet run --project CampusMate/CampusMate.csproj
```

---

## 3. Baseline Files Explained (Phase 01-এর মূল ফাইলগুলো)

### File 1: `CampusMate/CampusMate.csproj`
- **File path:** `CampusMate/CampusMate.csproj`
- **Purpose:** MSBuild configuration ফাইল — .NET ভার্সন, C# সেটিংস, Assets, এবং NuGet packages নির্ধারণ করে।

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ApplicationManifest>app.manifest</ApplicationManifest>
  </PropertyGroup>

  <ItemGroup>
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
    <PackageReference Include="Microsoft.Extensions.DependencyInjection" Version="10.0.15" />
  </ItemGroup>
</Project>
```

- **গুরুত্বপূর্ণ অংশগুলোর ব্যাখ্যা:**
  - `<OutputType>WinExe</OutputType>`: এটিকে Console অ্যাপ নয়, GUI ডেস্কটপ অ্যাপ হিসেবে তৈরি করে।
  - `<TargetFramework>net10.0</TargetFramework>`: `.NET 10 LTS`-এ কম্পাইল করে।
  - `<Nullable>enable</Nullable>`: C#-এ সম্ভাব্য `null` বাগ compile time-এই ধরে ফেলে।
  - `<AvaloniaResource Include="Assets\**" />`: `Assets/` ফোল্ডারের আইকন/ছবি অ্যাপের ভেতরে embed করে।
  - **Package References:**
    - `Avalonia` (`12.2.0`): মূল UI controls, layout ও XAML compiler।
    - `Avalonia.Desktop` (`12.2.0`): macOS, Windows ও Linux-এর native windowing backend।
    - `Avalonia.Themes.Fluent2` (`12.2.0`): আধুনিক Fluent 2 থিম (`Fluent2Theme`)।
    - `Avalonia.Fonts.Inter` (`12.2.0`): সব OS-এ একরকম পরিষ্কার ফন্ট নিশ্চিত করতে **Inter** ফন্ট দেয়।
    - `AvaloniaUI.DiagnosticsSupport` (`2.2.3`): শুধু `Debug` build-এ `F12` Developer Tools দেয় (`Release` build-এ বাদ থাকে)।
    - `CommunityToolkit.Mvvm` (`8.4.2`): `ObservableObject` ও `RelayCommand` সরবরাহ করে।
    - `Microsoft.Extensions.DependencyInjection` (`10.0.15`): Phase 02-তে DI container-এর জন্য যুক্ত।

---

### File 2: `CampusMate/Program.cs`
- **File path:** `CampusMate/Program.cs`
- **Purpose:** অ্যাপ্লিকেশনের প্রথম entry point (`Main`), যা Avalonia কনফিগার করে এবং macOS ডেস্কটপ event loop শুরু করে।

```csharp
using Avalonia;
using System;

namespace CampusMate;

sealed class Program
{
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp()
        .StartWithClassicDesktopLifetime(args);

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

- **Line-by-line ব্যাখ্যা:**
  - `[STAThread]`: মূল UI thread-কে Single-Threaded Apartment হিসেবে চিহ্নিত করে (GUI/clipboard অপারেশনের জন্য দরকার)।
  - `Main(string[] args)`: `BuildAvaloniaApp()` ডেকে `.StartWithClassicDesktopLifetime(args)` চালু করে, যা মূল window বন্ধ না হওয়া পর্যন্ত অ্যাপটি সচল রাখে।
  - `AppBuilder.Configure<App>()`: আমাদের `CampusMate.App` ক্লাসটিকে root application হিসেবে বেছে নেয়।
  - `.UsePlatformDetect()`: রানটাইমে বুঝে নেয় এটি macOS (`osx-arm64`), Windows নাকি Linux, এবং সেই অনুযায়ী native backend লোড করে।
  - `.WithDeveloperTools()`: `Debug` মোডে `F12` UI inspector চালু করে।
  - `.WithInterFont()`: bundled Inter ফন্ট লোড করে।
  - `.LogToTrace()`: ফ্রেমওয়ার্ক লগ `System.Diagnostics.Trace`-এ পাঠায়।

---

### File 3: `CampusMate/App.axaml` & `CampusMate/App.axaml.cs`
- **File paths:** `CampusMate/App.axaml`, `CampusMate/App.axaml.cs`
- **Purpose:** অ্যাপের গ্লোবাল থিম, `ViewLocator`, shared styles এবং startup wiring পরিচালনা করে।
- `RequestedThemeVariant="Default"` macOS-এর Light/Dark appearance অটোমেটিক অনুসরণ করে।
- `Initialize()`-এ `AvaloniaXamlLoader.Load(this)` XAML রিসোর্স লোড করে।
- `OnFrameworkInitializationCompleted()` Phase 02-তে DI container তৈরি করে `MainWindow` ও `MainViewModel` সংযুক্ত করে।

---

### File 4: `CampusMate/Views/MainWindow.axaml.cs`
- **File path:** `CampusMate/Views/MainWindow.axaml.cs`
- **Purpose:** `MainWindow.axaml`-এর C# code-behind।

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

- **ব্যাখ্যা:** `partial class` মানে XAML থেকে জেনারেট হওয়া কোড ও এই C# কোড মিলে একটিই `MainWindow` ক্লাস তৈরি হয়। Constructor-এ `InitializeComponent()` কল করলে XAML-এ লেখা সব UI controls তৈরি হয়। MVVM নিয়ম অনুযায়ী এখানে কোনো business logic রাখা হয় না।

---

### File 5: `CampusMate/app.manifest`
- **File path:** `CampusMate/app.manifest`
- **Purpose:** Windows builds-এর জন্য DPI ও OS compatibility ঘোষণা করে (`macOS`-এ harmlessly উপেক্ষা করা হয়, কিন্তু Windows-এ শেয়ার করলে সঠিকভাবে কাজ করতে সাহায্য করে)।
