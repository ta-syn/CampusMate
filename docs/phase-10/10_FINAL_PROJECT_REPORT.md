# 10 — Final University Project Report & Live Demo Script (English + বাংলা)

> **ইউনিভার্সিটি প্রজেক্ট রিপোর্ট টেমপ্লেট (সকল ২০টি অধ্যায়) + ১৬-ধাপের লাইভ ডেমো স্ক্রিপ্ট**
> Grounded strictly in verified **CampusMate** code & test outputs (`198 / 198` passing tests, `10` ShareBox themes + **Glassmorphism Studio**) — **zero fabricated numbers or survey claims**. Fill your personal details in Section `1` before printing/PDF export.

---

## Part 1: 20-Section Academic Report Blueprint

### 1. Title Page (শিরোনাম পাতা)
- **Project Title:** CampusMate — Student Life Manager (`v1.5.0`)
- **Platform & Stack:** macOS (`osx-arm64`) & Windows (`win-x64`), C#, `.NET 10.0 LTS`, Avalonia UI `12.2.0`, MVVM (`CommunityToolkit.Mvvm 8.4.2`), EF Core `10.0.15`, **SQLCipher AES-256** (`2.1.11`), AES-256-GCM `.cmvault` sync

### 2. Abstract (সারসংক্ষেপ)
- **English:** CampusMate is a privacy-first, offline cross-platform desktop workspace built in C# and Avalonia UI enforcing 4-layer MVVM architecture (`WorkspacePageViewModelBase`, `EF.CompileAsyncQuery`, true `<components:PagerBar />` SQL pagination) atop live **SQLCipher AES-256** encryption (`10` relational tables, `10` additive migrations, `12` DB `CHECK` constraints, per-workspace `0600` `.dbkey`). Secured with `v2$` `600,000`-iteration `PBKDF2-SHA256`, canonical 5-attempt/30s brute-force lockouts on both Sign In and 24-character Recovery Key resets, `KeepMeSignedIn` local session persistence, AES-256-GCM **`.cmvault` two-pass E2EE Merge Sync (`SyncId` + `SyncTombstone`)**, and SHA-256 verified GitHub updates, it enables students to manage multi-semester courses, AIUB/UGC/US GPA/CGPA, multi-session + `Excused` attendance skip math, Unified Monthly Calendar Grid, 7-day Routine (with `.ics` import/export), Assignments, Exams, Markdown Notes + `#tags` + Flashcards, linked Study Planner with atomic batch actions, Pomodoro Timer HUD, Academic Risk Radar, **10 calibrated ShareBox Light/Dark themes + Glassmorphism Studio** (`8` scenes incl. `Custom Photo` & `OS Desktop Clear / Frost`, Blur/Transparency/Clarity sliders, `ModalSurfaceBrush` contrast floor, **`Fill Screen ↔ Restore Size`**, & Topbar `StudentAvatar`), opt-in AI Copilot, and Multi-Profile workspaces — verified with **`0` warnings** (`latest-recommended` analyzers) and **`198 / 198` passing tests** (`31` suites / `33` test files).
- **বাংলা:** CampusMate হলো C#, .NET 10, Avalonia UI, ৪-স্তরের MVVM ও **SQLCipher AES-256** এনক্রিপ্টেড ডাটাবেস (`১০টি` টেবিল, `১০টি` মাইগ্রেশন) ভিত্তিক macOS ও Windows-এর অফলাইন ডেস্কটপ অ্যাপ। এতে `600k` PBKDF2-SHA256 + লকআউট, `KeepMeSignedIn`, ২৪-অক্ষরের Recovery Key, `.cmvault` E2EE ক্রস-ডিভাইস সিঙ্ক (`SyncId` + `SyncTombstone`), ১০টি ShareBox Light/Dark থিম ও **Glassmorphism Studio** (`Custom Photo`, `OS Desktop Clear / Frost`, Blur/Transparency/Clarity স্লাইডার, `Fill Screen ↔ Restore Size`, টপবার `StudentAvatar`), মাল্টি-সেমিস্টার GPA/CGPA, অ্যাটেনডেন্স স্কিপ-ক্যালকুলেটর, মাসিক ক্যালেন্ডার, Markdown নোটস + ফ্ল্যাশকার্ড, Pomodoro টাইমার, Risk Radar ও `PagerBar` SQL পেজিং রয়েছে — যা **`198 / 198` অটোমেটেড টেস্ট** ও শূন্য বিল্ড ওয়ার্নিংয়ে প্রমাণিত।

