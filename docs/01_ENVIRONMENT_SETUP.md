# 01 — Environment Setup Guide (macOS Apple Silicon)

This guide explains every piece of software required to build and run **CampusMate** on an Apple Silicon Mac using Visual Studio Code, why each tool exists, how we verified the environment, and how to troubleshoot setup issues.

---

## 1. Required Software Overview

| Tool | Purpose | Why CampusMate Needs It |
|---|---|---|
| **macOS (Apple Silicon `arm64`)** | Operating system & hardware | Provides the Cocoa windowing system and Metal/CPU execution environment where the native macOS desktop window runs. |
| **.NET 10.0 SDK (LTS)** | Software Development Kit | Provides the `dotnet` CLI, C# compiler (`csc`), MSBuild engine, NuGet restore client, and .NET 10 runtime libraries needed to build and run C# code. |
| **Avalonia Project Templates (`Avalonia.Templates`)** | `dotnet new` template pack | Supplies official project/item templates (`avalonia.mvvm`, `avalonia.window`, etc.) so projects start cleanly with verified structure and package versions. |
| **Visual Studio Code** | Lightweight code editor / IDE | Provides editing, C# IntelliSense, `.axaml` preview/highlighting, project tree browsing, and debugging. |
| **Git** | Distributed version control | Tracks source changes safely and prevents generated build files (`bin/`, `obj/`) from cluttering the project using `.gitignore`. |

---

## 2. Verifying macOS and Apple Silicon

Before installing developer tools, verify your operating system version and CPU architecture so you download the matching binaries (`osx-arm64` for Apple Silicon vs `osx-x64` for Intel).

### Commands & Verified Output
```bash
sw_vers
uname -m
```

Observed on this machine:
```text
ProductName:		macOS
ProductVersion:		27.2.1
BuildVersion:		26B131
arm64
```

- `sw_vers` prints the exact macOS product name, version, and build number.
- `uname -m` prints `arm64`, confirming an Apple Silicon (M-series) processor.

---

## 3. What Is the .NET SDK? (And SDK vs. Runtime)

Beginners often confuse the **.NET SDK** with the **.NET Runtime**. They serve two different roles:

| Aspect | .NET SDK (Software Development Kit) | .NET Runtime |
|---|---|---|
| **Who needs it?** | **Developers** writing and building code | **End users** running an already-compiled app (and developers running apps locally) |
| **What it contains** | `dotnet` CLI, C# compiler, MSBuild, project templates, and **includes** the matching Runtime | Common Language Runtime (CLR), JIT compiler, garbage collector, and base class libraries (`System.*`) |
| **Example command** | `dotnet build`, `dotnet new`, `dotnet restore` | Running a compiled `.dll`/executable (`dotnet CampusMate.dll`) |
| **Verified on this Mac** | `8.0.419` and `10.0.404` in `/usr/local/share/dotnet/sdk` | `Microsoft.NETCore.App 10.0.15` & `Microsoft.AspNetCore.App 10.0.15` in `/usr/local/share/dotnet/shared/` |

> **Key rule:** Every .NET SDK installation bundles a matching runtime, which is why installing `dotnet-sdk-10.0.404-osx-arm64.pkg` automatically installed `Microsoft.NETCore.App 10.0.15`.

### Why We Installed .NET 10 LTS Instead of Using .NET 8 or .NET 11
During initial inspection, this Mac had only **.NET SDK 8.0.419** installed:
1. **.NET 8 (LTS)** reached Microsoft's **End of Support on November 10, 2026** (no longer receiving security or bug-fix updates).
2. **.NET 10 (LTS)** (released November 11, 2025) has active Long-Term Support through **November 14, 2028**, is the explicitly targeted framework for CampusMate, aligns with **Entity Framework Core 10** (`Microsoft.EntityFrameworkCore.Sqlite` 10.x) for our upcoming database phase, and is fully supported by **Avalonia 12.2.0** (`net10.0`).
3. **.NET 11** also exists (as a newer release), but we intentionally did **not** install it because `.NET 10 LTS` offers long-term stability for a multi-phase university project.

### Installing & Verifying .NET 10 LTS on macOS
1. Download the official **macOS Arm64 `.pkg` installer** from https://dotnet.microsoft.com/en-us/download/dotnet/10.0 (`dotnet-sdk-10.0.404-osx-arm64.pkg`).
2. Verify the installer's Microsoft signature and Apple notarization before running:
   ```bash
   pkgutil --check-signature ~/Downloads/dotnet-sdk-10.0.404-osx-arm64.pkg
   shasum -a 512 ~/Downloads/dotnet-sdk-10.0.404-osx-arm64.pkg
   ```
   Verified signer: `Developer ID Installer: Microsoft Corporation (UBF8T346G9)`, notarization trusted by Apple notary service.
