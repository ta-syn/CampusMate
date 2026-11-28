# Command Reference — Phases 01 & 02

**Phase 01** ও **Phase 02**-তে ব্যবহৃত প্রতিটি গুরুত্বপূর্ণ terminal কমান্ড, তার উদ্দেশ্য, arguments, expected result, এবং common error ও সমাধান সহজ **English + বাংলা**-তে নিচে দেওয়া হলো।

---

## 1. Environment Verification Commands (সিস্টেম যাচাই)

| Command | Purpose & Arguments | Expected Result | Common Errors & Troubleshooting |
|---|---|---|---|
| `sw_vers` | macOS version ও build দেখা (কোনো arg নেই) | `ProductVersion: 27.2.1`, `BuildVersion: 26B131` | শুধু macOS-এ চলে; Linux/Windows-এ `command not found` |
| `uname -m` | CPU architecture যাচাই (`-m` = machine hardware) | `arm64` (Apple Silicon) | Rosetta terminal-এ `x86_64` দেখাতে পারে; Native Terminal ব্যবহার করো |
| `which dotnet` | `dotnet` কোথা থেকে চলছে দেখা | `/usr/local/share/dotnet/dotnet` | না পেলে `~/.zshrc`-এ `export PATH="$PATH:/usr/local/share/dotnet"` যোগ করো |
| `dotnet --version` | Default .NET SDK version দেখা (`--version`) | `10.0.404` | পুরোনো ভার্সন দেখালে `dotnet --list-sdks` ও `global.json` চেক করো |
| `dotnet --list-sdks` | ইনস্টলকৃত সব SDK দেখা | `8.0.419` ও `10.0.404` | `.NET 10` না থাকলে Arm64 **SDK** `.pkg` ইনস্টল করো |
| `dotnet --list-runtimes` | ইনস্টলকৃত Runtime দেখা | `Microsoft.NETCore.App 10.0.15` ইত্যাদি | Missing runtime error এলে `.NET 10 SDK` পুনরায় ইনস্টল করো |
| `dotnet --info` | সম্পূর্ণ SDK/RID/Host ডায়াগনস্টিক | `RID: osx-arm64`, `Architecture: arm64` | `osx-x64` হলে x64 বাদ দিয়ে Arm64 `.pkg` ইনস্টল করো |
| `git --version` | Git ভার্সন যাচাই | `git version 2.56.0` | `xcrun` error এলে `xcode-select --install` বা `brew install git` |
| `pkgutil --check-signature <pkg>` | `.pkg` আসল Microsoft-সাইনড কি না যাচাই | `Developer ID Installer: Microsoft Corporation` | অসম্পূর্ণ ডাউনলোড হলে ফাইলটি আবার ডাউনলোড করো |
| `shasum -a 512 <pkg>` | ডাউনলোড করা ফাইলের SHA-512 hash মেলানো (`-a 512`) | ১২৮ অক্ষরের hex hash | ফাইল না পেলে `ls ~/Downloads` দিয়ে সঠিক নাম দেখো |

---

## 2. Template & VS Code Extension Commands

| Command | Purpose & Important Arguments | Expected Result | Common Errors & Troubleshooting |
|---|---|---|---|
| `dotnet new install Avalonia.Templates` | Official Avalonia টেমপ্লেট (`12.2.0`) ইনস্টল (`install <NuGetId>`) | `Success: Avalonia.Templates::12.2.0 installed...` | অফলাইন বা NuGet timeout হলে ইন্টারনেট ও `dotnet nuget list source` দেখো |
| `dotnet new list avalonia` | ইনস্টলকৃত Avalonia টেমপ্লেট দেখা (`list <filter>`) | `avalonia.app`, `avalonia.mvvm`, `avalonia.xplat` দেখায় | না দেখালে আগে `dotnet new install Avalonia.Templates` চালাও |
| `dotnet new avalonia.mvvm --help` | `avalonia.mvvm`-এর সব option ও default দেখা | `-f` options (`net11.0`, `net10.0`), `-m` (`CommunityToolkit`) | টেমপ্লেট না থাকলে `--help` ব্যর্থ হয়; আগে টেমপ্লেট ইনস্টল করো |
| `"/Applications/Visual Studio Code.app/Contents/Resources/app/bin/code" --install-extension AvaloniaTeam.vscode-avalonia` | Official Avalonia VS Code extension (`12.5.0`) ইনস্টল | `Extension 'avaloniateam.vscode-avalonia' v12.5.0 was successfully installed.` | `code: command not found` এলে VS Code-এ `Shell Command: Install 'code' command in PATH` চালাও |

