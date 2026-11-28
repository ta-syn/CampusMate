# CampusMate — Student Life Manager (`v1.0.0`)

## Project Overview (প্রজেক্ট পরিচিতি)

**CampusMate** is an offline-first desktop application built with **C#**, **.NET 10.0 LTS**, **Avalonia UI (`12.2.0`)**, **MVVM**, **Entity Framework Core (`10.0.15`)**, and **SQLite** for **macOS (Apple Silicon `osx-arm64`)**.

**বাংলা সারাংশ:**  
**CampusMate** হলো বিশ্ববিদ্যালয়ের শিক্ষার্থীদের দৈনন্দিন একাডেমিক জীবন গুছিয়ে রাখার জন্য তৈরি একটি সম্পূর্ণ **অফলাইন ডেস্কটপ অ্যাপ্লিকেশন**। ইন্টারনেট বা ক্লাউড অ্যাকাউন্ট ছাড়াই এটি স্টুডেন্ট প্রোফাইল, কোর্স, ক্লাস রুটিন, অ্যাটেনডেন্স, অ্যাসাইনমেন্ট, পরীক্ষা, স্টাডি নোটস এবং স্টাডি প্ল্যানার — এই সবকিছুকে এক জায়গায় নিরাপদ লোকাল **SQLite ডাটাবেসে** সংরক্ষণ করে।

- **Main Purpose (মূল উদ্দেশ্য):** Unifies student profile records, enrolled courses, conflict-checked weekly timetables, weighted attendance percentages, dynamic assignment deadlines, exam countdowns, study notes, and weekly study goals in one workspace.
- **Target Users (কার জন্য তৈরি):** University and college students learning `.NET` or needing a reliable, zero-subscription offline academic planner.
- **Key Benefits (প্রধান সুবিধা):**
  - Zero internet dependency — 100% local SQLite persistence (`WAL` mode + `ForeignKeys=True`) with salted **PBKDF2-SHA256** (`100,000` iterations) offline student authentication.
  - Standalone self-contained macOS `.app` bundle (`v1.0.0`) needing no separate `.NET` runtime installation.
  - Strict relational safety (`DeleteBehavior.Restrict` protects courses with academic records; `DeleteBehavior.SetNull` preserves course notes cleanly).
  - **UI & Design System (`Obsidian` Minimalist Black / Graphite / Silver):** Clean 4-layer MVVM desktop architecture with modular Light (`#F7F7F8` / `#18181B`) & Dark (`#09090B` / `#E4E4E7`) Obsidian themes (`ObsidianLight.axaml` & `ObsidianDark.axaml`), live **OS System (`Auto`) theme synchronization** (`ThemeService` + `PlatformSettings`), zero-flash startup initialization, crisp `1px` borders, `150ms` button hover transitions, `2px FocusRing`, `Geist`/`Inter` typography hierarchy, and **English + বাংলা** step-by-step docs.

---

## Visual Previews (Avalonia Headless Skia Captures / অ্যাপের বাস্তব স্ক্রিনশট)

![CampusMate Offline Registration Light Theme](docs/screenshots/auth-register-light.png)
![CampusMate Offline Login Dark Theme](docs/screenshots/auth-login-dark.png)
![CampusMate Dashboard Light Theme](docs/screenshots/dashboard-light.png)
![CampusMate Dashboard Dark Theme](docs/screenshots/dashboard-dark.png)
![CampusMate Global Search Dark Theme](docs/screenshots/global-search-dark.png)
![CampusMate Courses Dark Theme](docs/screenshots/courses-dark.png)
![CampusMate Notes Light Theme](docs/screenshots/notes-light.png)
![CampusMate Study Planner Dark Theme](docs/screenshots/study-planner-dark.png)
![CampusMate Settings Dark Theme](docs/screenshots/settings-patterns-dark.png)

---

## Features — All Core & Security Modules (মডিউলসমূহ)

