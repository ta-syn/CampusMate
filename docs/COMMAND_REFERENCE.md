# Command Reference — Phase 01

Every terminal command used during CampusMate's Phase 01 setup, verification, creation, build, and execution is documented below.

---

## 1. Environment Verification Commands

### `sw_vers`
- **Purpose:** Verify the installed macOS version and build number.
- **Arguments:** None.
- **Expected Result:** Prints `ProductName`, `ProductVersion` (`27.2.1`), and `BuildVersion` (`26B131`).
- **Common Errors:** `command not found` if run on Linux/Windows (`sw_vers` is macOS-only).
- **Safe Troubleshooting:** On macOS, verify `/usr/bin/sw_vers` exists or check **Apple Menu -> About This Mac**.

### `uname -m`
- **Purpose:** Verify CPU hardware architecture.
- **Arguments:** `-m` prints the machine hardware name.
- **Expected Result:** `arm64` on Apple Silicon Macs (`x86_64` on Intel Macs).
- **Common Errors:** Running inside a Rosetta-emulated terminal can report `x86_64` on an Apple Silicon Mac.
- **Safe Troubleshooting:** Open native Terminal (without Rosetta) so native `arm64` SDKs and builds are used.

### `which dotnet`
- **Purpose:** Show the exact file path of the active `dotnet` executable on `PATH`.
- **Arguments:** `dotnet` is the binary name to locate.
- **Expected Result:** `/usr/local/share/dotnet/dotnet`.
- **Common Errors:** `dotnet not found`.
- **Safe Troubleshooting:** Add `export PATH="$PATH:/usr/local/share/dotnet"` to `~/.zshrc` if the `.pkg` installer path isn't loaded in your current shell session.

### `dotnet --version`
- **Purpose:** Print the active default .NET SDK version used in the current directory.
- **Arguments:** `--version`.
- **Expected Result:** `10.0.404`.
- **Common Errors:** Prints an older SDK (e.g., `8.0.419`) if `.NET 10` isn't installed or a `global.json` pins an older version.
- **Safe Troubleshooting:** Run `dotnet --list-sdks` to check all installed SDKs and check for any `global.json` file in parent folders.

### `dotnet --list-sdks`
- **Purpose:** List every installed .NET SDK and its install folder.
- **Arguments:** `--list-sdks`.
- **Expected Result:**
  ```text
  8.0.419 [/usr/local/share/dotnet/sdk]
  10.0.404 [/usr/local/share/dotnet/sdk]
  ```
- **Common Errors:** Only shows `8.0.x` if `.NET 10` was downloaded as a Runtime instead of the **SDK**.
- **Safe Troubleshooting:** Download and install the **SDK** (`dotnet-sdk-10.0.xxx-osx-arm64.pkg`), not just the Runtime.

### `dotnet --list-runtimes`
- **Purpose:** List installed .NET runtime frameworks (`Microsoft.NETCore.App`, `Microsoft.AspNetCore.App`).
- **Arguments:** `--list-runtimes`.
- **Expected Result:** Includes `Microsoft.NETCore.App 10.0.15 [/usr/local/share/dotnet/shared/Microsoft.NETCore.App]`.
- **Common Errors:** Missing `10.0.x` runtime causes `You must install or update .NET to run this application`.
- **Safe Troubleshooting:** Re-run the `.NET 10 SDK` `.pkg` installer (it bundles the matching runtime).

### `dotnet --info`
- **Purpose:** Print full diagnostic report: active SDK, MSBuild version, OS RID (`osx-arm64`), host architecture, and environment variables.
- **Arguments:** `--info`.
- **Expected Result:** Shows `.NET SDK: Version: 10.0.404` and `RID: osx-arm64`.
- **Common Errors:** Architecture mismatch (`osx-x64` instead of `osx-arm64`) if an x64 installer was accidentally installed.
- **Safe Troubleshooting:** Uninstall x64 `.NET` binaries and install the **Arm64** package.

### `git --version`
- **Purpose:** Confirm Git is available for version control.
- **Arguments:** `--version`.
- **Expected Result:** `git version 2.56.0` (or similar installed Git version).
- **Common Errors:** `xcrun: error: invalid active developer path` on a fresh Mac without Xcode Command Line Tools.
- **Safe Troubleshooting:** Install Xcode Command Line Tools via `xcode-select --install` or install Git with Homebrew (`brew install git`).