### 3. Introduction & Problem Statement (Sections 3–4)
Disconnected timetables, attendance spreadsheets, GPA calculators, sticky notes, and unencrypted student files cause overlapping classes, attendance math errors, orphaned notes, and lost deadlines. CampusMate replaces fragmented workflows with one unified, encrypted desktop platform.

### 5. Project Objectives
1. Enforce strict 4-layer MVVM (`WorkspacePageViewModelBase`, `FilterableQueryCoordinator`, `DatabaseErrorTranslator.ExecuteAsync`).
2. Encrypt local workspaces transparently using **SQLCipher AES-256** (`SqliteCipherHelper` + `FileSecurityHelper` `0600` ACLs) with non-destructive migrations (`10` migrations, `0` `EnsureDeleted()`).
3. Deliver deterministic academic intelligence (AIUB/UGC/US GPA/CGPA, multi-session attendance skip math, dynamic local `Overdue`, Risk Radar) with `"N/A"` honesty on zero denominators.
4. Achieve production verification: `0` warnings under `latest-recommended` analyzers, **`198 / 198` passing tests**, **10 ShareBox Light/Dark themes + Glassmorphism Studio**, and cross-platform macOS + Windows bundles.

### 6. Scope & Honest Boundaries (Sections 6 & 17)
- Verified locally on macOS (`osx-arm64`) and CI-compiled/packaged on Windows (`win-x64`) across **`249` app `.cs`**, **`55` `.axaml` (`231` `<Button>` elements)**, and **`33` test `.cs` files**.
- Explicitly excludes hosted cloud servers, mobile companion apps, background tray daemon, paid Apple/Microsoft signing certificates, and physical Windows desktop / live VoiceOver audio execution on this macOS host ([10_KNOWN_LIMITATIONS.md](./10_KNOWN_LIMITATIONS.md)).

### 7–11. Requirements, Tech Stack, Architecture & 10-Table SQLCipher Schema
- See [10_TECHNOLOGY_STACK.md](./10_TECHNOLOGY_STACK.md), [10_SYSTEM_ARCHITECTURE.md](./10_SYSTEM_ARCHITECTURE.md), [10_DATABASE_GUIDE.md](./10_DATABASE_GUIDE.md), and [DATABASE_SCHEMA.md](../reference/DATABASE_SCHEMA.md) (`10` entities: `Students`, `Semesters`, `Courses`, `ClassSchedules`, `Attendances`, `Assignments`, `Exams`, `Notes`, `StudyTasks`, `SyncTombstones`).

### 12–14. UI/UX, All Modules & Key Implementations
- **10 ShareBox Themes (`Series 22.1–22.10` with Obsidian default) + Glassmorphism Studio** (`8` scenes incl. `Custom Photo` & `OS Desktop Clear / Frost`, Blur/Transparency/Clarity sliders, `ModalSurfaceBrush`, `Fill Screen ↔ Restore Size`, Topbar `StudentAvatar` Profile pill, Prism header toggle & `>` commands) + Light/Dark/System modes, `Cmd+K`/`>` Command Palette (`RecordId` deep-linking & quick theme commands), Monthly Calendar Grid, `4` theme-aware vector charts, `<components:PagerBar />`, dirty-form `TryLeavePage` guards, 4-step `ShowFirstRunChecklist`, atomic batch transactions, `.prefs.json` state, zero-PII `BuildDiagnosticsReportAsync`, and AES-256-GCM `.cmvault` Merge Sync ([10_COMPLETE_FEATURE_GUIDE.md](./10_COMPLETE_FEATURE_GUIDE.md), [THEME_SYSTEM.md](../reference/THEME_SYSTEM.md)).