---

## 3. Project Creation, DI & Test Setup Commands

| Command | Purpose & Important Arguments | Expected Result | Common Errors & Troubleshooting |
|---|---|---|---|
| `dotnet new sln -n CampusMate --format sln` | `-n CampusMate` নামে ক্লাসিক `.sln` ফাইল তৈরি (`--format sln` না দিলে `.slnx` হয়) | `The template "Solution File" was created successfully.` | ফাইল আগে থাকলে overwrite error দেয়; `--force` না দিয়ে আগে যাচাই করো |
| `dotnet new gitignore` | `.NET`-এর স্ট্যান্ডার্ড `.gitignore` তৈরি | `The template "dotnet gitignore file" was created successfully.` | `.gitignore` আগে থাকলে তা পড়ে দেখো |
| `dotnet new avalonia.mvvm -n CampusMate -o CampusMate -f net10.0 -m CommunityToolkit` | `-n`/`-o` প্রজেক্ট নাম/ফোল্ডার, `-f net10.0` টার্গেট ফ্রেমওয়ার্ক, `-m CommunityToolkit` MVVM টুলকিট | `Avalonia .NET MVVM App` তৈরি হয় এবং NuGet restore হয় | `-f net10.0` না দিলে ডিফল্ট `net11.0` হয়ে যায় |
| `dotnet sln CampusMate.sln add CampusMate/CampusMate.csproj` | `CampusMate.csproj`-কে সল্যুশনে যুক্ত করে | `Project 'CampusMate/CampusMate.csproj' added to the solution.` | ভুল ফোল্ডারে থাকলে `cd /Users/nishan/CampusMate` করে চালাও |
| `dotnet add CampusMate/CampusMate.csproj package Microsoft.Extensions.DependencyInjection --version 10.0.15` | `.NET 10.0.15`-এর ম্যাচিং DI প্যাকেজ যোগ (`--version` দিয়ে pin করা) | `<PackageReference>` যুক্ত হয় ও restore সফল হয় | Version mismatch হলে `dotnet package search` দিয়ে চেক করো |
| `dotnet new xunit -n CampusMate.Tests -o CampusMate.Tests -f net10.0` | `.NET 10`-এর হালকা xUnit test প্রজেক্ট তৈরি | `xUnit Test Project` তৈরি হয় | এরপর `dotnet sln add` ও `dotnet add reference` চালাতে ভুলো না |
| `dotnet add CampusMate.Tests/CampusMate.Tests.csproj reference CampusMate/CampusMate.csproj` | Test প্রজেক্ট থেকে মেইন প্রজেক্টের ক্লাস ব্যবহার করার লিংক তৈরি | `<ProjectReference>` যুক্ত হয় | উল্টো reference দিও না (circular dependency তৈরি হবে) |

---

## 4. Build, Test & Run Commands (প্রতিদিনের কমান্ড)

| Command | Purpose & Arguments | Expected Result | Common Errors & Safe Fix |
|---|---|---|---|
| `dotnet restore CampusMate.sln` | NuGet packages ডাউনলোড ও `obj/` মেটাডাটা তৈরি | `All projects are up-to-date` বা `Restored` | `NU1101` / network timeout এলে ইন্টারনেট ও `nuget.org` source চেক করো |
| `dotnet build CampusMate.sln` | পুরো solution compile করা (`--no-restore` দিয়ে দ্রুত build করা যায়) | `Build succeeded. 0 Warning(s) 0 Error(s)` | `CSxxxx` বা `AVLNxxxx` এলে error লাইন নম্বর পড়ে ঠিক করো |
| `dotnet test CampusMate.sln` | সব xUnit unit test চালানো (`--verbosity normal` বিস্তারিত দেখায়) | `Passed: 27, Failed: 0` | Root ফোল্ডারের বাইরে চালালে `.sln` পায় না (`cd /Users/nishan/CampusMate`) |
| `dotnet run --project CampusMate/CampusMate.csproj` | ডেস্কটপ অ্যাপ রান করা (`--project` দিয়ে startup প্রজেক্ট বলা হয়) | `1120 × 720` macOS window খোলে | Root ফোল্ডারে `--project` ছাড়া চালালে `Couldn't find a project to run` দেখায় |