- **Offline Registration, Login & Sign Out (`AuthView` / `AuthService`):** First-time offline student registration (`PasswordHasher`: `16`-byte salt + `100,000`-iteration `PBKDF2-SHA256` + fixed-time comparison) with hardened anti-dummy rules (rejecting `"11"`, `"111111"`, `"---"`, and single-character/digits-only passwords; requiring letters + numbers for `6+` char passwords and Bangla Unicode combining mark support), Student ID or Email Sign In, seamless password setup upgrade for legacy passwordless profiles without losing existing coursework, sidebar Sign Out / Lock button, and persistent Light/Dark startup theme toggle. *(প্রথমবার অফলাইনে সঠিক তথ্য ও পাসওয়ার্ড দিয়ে সুরক্ষিত অ্যাকাউন্ট খোলা, লগআউট/লক এবং সেভ করা থিম নিয়ে অ্যাপ চালু হয়।)*
- **Real-Time Header Global Search (`GlobalSearchService` + `AppHeader` + `MainWindow`):** Live debounced cross-module SQLite search (`Cmd+K` / `Ctrl+K` shortcut) from the top header bar across all **7** academic & productivity tables (`Courses`, `ClassSchedules`, `Attendances`, `Assignments`, `Exams`, `Notes`, `StudyTasks`), wildcard-escaped & Bengali UTF-8 safe (`BUG-04`), showing balanced results with semantic badges and one-click navigation directly into the matching module (`Esc`, backdrop, or `×` closes; `Logout` clears search state). *(হেডার থেকে `Cmd+K` / `Ctrl+K` বা ক্লিক করে কোর্স, রুটিন, অ্যাটেনডেন্স, অ্যাসাইনমেন্ট, পরীক্ষা, নোট ও স্টাডি টাস্ক রিয়েল-টাইম সার্চ করে সরাসরি সেই পেজে যাওয়া যায়।)*
1. **Dashboard (`DashboardView`):** Live 8 SQLite KPI cards, Urgent Deadline & Exam alerts (`Overdue`, `Due Today`, `Due Tomorrow`), Today's classes & study tasks, Attendance progress bars, Recent Notes, empty states (`"N/A"` on `0`), and manual refresh. *(ড্যাশবোর্ডে সব ৮টি মডিউলের রিয়েল-টাইম হিসাব সরাসরি SQLite থেকে দেখানো হয়, কোনো নকল স্ট্যাটিস্টিক্স নেই।)*
2. **Student Profile (`ProfileView`):** Single active authenticated student profile View / Update / Delete (preserving `PasswordHash`/`PasswordSalt`), offline device profile picture upload/remove inside Edit Mode (`AvatarData BLOB`, resized PNG <= `256px`, synced live to the sidebar footer via `StudentAvatar`), unique `StudentId` & `Email` validation, confirmation modal before deletion (`Logout()` returns to Registration). *(একজন শিক্ষার্থীর একক প্রোফাইল দেখা, এডিট মোড থেকে ডিভাইসের ছবি আপলোড/রিমুভ ও প্রোফাইল ডিলিট করা যায়।)*
3. **Course Management (`CoursesView`):** Full CRUD, unique case-insensitive `CourseCode`, credit bounds (`0.5–10`), wildcard-escaped SQLite `LIKE` search, credit filters, 4 sort options, safe FK delete guards. *(কোর্স যোগ, খোঁজা, ফিল্টার, সর্ট এবং নিরাপদ ডিলিট সুবিধা।)*
4. **Class Routine (`RoutineView`):** Weekly timetable grouped Saturday–Friday chronologically (`TimeOnly`), Today's running/upcoming/completed indicators, `EndTime > StartTime` check, interval conflict detection (`newStart < existingEnd && newEnd > existingStart`) permitting back-to-back slots. *(একই দিনে ওভারল্যাপিং ক্লাস স্লট স্বয়ংক্রিয়ভাবে আটকে দেয়।)*
5. **Attendance (`AttendanceView`):** `Present`, `Absent`, and `Late` logging, auto-detection of existing `(CourseId, ClassDate)` into Update mode, filters/search, weighted overall & course-wise formula `(Present / (Present + Absent + Late)) * 100` (`N/A` on zero classes). *(Late গণনায় মোট ক্লাসে থাকে কিন্তু উপস্থিতিতে নয়, আর সব কোর্সের Weighted হিসাব দেখায়।)*
6. **Assignments (`AssignmentsView`):** Full CRUD, `Pending`/`InProgress`/`Submitted` workflow states, dynamic local-calendar `Overdue` derivation excluding submitted tasks, quick Submit toggle, priorities, filters & details drawer. *(সাবমিট না করা অতীত ডেডলাইন স্বয়ংক্রিয়ভাবে Overdue দেখায়।)*
7. **Exams (`ExamsView`):** Full CRUD across 7 categories (`Quiz`, `ClassTest`, `Midterm`, `Final`, `Practical`, `Presentation`, `Other`), chronological Upcoming vs Completed split without fabricated grades, calendar countdowns. *(পরীক্ষার দিন গণনা ও পূর্বের পরীক্ষা আলাদা তালিকায় দেখায়।)*
8. **Notes (`NotesView`):** Full CRUD for optional course-linked (`SetNull` preserves notes if empty course deletes) or standalone notes, SQLite `IsPinned` pinning, inline Reader, wildcard-escaped `Title/Content` search, 5 sorts, dirty-edit discard confirmation. *(গুরুত্বপূর্ণ নোট পিন করা, এডিটর বাতিলের আগে সতর্কতা এবং কোর্স ছাড়াও নোট রাখা যায়।)*
9. **Study Planner (`StudyPlannerView`):** Full CRUD (`StudyTask`), nullable target dates, instant Complete/Reopen toggling, dynamic `Overdue`/`Pending`/`Completed`, Daily (`Today`, `Overdue`, `Upcoming`) + Monday–Sunday Weekly board across month/year boundaries with `Left`/`Right`/`Home`/`End` keyboard navigation, zero-safe completion `%` (`N/A` on `0`). *(সোম–রবিবার সাপ্তাহিক বোর্ড ও কীবোর্ড নেভিগেশনসহ দৈনিক টাস্ক ট্র্যাক করে।)*
10. **Settings (`SettingsView`):** Persistent Obsidian Light / Dark / System (`Auto`) live OS-synced theme switching (`campusmate.db.prefs.json`), inline **Change Password** form (`PBKDF2-SHA256`), one-click **WAL-safe SQLite Backup & Verified Restore** (`Export Backup...` / `Restore Backup...`), displayed version (`1.0.0`), target runtime metadata, live per-user SQLite & preferences path + WAL/FK integrity status table, and private per-Mac isolation info. *(স্থায়ী অবসিডিয়ান থিম বদল, সেটিংস থেকেই পাসওয়ার্ড পরিবর্তন, WAL-নিরাপদ ডাটাবেস ব্যাকআপ/রিস্টোর, ভার্সন `1.0.0`, এবং আপনার Mac-এর ডাটাবেস তথ্য দেখায়।)*