### `"/Applications/Visual Studio Code.app/Contents/Resources/app/bin/code" --version`
- **Purpose:** Verify Visual Studio Code version and architecture when `code` isn't yet linked into `/usr/local/bin`.
- **Arguments:** `--version`.
- **Expected Result:** Prints VS Code version (`1.147.0`), commit hash, and `arm64`.
- **Common Errors:** `code: command not found` when typing plain `code`.
- **Safe Troubleshooting:** Open VS Code -> `Cmd + Shift + P` -> run **`Shell Command: Install 'code' command in PATH`**.

### `pkgutil --check-signature ~/Downloads/dotnet-sdk-10.0.404-osx-arm64.pkg`
- **Purpose:** Verify a downloaded macOS `.pkg` installer is genuinely signed by Microsoft and notarized by Apple before installing.
- **Arguments:** `--check-signature` followed by the `.pkg` path.
- **Expected Result:** `Developer ID Installer: Microsoft Corporation (UBF8T346G9)` and `Notarization: trusted by the Apple notary service`.
- **Common Errors:** `Package does not exist` or signature invalid if download was truncated.
- **Safe Troubleshooting:** Re-download the `.pkg` from the official Microsoft download page if incomplete.

### `shasum -a 512 ~/Downloads/dotnet-sdk-10.0.404-osx-arm64.pkg`
- **Purpose:** Compute the SHA-512 cryptographic checksum of an installer to verify file integrity against Microsoft's download page.
- **Arguments:** `-a 512` selects the SHA-512 hash algorithm.
- **Expected Result:** Prints the 128-character hex digest and file path.
- **Common Errors:** `No such file or directory` if downloaded elsewhere or filename differs.
- **Safe Troubleshooting:** Check `ls ~/Downloads` to verify the exact filename.

---

## 2. Template & IDE Extension Commands

### `dotnet new install Avalonia.Templates`
- **Purpose:** Download and install the official Avalonia project and item templates from NuGet.
- **Arguments:** `install Avalonia.Templates` specifies the NuGet package ID.
- **Expected Result:** `Success: Avalonia.Templates::12.2.0 installed the following templates...`
- **Common Errors:** Network failure or offline NuGet timeout.
- **Safe Troubleshooting:** Verify internet connection and retry; if needed, check `dotnet nuget list source` ensures `nuget.org` is enabled.

### `dotnet new list avalonia`
- **Purpose:** Verify Avalonia templates are installed and view their short names.
- **Arguments:** `list avalonia` filters installed templates matching `avalonia`.
- **Expected Result:** Lists `avalonia.app`, `avalonia.mvvm`, `avalonia.xplat`, etc.
- **Common Errors:** `No templates found matching: 'avalonia'`.
- **Safe Troubleshooting:** Run `dotnet new install Avalonia.Templates` first.

### `dotnet new avalonia.mvvm --help`
- **Purpose:** Inspect all supported options and default values of the MVVM template before scaffolding.
- **Arguments:** `--help` prints option descriptions, choices, and defaults.
- **Expected Result:** Shows `-f|--framework` (`net11.0`, `net10.0`, default `net11.0`) and `-m|--mvvm` (`CommunityToolkit`, `ReactiveUI`).
- **Common Errors:** `No templates found` if `Avalonia.Templates` is not installed.
- **Safe Troubleshooting:** Install `Avalonia.Templates` first, then run `--help`.

### `"/Applications/Visual Studio Code.app/Contents/Resources/app/bin/code" --install-extension AvaloniaTeam.vscode-avalonia`
- **Purpose:** Install the official **Avalonia for Visual Studio Code** extension (`12.5.0`).
- **Arguments:** `--install-extension <Publisher.ExtensionName>`.
- **Expected Result:** `Extension 'avaloniateam.vscode-avalonia' v12.5.0 was successfully installed.`
- **Common Errors:** `code: command not found` if using bare `code` without installing the shell command.
- **Safe Troubleshooting:** Install from VS Code Extensions sidebar (`Cmd + Shift + X`, search `Avalonia for Visual Studio Code`) or link `code` in PATH.

---

## 3. Project Creation Commands

### `dotnet new sln -n CampusMate --format sln`
- **Purpose:** Create the root `.sln` solution file (`CampusMate.sln`).
- **Arguments:**
  - `-n CampusMate`: Names the solution `CampusMate.sln`.
  - `--format sln`: Generates a traditional `.sln` file instead of `.NET 10`'s default `.slnx` format.
