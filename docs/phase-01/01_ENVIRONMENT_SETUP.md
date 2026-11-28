# 01 — Environment Setup Guide (macOS Apple Silicon)

এই গাইডে **CampusMate** প্রজেক্ট চালানোর জন্য Apple Silicon Mac এবং Visual Studio Code-এ কী কী সফটওয়্যার প্রয়োজন, প্রতিটি সফটওয়্যার কেন দরকার, এবং কীভাবে সেগুলো verify ও troubleshoot করতে হয় তা সহজ **English + বাংলা**-তে ব্যাখ্যা করা হয়েছে।

---

## 1. Required Software Overview (প্রয়োজনীয় সফটওয়্যার)

| Tool | Purpose | CampusMate-এ কেন দরকার? |
|---|---|---|
| **macOS (Apple Silicon `arm64`)** | Operating System & Hardware | Native Cocoa windowing এবং Metal/CPU execution environment দেয় যেখানে আমাদের ডেস্কটপ অ্যাপটি রান করে। |
| **.NET 10.0 SDK (LTS)** | Software Development Kit | `dotnet` CLI, C# compiler (`csc`), MSBuild, NuGet restore, এবং `.NET 10` runtime libraries সরবরাহ করে। |
| **Avalonia Project Templates (`Avalonia.Templates`)** | `dotnet new` template pack | Official প্রজেক্ট টেমপ্লেট (`avalonia.mvvm`, `avalonia.window` ইত্যাদি) দেয় যাতে সঠিক structure-এ প্রজেক্ট শুরু করা যায়। |
| **Visual Studio Code** | Code Editor / IDE | C# IntelliSense, `.axaml` syntax highlighting/preview এবং debugging-এর জন্য ব্যবহৃত হয়। |
| **Git** | Version Control | প্রতিটি Phase-এর পরিবর্তন track করে এবং `.gitignore`-এর মাধ্যমে `bin/` ও `obj/` ফাইলগুলো আলাদা রাখে। |

---

## 2. Verifying macOS & Apple Silicon (Mac যাচাই করা)

কোনো SDK বা সফটওয়্যার ডাউনলোডের আগে নিজের OS version এবং CPU architecture যাচাই করা জরুরি, যাতে `osx-x64` (Intel)-এর বদলে সঠিক `osx-arm64` (Apple Silicon) installer ব্যবহার করা হয়।

```bash
sw_vers
uname -m
```

এই Mac-এ verified output:
```text
ProductName:		macOS
ProductVersion:		27.2.1
BuildVersion:		26B131
arm64
```

- `sw_vers`: macOS-এর নাম, ভার্সন এবং build number দেখায়।
- `uname -m`: `arm64` প্রিন্ট করলে বোঝা যায় এটি Apple Silicon (M-series) প্রসেসর।

---

## 3. What Is the .NET SDK? (SDK বনাম Runtime)

শুরুতে অনেকেই **.NET SDK** আর **.NET Runtime**-এর মধ্যে গুলিয়ে ফেলেন। সহজ পার্থক্য নিচে দেওয়া হলো:

| বিষয় | .NET SDK (Software Development Kit) | .NET Runtime |
|---|---|---|
| **কারা ব্যবহার করে?** | **Developers** যারা কোড লিখে অ্যাপ তৈরি (build) করেন | **End Users** যারা আগে থেকেই compiled অ্যাপ চালান |
| **ভেতরে কী থাকে?** | `dotnet` CLI, C# compiler, MSBuild, project templates + **নিজস্ব Runtime** | Common Language Runtime (CLR), JIT compiler, Garbage Collector এবং `System.*` libraries |
| **উদাহরণ কমান্ড** | `dotnet build`, `dotnet new`, `dotnet restore` | Compiled অ্যাপ চালু করা (`dotnet CampusMate.dll`) |
| **এই Mac-এ verified** | `/usr/local/share/dotnet/sdk`-তে `8.0.419` ও `10.0.404` | `/usr/local/share/dotnet/shared/`-এ `Microsoft.NETCore.App 10.0.15` & `8.0.25` |

> **মনে রাখার বিষয়:** প্রতিটি `.NET SDK` installer-এর সাথেই ম্যাচিং Runtime অটোমেটিক ইনস্টল হয়।

### কেন `.NET 8` বা `.NET 11`-এর বদলে `.NET 10 LTS` নেওয়া হলো?
1. প্রাথমিকভাবে এই Mac-এ শুধু **.NET SDK 8.0.419** ছিল, কিন্তু **.NET 8 (LTS)**-এর official Microsoft support **November 10, 2026**-এ শেষ হয়ে গেছে।
2. **.NET 10 (LTS)** (released Nov 11, 2025) **November 14, 2028** পর্যন্ত active Long-Term Support পাবে, **Avalonia 12.2.0** (`net10.0`) এবং ভবিষ্যতের **EF Core 10 (SQLite)**-এর সাথে সম্পূর্ণ compatible।
3. **.NET 11** নতুন ভার্সন হিসেবে থাকলেও, একটি academic প্রজেক্টের দীর্ঘমেয়াদি স্থিতিশীলতার জন্য `.NET 10 LTS` ব্যবহার করা হয়েছে।

