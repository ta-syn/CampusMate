<div align="center">

<img src="CampusMate/Assets/brand-mark.png" alt="CampusMate Titanium Obsidian Logo" width="120" />

# CampusMate — Student Life Manager (`v1.0.0`)

**Offline-first desktop academic workspace built with C#, .NET 10.0 LTS, Avalonia UI 12.2.0, MVVM, EF Core 10, and SQLite (WAL) for macOS Apple Silicon.**

[![CampusMate CI](https://github.com/ta-syn/CampusMate/actions/workflows/ci.yml/badge.svg)](https://github.com/ta-syn/CampusMate/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/ta-syn/CampusMate?style=flat-square&color=18181B&labelColor=27272A)](https://github.com/ta-syn/CampusMate/releases)
![Platform](https://img.shields.io/badge/macOS-Apple%20Silicon%20arm64-18181B?style=flat-square&logo=apple&logoColor=white)
![DotNet](https://img.shields.io/badge/.NET-10.0%20LTS-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![Avalonia](https://img.shields.io/badge/Avalonia%20UI-12.2.0-8B44AC?style=flat-square)
![Tests](https://img.shields.io/badge/Tests-88%20Passing-10B981?style=flat-square)
[![License: MIT](https://img.shields.io/badge/License-MIT-E4E4E7?style=flat-square&labelColor=18181B)](LICENSE)

[**Install**](#download--install-macos-apple-silicon) ·
[**Features**](#features--all-core--security-modules-মডিউলসমূহ) ·
[**Screenshots**](#visual-showcase--obsidian-light--dark-অ্যাপের-বাস্তব-স্ক্রিনশট) ·
[**Architecture**](#architecture-সিস্টেম-আর্কিটেকচার) ·
[**Build & Test**](#setup-instructions--running-commands-সেটআপ-রান-ও-টেস্ট) ·
[**Docs Hub**](docs/README.md)

</div>

---

## Project Overview (প্রজেক্ট পরিচিতি)

**CampusMate** is an offline-first desktop application built with **C#**, **.NET 10.0 LTS**, **Avalonia UI (`12.2.0`)**, **MVVM**, **Entity Framework Core (`10.0.15`)**, and **SQLite** for **macOS (Apple Silicon `osx-arm64`)**.

**বাংলা সারাংশ:**  
**CampusMate** হলো বিশ্ববিদ্যালয়ের শিক্ষার্থীদের দৈনন্দিন একাডেমিক জীবন গুছিয়ে রাখার জন্য তৈরি একটি সম্পূর্ণ **অফলাইন ডেস্কটপ অ্যাপ্লিকেশন**। ইন্টারনেট বা ক্লাউড অ্যাকাউন্ট ছাড়াই এটি স্টুডেন্ট প্রোফাইল, কোর্স, ক্লাস রুটিন, অ্যাটেনডেন্স, অ্যাসাইনমেন্ট, পরীক্ষা, স্টাডি নোটস এবং স্টাডি প্ল্যানার — এই সবকিছুকে এক জায়গায় নিরাপদ লোকাল **SQLite ডাটাবেসে** সংরক্ষণ করে।

- **Zero Internet Dependency:** 100% local SQLite persistence (`WAL` mode + `ForeignKeys=True`) with salted **PBKDF2-SHA256** (`100,000` iterations) offline authentication, in-Settings Change Password, and online WAL-safe Backup & Validated Restore.
- **Standalone Native Mac Bundle:** Self-contained single-file macOS `.app` bundle (`v1.0.0`, `117 MB`, custom Titanium Obsidian Cap `.icns`) needing zero separate `.NET` runtime installation.
- **Obsidian Design System:** Light (`#F7F7F8` / `#18181B`) & Dark (`#09090B` / `#E4E4E7`) theme parity (`163` tokens each), live **OS System (`Auto`)** synchronization, zero-flash non-blocking async startup, `150ms` button hover transitions, `2px FocusRing`, `Cmd+K` Global Search, and **English + বাংলা** step-by-step documentation.

---

## Download & Install (macOS Apple Silicon)

> **যেকোনো শিক্ষার্থী বা পরীক্ষক `.NET SDK` বা কোডিং সফটওয়্যার ছাড়াই নিচের ৪টি ধাপে CampusMate ইনস্টল করে অফলাইনে ব্যবহার করতে পারবেন:**

### Who Can Use CampusMate? (কারা ও কোন ডিভাইসে চলবে?)
- **Users:** University & college students needing an offline academic workspace (profile, courses, clash-checked routine, weighted attendance, assignments, exams, notes & weekly planner).
- **Hardware & OS:** Apple Silicon Mac (**M1, M2, M3, or M4**), **macOS 12.0 Monterey or newer**, ~`150 MB` free space. **No `.NET` runtime or internet required.**
- *(Note: Prebuilt installers target Apple Silicon macOS `osx-arm64` only; Windows/Linux `.app`/`.dmg` binaries are not published here — developers on other platforms can run from source via `.NET 10 SDK`.)*

### Step 1 — Download the Installer
Open [**Releases -> v1.0.0 (Latest)**](https://github.com/ta-syn/CampusMate/releases/latest) and download:
- **`CampusMate-1.0.0-osx-arm64.dmg`** (`~46 MB` — recommended drag-and-drop installer), **or**
- **`CampusMate-1.0.0-osx-arm64.zip`** (`~46 MB` — portable ZIP archive).

*(Optional checksum check: compare with `SHA256SUMS.txt` attached to the release.)*

### Step 2 — Install into Applications
- **From `.dmg`:** Double-click `CampusMate-1.0.0-osx-arm64.dmg` -> drag **CampusMate** onto the **`Applications`** shortcut inside the window -> eject the mounted `CampusMate 1.0.0` disk.
- **From `.zip`:** Double-click `CampusMate-1.0.0-osx-arm64.zip` to extract `CampusMate.app` -> drag **`CampusMate.app`** into Finder's **`/Applications`** folder.

*(বাংলা: `.dmg` ফাইলটি ডাবল-ক্লিক করে খোলার পর **CampusMate** আইকনটি টেনে পাশের **`Applications`** ফোল্ডারে ছেড়ে দিন এবং ডিস্ক ইজেক্ট করুন।)*

### Step 3 — First Launch Safely (`Right-click -> Open`)

> [!IMPORTANT]
> Because `CampusMate` is an academic open-source release signed locally with an **ad-hoc** certificate (`codesign --sign -`) rather than a paid \$99/yr Apple Developer notarization account, macOS Gatekeeper shows *"CampusMate cannot be verified"* on the first double-click. **Do NOT disable Gatekeeper (`spctl --master-disable` চালাবেন না)।**

Follow this **one-time step** (শুধু প্রথমবার একবারই করতে হবে):
1. Open **Finder -> `/Applications`**.
2. Hold **`Control` + Click** (or **two-finger Right-click**) on **`CampusMate.app`** and select **Open**.
3. Click **Open** in the confirmation dialog *(or if blocked earlier, open **System Settings -> Privacy & Security**, scroll down, and click **Open Anyway**)*.
4. Every launch after that opens normally via double-click, Dock, or Spotlight (`Cmd + Space`).

*(বাংলা: Finder থেকে `Applications` ফোল্ডারে গিয়ে **CampusMate.app**-এর ওপর **Right-click (বা `Control + Click`) -> `Open` -> `Open`** চাপুন। এরপর থেকে সবসময় স্বাভাবিক ডাবল-ক্লিকেই খুলবে।)*

### Step 4 — How to Use After Opening (চালু করার পর সহজ ধাপ)
1. **Register Offline:** On first open, enter your Name, Student ID (e.g., `23-53919-3`), Email, Department, University, Semester & a `6+` char alphanumeric password.
2. **Profile & Courses:** Upload a profile photo under **Student Profile -> Edit Profile**, then add your semester courses under **Courses**.
3. **Daily Academic Workflow:** Configure **Class Routine** (auto conflict check), log **Attendance** (`Present`/`Absent`/`Late`), track **Assignments** (`Overdue` auto-detected) & **Exams**, pin **Notes**, plan weeks in **Study Planner** (`Left`/`Right`/`Home`/`End` arrows), and jump anywhere with **`Cmd + K`** Global Search.
4. **Themes, Password & Backup:** Switch `Light` / `Dark` / `Auto` live, rotate your password via **Settings -> Change Password**, or export/restore your local database cleanly via **Settings -> Export Backup...** / **Restore Backup...** (`~/Library/Application Support/CampusMate/campusmate.db`).

*Full bilingual guides:* [`docs/phase-10/10_INSTALLATION_GUIDE.md`](docs/phase-10/10_INSTALLATION_GUIDE.md) · [`docs/phase-10/10_USER_MANUAL.md`](docs/phase-10/10_USER_MANUAL.md) · [`docs/phase-10/10_TROUBLESHOOTING.md`](docs/phase-10/10_TROUBLESHOOTING.md)

---

## Visual Showcase — Obsidian Light & Dark (অ্যাপের বাস্তব স্ক্রিনশট)

### Authentication, Security & Live `Cmd+K` Global Search
| Offline Registration (Obsidian Light) | Offline Sign In (Obsidian Dark) | Live 7-Table Global Search (`Cmd+K`) |
|---|---|---|
| ![Auth Register Light](docs/screenshots/auth-register-light.png) | ![Auth Login Dark](docs/screenshots/auth-login-dark.png) | ![Global Search Dark](docs/screenshots/global-search-dark.png) |

### Dashboard & Student Profile (with Offline Avatar)
| Live 8-KPI Dashboard (Light) | Live 8-KPI Dashboard (Dark) | Student Profile & Sidebar Sync (Light) |
|---|---|---|
| ![Dashboard Light](docs/screenshots/dashboard-light.png) | ![Dashboard Dark](docs/screenshots/dashboard-dark.png) | ![Student Profile Light](docs/screenshots/profile-light.png) |

### Academics & Productivity Modules
| Courses Management (Dark) | Class Routine Timetable (Dark) | Weighted Attendance Tracker (Dark) |
|---|---|---|
| ![Courses Dark](docs/screenshots/courses-dark.png) | ![Routine Dark](docs/screenshots/routine-dark.png) | ![Attendance Dark](docs/screenshots/attendance-dark.png) |

| Assignments & Overdue Engine (Dark) | Exams Countdown & History (Dark) | Study Notes & Pinning (Light) |
|---|---|---|
| ![Assignments Dark](docs/screenshots/assignments-dark.png) | ![Exams Dark](docs/screenshots/exams-dark.png) | ![Notes Light](docs/screenshots/notes-light.png) |

### Weekly Study Planner & Settings (Change Password + WAL Backup/Restore)
| Study Planner Weekly Board (Dark) | Settings: Theme, Password & WAL Backup (Dark) | Course Creation Validation (Dark) |
|---|---|---|
| ![Study Planner Dark](docs/screenshots/study-planner-dark.png) | ![Settings Dark](docs/screenshots/settings-patterns-dark.png) | ![Course Form Dark](docs/screenshots/course-form-dark.png) |

<details>
<summary><strong>View All Additional Light, Dark & Modal Form Captures (All 28 Verified Skia PNGs)</strong></summary>

| Courses (Light) | Routine (Light) | Routine Form (Light) |
|---|---|---|
| ![Courses Light](docs/screenshots/courses-light.png) | ![Routine Light](docs/screenshots/routine-light.png) | ![Routine Form Light](docs/screenshots/routine-form-light.png) |

| Attendance (Light) | Assignments (Light) | Assignment Form (Light) |
|---|---|---|
| ![Attendance Light](docs/screenshots/attendance-light.png) | ![Assignments Light](docs/screenshots/assignments-light.png) | ![Assignment Form Light](docs/screenshots/assignment-form-light.png) |

| Exams (Light) | Exam Form (Light) | Notes (Dark) |
|---|---|---|
| ![Exams Light](docs/screenshots/exams-light.png) | ![Exam Form Light](docs/screenshots/exam-form-light.png) | ![Notes Dark](docs/screenshots/notes-dark.png) |

| Note Editor (Light) | Study Planner (Light) | Study Task Form (Light) |
|---|---|---|
| ![Note Editor Light](docs/screenshots/note-editor-light.png) | ![Study Planner Light](docs/screenshots/study-planner-light.png) | ![Study Task Form Light](docs/screenshots/study-task-form-light.png) |

| Profile Edit & Avatar Form (Light) | | |
|---|---|---|
| ![Profile Form Light](docs/screenshots/profile-form-light.png) | | |

</details>

---

## Features — All Core & Security Modules (মডিউলসমূহ)

- **Offline Registration, Login & Sign Out (`AuthView` / `AuthService`):** First-time offline registration (`PasswordHasher`: `16`-byte salt + `100,000`-iteration `PBKDF2-SHA256` + fixed-time verify) with hardened anti-dummy rules (rejects `"11"`, `"111111"`, `"---"`, digits-only weak passwords; preserves Bangla Unicode combining vowel marks), Student ID or Email Sign In, legacy passwordless upgrade without losing coursework, sidebar `Sign Out / Lock`, and persistent Obsidian theme toggle. *(অফলাইনে সুরক্ষিত রেজিস্ট্রেশন, লগইন, পুরোনো প্রোফাইল আপগ্রেড এবং তাৎক্ষণিক লক সুবিধা।)*
- **Real-Time Header Global Search (`GlobalSearchService` + `Cmd+K` / `Ctrl+K`):** Live debounced cross-module SQLite search across all **7** academic & productivity tables (`Courses`, `ClassSchedules`, `Attendances`, `Assignments`, `Exams`, `Notes`, `StudyTasks`), wildcard-escaped & Bengali UTF-8 safe (`BUG-04`), showing balanced results with semantic badges and 1-click navigation (`Cmd+K` / `Ctrl+K` opens & focuses; `Esc`, backdrop, or `×` closes; `Logout` clears search state). *(হেডার থেকে `Cmd+K` / `Ctrl+K` বা ক্লিক করে সব ৭টি মডিউলে রিয়েল-টাইম সার্চ করা যায়।)*
1. **Dashboard (`DashboardView`):** Live 8 SQLite KPI cards, Urgent Deadline & Exam alerts (`Overdue`, `Due Today`, `Due Tomorrow`), Today's classes & study tasks, Attendance progress bars, Recent Notes, empty states (`"N/A"` on `0`), and manual refresh.
2. **Student Profile (`ProfileView`):** Single active authenticated student profile CRUD (preserving `PasswordHash`/`PasswordSalt`), offline device portrait upload/remove inside Edit Mode (`AvatarData BLOB`, resized PNG <= `256px`, synced live to the sidebar footer via `StudentAvatar`), unique `StudentId` & `Email` validation, and confirmation before profile deletion (`Logout()` returns cleanly to Registration).
3. **Course Management (`CoursesView`):** Full CRUD, unique case-insensitive `CourseCode`, credit bounds (`0.5–10`), wildcard-escaped SQLite `LIKE` search, credit filters, 4 sort options, and `DeleteBehavior.Restrict` / `SetNull` relational safety.
4. **Class Routine (`RoutineView`):** Weekly Saturday–Friday timetable chronologically (`TimeOnly`), Today's running/upcoming/completed indicators, `EndTime > StartTime`, and interval conflict detection (`newStart < existingEnd && newEnd > existingStart`) allowing touching back-to-back slots.
5. **Attendance (`AttendanceView`):** `Present`, `Absent`, and `Late` logging, auto-detection of existing `(CourseId, ClassDate)` into Update mode, filters/search, weighted overall & course-wise formula `(Present / (Present + Absent + Late)) * 100` (`N/A` on zero classes).
6. **Assignments (`AssignmentsView`):** Full CRUD, `Pending`/`InProgress`/`Submitted` states, dynamic local-calendar `Overdue` derivation excluding submitted tasks, quick Submit toggle, priorities, filters & details drawer.
7. **Exams (`ExamsView`):** Full CRUD across 7 categories (`Quiz`, `ClassTest`, `Midterm`, `Final`, `Practical`, `Presentation`, `Other`), chronological Upcoming vs Completed split without fabricated grades, and calendar countdowns.
8. **Notes (`NotesView`):** Optional course-linked (`SetNull`) or standalone notes, SQLite `IsPinned` sorting, inline Reader, wildcard-escaped `Title/Content` search, 5 sorts, and dirty-edit discard confirmation.
9. **Study Planner (`StudyPlannerView`):** Full CRUD (`StudyTask`), nullable target dates, instant Complete/Reopen toggling, Daily (`Today`, `Overdue`, `Upcoming`) + Monday–Sunday Weekly board across month/year boundaries with `Left`/`Right`/`Home`/`End` keyboard navigation, and zero-safe completion `%`.
10. **Settings (`SettingsView`):** Persistent Obsidian Light / Dark / System (`Auto`) live OS-synced theme switching (`campusmate.db.prefs.json`), inline **Change Password** form (`PBKDF2-SHA256`), one-click **WAL-safe SQLite Backup & Verified Restore** (`Export Backup...` / `Restore Backup...`), displayed version (`1.0.0`), target runtime metadata, and live SQLite + WAL/FK health status.

---

## Technology Stack (ব্যবহৃত প্রযুক্তি ও সংস্করণ)

| Layer | Technology & Verified Version | Role in CampusMate (বাংলা ও ইংরেজি ব্যাখ্যা) |
|---|---|---|
| **Language** | C# (`<Nullable>enable</Nullable>`) | Strongly-typed models, partial validators, calculators & ViewModels (কম্পাইল-টাইম নাল নিরাপত্তা) |
| **Platform** | `.NET 10.0` LTS (Runtime `10.0.15`) | Long-Term Support runtime & self-contained `osx-arm64` compilation |
| **Desktop UI** | Avalonia UI `12.2.0` (`Desktop`, `Fluent2`, `Fonts.Inter`) | Cross-platform native macOS desktop rendering & theme support |
| **UI Markup** | XAML (`.axaml`, `x:DataType` compiled bindings) | Modular Obsidian themes, `Sections/*` stylesheets, `125/125` accessible buttons across `50` `.axaml` files |
| **MVVM** | `CommunityToolkit.Mvvm` `8.4.2` | `ObservableObject`, `RelayCommand`, `AsyncRelayCommand` |
| **DI Container** | `Microsoft.Extensions.DependencyInjection` `10.0.15` | Composition root (`Singleton` services/shell, `Transient` pages) + async non-blocking startup |
| **ORM & Database** | EF Core `10.0.15` (`Sqlite` + `Design`) + SQLite (`WAL` + `ForeignKeys=True`) | Relational persistence across `8` tables, `4` additive migrations & WAL-safe online `BackupDatabase` snapshots |
| **Testing & CI** | `xunit.v3` `3.2.2` + `Avalonia.Headless.XUnit` `12.2.0` + GitHub Actions | `88` passing tests (`0` failures) across GitHub `macos-latest` CI & Skia headless pixel suites |

---

## Architecture (সিস্টেম আর্কিটেকচার)

CampusMate follows strict **4-Layer MVVM** separation (`Views -> ViewModels -> Services -> Data / Models`): UI markup never touches SQLite, domain math lives in static calculators (`AttendanceCalculator`, `AcademicDeadlinesCalculator`, `ProductivityCalculator`), offline authentication uses salted `PBKDF2-SHA256` (`PasswordHasher` + `AuthService`), and `BaseViewModel.OnNavigatedFrom()` cleans up event subscriptions & secrets without leaking memory.

```mermaid
flowchart LR
    Views["Views (AXAML + AuthView + Compiled Bindings)"] --> VMs["ViewModels (State, Commands & OnNavigatedFrom)"]
    VMs --> Services["Services (Auth, WAL Backup, GlobalSearch, Preferences & Calculators)"]
    Services --> SQLite[("SQLite DB + .prefs.json (~Library/Application Support/CampusMate/)")]
```

---

## Project Structure (ফোল্ডার কাঠামো)

*(মূল অ্যাপ `CampusMate/`, ৮৮টি টেস্টের `১৮টি` টেস্ট সুইট `CampusMate.Tests/`, CI/Release ওয়ার্কফ্লো `.github/`, ডকুমেন্টেশন `docs/` এবং macOS রিলিজ স্ক্রিপ্ট `scripts/` আলাদা রাখা হয়েছে।)*

```text
CampusMate/
├── .github/
│   ├── workflows/                    # ci.yml (Docs/Build/88 Tests/Package) & release.yml (Tag Release)
│   ├── ISSUE_TEMPLATE/               # Structured GitHub Bug Report & Feature Request forms
│   └── PULL_REQUEST_TEMPLATE.md      # Contributor verification checklist
├── CampusMate.sln
├── LICENSE                           # MIT License
├── CONTRIBUTING.md                   # Coding, formatting, MVVM & testing guidelines
├── SECURITY.md                       # Offline threat model, cryptography & disclosure policy
├── README.md
├── .gitignore
├── scripts/
│   └── package-macos.sh              # Publishes self-contained osx-arm64 .app + .zip + .dmg
├── CampusMate/                       # Main Avalonia desktop app (v1.0.0)
│   ├── CampusMate.csproj             # net10.0, Version 1.0.0, RuntimeIdentifiers osx-arm64
│   ├── Program.cs / App.axaml(.cs)   # Entry point, Composition Root & async non-blocking DB startup
│   ├── Assets/                       # Branded CampusMate.icns, campusmate.ico & Titanium Obsidian brand-mark.png
│   ├── Data/                         # DbContext, 8 Entity Configs, 4 Migrations, Error Translator
│   ├── Infrastructure/               # ServiceRegistration, ViewLocator, TopLevelResolver, IconResourceConverter
│   ├── Models/                       # Entities, AuthModels, DatabaseBackupModels, GlobalSearchModels, Enums, DTOs
│   ├── Services/                     # Auth, GlobalSearch, WAL Backup/Restore, Preferences, Calculators & Partial Validators
│   ├── Styles/                       # Tokens.axaml, Themes/ObsidianLight & ObsidianDark, Icons.axaml, AppStyles.axaml + Sections/*.axaml
│   ├── ViewModels/                   # BaseViewModel, PageViewModelBase, AuthViewModel, MainViewModel, 10 Pages
│   └── Views/                        # MainWindow (+ Search Overlay & Splash), AuthView, Reusable UI Kit, 10 Page Views
├── CampusMate.Tests/                 # 18 test suites (88 passing automated tests)
├── docs/                             # Bilingual docs (README.md, phase-01..10/, reference/, audit/, screenshots/)
└── releases/                         # Git-ignored local macOS .app, .zip & .dmg release artifacts
```

---

## Prerequisites (পূর্বশর্ত)

- **Running Prebuilt App (`CampusMate.app`):** Apple Silicon Mac (`M1/M2/M3/M4`), macOS `12.0`+. No `.NET SDK` required! *(Prebuilt `.app` চালাতে আলাদা `.NET` ইনস্টল করতে হবে না।)*
- **Building from Source / Running Tests:** [.NET 10.0 SDK (LTS)](https://dotnet.microsoft.com/en-us/download/dotnet/10.0), macOS Command Line Tools (`codesign`, `hdiutil`, `sips`, `iconutil`) for bundling.

---

## Setup Instructions & Running Commands (সেটআপ, রান ও টেস্ট)

```bash
git clone https://github.com/ta-syn/CampusMate.git
cd CampusMate

# 1. Restore NuGet packages & verify formatting
dotnet restore CampusMate.sln
dotnet format CampusMate.sln --verify-no-changes

# 2. Build Debug & run all 88 automated tests (isolated temp SQLite, zero production impact)
dotnet build CampusMate.sln --no-restore
dotnet test CampusMate.sln --no-build

# 3. Launch CampusMate desktop app from source
dotnet run --project CampusMate/CampusMate.csproj
```

---

## Release Build & macOS Packaging (রিলিজ বিল্ড ও প্যাকেজিং)

```bash
./scripts/package-macos.sh
```

Publishes a self-contained single-file `osx-arm64` binary and builds verified artifacts inside `releases/` (git-ignored) — prebuilt installers are published automatically under [**GitHub Releases**](https://github.com/ta-syn/CampusMate/releases):
- `CampusMate.app` (`117 MB`, ad-hoc signed, `codesign --verify --deep --strict` valid)
- `CampusMate-1.0.0-osx-arm64.zip` (`46 MB`, `unzip -tqq` clean)
- `CampusMate-1.0.0-osx-arm64.dmg` (`46 MB`, `hdiutil verify` VALID)

*(Prebuilt অ্যাপ প্রথমবার চালু করতে Finder-এ Right-click -> Open ব্যবহার করুন — বিস্তারিত দেখুন [`docs/phase-10/10_INSTALLATION_GUIDE.md`](docs/phase-10/10_INSTALLATION_GUIDE.md)।)*

---

## Database & Backup (ডাটাবেস ও ব্যাকআপ)

- **Location (অবস্থান):** `~/Library/Application Support/CampusMate/campusmate.db` (plus `campusmate.db.prefs.json` for saved theme preferences)
- **Initialization & Safety:** `DatabaseInitializer` runs `MigrateAsync()` cleanly (`InitialCreate`, `AddNotePinning`, `AddStudentAuthentication`, `AddStudentAvatar`) off the UI thread (`InitializeDesktopShellAsync`) with zero `EnsureDeleted()` calls, `ForeignKeys=True`, and `PRAGMA journal_mode=WAL;`.
- **In-App WAL Backup & Verified Restore (`Settings`):** Click **Export Backup...** inside **Settings -> Data Storage, Backup & Restore** anytime to save an online WAL-consistent `.db` copy, or **Restore Backup...** (header/integrity/schema verified + automatic rollback snapshot + post-restore lock).
- **Optional CLI Backup (`Cmd + Q` দিয়ে অ্যাপ বন্ধ করে চালান):**
  ```bash
  sqlite3 "$HOME/Library/Application Support/CampusMate/campusmate.db" ".backup '$HOME/Desktop/campusmate-backup.db'"
  ```

---

## Key Documentation — Bilingual Guides (`docs/`)

| Document | Purpose (English + বাংলা বিবরণ) |
|---|---|
| [`docs/README.md`](docs/README.md) | **Master Documentation Hub** — Browse all `128` guides under `docs/` (`phase-01..10/`, `reference/`, `audit/`, `screenshots/`) |
| [`docs/audit/ULTIMATE_FINAL_EVALUATION_AND_SCORE_REPORT.md`](docs/audit/ULTIMATE_FINAL_EVALUATION_AND_SCORE_REPORT.md) | **Final Engineering Audit, Honest 18-Category Evaluation & Score (`9.6 / 10`)** |
| [`docs/phase-10/10_FINAL_PROJECT_OVERVIEW.md`](docs/phase-10/10_FINAL_PROJECT_OVERVIEW.md) | Executive summary across Phases 01–10 (পূর্ণ প্রজেক্ট পরিচিতি) |
| [`docs/phase-10/10_SYSTEM_ARCHITECTURE.md`](docs/phase-10/10_SYSTEM_ARCHITECTURE.md) | 4-layer MVVM diagram, DI lifetimes & lifecycle hooks |
| [`docs/phase-10/10_TECHNOLOGY_STACK.md`](docs/phase-10/10_TECHNOLOGY_STACK.md) | Verified package versions & selection rationale |
| [`docs/phase-10/10_COMPLETE_FEATURE_GUIDE.md`](docs/phase-10/10_COMPLETE_FEATURE_GUIDE.md) | Feature inventory across Auth, Global Search, Theme & all 10 modules |
| [`docs/phase-10/10_GLOBAL_SEARCH_GUIDE.md`](docs/phase-10/10_GLOBAL_SEARCH_GUIDE.md) | Complete code walkthrough & Fluent2 focus-styling fix for 7-table Header Global Search |
| [`docs/phase-10/10_DATABASE_GUIDE.md`](docs/phase-10/10_DATABASE_GUIDE.md) | 8-table schema, ER relationships, `Restrict`/`SetNull` & 4 migrations |
| [`docs/phase-10/10_BACKUP_AND_DATA_SAFETY.md`](docs/phase-10/10_BACKUP_AND_DATA_SAFETY.md) | Safe in-app & manual SQLite backup + validated restore procedures |
| [`docs/phase-10/10_FINAL_TEST_REPORT.md`](docs/phase-10/10_FINAL_TEST_REPORT.md) | Full build, `88`-test suite, security & Launch 1/2 evidence |
| [`docs/phase-10/10_FINAL_QA_REPORT.md`](docs/phase-10/10_FINAL_QA_REPORT.md) | Consolidated `BUG-01`–`BUG-12` fixes & QA ledger |
| [`docs/phase-10/10_USER_MANUAL.md`](docs/phase-10/10_USER_MANUAL.md) | End-user step-by-step usage guide (শিক্ষার্থীদের ব্যবহারবিধি) |
| [`docs/phase-10/10_INSTALLATION_GUIDE.md`](docs/phase-10/10_INSTALLATION_GUIDE.md) | Beginner macOS DMG/ZIP installation & Gatekeeper guide |
| [`docs/phase-10/10_RELEASE_AND_PACKAGING.md`](docs/phase-10/10_RELEASE_AND_PACKAGING.md) | `osx-arm64` packaging steps, SHA-256 checksums & signing |
| [`docs/phase-10/10_TROUBLESHOOTING.md`](docs/phase-10/10_TROUBLESHOOTING.md) | Solutions for common macOS, Auth, DB, build & UI issues |
| [`docs/phase-10/10_KNOWN_LIMITATIONS.md`](docs/phase-10/10_KNOWN_LIMITATIONS.md) | Honest disclosure of current boundaries (সীমাবদ্ধতাসমূহ) |
| [`docs/phase-10/10_VIVA_PREPARATION.md`](docs/phase-10/10_VIVA_PREPARATION.md) | **`220` Viva Q&As, practical coding problems & debugging scenarios** |
| [`docs/phase-10/10_FINAL_PROJECT_REPORT.md`](docs/phase-10/10_FINAL_PROJECT_REPORT.md) | 20-section academic report template + 16-step live demo script |
| [`docs/phase-09/09_MANUAL_TEST_CHECKLIST.md`](docs/phase-09/09_MANUAL_TEST_CHECKLIST.md) | Hands-on desktop window test checklist |
| [`docs/reference/ARCHITECTURE_DECISIONS.md`](docs/reference/ARCHITECTURE_DECISIONS.md) | Complete ADR log (`ADR-01`–`ADR-23`) |
| [`docs/reference/PROJECT_STRUCTURE.md`](docs/reference/PROJECT_STRUCTURE.md) | Exact workspace directory & file map |

---

## Limitations (সীমাবদ্ধতাসমূহ)

- Built & verified strictly on **macOS Apple Silicon (`osx-arm64`)** — no Windows `.exe` built or tested here. *(শুধু Apple Silicon Mac-এ বিল্ড ও পরীক্ষিত; Windows `.exe` এখনো তৈরি করা হয়নি।)*
- Bundled `.app` carries local **ad-hoc** signing (`codesign --sign -`), not Apple Developer ID notarization (**Right-click -> Open** required on first launch on another Mac). *(অন্য ম্যাক-এ প্রথমবার চালু করতে `Right-click -> Open` ব্যবহার করতে হবে।)*
- `CampusMate` protects a single local offline account per SQLite database (`PBKDF2-SHA256`, with in-Settings **Change Password**, zero cloud Forgot-Password email reset). *(একক অফলাইন অ্যাকাউন্ট, ইন-অ্যাপ পাসওয়ার্ড পরিবর্তন, `Cmd+K` গ্লোবাল সার্চ ও Obsidian Light/Dark/System থিম সিঙ্ক এখন সক্রিয়ভাবে কাজ করে।)*
- Interactive manual GUI mouse click-through and live VoiceOver narration remain pending hands-on user execution ([`09_MANUAL_TEST_CHECKLIST.md`](docs/phase-09/09_MANUAL_TEST_CHECKLIST.md)). *(অ্যাপের ভেতর থেকেই এখন ব্যাকআপ/রিস্টোর, পাসওয়ার্ড বদল ও কীবোর্ড শর্টকাট কাজ করে; কেবল নিজ হাতে মাউসে ক্লিক করে এবং VoiceOver চালিয়ে একবার পরীক্ষা করা বাকি আছে।)*

---

## Contributing, Security & License

- **Contributing:** See [CONTRIBUTING.md](CONTRIBUTING.md) before opening pull requests.
- **Security Policy:** See [SECURITY.md](SECURITY.md) for offline security guarantees and responsible reporting.
- **License:** Released cleanly under the [MIT License](LICENSE). Built with **Avalonia UI**, **CommunityToolkit.Mvvm**, **Microsoft.EntityFrameworkCore.Sqlite**, **Microsoft.Extensions.DependencyInjection**, **SQLite**, **SkiaSharp**, and **xUnit v3**.
