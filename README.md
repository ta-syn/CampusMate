<div align="center">

<img src="CampusMate/Assets/brand-mark.png" alt="CampusMate Titanium Obsidian Logo" width="112" />

# CampusMate — Student Life Manager (`v1.5.0`)

**Offline-first cross-platform desktop workspace for macOS & Windows built with C#, .NET 10.0 LTS, Avalonia UI 12.2, MVVM, EF Core 10, SQLCipher, and AES-256-GCM E2EE Snapshots.**
*বিশ্ববিদ্যালয়ের শিক্ষার্থীদের একাধিক সেমিস্টার, GPA/CGPA, কোর্স, রুটিন, অ্যাটেনডেন্স, অ্যাসাইনমেন্ট, পরীক্ষা, Markdown নোটস, Pomodoro ফোকাস, ও ক্যালেন্ডার পরিচালনার সম্পূর্ণ অফলাইন ও এনক্রিপ্টেড ডেস্কটপ অ্যাপ।*

[![CampusMate CI](https://github.com/ta-syn/CampusMate/actions/workflows/ci.yml/badge.svg)](https://github.com/ta-syn/CampusMate/actions/workflows/ci.yml)
[![Release v1.5.0](https://img.shields.io/github/v/release/ta-syn/CampusMate?style=flat-square&color=18181B&labelColor=27272A)](https://github.com/ta-syn/CampusMate/releases/tag/v1.5.0)
![macOS](https://img.shields.io/badge/macOS-Apple%20Silicon%20arm64-18181B?style=flat-square&logo=apple&logoColor=white)
![Windows](https://img.shields.io/badge/Windows-10%2F11%20x64-18181B?style=flat-square&logo=windows&logoColor=white)
![DotNet](https://img.shields.io/badge/.NET-10.0%20LTS-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![SQLCipher](https://img.shields.io/badge/Database-SQLCipher%20AES--256-0F766E?style=flat-square)
![Tests](https://img.shields.io/badge/Tests-198%20Passing-10B981?style=flat-square)
[![License: MIT](https://img.shields.io/badge/License-MIT-E4E4E7?style=flat-square&labelColor=18181B)](LICENSE)

[**What's Included**](#whats-new--upgraded-across-phases-ixii--v150) ·
[**Download & Install**](#download--install) ·
[**Developer Setup**](#developer-setup) ·
[**Screenshots**](#screenshots) ·
[**Features**](#features) ·
[**Architecture**](#architecture) ·
[**Docs Hub**](#documentation)

<br />

![CampusMate Dashboard Dark Theme](docs/screenshots/dashboard-dark.png)

</div>

---

## Why CampusMate?

University students often split timetables across PDFs, attendance across spreadsheets, grades across calculators, deadlines across sticky notes, and study logs across disconnected apps. **CampusMate** unifies your entire degree workflow into one fast, zero-subscription desktop workspace stored **100% locally** inside a **SQLCipher AES-256 encrypted** relational database (`WAL` mode + `ForeignKeys=True` + per-workspace `.dbkey`) protected by OWASP-strength **`v2$` 600,000-iteration `PBKDF2-SHA256`** authentication.

- **Local-First Encryption & Zero Forced Cloud:** All academic data lives locally inside SQLCipher-encrypted SQLite (`SQLitePCLRaw.bundle_e_sqlcipher` `2.1.11`) with automatic lossless upgrade from legacy plaintext DBs, POSIX `0600` ACLs (`FileSecurityHelper`), zero telemetry, and opt-in GitHub Releases version checking (`SHA256SUMS.txt` verified).
- **Bi-Directional E2EE `.cmvault` Cross-Device Sync:** Exchange **AES-256-GCM** encrypted `.cmvault` snapshots across macOS & Windows via any local drive or personal cloud folder (`MergeEncryptedVaultAsync`) backed by immutable `Guid SyncId` columns and `SyncTombstone` delete/rename propagation.
- **No `.NET` Runtime Needed for End Users (Self-Contained Native Bundles):**
  - **macOS (`osx-arm64`):** Self-contained `CampusMate.app` inside drag-and-drop `.dmg` or portable `.zip`
  - **Windows (`win-x64`):** Self-contained `CampusMate.exe` inside Inno Setup `-setup.exe` wizard or portable `.zip`
- **10-Theme ShareBox & Glassmorphism Studio (`Series 22.1`–`22.10` + Live Glass Mode):** Complete 10-theme Light/Dark/System engine preserving **Obsidian (`22.6`)** as default (`Royal Indigo`, `Emerald Luxe`, `Ocean Blue`, `Rose Quartz`, `Midnight Purple`, `Obsidian`, `Sunset Glow`, `Arctic Teal`, `Champagne`, `Midnight Ocean`) plus a full **Glassmorphism Studio** with translucent glass cards/chrome, **8 live backdrops** (including `Custom Photo`, `OS Desktop Clear`, and `OS Desktop Frost`), **Blur / Transparency / Clarity** sliders, **`Fill Screen ↔ Restore Size`** workspace toggle, Topbar `StudentAvatar` Profile button, instant header `<components:ColorThemePicker />`, 10 Settings preview cards, `Cmd+K`/`>` palette switching, **2-second** startup splash (`App.InitializeDesktopShellAsync`), tactile circular refresh feedback (`RefreshSpinBehavior`), collapsible compact sidebar, **Monthly Calendar Grid**, **4 theme-aware native vector charts**, and **Command Palette (`Cmd+K` / `Ctrl+K` / `>`)**.

### What's New & Upgraded Across Phases I–XII + `v1.5.0`
- **Glassmorphism Theme Studio, Custom Wallpapers & Topbar Avatar (`v1.5.0`):** Dedicated **Glassmorphism Studio** transforming cards, sidebar, topbar, modals, and dropdowns into luminous translucent glass with live **SkiaSharp** studio/custom-photo rendering (`GlassBackdropRenderer` + `GlassBackdropView`) and native **macOS / Windows OS Desktop Clear & Frost** transparency modes, `0–40 px` Blur, `12%–85%` Clear Transparency, and `50%–130%` Background Clarity sliders, **Modal Contrast Shield** (`ModalSurfaceBrush`), **`Fill Screen ↔ Restore Size`** toggle (macOS/Windows workspace framing without leaving your desktop Space), header Prism quick-toggle + **`>` Glass commands**, and synced `StudentAvatar` inside the topbar **Profile** pill.
- **Flagship Split Auth UI, 60fps Smooth Scroll & `2.0s` Refresh Feedback (`v1.4.0`):** Brand-new 2-column split Login & Registration showcase featuring bespoke Midnight Study Desk artwork (`auth-showcase.png`) + logical `TabIndex`, nested-aware 60fps interpolated `SmoothScrollBehavior` across every View/modal/grid, guaranteed 2.0-second Refresh spin feedback, click-outside/Esc Notification Inbox dismissal, Global Search keyboard selection highlight, and `920px` responsive header/KPI polish.
- **10-Theme ShareBox Palette Engine (`Series 22.1–22.10`):** Complete 10-theme system (`Royal Indigo`, `Emerald Luxe`, `Ocean Blue`, `Rose Quartz`, `Midnight Purple`, `Obsidian` default, `Sunset Glow`, `Arctic Teal`, `Champagne`, `Midnight Ocean`) across Light, Dark, and live OS System modes — accessible everywhere via header `<components:ColorThemePicker />`, `Settings` preview cards, and `>` Command Palette, with live chart & Markdown invalidation.
- **Live SQLCipher, `KeepMeSignedIn` & Hardened Security:** Runtime DB protected with live **SQLCipher (`2.1.11`)** + per-workspace 256-bit `.dbkey`, `SqliteHardeningInterceptor`, `0600` owner-only ACLs (`CopyFileRestricted` restore guard), `12` DB `CHECK` constraints, `v2$` **600,000-iter PBKDF2-SHA256**, canonical `StudentId` 5-attempt / 30s lockouts across password sign-in & 24-char **Recovery Key** resets, zeroed KDF buffers, convenient `KeepMeSignedIn` sessions, OWASP CSV formula injection guard, and two-pass `SyncId` slot-swap `.cmvault` merge sync.
- **Multi-Semester Academic Brain & `200+` Paging:** True `Semester` scoping & archive filters, multi-scale **GPA / CGPA Gradebook** (`AIUB`, `UGC`, `US`), multi-session + `Excused` attendance with **"Can I Skip / Must Attend"** margin math, **Academic Risk Radar**, snapshot-accurate dirty-form diffing across all 6 ViewModels, unlimited `200+` `<components:PagerBar />` & `Load More` SQL paging, `.ics` due-event round-trip guard, Monthly Calendar Grid, Pomodoro HUD, Markdown Notes + Flashcards, and zero-PII diagnostics.

---

## Download & Install

> **সাধারণ ব্যবহারকারী ও শিক্ষার্থীরা কোনো কোডিং বা `.NET SDK` ছাড়াই macOS এবং Windows-এ ইনস্টল করে চালাতে পারবেন।**

### 1. System Requirements & Storage Layout

| Requirement | macOS Specification | Windows Specification | Notes (বাংলা ব্যাখ্যা) |
|---|---|---|---|
| **Hardware** | Apple Silicon (**M1, M2, M3, M4**) | **64-bit x64** PC / Laptop | নিজ নিজ প্ল্যাটফর্মের নেটিভ self-contained বিল্ড |
| **Operating System** | **macOS 12.0 Monterey** or newer | **Windows 10 / 11 (64-bit)** | GitHub `macos-latest` ও `windows-latest` CI দ্বারা পরীক্ষিত |
| **Runtime** | Self-contained `.NET 10` bundled | Self-contained `.NET 10` bundled | আলাদা `.NET` রানটাইম ইনস্টল করতে হবে না |
| **Package Formats** | `.dmg` Disk Image & Portable `.zip` | `-setup.exe` Setup Wizard & Portable `.zip` | দু'টি প্ল্যাটফর্মেরই ডাউনলোড লিংক নিচে |
| **User Data Location** | `~/Library/Application Support/CampusMate/` | `%LocalAppData%\CampusMate\` | শতভাগ অফলাইন SQLCipher-এনক্রিপ্টেড ডাটাবেস (`campusmate.db` + `.dbkey`) |

### 2. Download `v1.5.0` Installers (`macOS` & `Windows`)

| Package Format | Platform | Verification | Direct Download Link |
|---|---|---|---|
| **macOS Disk Image (`.dmg`)** | macOS (`osx-arm64`) | `hdiutil verify` + `SHA256SUMS.txt` | [**Download `v1.5.0 .dmg`**](https://github.com/ta-syn/CampusMate/releases/download/v1.5.0/CampusMate-1.5.0-osx-arm64.dmg) |
| **macOS Portable `.zip`** | macOS (`osx-arm64`) | `unzip -tqq` + `SHA256SUMS.txt` | [**Download `v1.5.0 .zip`**](https://github.com/ta-syn/CampusMate/releases/download/v1.5.0/CampusMate-1.5.0-osx-arm64.zip) |
| **Windows Setup Wizard (`-setup.exe`)** | Windows (`win-x64`) | Inno Setup 6 + `SHA256SUMS.txt` | [**Download `v1.5.0 -setup.exe`**](https://github.com/ta-syn/CampusMate/releases/download/v1.5.0/CampusMate-1.5.0-win-x64-setup.exe) |
| **Windows Portable `.zip`** | Windows (`win-x64`) | Self-contained `win-x64` + `SHA256SUMS.txt` | [**Download `v1.5.0 .zip`**](https://github.com/ta-syn/CampusMate/releases/download/v1.5.0/CampusMate-1.5.0-win-x64.zip) |
| **Verification Checksums** | All | SHA-256 manifest | [**View `v1.5.0 SHA256SUMS.txt`**](https://github.com/ta-syn/CampusMate/releases/download/v1.5.0/SHA256SUMS.txt) |

> **Release `v1.5.0` Highlights:** Ships the **Glassmorphism Theme Studio** (`8` live backdrops incl. `Custom Photo`, `OS Desktop Clear`, and `OS Desktop Frost`), real-time Blur / Transparency / Clarity sliders, Modal Contrast Shield, **`Fill Screen ↔ Restore Size`** workspace toggle, **Topbar `StudentAvatar` Profile pill**, Option A Split Auth UI, `60fps` nested smooth scrolling, `2.0s` Refresh spin, snapshot dirty-form diffing, unlimited `200+` SQL paging, CSV formula guard, canonical Recovery Key lockouts, two-pass `SyncId` `.cmvault` sync, and **`198 / 198`** passing tests (`0` warnings Debug & Release).

### 3. Install & First Launch (`macOS` & `Windows`)

1. **Install or Upgrade on macOS (`osx-arm64`):**
   - **From `.dmg`:** Double-click **`CampusMate-1.5.0-osx-arm64.dmg`**, drag **CampusMate** onto **`Applications`** (click **Replace** when upgrading — your `campusmate.db` stays preserved and auto-upgrades cleanly), then eject the disk image.
   - **From `.zip`:** Extract **`CampusMate-1.5.0-osx-arm64.zip`** and move **`CampusMate.app`** into **`/Applications`**.
   - **Gatekeeper First-Launch Approval (`macOS 15+` Sequoia & newer):**
     1. Double-click **`CampusMate.app`** in `/Applications` -> click **`Done`** when `"CampusMate" Not Opened` appears (do **not** click `Move to Bin`).
     2. Open Apple **System Settings (`⚙`) -> `Privacy & Security`** -> scroll down to **`Security`** -> click **`Open Anyway`**.
     3. Click **`Open`** and confirm with your Mac password or Touch ID *(on macOS `12–14`, **Right-click -> Open -> Open** works directly)*.

2. **Install or Upgrade on Windows 10/11 (`win-x64`):**
   - **From Setup Wizard (`-setup.exe`):** Double-click **`CampusMate-1.5.0-win-x64-setup.exe`**, choose install options, and finish. Installs per-user under `%LocalAppData%\Programs\CampusMate\` without touching `%LocalAppData%\CampusMate\campusmate.db`.
   - **From Portable `.zip`:** Extract **`CampusMate-1.5.0-win-x64.zip`** anywhere and launch **`CampusMate.exe`**.
   - **SmartScreen First-Launch Approval:** Open-source binaries do not carry a paid Authenticode certificate; click **`More info`** -> **`Run anyway`** once on first launch.

3. **Quick First-Run Workflow (ব্যবহারের সহজ ধাপ):**
   1. **Register Offline & Save Your Recovery Key:** Create your student profile with Student ID, email, academic details & password, then save your 24-character offline **Recovery Key**.
   2. **Follow the 4-Step Dashboard Checklist:** Add courses for your active Semester, import or create **Class Routine** slots (`.ics` supported), log **Attendance** (`1-click` today check-in), and create **Assignments**, **Exams**, **Markdown Notes**, or **Study Tasks**.
   3. **Navigate Fast:** Press **`Cmd + K`** (macOS) / **`Ctrl + K`** (Windows) for Global Search, type **`>`** for quick actions (including **`>Apply <Theme>`**), switch any of the **10 curated themes** (`ColorThemePicker` or **Settings**), or run **Merge Sync... (`.cmvault`)**, **Compact & Optimize DB**, and **Zero-PII Diagnostics**.

---

## Developer Setup

### Prerequisites
- [.NET 10.0 SDK (LTS)](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- **macOS Packaging:** Apple Silicon Mac with Xcode Command Line Tools (`codesign`, `hdiutil`, `sips`, `iconutil`) for `.app`/`.dmg` bundles
- **Windows Packaging:** Windows 10/11 (`win-x64`) + PowerShell (`Compress-Archive`) + [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`ISCC.exe`) for the Setup Wizard `.exe`

### Clone, Build, Test & Run

```bash
git clone https://github.com/ta-syn/CampusMate.git
cd CampusMate

# 1. Restore NuGet packages & verify code formatting
dotnet restore CampusMate.sln
dotnet format CampusMate.sln --verify-no-changes

# 2. Build Debug & clean non-incremental Release (0 warnings with latest-recommended analyzers)
dotnet build CampusMate.sln -c Debug --no-restore
dotnet build CampusMate.sln -c Release --no-restore --no-incremental

# 3. Run all 198 automated unit, SQLCipher, 10-theme & Glassmorphism Skia UI & sync tests (isolated temp DBs only)
dotnet test CampusMate.sln -c Debug --no-build

# 4. Verify zero vulnerable transitive NuGet dependencies
dotnet list CampusMate.sln package --vulnerable --include-transitive

# 5. Launch the desktop app locally from source
dotnet run --project CampusMate/CampusMate.csproj
```

### Build Self-Contained macOS & Windows Release Packages

```bash
# macOS (osx-arm64): outputs .app, .zip & .dmg into git-ignored releases/
./scripts/package-macos.sh
```

```powershell
# Windows (win-x64): outputs portable .zip and Inno Setup -setup.exe into git-ignored releases/
./scripts/package-windows.ps1
```

---

## Screenshots

### Glassmorphism Theme Studio, Custom Wallpapers & Translucent Surfaces
| Glassmorphism Dashboard (Dark · Custom Wallpaper) | Glassmorphism Studio Controls (Custom Photo Selected) |
|---|---|
| ![Glassmorphism Custom Wallpaper Dashboard Dark](docs/screenshots/glass-custom-dashboard-dark.png) | ![Glassmorphism Custom Wallpaper Studio Dark](docs/screenshots/glass-custom-studio-dark.png) |

| Glassmorphism Dashboard (Dark · Emerald Botanical) | Glassmorphism Dashboard (Light · Aurora Prism) |
|---|---|
| ![Glassmorphism Dashboard Dark](docs/screenshots/glass-dashboard-dark.png) | ![Glassmorphism Dashboard Light](docs/screenshots/glass-dashboard-light.png) |

| Glassmorphism Studio Controls (Settings · Arctic Teal) | Glassmorphism Split Auth (Light · Royal Indigo) |
|---|---|
| ![Glassmorphism Studio Settings Dark](docs/screenshots/glass-studio-dark.png) | ![Glassmorphism Auth Light](docs/screenshots/glass-auth-light.png) |

### Authentication, Live Search (`Cmd+K` / `Ctrl+K`) & Adaptive Themes
| Offline Registration (Light) | Offline Sign In (Dark) |
|---|---|
| ![Auth Register Light](docs/screenshots/auth-register-light.png) | ![Auth Login Dark](docs/screenshots/auth-login-dark.png) |

| Live Dashboard (Light) | Global Search Overlay (`Cmd+K`) |
|---|---|
| ![Dashboard Light](docs/screenshots/dashboard-light.png) | ![Global Search Dark](docs/screenshots/global-search-dark.png) |

### Academics, Productivity & Settings
| Courses Management (Dark) | Class Routine Timetable (Dark) |
|---|---|
| ![Courses Dark](docs/screenshots/courses-dark.png) | ![Routine Dark](docs/screenshots/routine-dark.png) |

| Weighted Attendance Tracker (Dark) | Assignments & Overdue Detection (Dark) |
|---|---|
| ![Attendance Dark](docs/screenshots/attendance-dark.png) | ![Assignments Dark](docs/screenshots/assignments-dark.png) |

| Exams Countdown & History (Dark) | Study Notes & Pinning (Light) |
|---|---|
| ![Exams Dark](docs/screenshots/exams-dark.png) | ![Notes Light](docs/screenshots/notes-light.png) |

| Study Planner Weekly Board (Dark) | Student Profile & Avatar Sync (Light) |
|---|---|
| ![Study Planner Dark](docs/screenshots/study-planner-dark.png) | ![Profile Light](docs/screenshots/profile-light.png) |

| Settings: 10 Themes, Password & Sync (Dark) | Course Form Validation (Dark) |
|---|---|
| ![Settings Dark](docs/screenshots/settings-patterns-dark.png) | ![Course Form Dark](docs/screenshots/course-form-dark.png) |

### 10-Theme ShareBox Showcase (Instant Runtime Switching)
| Royal Indigo (Dark) | Midnight Purple (Dark) |
|---|---|
| ![Royal Indigo Settings Dark](docs/screenshots/theme-royal-indigo-settings-dark.png) | ![Midnight Purple Dashboard Dark](docs/screenshots/theme-midnight-purple-dark.png) |

| Emerald Luxe (Light) | Sunset Glow (Light) |
|---|---|
| ![Emerald Luxe Dashboard Light](docs/screenshots/theme-emerald-luxe-light.png) | ![Sunset Glow Settings Light](docs/screenshots/theme-sunset-glow-light.png) |

<details>
<summary><strong>Browse All Remaining Light Mode & Form Modal Captures (38 Verified Skia PNGs Total)</strong></summary>

| Courses (Light) | Routine (Light) |
|---|---|
| ![Courses Light](docs/screenshots/courses-light.png) | ![Routine Light](docs/screenshots/routine-light.png) |

| Routine Form (Light) | Attendance (Light) |
|---|---|
| ![Routine Form Light](docs/screenshots/routine-form-light.png) | ![Attendance Light](docs/screenshots/attendance-light.png) |

| Assignments (Light) | Assignment Form (Light) |
|---|---|
| ![Assignments Light](docs/screenshots/assignments-light.png) | ![Assignment Form Light](docs/screenshots/assignment-form-light.png) |

| Exams (Light) | Exam Form (Light) |
|---|---|
| ![Exams Light](docs/screenshots/exams-light.png) | ![Exam Form Light](docs/screenshots/exam-form-light.png) |

| Notes (Dark) | Note Editor (Light) |
|---|---|
| ![Notes Dark](docs/screenshots/notes-dark.png) | ![Note Editor Light](docs/screenshots/note-editor-light.png) |

| Study Planner (Light) | Study Task Form (Light) |
|---|---|
| ![Study Planner Light](docs/screenshots/study-planner-light.png) | ![Study Task Form Light](docs/screenshots/study-task-form-light.png) |

| Profile Edit & Avatar Picker (Light) | |
|---|---|
| ![Profile Form Light](docs/screenshots/profile-form-light.png) | |

</details>

---

## Features

| Module / System | Implemented Capabilities |
|---|---|
| **Offline Auth, Lock & Recovery** | `v2$` **`600,000`-iter `PBKDF2-SHA256`** (`16`-byte salt, constant-time `FixedTimeEquals`), `KeepMeSignedIn` HMAC-bound device session restoration + Startup Lock toggle, `5`-attempt / `30s` brute-force lockout on login and 24-char offline **Recovery Key** reset, zeroed KDF key buffers, Student ID or Email sign-in, anti-dummy rules supporting international names/codes (`"DU"`, `"O’Connor"`, `"C#"`), Multi-Profile switcher (`profiles.json`), **Sign Out / Lock** |
| **Command Palette (`Cmd+K` / `>` )** | OS-aware `⌘K` / `Ctrl+K` overlay, `120 ms` debounced `ESCAPE '\'` search across all academic tables, `>` quick action commands, deep-linked `RecordId` focus jump, Bangla UTF-8 support, `Up`/`Down`/`Enter` keyboard navigation |
| **Dashboard, Risk Radar & Onboarding** | Concurrent `Task.WhenAll` snapshot + lightweight SQL projections, 4-step **First-Run Checklist** (`ShowFirstRunChecklist`) on empty DBs, priority-sorted Deadline & Exam alerts (`Today`/`Tomorrow` never evicted), **Academic Risk Radar** with 1-click Schedule Block, 4 native vector charts (Attendance Bars, 14-day Workload, 52-week Heatmap, Study Hours Donut), **Pomodoro Timer HUD** |
| **Semesters & GPA Gradebook** | Multi-semester `Semester` isolation, active/archived term filtering, credit-weighted GPA & cumulative CGPA calculation across **AIUB**, **UGC**, and **US** grading scales |
| **Student Profile** | Isolated multi-profile workspaces, portrait picker (`PNG`/`JPG`/`WEBP`/`BMP` with `SKCodec` decompression guard, scaled `<= 256px` PNG `AvatarData BLOB`) synced live to **both** sidebar & Topbar `StudentAvatar` Profile button |
| **Courses & Class Routine** | Multi-semester Courses CRUD (`0.5–10` or pass/fail `0` credits, `COLLATE NOCASE` uniqueness, dirty-form `TryLeavePage`), **Unified 30-day Monthly Calendar Grid**, **7-day Visual Timetable**, `.ics` two-way import/export, syllabus importer & half-open slot conflict checks |
| **Attendance** | Multi-session `(CourseId, ClassDate, SessionType)` tracking (`Present`, `Absent`, `Late`, **`Excused`**), 1-click Today check-in, weighted overall/course `%`, **"Safe to Miss / Must Attend"** margin math, & `<components:PagerBar />` SQL history paging |
| **Assignments, Exams & Notes** | Full CRUD with `<components:PagerBar />` SQL pagination, dynamic local `Overdue`, dirty-form `TryLeavePage` guards, Exam countdowns, **Markdown Notes** + `#tags` + interactive Flashcards |
| **Study Planner & Notifications** | Linked `Course`/`Assignment`/`Exam` tasks, `Mon–Sun` weekly board, `Left`/`Right`/`Home`/`End` keyboard strip nav, atomic **`Complete Due Today`** & **`Clear Completed`** batch transactions, **Bell Notification Center** persisted in `.prefs.json` (30-day pruning) + OS toast dispatch |
| **Settings, 10 Themes, Glass Studio, Sync & Diagnostics** | **10 ShareBox themes** (`Royal Indigo`–`Midnight Ocean`, `Obsidian` default) across Light/Dark/System + full **Glassmorphism Studio** (`8` scenes incl. `Custom Photo` & `OS Desktop Clear / Frost`, `0–40px` Blur, `12–85%` Clear, `50–130%` Clarity, Modal Contrast Shield, `Fill Screen ↔ Restore Size` toggle, Prism header & `>` commands), **SHA-256** verified GitHub updates (`AppUpdateService`), online WAL/SQLCipher backup & validated restore, **Bi-directional `.cmvault` AES-256-GCM Merge Sync** (`SyncId` + `SyncTombstone`), `CompactAndOptimizeAsync` DB tuning, & **Zero-PII Diagnostics Report** |

---

## Architecture

CampusMate enforces strict **4-Layer MVVM** separation (`Views -> ViewModels -> Services -> Data / Models`) with `EF.CompileAsyncQuery` (`CampusMateCompiledQueries`), `WorkspacePageViewModelBase` + `FilterableQueryCoordinator` shared ViewModel infrastructure, centralized `DatabaseErrorTranslator.ExecuteAsync`, cached `JsonSerializerOptions`, and deterministic `IDisposable` + `OnNavigatedFrom()` cleanup.

```mermaid
flowchart LR
    Views["Views (55 AXAML + 10-Theme Picker + PagerBar + Splash)"] --> VMs["ViewModels (WorkspacePageViewModelBase + TryLeavePage)"]
    VMs --> Services["Services (Auth, SQLCipher Backup, .cmvault Sync, AppUpdateService)"]
    Services --> SQLite[("SQLCipher AES-256 WAL + .dbkey + .prefs.json (0600 ACL)")]
```

<details>
<summary><strong>Technology Stack & Repository Directory Map</strong></summary>

| Layer | Verified Technology & Version | Role |
|---|---|---|
| **Runtime & Language** | `.NET 10.0 LTS` · C# (`<Nullable>enable</Nullable>`, `<Deterministic>true</Deterministic>`) | Strict analyzer enforcement (`latest-recommended`, `0` warnings) & self-contained `osx-arm64` / `win-x64` builds |
| **UI Framework** | `Avalonia UI 12.2.0` (`Desktop`, `Fluent2`, `Fonts.Inter`) + `SkiaSharp 3.119.4` | Native macOS & Windows desktop UI, compiled `x:DataType` bindings, native charts & bounded image decoding |
| **MVVM & DI** | `CommunityToolkit.Mvvm 8.4.2` · `Microsoft.Extensions.DependencyInjection 10.0.15` | Observable commands, Singletons vs Transient workspaces |
| **Database & Crypto** | `EF Core 10.0.15` (`Sqlite.Core`) + `SQLitePCLRaw.bundle_e_sqlcipher 2.1.11` | `10` relational tables, `10` additive migrations, `12` DB `CHECK` constraints, `SqliteHardeningInterceptor`, AES-256-GCM `.cmvault` sync |
| **Testing & CI** | `xunit.v3 3.2.2` · `Avalonia.Headless.XUnit 12.2.0` · GitHub Actions | **`198 / 198` passing tests** (`31` test suites / `33` test `.cs` files) + 10-theme & Glassmorphism Skia pixel checks |

```text
CampusMate/
├── .github/workflows/                # ci.yml (Docs, macOS & Windows CI) & release.yml (Dual-OS Tag Release)
├── CampusMate/                       # Main Avalonia desktop app (249 .cs files, 55 .axaml files)
│   ├── Assets/                       # CampusMate.icns, campusmate.ico, brand-mark.png & auth-showcase.png
│   ├── Data/                         # DbContext, CompiledQueries, SqlCipherHelper, Interceptor, 10 Configs, 10 Migrations + Snapshot
│   ├── Infrastructure/               # ServiceRegistration, ViewLocator, ThemeResourceDictionaryBuilder, GlassBackdropRenderer, SmoothScrollBehavior, etc. (12 files)
│   ├── Models/                       # 10 Entities, Auth, AppUpdate, VaultSync, ThemeModels, GlassThemeModels, Calendar, Paging, RiskRadar, Copilot DTOs (39 files)
│   ├── Services/                     # Auth (600k + Lockout + KeepMeSignedIn), ThemeCatalog, ThemeService, WallpaperImagePickerService, VaultSync, Paging, Backup, etc. (81 files)
│   ├── Styles/                       # Tokens.axaml, ObsidianLight/Dark, Icons.axaml, AppStyles + Sections/ (9 .axaml files)
│   ├── ViewModels/                   # BaseViewModel, WorkspacePageViewModelBase, FilterableQueryCoordinator, ThemeOptionVM, GlassOptionVMs, Page VMs (20 files)
│   └── Views/                        # MainWindow, AuthView, Page Views & Reusable Components incl. GlassBackdropView/ColorThemePicker/PagerBar/Charts (45 .axaml files)
├── CampusMate.Tests/                 # 33 .cs files (31 test suites, 198 passing unit, SQLCipher, 10-theme & Glass Skia, GC & sync tests)
├── docs/                             # 129 bilingual docs (phase-01..10/, reference/, audit/, screenshots/ [38 PNGs])
├── scripts/                          # package-macos.sh, package-windows.ps1 & installer-windows.iss
├── Directory.Build.props             # EnableNETAnalyzers=true, latest-recommended, Deterministic=true
├── LICENSE / CONTRIBUTING.md / SECURITY.md
└── README.md
```

</details>

---

## Documentation

Full **English + বাংলা** architectural, database, testing, troubleshooting, audit, and university viva documentation lives inside [`docs/`](docs/README.md) (`135` `.md` files across the entire repository):

| Document | Focus |
|---|---|
| [`docs/README.md`](docs/README.md) | **Master Hub** across all `129` guides in `docs/` (`phase-01..10/`, `reference/`, `audit/`) |
| [`docs/reference/THEME_SYSTEM.md`](docs/reference/THEME_SYSTEM.md) | **10-Theme ShareBox & Glassmorphism Studio Design System (`22.1`–`22.10` + Live Glass Mode)** |
| [`docs/audit/ULTIMATE_FINAL_EVALUATION_AND_SCORE_REPORT.md`](docs/audit/ULTIMATE_FINAL_EVALUATION_AND_SCORE_REPORT.md) | **Complete Engineering Audit & Honest Evaluation (`9.5 / 10`)** |
| [`COMPLETE_APPLICATION_AUDIT_AND_IMPROVEMENT_ROADMAP.md`](COMPLETE_APPLICATION_AUDIT_AND_IMPROVEMENT_ROADMAP.md) | **Baseline (`6.8 / 10`) -> Completed Phases I–XII + Glassmorphism Studio Master Roadmap** |
| [`explanation.md`](explanation.md) | **Plain-Language Guide** explaining architecture, fixes & final readiness |
| [`docs/phase-10/10_APP_UPDATES_AND_STARTUP_GUIDE.md`](docs/phase-10/10_APP_UPDATES_AND_STARTUP_GUIDE.md) | **2-Second Splash & SHA-256 Verified GitHub Release Update Checker Guide** |
| [`docs/phase-10/10_INSTALLATION_GUIDE.md`](docs/phase-10/10_INSTALLATION_GUIDE.md) | Detailed macOS (`.dmg`/`.zip`) & Windows (`-setup.exe`/`.zip`) install guide |
| [`docs/phase-10/10_USER_MANUAL.md`](docs/phase-10/10_USER_MANUAL.md) | Complete student user manual across all modules |
| [`docs/phase-10/10_BACKUP_AND_DATA_SAFETY.md`](docs/phase-10/10_BACKUP_AND_DATA_SAFETY.md) | SQLCipher live encryption, WAL backup/restore & `.cmvault` E2EE merge sync |
| [`docs/phase-10/10_FINAL_TEST_REPORT.md`](docs/phase-10/10_FINAL_TEST_REPORT.md) | Full build (`0` warnings), **`198`-test suite**, security & 10-theme / Glass Skia checks |
| [`docs/phase-10/10_SYSTEM_ARCHITECTURE.md`](docs/phase-10/10_SYSTEM_ARCHITECTURE.md) | 4-layer MVVM design, `WorkspacePageViewModelBase`, DI lifetimes & cleanup |
| [`docs/reference/ARCHITECTURE_DECISIONS.md`](docs/reference/ARCHITECTURE_DECISIONS.md) | Architecture Decision Log (`ADR-01`–`ADR-33`) |

---

## Honest Boundaries

- **Paid OS Code Signing & Notarization:** Open-source binaries do not carry paid Apple Developer ID notarization or Windows Authenticode EV certificates (`Done -> Privacy & Security -> Open Anyway` on macOS once; SmartScreen `More info -> Run anyway` on Windows once).
- **Physical Windows Hardware & Live Screen Readers:** Automated CI compiles/tests on `macos-latest` and `windows-latest`, and Windows toast PowerShell XML escaping is unit-tested, while interactive mouse/toast walkthrough on physical Windows 10/11 hardware and live macOS **VoiceOver** / Windows **Narrator** audio traversal await manual desktop confirmation ([`09_MANUAL_TEST_CHECKLIST.md`](docs/phase-09/09_MANUAL_TEST_CHECKLIST.md)).
- **Offline-First P2P Sync:** Cross-device sync uses user-controlled AES-256-GCM `.cmvault` snapshot merging (`SyncId` + `SyncTombstone`) rather than a hosted cloud relay server, background tray daemon, or mobile companion apps.
- **SQLCipher `.dbkey` & Portable Backups:** Live workspaces encrypt data transparently via SQLCipher using owner-only `0600` / Windows-ACL `.dbkey` files for unattended desktop startup, while portable raw `.db` backups remain standard SQLite by design (use `.cmvault` snapshots for encrypted portability).

---

## Contributing, Security & License

- **Contributing:** Read [CONTRIBUTING.md](CONTRIBUTING.md) before opening pull requests.
- **Security:** See [SECURITY.md](SECURITY.md) for SQLCipher, `.cmvault` E2EE, PBKDF2-SHA256, and vulnerability reporting details.
- **License:** [MIT License](LICENSE) · Built with **Avalonia UI**, **CommunityToolkit.Mvvm**, **EF Core + SQLCipher**, **SkiaSharp**, and **xUnit v3**.
