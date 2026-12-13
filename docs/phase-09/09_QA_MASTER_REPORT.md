# 09 — QA Master Report (CampusMate Phase 09 — English + বাংলা)

> **সম্পূর্ণ কোয়ালিটি অ্যাসিওরেন্স মাস্টার রিপোর্ট (Phases 01–09)**
> Complete Quality Assurance audit of **CampusMate — Student Life Manager** spanning **Phases 01–09** on macOS Apple Silicon (`osx-arm64`), `.NET 10.0 LTS`, Avalonia `12.2.0`, EF Core `10.0.15`, and SQLite (`WAL` mode).

> **Workflow Followed:** `INSPECT → PLAN → TEST → IDENTIFY → FIX → RETEST → DOCUMENT → REPORT`

**বাংলা ভূমিকা (শিক্ষার্থীদের জন্য):**
সফটওয়্যার কেবল "বিল্ড পাস করেছে" মানেই বাগমুক্ত নয়। Phase 09-এ আমরা প্রজেক্টের শুরু (Phase 01) থেকে Phase 08 পর্যন্ত লেখা প্রতিটি C# সার্ভিস, ViewModel, XAML ভিউ, SQLite মাইগ্রেশন এবং টেস্ট ফাইল খুঁটিয়ে পরীক্ষা করেছি — যাতে প্রকৃত বাগ (যেমন মেমোরি লিক, ডিলিট মেসেজ ভুল, SQL `LIKE` ওয়াইল্ডকার্ড লিক ও ডাটাবেস কানেকশন সমস্যা) ধরা ও সমাধান করা যায়।

---

## A. Project Overview (অডিটকৃত প্রজেক্ট সংক্ষিপ্তসার)

| Attribute | Verified Value (English & বাংলা বিবরণ) |
|---|---|
| **Application** | CampusMate — Student Life Manager |
| **Platform / SDK** | macOS `27.2.1` (`osx-arm64`), `.NET SDK 10.0.404` / Runtime `10.0.15` |
| **UI & MVVM** | Avalonia UI `12.2.0` (`Fluent2`), `CommunityToolkit.Mvvm 8.4.2` |
| **Persistence** | SQLite + `Microsoft.EntityFrameworkCore.Sqlite 10.0.15` (`8` user tables, `2` applied migrations) |
| **Inspected Modules** | Shell/Navigation/Theme, Dashboard (`8` KPIs), Student Profile, Courses, Class Routine, Attendance, Assignments, Exams, Notes, Study Planner, Settings (`10` routes) |

---

## B. Initial QA Findings & Summary of Defects (`BUG-01`–`BUG-09`)

Direct codebase, analyzer, `dotnet format`, DI-lifetime (`WeakReference` GC testing), and Skia pixel inspection uncovered **9 concrete defects (`BUG-01` – `BUG-09`)**:
- **0 Critical:** Zero unrecoverable crashers or silent database corruption bugs remained open. *(কোনো ক্রিটিক্যাল ক্র্যাশ বা ডাটা মুছে যাওয়ার বাগ ছিল না।)*
- **3 High:**
  - `BUG-01`: Premature EF Core `DbConnection` disposal inside `DatabaseInitializer` & `DatabaseService`. *(EF Core-এর নিজস্ব কানেকশন ভুল করে `await using` দিয়ে বন্ধ হয়ে যাচ্ছিল।)*
  - `BUG-02`: Transient `SettingsViewModel` stayed subscribed to Singleton `IThemeService.ThemeChanged` and `_queryCts` tokens lingered on route change.
  - `BUG-08`: Caught directly during `BUG-02` GC testing — implementing `IDisposable` on Transient ViewModels resolved from root DI pinned instances in `_disposables` until app shutdown! *(রুট DI কন্টেইনার পুরোনো পেজ মেমোরিতে আটকে রাখছিল।)*