3. Run the `.pkg` installer, which installs into `/usr/local/share/dotnet/sdk/10.0.404/` alongside any existing SDKs.
4. Verify installation:
   ```bash
   which dotnet
   dotnet --version
   dotnet --list-sdks
   dotnet --list-runtimes
   dotnet --info
   ```
   Verified output:
   - `which dotnet` -> `/usr/local/share/dotnet/dotnet`
   - `dotnet --version` -> `10.0.404`
   - `dotnet --list-sdks` -> `8.0.419` and `10.0.404`
   - `RID` -> `osx-arm64`, `Architecture` -> `arm64`

---

## 4. What Is Avalonia UI & Why Is It Appropriate for macOS?

**Avalonia UI** is a modern, open-source, cross-platform desktop UI framework for .NET.

Why Avalonia is the right choice for **CampusMate** on macOS:
- **Cross-platform natively:** Unlike **Windows Forms** and **WPF** (which depend on Windows-only Win32/DirectX APIs and do not run on macOS), Avalonia draws its UI using Skia across **macOS**, **Windows**, and **Linux** from one shared codebase.
- **Native macOS integration:** `Program.cs` calls `.UsePlatformDetect()`, which uses Avalonia's native macOS Cocoa backend on `osx-arm64` and integrates cleanly with macOS Light/Dark themes (`RequestedThemeVariant="Default"`).
- **XAML + MVVM workflow:** Uses familiar `.axaml` declarative UI markup and supports `CommunityToolkit.Mvvm` cleanly.

### Installing & Verifying Avalonia Templates
Install the official template NuGet package once per machine:
```bash
dotnet new install Avalonia.Templates
```
Verify installed templates:
```bash
dotnet new list avalonia
```
Verified version installed: `Avalonia.Templates::12.2.0` (includes `avalonia.app`, `avalonia.mvvm`, `avalonia.xplat`, `avalonia.window`, `avalonia.usercontrol`, `avalonia.styles`, etc.).

---

## 5. Visual Studio Code Configuration

Verified VS Code installation:
- **App Path:** `/Applications/Visual Studio Code.app`
- **Version:** `1.147.0` (`arm64`)

### Required & Recommended Extensions

| Extension ID | Status on This Machine | Purpose |
|---|---|---|
| `ms-dotnettools.csharp` | Installed (`2.160.4`) | C# language server, IntelliSense, syntax highlighting, debugging |
| `ms-dotnettools.csdevkit` | Installed (`3.40.215`) | Solution Explorer view (`.sln`), build/run integration, project management |
| `ms-dotnettools.vscode-dotnet-runtime` | Installed (`3.2.0`) | Helps VS Code locate and manage .NET tooling runtimes |
| `AvaloniaTeam.vscode-avalonia` | Installed (`12.5.0`) | Official Avalonia extension for `.axaml` IntelliSense, autocomplete, and XAML preview |

### Optional Helpful VS Code Settings
1. **Enable the `code` command in Terminal:**
   In VS Code, open the Command Palette (`Cmd + Shift + P`), search for **`Shell Command: Install 'code' command in PATH`**, and run it. Then you can open CampusMate from Terminal with:
   ```bash
   cd /Users/nishan/CampusMate
   code .
   ```
2. **File Nesting (recommended by Avalonia docs):**
   Add to VS Code User `settings.json` (`Cmd + Shift + P` -> `Preferences: Open User Settings (JSON)`) so `MainWindow.axaml.cs` nests neatly under `MainWindow.axaml`:
   ```json
   {
     "explorer.fileNesting.enabled": true,
     "explorer.fileNesting.expand": false
   }
   ```

---

## 6. Troubleshooting Guide

### Problem 1: `dotnet: command not found`
- **Cause:** `/usr/local/share/dotnet` is missing from your shell `PATH`.
- **Safe Fix:** Add the official location to `~/.zshrc`:
  ```bash
  export PATH="$PATH:/usr/local/share/dotnet"
  ```
  Then reload with `source ~/.zshrc`.

### Problem 2: `code: command not found` in Terminal
- **Cause:** VS Code is installed in `/Applications/Visual Studio Code.app`, but its CLI symlink hasn't been added to `/usr/local/bin/code` (observed during initial verification).
- **Safe Fix:** Either run `Shell Command: Install 'code' command in PATH` inside VS Code, or launch directly via:
  ```bash
  "/Applications/Visual Studio Code.app/Contents/Resources/app/bin/code" /Users/nishan/CampusMate
  ```

### Problem 3: `dotnet new avalonia.mvvm` creates a `net11.0` project instead of `net10.0`
- **Cause:** `Avalonia.Templates::12.2.0` defaults `-f` to `net11.0`.
- **Safe Fix:** Always pass `-f net10.0` explicitly when creating new Avalonia projects, or verify `<TargetFramework>net10.0</TargetFramework>` in `.csproj`.

### Problem 4: VS Code shows red squiggles right after creating the project
- **Cause:** C# Dev Kit / Avalonia extension needs compiled build metadata (`obj/` and `bin/`).
- **Safe Fix:** Run `dotnet build CampusMate.sln` once in Terminal, then reload the VS Code window (`Cmd + Shift + P` -> `Developer: Reload Window`).