---

## Technology Stack (ব্যবহৃত প্রযুক্তি ও সংস্করণ)

| Layer | Technology & Verified Version | Role in CampusMate (বাংলা ও ইংরেজি ব্যাখ্যা) |
|---|---|---|
| **Language** | C# (`<Nullable>enable</Nullable>`) | Strongly-typed models, partial validators, calculators & ViewModels (কম্পাইল-টাইম নাল নিরাপত্তা) |
| **Platform** | `.NET 10.0` LTS (SDK `10.0.404` / Runtime `10.0.15`) | Long-Term Support runtime & self-contained `osx-arm64` compilation (Mac-এ নেটিভ পারফরম্যান্স) |
| **Desktop UI** | Avalonia UI `12.2.0` (`Desktop`, `Fluent2`, `Fonts.Inter`) | Cross-platform desktop rendering where WPF cannot run on macOS (নেটিভ Mac UI ও থিম সাপোর্ট) |
| **UI Markup** | XAML (`.axaml`, `x:DataType` compiled bindings) | Modular Obsidian Light/Dark/System themes, `Sections/*` stylesheets, `125/125` accessible buttons across `50` `.axaml` files |
| **MVVM** | `CommunityToolkit.Mvvm` `8.4.2` | `ObservableObject`, `RelayCommand`, `AsyncRelayCommand` |
| **DI Container** | `Microsoft.Extensions.DependencyInjection` `10.0.15` | Composition root (`Singleton` services/shell, `Transient` pages) + async non-blocking startup (`InitializeDesktopShellAsync`) |
| **ORM & Database** | EF Core `10.0.15` (`Sqlite` + `Design`) + SQLite (`WAL` + `ForeignKeys=True`) | Relational persistence across `8` tables, `4` additive migrations & WAL-safe online `BackupDatabase` snapshots |
| **Testing** | `xunit.v3` `3.2.2` + `Avalonia.Headless.XUnit` `12.2.0` | `88` passing Unit, SQLite Integration, Auth/Change-Password/Backup/Prefs, Avatar, Global Search (`Cmd+K`), Skia UI, Obsidian Contrast/Hover, Keyboard Nav, GC Leak, E2E & Perf tests |

