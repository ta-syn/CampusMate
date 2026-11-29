<div align="center">

<img src="CampusMate/Assets/brand-mark.png" alt="CampusMate Titanium Obsidian Logo" width="112" />

# CampusMate — Student Life Manager (`v1.1.0`)

**Offline-first macOS desktop workspace built with C#, .NET 10.0 LTS, Avalonia UI 12.2, MVVM, EF Core 10, and SQLite (WAL).**  
*বিশ্ববিদ্যালয়ের শিক্ষার্থীদের প্রোফাইল, কোর্স, রুটিন, উপস্থিতি, অ্যাসাইনমেন্ট, পরীক্ষা, নোট ও সাপ্তাহিক পড়াশোনার সম্পূর্ণ অফলাইন ডেস্কটপ অ্যাপ।*

[![CampusMate CI](https://github.com/ta-syn/CampusMate/actions/workflows/ci.yml/badge.svg)](https://github.com/ta-syn/CampusMate/actions/workflows/ci.yml)
[![Release v1.1.0](https://img.shields.io/github/v/release/ta-syn/CampusMate?style=flat-square&color=18181B&labelColor=27272A)](https://github.com/ta-syn/CampusMate/releases/tag/v1.1.0)
![Platform](https://img.shields.io/badge/macOS-Apple%20Silicon%20arm64-18181B?style=flat-square&logo=apple&logoColor=white)
![DotNet](https://img.shields.io/badge/.NET-10.0%20LTS-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![Tests](https://img.shields.io/badge/Tests-106%20Passing-10B981?style=flat-square)
[![License: MIT](https://img.shields.io/badge/License-MIT-E4E4E7?style=flat-square&labelColor=18181B)](LICENSE)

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
- **No `.NET` Runtime Needed for End Users:** Prebuilt releases bundle everything into a single self-contained `117 MiB` (`123.1 MB` Finder) macOS `.app` (`48.6 MB` `.dmg`).
- **Obsidian Design System:** High-contrast Light (`#F7F7F8`) & Dark (`#09090B`) themes with live OS (`Auto`) sync, **2-second** Obsidian startup splash (`App.InitializeDesktopShellAsync`), in-app **GitHub Release Update Checker** (`AppHeader` + **Settings**), `Cmd+K` Global Search, in-Settings Change Password, and WAL-safe `.db` Backup & Validated Restore.

---

## Download & Install

> **সাধারণ ব্যবহারকারী ও শিক্ষার্থীরা কোনো কোডিং বা `.NET SDK` ছাড়াই নিচের ধাপে সরাসরি Mac-এ ইনস্টল করে চালাতে পারবেন।**

### 1. System Requirements & Who Can Use It

| Requirement | Specification | Notes (বাংলা ব্যাখ্যা) |
|---|---|---|
| **Target Users** | University & college students | একজন শিক্ষার্থীর ব্যক্তিগত অফলাইন একাডেমিক অ্যাকাউন্ট |
| **Mac Hardware** | Apple Silicon (**M1, M2, M3, M4**) | `osx-arm64` native single-file binary |
| **Operating System** | **macOS 12.0 Monterey** or newer | Verified locally & on GitHub `macos-latest` CI |
| **Disk Space** | ~`150 MB` free (`CampusMate.app` = `117 MiB` / `123.1 MB` Finder) | কোন আলাদা `.NET` ইনস্টল করতে হবে না |
| **Internet** | **Not required** after download | শতভাগ অফলাইন — সব ডাটা Mac-এ লোকাল SQLite-এ থাকে (ঐচ্ছিক আপডেট চেক ছাড়া) |

*(Note: Prebuilt installers are compiled exclusively for **Apple Silicon macOS (`osx-arm64`)**. Developers on other platforms can run from source via [Developer Setup](#developer-setup).)*

### 2. Download `v1.1.0` Installer

| Package Format | Verified Size | Best For | Direct Link |
|---|---|---|---|
| **macOS Disk Image (Recommended)** | `48.6 MB` (`46.4 MiB`) | Drag-and-drop install to `/Applications` | [**Download `.dmg`**](https://github.com/ta-syn/CampusMate/releases/download/v1.1.0/CampusMate-1.1.0-osx-arm64.dmg) |
| **Portable ZIP Archive** | `48.3 MB` (`46.0 MiB`) | Quick extraction anywhere | [**Download `.zip`**](https://github.com/ta-syn/CampusMate/releases/download/v1.1.0/CampusMate-1.1.0-osx-arm64.zip) |
| **Verification Checksums** | `~194 B` | Verifying SHA-256 download integrity | [**View `SHA256SUMS.txt`**](https://github.com/ta-syn/CampusMate/releases/download/v1.1.0/SHA256SUMS.txt) |

All release files are also listed on [**GitHub Releases (`v1.1.0`)**](https://github.com/ta-syn/CampusMate/releases/tag/v1.1.0).

### 3. Install & First Launch on macOS

1. **Install or Upgrade the App (`v1.0.0 -> v1.1.0`):**
   - **From `.dmg`:** Double-click **`CampusMate-1.1.0-osx-arm64.dmg`**, drag **CampusMate** onto the **`Applications`** shortcut inside the installer window (click **Replace** if upgrading from `v1.0.0` — your `campusmate.db` stays 100% preserved!), then eject `CampusMate 1.1.0`.
   - **From `.zip`:** Double-click **`CampusMate-1.1.0-osx-arm64.zip`** to extract **`CampusMate.app`** and move it into **`/Applications`**.
   - *(বাংলা: `.dmg` খুলে **CampusMate** আইকনটি টেনে **`Applications`** ফোল্ডারে ছাড়ুন — আগে `v1.0.0` থাকলে **Replace** করুন, আপনার সব ডাটা অক্ষত থাকবে।)*

2. **First Launch on macOS (Gatekeeper One-Time Approval):**
   > [!IMPORTANT]
   > Because `CampusMate` is an academic open-source build signed locally with an **ad-hoc** certificate (`codesign --sign -`) rather than a paid \$99/yr Apple Developer notarization account, macOS shows **`"CampusMate" Not Opened`** (`Done` / `Move to Bin`) on first launch. **Never click `Move to Bin` and do not disable macOS Gatekeeper.**

   - **macOS 15 Sequoia & Newer (Exact 3-Click Flow):**
     1. Double-click **`CampusMate.app`** in `/Applications` -> click **`Done`** when the alert appears.
     2. Open Apple **System Settings (`⚙`) -> `Privacy & Security`** -> scroll down to **`Security`** where it says *`"CampusMate" was blocked to protect your Mac`* -> click **`Open Anyway`**.
     3. Click **`Open`** / confirm with your Mac password or Touch ID.
   - *(On older macOS `12–14` Ventura/Sonoma, **`Right-click -> Open -> Open`** also works directly.)*
   - After this single one-time approval, CampusMate opens normally anytime via **Spotlight (`Cmd + Space`)**, **Dock**, or double-click.
   - *(বাংলা: প্রথমবার চালু করলে পপআপে **`"CampusMate" Not Opened`** দেখালে **`Done`** চাপুন -> Mac-এর **`System Settings -> Privacy & Security`**-তে নিচে **`Security`** অংশ থেকে **`Open Anyway`** চাপুন -> **`Open`** ও পাসওয়ার্ড/Touch ID দিয়ে চালু করুন। শুধু প্রথমবার একবারই করতে হবে, এরপর থেকে স্বাভাবিক ডাবল-ক্লিকেই খুলবে।)*

3. **Quick First-Run Workflow (ব্যবহারের সহজ ধাপ):**
   1. **Register Offline:** Create your student profile with Student ID (e.g., `23-53919-3`), valid email, academic details & a `6+` character alphanumeric password.
   2. **Customize Profile & Courses:** Upload a profile photo under **Student Profile -> Edit Profile**, then add your semester courses under **Courses**.
   3. **Track Daily:** Build clash-free **Class Routine** slots, mark **Attendance**, track **Assignments** (`Overdue` auto-detected) & **Exams**, pin **Notes**, step weeks in **Study Planner** with **`Left`/`Right`/`Home`/`End`**, or press **`Cmd + K`** anytime for instant search across all modules.
   4. **Updates, Backups & Security:** CampusMate silently checks GitHub Releases on launch (toggleable in Settings) and notifies you with an **`Update vX.Y.Z`** pill whenever a newer `.dmg` ships — replacing `/Applications/CampusMate.app` preserves `~/Library/Application Support/CampusMate/campusmate.db` safely. You can also change your password, switch **Light / Dark / Auto** themes, or use **Settings -> Export Backup... / Restore Backup...** anytime.

---

## Developer Setup

### Prerequisites
- [.NET 10.0 SDK (LTS)](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- Apple Silicon Mac with Xcode Command Line Tools (`codesign`, `hdiutil`, `sips`, `iconutil`) if building macOS `.app`/`.dmg` release packages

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

# 3. Run all 106 unit, SQLite & headless Skia UI tests (isolated temp DBs only)
dotnet test CampusMate.sln -c Debug --no-build

# 4. Launch the desktop app locally from source
dotnet run --project CampusMate/CampusMate.csproj
```

### Build Self-Contained macOS Package (`.app`, `.zip`, `.dmg`)

```bash
./scripts/package-macos.sh
```

Outputs are generated inside git-ignored `releases/` and verified cleanly with:
- `codesign --verify --deep --strict --verbose=2 releases/CampusMate.app` (`117 MiB` / `123.1 MB` Finder)
- `unzip -tqq releases/CampusMate-1.1.0-osx-arm64.zip` (`48.3 MB` / `46.0 MiB`)
- `hdiutil verify releases/CampusMate-1.1.0-osx-arm64.dmg` (`48.6 MB` / `46.4 MiB`)

---

## Screenshots

### Authentication, Live `Cmd+K` Search & Obsidian Themes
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
| **Header Global Search (`Cmd+K`)** | `120 ms` debounced SQLite `LIKE` (`ESCAPE '\'`) search across all `7` academic/productivity tables (`Courses`, `ClassSchedules`, `Attendances`, `Assignments`, `Exams`, `Notes`, `StudyTasks`), round-robin merge, Bangla UTF-8 safe, 1-click route jump, auto-clear on lock |
| **Dashboard (`8` KPIs)** | Live SQLite summary cards, Urgent Deadline & Exam alerts (`Overdue`, `Due Today`, `Due Tomorrow`), Today's classes & study targets, weighted attendance bars, recent notes, honest `"N/A"` zero-state formatting |
| **Student Profile** | Single active student record (preserving password hashes), device portrait picker (`PNG`/`JPG`/`WEBP`/`BMP` scaled `<= 256px` PNG `AvatarData BLOB`) synced live to sidebar, safe delete confirmation + auto-logout |
| **Courses** | Full CRUD, case-insensitive unique `CourseCode`, `0.5–10` credits validation, wildcard-escaped search, credit filters, 4 sorts, `DeleteBehavior.Restrict` protection for records & `SetNull` for notes |
| **Class Routine** | Saturday–Friday grouped timetable, live Today indicators, half-open overlap guard (`newStart < existingEnd && newEnd > existingStart`) permitting back-to-back touching slots |
| **Attendance** | `Present`, `Absent`, `Late` status tracking, composite `(CourseId, ClassDate)` auto-Update detection, weighted overall & course `%` formula `(Present / (Present + Absent + Late)) * 100` (`N/A` on `0` classes) |
| **Assignments** | CRUD + `Pending`/`InProgress`/`Submitted` workflow, dynamic local-calendar `Overdue` status excluding submitted items, 1-click Submit toggle, priorities, filters & details drawer |
| **Exams** | CRUD across 7 exam types, chronological Upcoming vs Completed split without fabricated grades, venues, syllabus notes & calendar countdowns |
| **Notes** | Course-linked (`SetNull`) or independent notes, SQLite `IsPinned` sorting, inline Reader, escaped search, 5 sorts & dirty-edit discard dialog |
| **Study Planner** | Daily (`Today`, `Overdue`, `Upcoming`) + Monday–Sunday weekly board wrapping Dec/Jan cleanly, `Left`/`Right`/`Home`/`End` keyboard strip navigation, complete/reopen toggle & zero-safe progress `%` |
| **Settings & WAL Backup** | Live persistent Light / Dark / System (`Auto`) Obsidian themes (`campusmate.db.prefs.json`), inline **Change Password**, online WAL-safe **`Export Backup...`**, schema/integrity-verified **`Restore Backup...`** + auto-lock, and DB health metadata |

---

## Architecture

CampusMate enforces strict **4-Layer MVVM** separation (`Views -> ViewModels -> Services -> Data / Models`): UI markup never touches SQLite, domain calculations live in static pure helpers (`AttendanceCalculator`, `AcademicDeadlinesCalculator`, `ProductivityCalculator`), async DB init runs off the UI thread (`InitializeDesktopShellAsync`), and `BaseViewModel.OnNavigatedFrom()` cleans up subscriptions & secrets safely without memory leaks.

```mermaid
flowchart LR
    Views["Views (AXAML + Compiled Bindings + Splash)"] --> VMs["ViewModels (Commands & OnNavigatedFrom)"]
    VMs --> Services["Services (Auth, WAL Backup, GlobalSearch, Partial Validators & Calculators)"]
    Services --> SQLite[("SQLite WAL + .prefs.json (~Library/Application Support/CampusMate/)")]
```

<details>
<summary><strong>Technology Stack & Repository Directory Map</strong></summary>

| Layer | Verified Technology & Version | Role |
|---|---|---|
| **Runtime & Language** | `.NET 10.0 LTS` · C# (`<Nullable>enable</Nullable>`) | Compile-time null safety & native `osx-arm64` compilation |
| **UI Framework** | `Avalonia UI 12.2.0` (`Desktop`, `Fluent2`, `Fonts.Inter`) | Native macOS desktop UI & compiled `x:DataType` bindings |
| **MVVM & DI** | `CommunityToolkit.Mvvm 8.4.2` · `Microsoft.Extensions.DependencyInjection 10.0.15` | Observable commands, Singletons vs Transient pages |
| **Database** | `Entity Framework Core 10.0.15` + `SQLite` (`WAL`, `ForeignKeys=True`) | `8` relational tables, `4` additive migrations, online `BackupDatabase` |
| **Testing & CI** | `xunit.v3 3.2.2` · `Avalonia.Headless.XUnit 12.2.0` · GitHub Actions | `106 / 106` passing tests (`macos-latest` + Skia pixel verification) |

```text
CampusMate/
├── .github/workflows/                # ci.yml (Docs/Build/Tests/Package) & release.yml (Tag Release)
├── CampusMate/                       # Main Avalonia desktop app (v1.1.0)
│   ├── Assets/                       # CampusMate.icns, campusmate.ico & brand-mark.png
│   ├── Data/                         # DbContext, 8 Entity Configs, 4 Migrations, Error Translator
│   ├── Infrastructure/               # ServiceRegistration, ViewLocator, TopLevelResolver, IconResourceConverter
│   ├── Models/                       # Entities, Auth, AppUpdate, DatabaseBackup, GlobalSearch, DTOs (23 files)
│   ├── Services/                     # Auth, AppUpdateService, GlobalSearch, WAL Backup, Validators & Calculators (54 files)
│   ├── Styles/                       # Tokens.axaml, Themes/ObsidianLight & Dark, Icons.axaml, AppStyles + Sections/
│   ├── ViewModels/                   # BaseViewModel, MainViewModel, AuthViewModel & 10 Page ViewModels (16 files)
│   └── Views/                        # MainWindow (+ Search & 2s Splash), AuthView, UI Kit & 10 Page Views
├── CampusMate.Tests/                 # 19 test suites (106 passing unit, SQLite, Skia, GC & perf tests)
├── docs/                             # 129 bilingual docs (phase-01..10/, reference/, audit/, screenshots/)
├── scripts/package-macos.sh          # Dynamic-version osx-arm64 .app, .zip & .dmg packager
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
| [`docs/phase-10/10_APP_UPDATES_AND_STARTUP_GUIDE.md`](docs/phase-10/10_APP_UPDATES_AND_STARTUP_GUIDE.md) | **2-Second Splash & In-App GitHub Release Update Checker Guide** |
| [`docs/phase-10/10_INSTALLATION_GUIDE.md`](docs/phase-10/10_INSTALLATION_GUIDE.md) | Detailed macOS `.dmg` / `.zip` install & Gatekeeper guide (EN + বাংলা) |
| [`docs/phase-10/10_USER_MANUAL.md`](docs/phase-10/10_USER_MANUAL.md) | Complete student user manual across all modules |
| [`docs/phase-10/10_BACKUP_AND_DATA_SAFETY.md`](docs/phase-10/10_BACKUP_AND_DATA_SAFETY.md) | In-app WAL backup/restore & manual recovery commands |
| [`docs/phase-10/10_TROUBLESHOOTING.md`](docs/phase-10/10_TROUBLESHOOTING.md) | Common Gatekeeper, build, DB lock & validation fixes |
| [`docs/phase-10/10_FINAL_TEST_REPORT.md`](docs/phase-10/10_FINAL_TEST_REPORT.md) | Full build, `106`-test suite, security & cold Launch 1/2 proof |
| [`docs/phase-10/10_SYSTEM_ARCHITECTURE.md`](docs/phase-10/10_SYSTEM_ARCHITECTURE.md) | 4-layer MVVM design, DI lifetimes & `OnNavigatedFrom()` |
| [`docs/phase-10/10_VIVA_PREPARATION.md`](docs/phase-10/10_VIVA_PREPARATION.md) | `220` categorized Viva Q&As & practical debugging scenarios |
| [`docs/phase-10/10_FINAL_PROJECT_REPORT.md`](docs/phase-10/10_FINAL_PROJECT_REPORT.md) | `20`-section academic report template + `16`-step live demo script |
| [`docs/phase-09/09_MANUAL_TEST_CHECKLIST.md`](docs/phase-09/09_MANUAL_TEST_CHECKLIST.md) | Step-by-step hands-on desktop walkthrough checklist |
| [`docs/reference/ARCHITECTURE_DECISIONS.md`](docs/reference/ARCHITECTURE_DECISIONS.md) | Full Architecture Decision Log (`ADR-01`–`ADR-23`) |

---

## Honest Limitations

- Compiled & verified exclusively for **macOS Apple Silicon (`osx-arm64`)** — no prebuilt Windows `.exe` or Intel binary is shipped here.
- `.app` bundle uses local **ad-hoc** signing (`codesign --sign -`), not Apple Developer ID notarization (requires **`Done` -> `System Settings -> Privacy & Security -> Open Anyway`** once on first launch).
- Single local offline account per SQLite database (`PBKDF2-SHA256` hashed passwords; non-password tables rely on macOS directory ACLs rather than SQLCipher).
- Automated `106/106` tests & `28` Skia renders pass cleanly, while interactive mouse dragging and live macOS **VoiceOver** audio traversal remain for manual walkthrough ([`09_MANUAL_TEST_CHECKLIST.md`](docs/phase-09/09_MANUAL_TEST_CHECKLIST.md)).

---

## Contributing, Security & License

- **Contributing:** Read [CONTRIBUTING.md](CONTRIBUTING.md) before opening pull requests.
- **Security:** See [SECURITY.md](SECURITY.md) for local data safety boundaries and reporting guidelines.
- **License:** [MIT License](LICENSE) · Built with **Avalonia UI**, **CommunityToolkit.Mvvm**, **EF Core SQLite**, **SkiaSharp**, and **xUnit v3**.
