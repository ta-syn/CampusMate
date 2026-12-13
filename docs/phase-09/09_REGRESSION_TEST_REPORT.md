# 09 — Complete Regression Test Report (Phases 01–09 — English + বাংলা)

> **রিগ্রেশন টেস্টিং রিপোর্ট (`৬৮ / ৬৮` পাসিং কেস across `১৬` স্যুট)**
> Proves that resolving `BUG-01`–`BUG-09` (and later `BUG-10`–`BUG-12`) left zero regressions across earlier Phases 01–08 modules.
> *(বাংলা ব্যাখ্যা: নতুন কোনো বাগ ঠিক করতে গিয়ে বা কোড রিফ্যাক্টর করতে গিয়ে যেন আগের বানানো কোর্স, রুটিন, অ্যাটেনডেন্স, নোটস বা ড্যাশবোর্ড ভেঙে না যায় তা নিশ্চিত করার পূর্ণ প্রমাণ এখানে রয়েছে।)*

---

## 1. Build, Formatting & Execution Gates (পুনরায় যাচাইকৃত ফলাফল)

| Verification Step | Exact Command | Verified Outcome (EN + বাংলা) |
|---|---|---|
| **Formatting Check (`BUG-06`)** | `dotnet format CampusMate.sln --verify-no-changes` | **Exit `0` (`CLEAN`)** — শূন্য ফরম্যাটিং অমিল |
| **Debug Compilation** | `dotnet build CampusMate.sln --no-restore` | **`0 Warning(s), 0 Error(s)`** — নিখুঁত ডিবাগ বিল্ড |
| **Release Compilation** | `dotnet build CampusMate.sln -c Release --no-restore --no-incremental` | **`0 Warning(s), 0 Error(s)`** — পূর্ণ রিলিজ বিল্ড সফল |
| **Full xUnit + Skia Run** | `dotnet test CampusMate.sln --no-build` | **`Passed: 68, Failed: 0, Skipped: 0, Total: 68`** — শতভাগ পাস |

---

## 2. Exact Per-Suite Breakdown (`16` Test Files = `68` Verified Cases)