---

## Architecture (সিস্টেম আর্কিটেকচার)

CampusMate follows strict **4-Layer MVVM** separation (`Views -> ViewModels -> Services -> Data / Models`): UI markup never touches SQLite, domain math lives in static calculators (`AttendanceCalculator`, `AcademicDeadlinesCalculator`, `ProductivityCalculator`), offline authentication uses salted `PBKDF2-SHA256` (`PasswordHasher` + `AuthService`), and `BaseViewModel.OnNavigatedFrom()` cleans up event subscriptions & cancellation tokens without leaking memory.  
*(বাংলা ব্যাখ্যা: অ্যাপের ৪টি স্তর সম্পূর্ণ আলাদা—AXAML ভিউ কখনোই সরাসরি ডাটাবেসে SQL চালায় না, সমস্ত গণনা পিউর ক্যালকুলেটর ক্লাসে থাকে, পাসওয়ার্ড `PBKDF2-SHA256` দিয়ে হ্যাশ হয় এবং পেজ ছাড়ামাত্র মেমোরি ও ইভেন্ট পরিষ্কার হয়।)*

```mermaid
flowchart LR
    Views["Views (AXAML + AuthView + Compiled Bindings)"] --> VMs["ViewModels (State, Commands & OnNavigatedFrom)"]
    VMs --> Services["Services (Auth, Preferences, Business Rules & IDbContextFactory)"]
    Services --> SQLite[("SQLite DB + .prefs.json (~Library/Application Support/CampusMate/)")]
```

---

## Project Structure (ফোল্ডার কাঠামো)

*(মূল অ্যাপ `CampusMate/`, ৮৮টি টেস্টের `১৮টি` টেস্ট সুইট `CampusMate.Tests/`, ডকুমেন্টেশন `docs/` এবং macOS রিলিজ স্ক্রিপ্ট `scripts/` আলাদা রাখা হয়েছে।)*

```text
CampusMate/
├── CampusMate.sln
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
│   ├── Services/                     # Auth, GlobalSearch, WAL Backup/Restore, Preferences, Calculators, Partial Validators & Domain Services
│   ├── Styles/                       # Tokens.axaml, Themes/ObsidianLight & ObsidianDark, Icons.axaml, AppStyles.axaml + Sections/*.axaml
│   ├── ViewModels/                   # BaseViewModel, PageViewModelBase, AuthViewModel, MainViewModel, 10 Pages
│   └── Views/                        # MainWindow (+ Search Overlay & Splash), AuthView, Reusable UI Kit, 10 Page Views
├── CampusMate.Tests/                 # 18 test suites (88 passing automated tests)
├── docs/                             # Organized bilingual docs (README.md, phase-01..10/, reference/, audit/, screenshots/)
└── releases/                         # Git-ignored macOS .app, .zip & .dmg release artifacts
```

---

## Prerequisites (পূর্বশর্ত)

- **Running Prebuilt App (`CampusMate.app`):** Apple Silicon Mac (`M1/M2/M3/M4`), macOS `12.0`+ (verified on macOS `27.2.1`). No `.NET SDK` required! *(Prebuilt `.app` চালাতে আলাদা `.NET` ইনস্টল করতে হবে না।)*
- **Building from Source / Running Tests:** [.NET 10.0 SDK (LTS)](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) (`arm64`), macOS Command Line Tools (`codesign`, `hdiutil`, `sips`, `iconutil`).

---

## Setup Instructions & Running Commands (সেটআপ, রান ও টেস্ট)

*(বাংলা নির্দেশনা: নিচের কমান্ডগুলো প্রজেক্টের মূল ফোল্ডার থেকে চালালে ফরম্যাটিং যাচাই, ডিবাগ বিল্ড, ৮৮টি অটোমেটেড টেস্ট এবং ডেস্কটপ অ্যাপ চালু হবে।)*

```bash
cd /Users/nishan/CampusMate

# 1. Restore NuGet packages & check formatting
dotnet restore CampusMate.sln
dotnet format CampusMate.sln --verify-no-changes

# 2. Build Debug & run all 88 automated tests (isolated temp SQLite, zero production impact)
dotnet build CampusMate.sln --no-restore
dotnet test CampusMate.sln --no-build

# 3. Launch CampusMate desktop app from source
dotnet run --project /Users/nishan/CampusMate/CampusMate/CampusMate.csproj
```

---