### macOS-এ `.NET 10 LTS` ইনস্টল ও যাচাইয়ের ধাপ
1. Official Microsoft পেজ (https://dotnet.microsoft.com/en-us/download/dotnet/10.0) থেকে **macOS Arm64 `.pkg` installer** (`dotnet-sdk-10.0.404-osx-arm64.pkg`) ডাউনলোড করা হয়।
2. ইনস্টল করার আগে Microsoft signature এবং Apple notarization যাচাই করা হয়:
   ```bash
   pkgutil --check-signature ~/Downloads/dotnet-sdk-10.0.404-osx-arm64.pkg
   shasum -a 512 ~/Downloads/dotnet-sdk-10.0.404-osx-arm64.pkg
   ```
   Verified signer: `Developer ID Installer: Microsoft Corporation (UBF8T346G9)` (Apple notary service দ্বারা trusted)।
3. `.pkg` চালানোর পর `/usr/local/share/dotnet/sdk/10.0.404/` ইনস্টল হয়।
4. নিচের কমান্ডগুলো দিয়ে verify করা হয়:
   ```bash
   which dotnet          # /usr/local/share/dotnet/dotnet
   dotnet --version      # 10.0.404
   dotnet --list-sdks    # 8.0.419 এবং 10.0.404
   dotnet --list-runtimes
   dotnet --info         # RID: osx-arm64, Architecture: arm64
   ```

---

## 4. What Is Avalonia UI & Why Is It Good for macOS?

**Avalonia UI** হলো একটি modern, open-source, cross-platform .NET ডেস্কটপ UI framework।

- **Windows Forms / WPF শুধু Windows-এ চলে** — macOS-এ natively চলে না।
- **Avalonia UI** Skia graphics engine এবং `.UsePlatformDetect()` ব্যবহার করে **macOS, Windows ও Linux**-এ একই কোড থেকে native desktop window তৈরি করে।
- `RequestedThemeVariant="Default"` থাকায় macOS-এর Light এবং Dark Mode অটোমেটিক ফলো করে।

### Avalonia Templates ইনস্টল ও যাচাই
```bash
dotnet new install Avalonia.Templates
dotnet new list avalonia
```
Verified installed version: `Avalonia.Templates::12.2.0` (`avalonia.app`, `avalonia.mvvm`, `avalonia.xplat` ইত্যাদি)।

---

## 5. Visual Studio Code Configuration

Verified IDE: `/Applications/Visual Studio Code.app` (Version `1.147.0`, `arm64`)।

| Extension ID | Verified Version | কাজ কী? |
|---|---|---|
| `ms-dotnettools.csharp` | `2.160.4` | C# syntax, IntelliSense, error checking ও debugging |
| `ms-dotnettools.csdevkit` | `3.40.215` | `.sln` Solution Explorer ও project management |
| `ms-dotnettools.vscode-dotnet-runtime` | `3.2.0` | .NET runtime খুঁজে পেতে সাহায্য করে |
| `AvaloniaTeam.vscode-avalonia` | `12.5.0` | Official Avalonia extension (`.axaml` IntelliSense ও preview) |

### Optional Helpful Settings
1. **Terminal-এ `code .` চালু করতে চাইলে:** VS Code-এ `Cmd + Shift + P` চেপে **`Shell Command: Install 'code' command in PATH`** চালিয়ে নিতে পারো।
2. **File Nesting (`settings.json`):** `MainWindow.axaml.cs`-কে `MainWindow.axaml`-এর নিচে গুছিয়ে রাখতে:
   ```json
   {
     "explorer.fileNesting.enabled": true,
     "explorer.fileNesting.expand": false
   }
   ```

---

## 6. Troubleshooting Guide (সাধারণ সমস্যা ও সমাধান)

1. **`dotnet: command not found`:** `~/.zshrc`-এ `export PATH="$PATH:/usr/local/share/dotnet"` যোগ করে `source ~/.zshrc` চালাও।
2. **`code: command not found`:** VS Code থেকে `Shell Command: Install 'code' command in PATH` চালাও অথবা সরাসরি `"/Applications/Visual Studio Code.app/Contents/Resources/app/bin/code" /Users/nishan/CampusMate` ব্যবহার করো।
3. **`dotnet new avalonia.mvvm` ডিফল্টভাবে `net11.0` বানায়:** `Avalonia.Templates::12.2.0`-এর default হলো `net11.0`, তাই সবসময় `-f net10.0` দিয়ে প্রজেক্ট তৈরি করতে হবে।
4. **নতুন ফাইল বানানোর পর VS Code-এ লাল দাগ দেখায়:** Terminal-এ একবার `dotnet build CampusMate.sln` চালিয়ে VS Code-এ `Developer: Reload Window` করো।