### 15–16. Testing Methodology & Measured Results
- `dotnet format --verify-no-changes`: **Exit `0`**
- Debug & non-incremental Release builds: **`0 Warning(s), 0 Error(s)`**
- `dotnet test CampusMate.sln -c Debug --no-build --logger "console;verbosity=normal"`: **`Passed: 198, Failed: 0, Skipped: 0, Total: 198`** (`31` suites)
- Docs/UI footprint: **`231` `<Button>` elements across `55` `.axaml` files**, **`135` `.md` docs (`0` failures)** & **`38` Skia PNGs** ([10_FINAL_TEST_REPORT.md](./10_FINAL_TEST_REPORT.md)).

### 18–20. Future Work, Conclusion & References
- **Future Extensions:** Paid Apple Developer ID notarization / Windows Authenticode EV signing certificates, physical Windows hardware QA + VoiceOver/Narrator audio audit, and optional cloud relay/mobile clients if ever desired beyond offline-first scope.
- **Conclusion:** Achieves **`9.7 / 10`** commercial-benchmark readiness ([ULTIMATE_FINAL_EVALUATION_AND_SCORE_REPORT.md](../audit/ULTIMATE_FINAL_EVALUATION_AND_SCORE_REPORT.md)).
- **References:** Microsoft .NET 10.0 LTS, EF Core 10, SQLCipher (`SQLitePCLRaw.bundle_e_sqlcipher`), Avalonia UI `12.2.0`, xUnit v3, OWASP PBKDF2 Guidelines.

---

## Part 2: Live University Demonstration Script (`16` Steps)

| Step | What to Show | Concept Proven |
|---|---|---|
| **01–02** | Launch app (`2s` Obsidian splash -> Register/Sign In -> 24-char **Recovery Key**) & inspect 4-step **First-Run Checklist** | Standalone `.NET 10`, SQLCipher `.dbkey`, `600k` PBKDF2 + Lockouts |
| **03–04** | Switch **Multi-Profile** / upload Avatar (`SKCodec` guard) -> create **Semester** & **Courses** (`0.5–10` or `0` credits) | Multi-profile isolation, `COLLATE NOCASE`, dirty-form `TryLeavePage` |
| **05–06** | Open **Unified Monthly Calendar Grid** + **7-day Routine** (`.ics` + half-open overlap guard) -> **1-Click Attendance** (`Lecture` + `Lab` + `Excused` + Skip Margin) | Multi-session `(CourseId, ClassDate, SessionType)`, Skip Math, `<components:PagerBar />` |
| **07–08** | Add past-due Assignment (`Overdue`) -> **Exams** + **GPA/CGPA Gradebook** (`AIUB`/`UGC`/`US`) | Deterministic domain calculators, `"N/A"` honesty |
| **09–10** | Write **Markdown Note** (`#tag`, Flashcards, Pin) -> **Study Planner** atomic **`Complete Due Today`** + **Pomodoro Timer HUD** | `SetNull` safety, atomic transactions, `Left`/`Right`/`Home`/`End` |
| **11–12** | Open **Dashboard** (**4 charts** + **Risk Radar** 1-click Schedule Block) -> **`Cmd+K` / `>` Command Palette** deep jump | `Task.WhenAll` snapshot, `RecordId` deep-linking |
| **13–14** | Switch **Obsidian Light/Dark/System** -> Settings: **Export/Merge `.cmvault`**, **Compact & Optimize**, **Diagnostics (Zero PII)** | AES-256-GCM `SyncId` + `SyncTombstone`, `VACUUM`, privacy |
| **15–16** | Verify `Restrict` FK protection -> **Sign Out / Lock** & relaunch cleanly | SQLCipher + WAL persistence, zero-flash startup |