| Suite File | Covered Phases / Scope (যাচাইকৃত মডিউল ও বিষয়) | Count | Result |
|---|---|---|---|
| [BaseViewModelTests.cs](../../CampusMate.Tests/BaseViewModelTests.cs) | `INotifyPropertyChanged` baseline *(প্রোপার্টি নোটিফিকেশন ভিত্তি)* | `1` | Passed |
| [NavigationServiceTests.cs](../../CampusMate.Tests/NavigationServiceTests.cs) | All `10` `AppSection` routes (`[Theory]`) + invalid enum check *(১০টি পেজ নেভিগেশন)* | `11` | Passed |
| [MainViewModelTests.cs](../../CampusMate.Tests/MainViewModelTests.cs) | 4 sidebar groups, theme icon toggle, Profile shortcut *(সাইডবার ও থিম বাটন)* | `2` | Passed |
| [ViewLocatorAndDiTests.cs](../../CampusMate.Tests/ViewLocatorAndDiTests.cs) | All `10` View mappings (`[Theory]`), fallback card, DI lifetimes *(ViewLocator ও DI)* | `13` | Passed |
| [ThemeAndDashboardTests.cs](../../CampusMate.Tests/ThemeAndDashboardTests.cs) | Live Light/Dark switch + 8-KPI real SQLite Dashboard *(লাইভ থিম ও ড্যাশবোর্ড)* | `3` | Passed |
| [HeadlessUiRenderTests.cs](../../CampusMate.Tests/HeadlessUiRenderTests.cs) | Real Skia Light/Dark renders, inline modals, `920×600` resize & `25` PNGs *(Skia UI ছবি)* | `1` | Passed |
| [DatabaseTests.cs](../../CampusMate.Tests/DatabaseTests.cs) | AppData path isolation, idempotent migrations, 8-table CRUD, FKs, rollback *(SQLite স্কিমা)* | `6` | Passed |
| [StudentProfileManagementTests.cs](../../CampusMate.Tests/StudentProfileManagementTests.cs) | Student CRUD, single-profile guard, duplicate ID/Email, delete dialog *(প্রোফাইল CRUD)* | `4` | Passed |
| [CourseManagementTests.cs](../../CampusMate.Tests/CourseManagementTests.cs) | Course CRUD, search/credit filter/sorts, `Restrict` FK guard *(কোর্স ব্যবস্থাপনা)* | `4` | Passed |
| [ClassRoutineTests.cs](../../CampusMate.Tests/ClassRoutineTests.cs) | Overlap formula `newStart < existingEnd && newEnd > existingStart`, day grouping *(ক্লাস রুটিন)* | `3` | Passed |
| [AttendanceManagementTests.cs](../../CampusMate.Tests/AttendanceManagementTests.cs) | Weighted `(Present / (P+A+L))*100`, duplicate `(Course, Date)` auto-update *(অ্যাটেনডেন্স)* | `3` | Passed |
| [AssignmentManagementTests.cs](../../CampusMate.Tests/AssignmentManagementTests.cs) | Dynamic `Overdue` vs `Submitted`, quick Submit, filters/alerts *(অ্যাসাইনমেন্ট)* | `3` | Passed |
| [ExamManagementTests.cs](../../CampusMate.Tests/ExamManagementTests.cs) | 7 `ExamType` choices, upcoming countdown vs past exam history *(পরীক্ষার রুটিন)* | `3` | Passed |
| [NotesManagementTests.cs](../../CampusMate.Tests/NotesManagementTests.cs) | Note CRUD, `SetNull` survival, pinning, 5 sorts, dirty discard guard *(নোটস ও পিনিং)* | `2` | Passed |
| [StudyPlannerTests.cs](../../CampusMate.Tests/StudyPlannerTests.cs) | Zero-safe completion `%` (Examples A–D), Mon–Sun week jumps, task CRUD *(স্টাডি প্ল্যানার)* | `3` | Passed |
| [QualityAssuranceTests.cs](../../CampusMate.Tests/QualityAssuranceTests.cs) | `BUG-01..08` fixes, Bengali UTF-8, Session 1->2 cold restart, `1,095`-row perf *(QA ও স্কেল)* | `6` | Passed |

> **Total Test Cases Verified (Phase 09 Historical Baseline):** `68 Passed (0 Failed, 0 Skipped)` across `16` suites.
> **Current Full Suite (`main`):** Expanded across Phases I–XII & post-release hardening + **Glassmorphism Studio** to **`198 Passed, 0 Failed, 0 Skipped` across `31` test suites (`33` `.cs` files)** covering 10 ShareBox Light/Dark themes & translucent Glass modes (`GlassThemeSystemTests` + `38` Skia PNG captures), SQLCipher `.dbkey`, `600k` PBKDF2 + canonical lockouts, E2EE `.cmvault` two-pass slot-swap sync (`SyncId` + `SyncTombstone`), `200+` SQL `PagerBar` / incremental paging, `EF.CompileAsyncQuery`, multi-semester & GPA/CGPA, attendance skip math, Pomodoro, `.ics`, Risk Radar, AI Copilot URI guard, `Cmd+K`/`>` Command Palette, `2s` splash, `AppUpdateTests` (`SHA256SUMS.txt`), snapshot dirty-form diffs, Option A Split Auth / 2s `RefreshSpinBehavior` / nested-aware `SmoothScrollBehavior`, CSV formula injection guard, Topbar `StudentAvatar`, `Fill Screen ↔ Restore Size`, First-Run Checklist & diagnostics ([10_FINAL_TEST_REPORT.md](../phase-10/10_FINAL_TEST_REPORT.md)).