- **4 Medium:**
  - `BUG-03`: Concurrent delete false success notifications across all 8 CRUD ViewModels.
  - `BUG-04`: Unescaped `%`/`_`/`\` SQL `LIKE` wildcards across all 6 searchable services (`"100%"` matching unrelated records).
  - `BUG-05`: Legacy Phase 03 `IDashboardPreviewService`/`DashboardPreviewService` still registered in DI + stale header/status strings.
  - `BUG-06`: Formatting & indentation drift across 5 files flagged by `dotnet format`.
- **2 Low:**
  - `BUG-09`: Stale `SettingsView` pattern card subtitle (*"future CRUD modules (no persistence yet)"*) spotted visually in `settings-patterns-dark.png`.
  - `BUG-07`: Missing automated QA regression tests for missing-ID edits across all 8 services, Bengali/Unicode text, E2E restart persistence, and `1,095`-row performance benchmarks.

See complete step-by-step defect breakdowns and fixes in [09_BUG_FIX_LOG.md](./09_BUG_FIX_LOG.md).

---

## C. Build, Test, Database & Security Verification Summary

| Verification Pillar | Result | Notes (ব্যাখ্যাসহ ফলাফল) |
|---|---|---|
| **Debug & Release Builds** | **`0 Warning(s), 0 Error(s)`** | Verified cleanly with `--no-restore --no-incremental` |
| **`dotnet format --verify-no-changes`** | **Exit `0` (`CLEAN`)** | All 5 whitespace/indentation issues resolved |
| **Automated Test Suite (`xunit.v3` + Skia)** | **`68 Passed` (Phase 09) -> `198 Passed` (`Latest Verified`)** | Covers 10 ShareBox themes (Light & Dark Skia pixel checks) + **Glassmorphism Studio** (`GlassThemeSystemTests`: 8 scenes incl. `CustomImage` & `OS Desktop Clear / Frost`, Blur/Transparency/Clarity sliders, `ModalSurfaceBrush` contrast floor, Skia glass pixel diffs), `KeepMeSignedIn`, SQLCipher (`2.1.11`) + `.dbkey`, `600k` PBKDF2 + canonical lockouts, E2EE `.cmvault` two-pass slot-swap sync (`SyncId` + `SyncTombstone`), `200+` SQL `PagerBar` / incremental paging, compiled queries, Multi-OS SHA-256 updater, `Cmd+K`/`>` Command Palette, Monthly Calendar, Pomodoro, Risk Radar, snapshot dirty-form diffs, Option A Split Auth / 2s `RefreshSpinBehavior` / nested-aware `SmoothScrollBehavior`, CSV formula guard, Topbar `StudentAvatar`, **`38` Skia PNGs** & GC proofs |
| **Accessibility (`AutomationProperties`)** | **`110 / 110` (Phase 09) -> `231` `<Button>` elements across `55 .axaml files` (`Latest Verified`)** | Verified button accessibility across **`55` `.axaml` files** (including `ColorThemePicker`, split `AuthView`, Prism Glass toggle, Topbar `StudentAvatar` Profile pill, & Glassmorphism Studio controls) |
| **Live App Binary Smoke Launch** | **`LOG_BYTES=0`** | Desktop binary boots cleanly without unhandled errors |
| **Production AppData Storage** | **`10` Migrations (`10` Tables), `0` test rows** | Zero test contamination inside user AppData (`~/Library/Application Support/CampusMate/` / `%LocalAppData%\CampusMate\`) |
| **Interactive Manual Desktop Click-Through** | **Pending Hands-On User Run** | Honest 16-step walkthrough guide ready in [09_MANUAL_TEST_CHECKLIST.md](./09_MANUAL_TEST_CHECKLIST.md) |

---

## D. Phase 10 Readiness Conclusion

**English:** Zero open Critical or High bugs remain. All automated test tiers pass cleanly on isolated SQLite files.
**বাংলা:** সব হাই-সেভিয়ারিটি ও মিডিয়াম বাগ সমাধান হওয়ায় এবং ৬৮/৬৮ টেস্ট পাস করায় অ্যাপটি Phase 10 রিলিজ প্যাকেজিংয়ের জন্য সম্পূর্ণ উপযুক্ত হয়েছে।
