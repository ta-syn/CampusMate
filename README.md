<div align="center">

<img src="CampusMate/Assets/brand-mark.png" alt="CampusMate Titanium Obsidian Logo" width="112" />

# CampusMate — Student Life Manager (`v1.2.0`)

**Offline-first cross-platform desktop workspace for macOS & Windows built with C#, .NET 10.0 LTS, Avalonia UI 12.2, MVVM, EF Core 10, and SQLite (WAL).**  
*বিশ্ববিদ্যালয়ের শিক্ষার্থীদের প্রোফাইল, কোর্স, রুটিন, উপস্থিতি, অ্যাসাইনমেন্ট, পরীক্ষা, নোট ও সাপ্তাহিক পড়াশোনার সম্পূর্ণ অফলাইন ডেস্কটপ অ্যাপ।*

[![CampusMate CI](https://github.com/ta-syn/CampusMate/actions/workflows/ci.yml/badge.svg)](https://github.com/ta-syn/CampusMate/actions/workflows/ci.yml)
[![Release v1.2.0](https://img.shields.io/github/v/release/ta-syn/CampusMate?style=flat-square&color=18181B&labelColor=27272A)](https://github.com/ta-syn/CampusMate/releases/tag/v1.2.0)
![macOS](https://img.shields.io/badge/macOS-Apple%20Silicon%20arm64-18181B?style=flat-square&logo=apple&logoColor=white)
![Windows](https://img.shields.io/badge/Windows-10%2F11%20x64-18181B?style=flat-square&logo=windows&logoColor=white)
![DotNet](https://img.shields.io/badge/.NET-10.0%20LTS-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![Tests](https://img.shields.io/badge/Tests-108%20Passing-10B981?style=flat-square)
[![License: MIT](https://img.shields.io/badge/License-MIT-E4E4E7?style=flat-square&labelColor=18181B)](LICENSE)

[**What's New (`v1.2.0`)**](#whats-new-in-v120) ·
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

University students often split timetables across PDFs, attendance across spreadsheets, deadlines across sticky notes, and revision sheets across folders. **CampusMate** unifies all academic tracking into a fast, zero-subscription desktop app stored **100% locally** inside a relational SQLite database (`WAL` mode + `ForeignKeys=True`) protected by salted **`PBKDF2-SHA256`** authentication.

- **Local-First Privacy (Zero Cloud Accounts):** Runs completely locally with no required internet, telemetry, or cloud sync — only an optional read-only GitHub Releases version check (configurable on/off inside Settings).
- **No `.NET` Runtime Needed for End Users (`v1.2.0` Self-Contained Sizes):**
  - **macOS (`osx-arm64`):** `CampusMate.app` = **`123.1 MB` (`117.4 MiB`)** · `.dmg` installer = **`48.6 MB` (`46.4 MiB`)** · portable `.zip` = **`48.3 MB` (`46.0 MiB`)**
  - **Windows (`win-x64`):** single-file `CampusMate.exe` = **`114.3 MB` (`109.0 MiB`)** · portable `.zip` = **`48.1 MB` (`45.8 MiB`)** · Inno Setup `-setup.exe` wizard (`lzma2/max` compressed on GitHub Actions)
- **Obsidian Design System:** High-contrast Light (`#F7F7F8`) & Dark (`#09090B`) themes with live OS (`Auto`) sync, **2-second** Obsidian startup splash (`App.InitializeDesktopShellAsync`), tactile clockwise circular spin feedback on refresh actions (`RefreshSpinBehavior`), platform-aware **GitHub Release Update Checker** (`AppHeader` + **Settings**), `Cmd+K` / `Ctrl+K` Global Search, in-Settings Change Password, and WAL-safe `.db` Backup & Validated Restore.

### What's New in `v1.2.0`
- **Full Windows (`win-x64`) + macOS (`osx-arm64`) Support:** Added single-file Windows packaging ([`package-windows.ps1`](scripts/package-windows.ps1)), per-user Inno Setup wizard ([`installer-windows.iss`](scripts/installer-windows.iss)), OS-aware shortcut/storage copy (`Global search... (Ctrl+K)` & `%LocalAppData%\CampusMate`), and dual-OS `ci.yml` + `release.yml` workflows.
- **Platform-Aware Release Updater:** [`AppUpdateService`](CampusMate/Services/AppUpdateService.cs) now picks `.dmg`/`.zip` cleanly on Apple Silicon macOS and `-setup.exe`/`.exe`/`win-x64.zip` cleanly on 64-bit Windows (`SelectPreferredAsset`), never mixing wrong-OS downloads.
- **Smooth Tactile Refresh Feedback:** Added crisp clockwise reload icons (`IconRefresh`), `0° -> 360°` click + busy loop animations (`RefreshSpinBehavior`), tactile `:pressed` button compression, Dashboard `Synced · h:mm:ss tt` indicator, and live `Checking...` state across all sections.

---

## Download & Install

> **সাধারণ ব্যবহারকারী ও শিক্ষার্থীরা কোনো কোডিং বা `.NET SDK` ছাড়াই macOS এবং Windows-এ ইনস্টল করে চালাতে পারবেন।**

### 1. System Requirements & Verified Build Sizes (`v1.2.0`)

| Requirement | macOS Specification | Windows Specification | Notes (বাংলা ব্যাখ্যা) |
|---|---|---|---|
| **Hardware** | Apple Silicon (**M1, M2, M3, M4**) | **64-bit x64** PC / Laptop | নিজ নিজ প্ল্যাটফর্মের নেটিভ self-contained বিল্ড |
| **Operating System** | **macOS 12.0 Monterey** or newer | **Windows 10 / 11 (64-bit)** | GitHub `macos-latest` ও `windows-latest` CI দ্বারা পরীক্ষিত |
| **Installed App Size** | `CampusMate.app` = **`123.1 MB`** (`117.4 MiB`) | `CampusMate.exe` = **`114.3 MB`** (`109.0 MiB`) | আলাদা `.NET` রানটাইম ইনস্টল করতে হবে না |
| **Download Archive Size** | `.dmg` = **`48.6 MB`** (`46.4 MiB`) · `.zip` = **`48.3 MB`** (`46.0 MiB`) | Portable `.zip` = **`48.1 MB`** (`45.8 MiB`) · `-setup.exe` (LZMA2 via CI) | প্রায় ~`48 MB` কমপ্রেসড ডাউনলোড সাইজ |
| **User Data Location** | `~/Library/Application Support/CampusMate/` | `%LocalAppData%\CampusMate\` | শতভাগ অফলাইন লোকাল SQLite ডাটাবেস (`campusmate.db`) |

### 2. Download `v1.2.0` Installers (`macOS` & `Windows`)

| Package Format | Platform | Measured Size | Direct Download Link |
|---|---|---|---|
| **macOS Disk Image (`.dmg`)** | macOS (`osx-arm64`) | **`48.6 MB`** (`46.4 MiB`, `48,620,544` B) | [**Download `v1.2.0 .dmg`**](https://github.com/ta-syn/CampusMate/releases/download/v1.2.0/CampusMate-1.2.0-osx-arm64.dmg) |
| **macOS Portable `.zip`** | macOS (`osx-arm64`) | **`48.3 MB`** (`46.0 MiB`, `48,260,165` B) | [**Download `v1.2.0 .zip`**](https://github.com/ta-syn/CampusMate/releases/download/v1.2.0/CampusMate-1.2.0-osx-arm64.zip) |
| **Windows Setup Wizard (`-setup.exe`)** | Windows (`win-x64`) | *LZMA2 compressed installer (via `release.yml` CI)* | [**Download `v1.2.0 -setup.exe`**](https://github.com/ta-syn/CampusMate/releases/download/v1.2.0/CampusMate-1.2.0-win-x64-setup.exe) |
| **Windows Portable `.zip`** | Windows (`win-x64`) | **`48.1 MB`** (`45.8 MiB`, `48,071,137` B; contains `114.3 MB` `CampusMate.exe`) | [**Download `v1.2.0 .zip`**](https://github.com/ta-syn/CampusMate/releases/download/v1.2.0/CampusMate-1.2.0-win-x64.zip) |
| **Verification Checksums** | All | SHA-256 checksum manifest | [**View `v1.2.0 SHA256SUMS.txt`**](https://github.com/ta-syn/CampusMate/releases/download/v1.2.0/SHA256SUMS.txt) |

All release files and release notes are listed on [**GitHub Releases (`v1.2.0`)**](https://github.com/ta-syn/CampusMate/releases/tag/v1.2.0).

### 3. Install & First Launch (`macOS` & `Windows`)

1. **Install or Upgrade on macOS (`osx-arm64`):**
   - **From `.dmg`:** Double-click **`CampusMate-1.2.0-osx-arm64.dmg`**, drag **CampusMate** onto **`Applications`** (click **Replace** if upgrading from `v1.0.0`/`v1.1.0` — your `campusmate.db` stays 100% preserved!), then eject the disk image.
   - **From `.zip`:** Double-click **`CampusMate-1.2.0-osx-arm64.zip`** to extract **`CampusMate.app`** and move it into **`/Applications`**.
   - **Gatekeeper First-Launch Approval (`macOS 15+` Sequoia & newer):**
     1. Double-click **`CampusMate.app`** in `/Applications` -> click **`Done`** when `"CampusMate" Not Opened` appears (do **not** click `Move to Bin`).
     2. Open Apple **System Settings (`⚙`) -> `Privacy & Security`** -> scroll down to **`Security`** -> click **`Open Anyway`**.
     3. Click **`Open`** and confirm with your Mac password or Touch ID *(on macOS `12–14`, **Right-click -> Open -> Open** also works directly)*.

2. **Install or Upgrade on Windows 10/11 (`win-x64`):**
   - **From Setup Wizard (`-setup.exe`):** Double-click **`CampusMate-1.2.0-win-x64-setup.exe`**, choose your options (Desktop shortcut optional), and complete the wizard. Installs per-user cleanly (`%LocalAppData%\Programs\CampusMate\`) without touching `%LocalAppData%\CampusMate\campusmate.db`.
   - **From Portable `.zip`:** Extract **`CampusMate-1.2.0-win-x64.zip`** anywhere and double-click **`CampusMate.exe`**.
   - **SmartScreen First-Launch Approval:** Because open-source builds do not carry a paid Authenticode certificate, Windows may show **`Windows protected your PC`**. Click **`More info`** -> **`Run anyway`** once on first launch.

3. **Quick First-Run Workflow (ব্যবহারের সহজ ধাপ):**
   1. **Register Offline:** Create your student profile with Student ID (e.g., `23-53919-3`), valid email, academic details & a `6+` character alphanumeric password.
   2. **Customize Profile & Courses:** Upload a profile photo under **Student Profile -> Edit Profile**, then add your semester courses under **Courses**.
   3. **Track Daily:** Build clash-free **Class Routine** slots, mark **Attendance**, track **Assignments** (`Overdue` auto-detected) & **Exams**, pin **Notes**, step weeks in **Study Planner** with **`Left`/`Right`/`Home`/`End`**, or press **`Cmd + K`** (macOS) / **`Ctrl + K`** (Windows) anytime for instant search across all modules.
   4. **Updates, Backups & Security:** CampusMate silently checks GitHub Releases on launch (toggleable in Settings) and notifies you with an **`Update vX.Y.Z`** pill picking the matching `.dmg` (macOS) or `-setup.exe`/`.zip` (Windows) automatically — replacing the binary preserves `campusmate.db` safely. You can also change your password, switch **Light / Dark / Auto** themes, or use **Settings -> Export Backup... / Restore Backup...** anytime.

---

## Developer Setup

### Prerequisites
- [.NET 10.0 SDK (LTS)](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- **macOS Packaging:** Apple Silicon Mac with Xcode Command Line Tools (`codesign`, `hdiutil`, `sips`, `iconutil`) for `.app`/`.dmg` release bundles
- **Windows Packaging:** Windows 10/11 (`win-x64`) + PowerShell (`Compress-Archive`) + [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`ISCC.exe`) for the Setup Wizard `.exe` (optional for portable `.zip` only)

### Clone, Build, Test & Run

```bash
git clone https://github.com/ta-syn/CampusMate.git
cd CampusMate

# 1. Restore NuGet packages & verify code formatting
dotnet restore CampusMate.sln
dotnet format CampusMate.sln --verify-no-changes

# 2. Build Debug & clean non-incremental Release (0 warnings expected)
dotnet build CampusMate.sln -c Debug --no-restore
dotnet build CampusMate.sln -c Release --no-restore --no-incremental

# 3. Run all 108 unit, SQLite & headless Skia UI tests (isolated temp DBs only)
dotnet test CampusMate.sln -c Debug --no-build

# 4. Launch the desktop app locally from source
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

Outputs are generated inside git-ignored `releases/` cleanly for each platform.

---

## Screenshots

### Authentication, Live Search (`Cmd+K` / `Ctrl+K`) & Obsidian Themes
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

| Settings: Theme, Password & WAL Backup (Dark) | Course Form Validation (Dark) |
|---|---|
| ![Settings Dark](docs/screenshots/settings-patterns-dark.png) | ![Course Form Dark](docs/screenshots/course-form-dark.png) |

<details>
<summary><strong>Browse All Remaining Light Mode & Form Modal Captures (28 Verified Skia PNGs Total)</strong></summary>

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
| **Offline Auth & Lock Gate** | `PBKDF2-SHA256` (`100,000` iterations, `16`-byte salt, fixed-time verification), Student ID or Email login, anti-dummy registration validation with Bangla Unicode mark support, legacy profile password upgrade, sidebar **Sign Out / Lock** |
| **Header Global Search (`Cmd+K` / `Ctrl+K`)** | OS-aware shortcut (`⌘K` / `Ctrl+K`), `120 ms` debounced SQLite `LIKE` (`ESCAPE '\'`) search across all `7` academic/productivity tables (`Courses`, `ClassSchedules`, `Attendances`, `Assignments`, `Exams`, `Notes`, `StudyTasks`), round-robin merge, Bangla UTF-8 safe, 1-click route jump, auto-clear on lock |
| **Dashboard (`8` KPIs)** | Live SQLite summary cards, Urgent Deadline & Exam alerts (`Overdue`, `Due Today`, `Due Tomorrow`), Today's classes & study targets, weighted attendance bars, recent notes, live `Synced · h:mm:ss tt` indicator, tactile spinning refresh (`RefreshSpinBehavior`), honest `"N/A"` zero-state formatting |
| **Student Profile** | Single active student record (preserving password hashes), device portrait picker (`PNG`/`JPG`/`WEBP`/`BMP` scaled `<= 256px` PNG `AvatarData BLOB`) synced live to sidebar, safe delete confirmation + auto-logout |
| **Courses** | Full CRUD, case-insensitive unique `CourseCode`, `0.5–10` credits validation, wildcard-escaped search, credit filters, 4 sorts, `DeleteBehavior.Restrict` protection for records & `SetNull` for notes |
| **Class Routine** | Saturday–Friday grouped timetable, live Today indicators, half-open overlap guard (`newStart < existingEnd && newEnd > existingStart`) permitting back-to-back touching slots |
| **Attendance** | `Present`, `Absent`, `Late` status tracking, composite `(CourseId, ClassDate)` auto-Update detection, weighted overall & course `%` formula `(Present / (Present + Absent + Late)) * 100` (`N/A` on `0` classes) |
| **Assignments** | CRUD + `Pending`/`InProgress`/`Submitted` workflow, dynamic local-calendar `Overdue` status excluding submitted items, 1-click Submit toggle, priorities, filters & details drawer |
| **Exams** | CRUD across 7 exam types, chronological Upcoming vs Completed split without fabricated grades, venues, syllabus notes & calendar countdowns |
| **Notes** | Course-linked (`SetNull`) or independent notes, SQLite `IsPinned` sorting, inline Reader, escaped search, 5 sorts & dirty-edit discard dialog |
| **Study Planner** | Daily (`Today`, `Overdue`, `Upcoming`) + Monday–Sunday weekly board wrapping Dec/Jan cleanly, `Left`/`Right`/`Home`/`End` keyboard strip navigation, complete/reopen toggle & zero-safe progress `%` |
| **Settings, Updates & Backup** | Live persistent Light / Dark / System (`Auto`) Obsidian themes (`campusmate.db.prefs.json`), platform-aware GitHub Release Update Checker (`AppUpdateService` picking macOS `.dmg` or Windows `-setup.exe`/`.zip` with spinning check button), inline **Change Password**, online WAL-safe **`Export Backup...`**, schema/integrity-verified **`Restore Backup...`** + auto-lock, and DB health metadata |

---

## Architecture

CampusMate enforces strict **4-Layer MVVM** separation (`Views -> ViewModels -> Services -> Data / Models`): UI markup never touches SQLite, domain calculations live in static pure helpers (`AttendanceCalculator`, `AcademicDeadlinesCalculator`, `ProductivityCalculator`), async DB init runs off the UI thread (`InitializeDesktopShellAsync`), and `BaseViewModel.OnNavigatedFrom()` cleans up subscriptions & secrets safely without memory leaks.

```mermaid
flowchart LR
    Views["Views (AXAML + Compiled Bindings + Splash + RefreshSpinBehavior)"] --> VMs["ViewModels (Commands & OnNavigatedFrom)"]
    VMs --> Services["Services (Auth, WAL Backup, GlobalSearch, AppUpdateService)"]
    Services --> SQLite[("SQLite WAL + .prefs.json (macOS App Support / Windows LocalAppData)")]
```

<details>
<summary><strong>Technology Stack & Repository Directory Map</strong></summary>

| Layer | Verified Technology & Version | Role |
|---|---|---|
| **Runtime & Language** | `.NET 10.0 LTS` · C# (`<Nullable>enable</Nullable>`) | Compile-time null safety & self-contained `osx-arm64` / `win-x64` compilation |
| **UI Framework** | `Avalonia UI 12.2.0` (`Desktop`, `Fluent2`, `Fonts.Inter`) | Native macOS & Windows desktop UI + compiled `x:DataType` bindings |
| **MVVM & DI** | `CommunityToolkit.Mvvm 8.4.2` · `Microsoft.Extensions.DependencyInjection 10.0.15` | Observable commands, Singletons vs Transient pages |
| **Database** | `Entity Framework Core 10.0.15` + `SQLite` (`WAL`, `ForeignKeys=True`) | `8` relational tables, `4` additive migrations, online `BackupDatabase` |
| **Testing & CI** | `xunit.v3 3.2.2` · `Avalonia.Headless.XUnit 12.2.0` · GitHub Actions | `108 / 108` passing tests (`macos-latest` & `windows-latest` + Skia pixel checks) |

```text
CampusMate/
├── .github/workflows/                # ci.yml (Docs, macOS & Windows CI) & release.yml (Dual-OS Tag Release)
├── CampusMate/                       # Main Avalonia desktop app (v1.2.0)
│   ├── Assets/                       # CampusMate.icns, campusmate.ico & brand-mark.png
│   ├── Data/                         # DbContext, 8 Entity Configs, 4 Migrations, Error Translator
│   ├── Infrastructure/               # ServiceRegistration, ViewLocator, TopLevelResolver, IconResourceConverter, RefreshSpinBehavior (5 files)
│   ├── Models/                       # Entities, Auth, AppUpdate, DatabaseBackup, GlobalSearch, DTOs (23 files)
│   ├── Services/                     # Auth, AppUpdateService, GlobalSearch, WAL Backup, Validators & Calculators (54 files)
│   ├── Styles/                       # Tokens.axaml, Themes/ObsidianLight & Dark, Icons.axaml, AppStyles + Sections/
│   ├── ViewModels/                   # BaseViewModel, MainViewModel, AuthViewModel & 10 Page ViewModels (16 files)
│   └── Views/                        # MainWindow (+ Search & 2s Splash), AuthView, UI Kit & 10 Page Views
├── CampusMate.Tests/                 # 19 test suites (108 passing unit, SQLite, Skia, GC & perf tests)
├── docs/                             # 129 bilingual docs (phase-01..10/, reference/, audit/, screenshots/)
├── scripts/                          # package-macos.sh, package-windows.ps1 & installer-windows.iss
├── LICENSE / CONTRIBUTING.md / SECURITY.md
└── README.md
```

</details>

---

## Documentation

Full **English + বাংলা** architectural, database, testing, troubleshooting, audit, and university viva documentation lives inside [`docs/`](docs/README.md):

| Document | Focus |
|---|---|
| [`docs/README.md`](docs/README.md) | **Master Hub** across all `129` guides in `docs/` (`phase-01..10/`, `reference/`, `audit/`) |
| [`docs/audit/ULTIMATE_FINAL_EVALUATION_AND_SCORE_REPORT.md`](docs/audit/ULTIMATE_FINAL_EVALUATION_AND_SCORE_REPORT.md) | **Complete Engineering Audit & Honest Evaluation (`9.6 / 10`)** |
| [`docs/phase-10/10_APP_UPDATES_AND_STARTUP_GUIDE.md`](docs/phase-10/10_APP_UPDATES_AND_STARTUP_GUIDE.md) | **2-Second Splash & Platform-Aware GitHub Release Update Checker Guide** |
| [`docs/phase-10/10_INSTALLATION_GUIDE.md`](docs/phase-10/10_INSTALLATION_GUIDE.md) | Detailed macOS (`.dmg`/`.zip`) & Windows (`-setup.exe`/`.zip`) install guide (EN + বাংলা) |
| [`docs/phase-10/10_USER_MANUAL.md`](docs/phase-10/10_USER_MANUAL.md) | Complete student user manual across all modules |
| [`docs/phase-10/10_BACKUP_AND_DATA_SAFETY.md`](docs/phase-10/10_BACKUP_AND_DATA_SAFETY.md) | In-app WAL backup/restore & manual recovery commands |
| [`docs/phase-10/10_TROUBLESHOOTING.md`](docs/phase-10/10_TROUBLESHOOTING.md) | Common Gatekeeper, SmartScreen, build, DB lock & validation fixes |
| [`docs/phase-10/10_FINAL_TEST_REPORT.md`](docs/phase-10/10_FINAL_TEST_REPORT.md) | Full build, `108`-test suite, security & cold Launch 1/2 proof |
| [`docs/phase-10/10_SYSTEM_ARCHITECTURE.md`](docs/phase-10/10_SYSTEM_ARCHITECTURE.md) | 4-layer MVVM design, DI lifetimes & `OnNavigatedFrom()` |
| [`docs/phase-10/10_VIVA_PREPARATION.md`](docs/phase-10/10_VIVA_PREPARATION.md) | `220` categorized Viva Q&As & practical debugging scenarios |
| [`docs/phase-10/10_FINAL_PROJECT_REPORT.md`](docs/phase-10/10_FINAL_PROJECT_REPORT.md) | `20`-section academic report template + `16`-step live demo script |
| [`docs/phase-09/09_MANUAL_TEST_CHECKLIST.md`](docs/phase-09/09_MANUAL_TEST_CHECKLIST.md) | Step-by-step hands-on desktop walkthrough checklist |
| [`docs/reference/ARCHITECTURE_DECISIONS.md`](docs/reference/ARCHITECTURE_DECISIONS.md) | Full Architecture Decision Log (`ADR-01`–`ADR-25`) |

---

## Honest Limitations

- **macOS (`osx-arm64`) & Windows (`win-x64`) Support:** Prebuilt `v1.2.0` macOS `.dmg`/`.zip` bundles are verified cleanly locally (Launch 1/2, `codesign`, `hdiutil`) and `win-x64` single-file `CampusMate.exe` (`114.3 MB`) + portable `.zip` (`48.1 MB`) are verified via cross-platform publish and automated GitHub Actions (`windows-latest`), while hands-on mouse/keyboard walkthrough on a physical Windows PC remains for your final desktop check.
- Release installers are unsigned/ad-hoc open-source builds (`codesign --sign -` on macOS requiring **`Done` -> `System Settings -> Privacy & Security -> Open Anyway`** once; Windows SmartScreen requiring **`More info -> Run anyway`** once).
- Single local offline account per SQLite database (`PBKDF2-SHA256` hashed passwords; non-password tables rely on OS per-user directory ACLs rather than SQLCipher).
- Automated `108/108` tests & `28` Skia renders pass cleanly, while interactive mouse dragging and live macOS **VoiceOver** / Windows **Narrator** audio traversal remain for manual walkthrough ([`09_MANUAL_TEST_CHECKLIST.md`](docs/phase-09/09_MANUAL_TEST_CHECKLIST.md)).

---

## Contributing, Security & License

- **Contributing:** Read [CONTRIBUTING.md](CONTRIBUTING.md) before opening pull requests.
- **Security:** See [SECURITY.md](SECURITY.md) for local data safety boundaries and reporting guidelines.
- **License:** [MIT License](LICENSE) · Built with **Avalonia UI**, **CommunityToolkit.Mvvm**, **EF Core SQLite**, **SkiaSharp**, and **xUnit v3**.