## Release Build & macOS Packaging (রিলিজ বিল্ড ও প্যাকেজিং)

```bash
cd /Users/nishan/CampusMate
./scripts/package-macos.sh
```

Publishes a self-contained single-file `osx-arm64` binary and builds verified artifacts inside `releases/` (git-ignored):
- `releases/CampusMate.app` (`117 MB`, ad-hoc signed, `codesign --verify --deep --strict` valid)
- `releases/CampusMate-1.0.0-osx-arm64.zip` (`46 MB`, `unzip -tqq` clean)
- `releases/CampusMate-1.0.0-osx-arm64.dmg` (`46 MB`, `hdiutil verify` VALID)

*(Prebuilt অ্যাপ চালু করতে Finder-এ Right-click -> Open ব্যবহার করুন — বিস্তারিত দেখুন [`docs/phase-10/10_INSTALLATION_GUIDE.md`](docs/phase-10/10_INSTALLATION_GUIDE.md)।)*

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
| [`docs/README.md`](docs/README.md) | **Master Documentation Hub** — Start here to browse `phase-01..10/`, `reference/` & `screenshots/` |
| [`docs/phase-10/10_FINAL_PROJECT_OVERVIEW.md`](docs/phase-10/10_FINAL_PROJECT_OVERVIEW.md) | Executive summary across Phases 01–10 (পূর্ণ প্রজেক্ট পরিচিতি) |
| [`docs/phase-10/10_SYSTEM_ARCHITECTURE.md`](docs/phase-10/10_SYSTEM_ARCHITECTURE.md) | 4-layer MVVM diagram, DI lifetimes & lifecycle hooks |
| [`docs/phase-10/10_TECHNOLOGY_STACK.md`](docs/phase-10/10_TECHNOLOGY_STACK.md) | Verified package versions & selection rationale |
| [`docs/phase-10/10_COMPLETE_FEATURE_GUIDE.md`](docs/phase-10/10_COMPLETE_FEATURE_GUIDE.md) | Feature inventory across Auth, Global Search, Theme & all 10 modules |
| [`docs/phase-10/10_GLOBAL_SEARCH_GUIDE.md`](docs/phase-10/10_GLOBAL_SEARCH_GUIDE.md) | Complete code walkthrough & Fluent2 focus-styling fix for 7-table Header Global Search |
| [`docs/phase-10/10_DATABASE_GUIDE.md`](docs/phase-10/10_DATABASE_GUIDE.md) | 8-table schema, ER relationships, `Restrict`/`SetNull` & 4 migrations |
| [`docs/phase-10/10_BUILD_AND_RUN_GUIDE.md`](docs/phase-10/10_BUILD_AND_RUN_GUIDE.md) | Exact Debug, Test, EF & Release terminal commands |
| [`docs/phase-10/10_RELEASE_AND_PACKAGING.md`](docs/phase-10/10_RELEASE_AND_PACKAGING.md) | `osx-arm64` packaging steps, SHA-256 checksums & signing |
| [`docs/phase-10/10_INSTALLATION_GUIDE.md`](docs/phase-10/10_INSTALLATION_GUIDE.md) | Beginner macOS DMG/ZIP installation & Gatekeeper guide |
| [`docs/phase-10/10_USER_MANUAL.md`](docs/phase-10/10_USER_MANUAL.md) | End-user step-by-step usage guide (শিক্ষার্থীদের ব্যবহারবিধি) |
| [`docs/phase-10/10_TROUBLESHOOTING.md`](docs/phase-10/10_TROUBLESHOOTING.md) | Solutions for common macOS, Auth, DB, build & UI issues |
| [`docs/phase-10/10_BACKUP_AND_DATA_SAFETY.md`](docs/phase-10/10_BACKUP_AND_DATA_SAFETY.md) | Safe in-app & manual SQLite backup + validated restore procedures |
| [`docs/phase-10/10_FINAL_TEST_REPORT.md`](docs/phase-10/10_FINAL_TEST_REPORT.md) | Full build, `88`-test suite, security & Launch 1/2 evidence |
| [`docs/audit/ULTIMATE_FINAL_EVALUATION_AND_SCORE_REPORT.md`](docs/audit/ULTIMATE_FINAL_EVALUATION_AND_SCORE_REPORT.md) | **Complete Project-Wide Engineering Audit, Honest 18-Category Evaluation & Score Report** |
| [`docs/phase-10/10_FINAL_QA_REPORT.md`](docs/phase-10/10_FINAL_QA_REPORT.md) | Consolidated `BUG-01`–`BUG-12` fixes & QA ledger |
| [`docs/phase-10/10_KNOWN_LIMITATIONS.md`](docs/phase-10/10_KNOWN_LIMITATIONS.md) | Honest disclosure of current constraints (সীমাবদ্ধতাসমূহ) |
| [`docs/phase-10/10_CODE_EXPLANATION.md`](docs/phase-10/10_CODE_EXPLANATION.md) | Production code walkthroughs (কোডের বিস্তারিত ব্যাখ্যা) |
| [`docs/phase-10/10_PROJECT_LEARNING_SUMMARY.md`](docs/phase-10/10_PROJECT_LEARNING_SUMMARY.md) | Complete 20-topic C#/OOP/MVVM/SQLite learning guide |
| [`docs/phase-10/10_VIVA_PREPARATION.md`](docs/phase-10/10_VIVA_PREPARATION.md) | **`220` Viva Q&As, practical coding problems & debugging scenarios** |
| [`docs/phase-10/10_UNIVERSITY_SUBMISSION_CHECKLIST.md`](docs/phase-10/10_UNIVERSITY_SUBMISSION_CHECKLIST.md) | Pre-submission checklist separating repo vs professor items |
| [`docs/phase-10/10_FINAL_PROJECT_REPORT.md`](docs/phase-10/10_FINAL_PROJECT_REPORT.md) | 20-section academic report template + 16-step live demo script |
| [`docs/phase-09/09_MANUAL_TEST_CHECKLIST.md`](docs/phase-09/09_MANUAL_TEST_CHECKLIST.md) | Hands-on desktop window test checklist |
| [`docs/reference/ARCHITECTURE_DECISIONS.md`](docs/reference/ARCHITECTURE_DECISIONS.md) | Complete ADR log (`ADR-01`–`ADR-22`) |
| [`docs/reference/PROJECT_STRUCTURE.md`](docs/reference/PROJECT_STRUCTURE.md) | Exact workspace directory & file map |
| [`docs/reference/LEARNING_NOTES.md`](docs/reference/LEARNING_NOTES.md) | Index of all Phase 01–10 bilingual study guides |

