# 10 — Final Project Overview (CampusMate — Phases I–XII + 10-Theme & Glassmorphism System)

> **English + বাংলা দ্বিভাষিক প্রজেক্ট পরিচিতি**
> **CampusMate — Student Life Manager** is an offline-first, cross-platform C# desktop application (`1105976`) built across **Phases I–XII** for **macOS Apple Silicon (`osx-arm64`) & Windows (`win-x64`)** using **.NET `10.0` LTS**, **Avalonia UI `12.2.0`**, **MVVM (`CommunityToolkit.Mvvm 8.4.2`)**, **Entity Framework Core `10.0.15`**, and **SQLCipher AES-256 (`SQLitePCLRaw.bundle_e_sqlcipher 2.1.11`)**.

**বাংলা ব্যাখ্যা (সহজ ভাষায়):**
CampusMate হলো বিশ্ববিদ্যালয়ের শিক্ষার্থীদের জন্য তৈরি একটি পূর্ণাঙ্গ এনক্রিপ্টেড ডেস্কটপ অ্যাপ্লিকেশন। একাডেমিক সেমিস্টার, GPA/CGPA, ক্লাস রুটিন, অ্যাটেনডেন্স ও স্কিপ-ক্যালকুলেশন, অ্যাসাইনমেন্ট, পরীক্ষা, Markdown নোটস + ফ্ল্যাশকার্ড, Pomodoro টাইমার, ক্যালেন্ডার এবং ক্রস-ডিভাইস E2EE `.cmvault` সিঙ্ক — সবকিছুই **১টি নিরাপদ অফলাইন ডেস্কটপ ওয়ার্কস্পেসের** ভেতরে পাওয়া যায়।

---

## 1. Engineering Evolution (Phases 01–10 Foundation -> Phases I–XII Flagship Upgrade)

| Stage | English Milestone Summary | বাংলা সারসংক্ষেপ |
|---|---|---|
| **Phases 01–04** | `.NET 10` + Avalonia `12.2.0` setup, 4-layer MVVM + DI, Obsidian Design System, EF Core SQLite WAL schema & migrations | `.NET 10` + Avalonia সেটআপ, MVVM, Obsidian ডিজাইন ও রিলেশনাল ডাটাবেস |
| **Phases 05–08** | Core Student, Courses, Routine, Attendance, Assignments, Exams, Notes, Study Planner & 8-KPI Dashboard | ১০টি মূল মডিউল, রুটিন কনফ্লিক্ট ও লাইভ ড্যাশবোর্ড |
| **Phases 09–10 (`v1.2.0`)** | `PBKDF2-SHA256` Auth, WAL Backup/Restore, `2s` Splash, GitHub Updater, `RefreshSpinBehavior`, macOS + Windows packaging | অফলাইন লগইন, ব্যাকআপ/রিস্টোর, আপডেট চেকার ও macOS + Windows প্যাকেজিং |
| **Roadmap Phases I–VIII** | Resolved all confirmed UI/data bugs (`B-01..B-15`), `WorkspacePageViewModelBase`, multi-semester `Semester` & AIUB/UGC/US **GPA/CGPA**, multi-session + `Excused` attendance skip math, linked `StudyTask`s, **Monthly Calendar Grid**, **Pomodoro HUD**, **Markdown + `#tags` + Flashcards**, **4 native vector charts**, **`.ics` two-way sync**, **Risk Radar**, opt-in **AI Copilot**, **Multi-Profile workspaces**, & `Cmd+K`/`>` Command Palette | বাগ ফিক্স, মাল্টি-সেমিস্টার, GPA/CGPA, স্কিপ-ক্যালকুলেটর, মাসিক ক্যালেন্ডার, Pomodoro, চার্ট, Risk Radar ও AI Copilot |
| **Phases IX–XII & Latest Additions** | **Live SQLCipher AES-256** (`2.1.11`) + `.dbkey`, lossless DB upgrade, `v2$` `600k` PBKDF2 + 5-attempt/30s lockouts (login & Recovery Key), **`KeepMeSignedIn` local session persistence**, **10 curated ShareBox Light/Dark themes** (`Series 22.1–22.10` + `ColorThemePicker` & theme-aware charts/Markdown) + **Glassmorphism Studio** (`8` scenes incl. `Custom Photo` & `OS Desktop Clear / Frost`, live Blur/Transparency/Clarity sliders, `ModalSurfaceBrush` contrast floor, **`Fill Screen ↔ Restore Size`**, & Topbar `StudentAvatar`), POSIX `0600` ACLs (`FileSecurityHelper`), `12` DB `CHECK` constraints, **bi-directional E2EE `.cmvault` Merge Sync** (`SyncId` + `SyncTombstone`), `EF.CompileAsyncQuery`, `<components:PagerBar />` SQL paging, atomic batch transactions, `.prefs.json` persistent notifications, dirty-form `TryLeavePage` guards, First-Run Checklist, zero-PII Diagnostics, `latest-recommended` analyzers (`0` warnings) & **`198 / 198` tests** | লাইভ SQLCipher এনক্রিপশন, `600k` PBKDF2 + `KeepMeSignedIn`, ১০টি ShareBox থিম + Glassmorphism Studio (`Fill Screen` & `StudentAvatar`), `.cmvault` সিঙ্ক + Tombstone, SQL পেজিং, শূন্য ওয়ার্নিং ও **`198/198` টেস্ট** |

---

## 2. Core Engineering Pillars

1. **Encryption at Rest & Zero Forced Cloud:** Live **SQLCipher AES-256** (`campusmate.db` + `0600` `.dbkey`), `v2$` `600,000`-iter `PBKDF2-SHA256` auth with lockouts + Recovery Key, optional E2EE **AES-256-GCM `.cmvault`** merge sync, and opt-in SHA-256 verified GitHub update checks.
2. **Honest Derived Calculations:** Attendance `%`, skip margins, GPA/CGPA, `Overdue` flags, and study completion compute deterministically without fabricated placeholder numbers (`"N/A"` when `0`).
3. **Referential Safety & Sync Consistency:** `DeleteBehavior.Restrict` / `SetNull`, `12` DB `CHECK` constraints, immutable `Guid SyncId` columns + `SyncTombstones` (`90`-day pruning in `CompactAndOptimizeAsync`).
4. **Maintainable, Analyzer-Clean Codebase:** `WorkspacePageViewModelBase`, `FilterableQueryCoordinator`, `DatabaseErrorTranslator.ExecuteAsync`, `<EnableNETAnalyzers>true</EnableNETAnalyzers>` (`latest-recommended`, **`0` warnings** Debug & Release).