- **Expected Result:** `The template "Solution File" was created successfully.`
- **Common Errors:** `Creating this template will make changes to existing files` if `CampusMate.sln` already exists.
- **Safe Troubleshooting:** Inspect existing `.sln` files before modifying; never blindly pass `--force`.

### `dotnet new gitignore`
- **Purpose:** Create a standard `.NET` `.gitignore` file in `/Users/nishan/CampusMate`.
- **Arguments:** `gitignore` selects the built-in Microsoft `.gitignore` template.
- **Expected Result:** `The template "dotnet gitignore file" was created successfully.`
- **Common Errors:** File already exists error if `.gitignore` is already present.
- **Safe Troubleshooting:** Read the existing `.gitignore` before overwriting.

### `dotnet new avalonia.mvvm -n CampusMate -o CampusMate -f net10.0 -m CommunityToolkit`
- **Purpose:** Generate the CampusMate Avalonia MVVM desktop project targeting `.NET 10 LTS`.
- **Arguments:**
  - `avalonia.mvvm`: Template short name.
  - `-n CampusMate`: Project and root namespace name.
  - `-o CampusMate`: Output folder path (`CampusMate/`).
  - `-f net10.0`: Target framework `.NET 10 LTS` (explicitly required because template defaults to `net11.0`).
  - `-m CommunityToolkit`: Use `CommunityToolkit.Mvvm` rather than `ReactiveUI`.
- **Expected Result:** `The template "Avalonia .NET MVVM App" was created successfully.` followed by `Restore succeeded.`
- **Common Errors:** `Invalid option value 'net10.0'` if `Avalonia.Templates` is outdated; restore failures if offline.
- **Safe Troubleshooting:** Update templates (`dotnet new update`) or run `dotnet restore` once online.

### `dotnet sln CampusMate.sln add CampusMate/CampusMate.csproj`
- **Purpose:** Register the C# project inside the solution file.
- **Arguments:** `add <csproj-path>`.
- **Expected Result:** `Project 'CampusMate/CampusMate.csproj' added to the solution.`
- **Common Errors:** `Could not find project` if run from the wrong directory.
- **Safe Troubleshooting:** Run `pwd` and `cd /Users/nishan/CampusMate` first.

---

## 4. Build, Restore & Run Commands

### `dotnet restore CampusMate.sln`
- **Purpose:** Download all NuGet packages listed in `.csproj` files into `~/.nuget/packages` and write `obj/` restore metadata.
- **Arguments:** Solution path (`CampusMate.sln`).
- **Expected Result:** `Restored ...` or `All projects are up-to-date for restore.`
- **Common Errors:** `NU1101` / network timeout if offline or NuGet source disabled.
- **Safe Troubleshooting:** Check internet connectivity and verify NuGet sources with `dotnet nuget list source`.

### `dotnet build CampusMate.sln`
- **Purpose:** Compile `.cs` code and `.axaml` XAML files into `CampusMate/bin/Debug/net10.0/`.
- **Arguments:** `CampusMate.sln` (optional `--no-restore` skips re-checking NuGet when already restored).
- **Expected Result:** `Build succeeded. 0 Warning(s) 0 Error(s)`.
- **Common Errors:** C# syntax errors (`CSxxxx`), XAML/compiled binding errors (`AVLNxxxx`), or missing SDK (`NETSDK1045` if targeting `net10.0` with only `.NET 8` installed).
- **Safe Troubleshooting:** Read the exact file and line number in the compiler error; confirm `dotnet --version` is `10.0.x`.

### `dotnet run --project CampusMate/CampusMate.csproj`
- **Purpose:** Build (if needed) and launch the CampusMate desktop application.
- **Arguments:** `--project CampusMate/CampusMate.csproj` specifies which project inside the solution to run (necessary when running from the solution root `/Users/nishan/CampusMate`).
- **Expected Result:** Launches the native macOS window titled **CampusMate** showing the **Welcome to CampusMate** screen.
- **Common Errors:** `Couldn't find a project to run` if run from the root folder without `--project`.
- **Safe Troubleshooting:** Either pass `--project CampusMate/CampusMate.csproj` from `/Users/nishan/CampusMate`, or `cd CampusMate` and run `dotnet run`.