---

## Limitations (সীমাবদ্ধতাসমূহ)

- Built & verified strictly on **macOS Apple Silicon (`osx-arm64`)** — no Windows `.exe` built or tested here. *(শুধু Apple Silicon Mac-এ বিল্ড ও পরীক্ষিত; Windows `.exe` এখনো তৈরি করা হয়নি।)*
- Bundled `.app` carries local **ad-hoc** signing (`codesign --sign -`), not Apple Developer ID notarization (**Right-click -> Open** required on first launch on another Mac). *(অন্য ম্যাক-এ প্রথমবার চালু করতে `Right-click -> Open` ব্যবহার করতে হবে।)*
- `CampusMate` protects a single local offline account per SQLite database (`PBKDF2-SHA256`, with in-Settings **Change Password**, zero cloud Forgot-Password email reset). *(একক অফলাইন অ্যাকাউন্ট, ইন-অ্যাপ পাসওয়ার্ড পরিবর্তন, রিয়েল-টাইম `Cmd+K` হেডার গ্লোবাল সার্চ ও Obsidian Light/Dark/System থিম সিঙ্ক এখন সক্রিয়ভাবে কাজ করে।)*
- Interactive manual GUI mouse click-through and live VoiceOver narration remain pending hands-on user execution ([`09_MANUAL_TEST_CHECKLIST.md`](docs/phase-09/09_MANUAL_TEST_CHECKLIST.md)). *(অ্যাপের ভেতর থেকেই এখন ব্যাকআপ/রিস্টোর, পাসওয়ার্ড বদল ও কীবোর্ড শর্টকাট কাজ করে; কেবল নিজ হাতে মাউসে ক্লিক করে এবং VoiceOver চালিয়ে একবার পরীক্ষা করা বাকি আছে।)*

---

## Credits & Open-Source Dependencies

Built for academic learning on `.NET 10.0 LTS` using open-source libraries: **Avalonia UI**, **CommunityToolkit.Mvvm**, **Microsoft.EntityFrameworkCore.Sqlite**, **Microsoft.Extensions.DependencyInjection**, **SQLite**, **SkiaSharp**, and **xUnit v3**.
