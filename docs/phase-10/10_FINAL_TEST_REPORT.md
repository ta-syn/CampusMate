# 10 — Final Build, Testing & Verification Report (v1.0.0 — English + বাংলা)

> **সম্পূর্ণ বিল্ড, টেস্ট, স্কিয়া ভিজ্যুয়াল ও প্যাকেজ ভেরিফিকেশন রিপোর্ট**  
> Documents **actual measured command outputs** verified for **CampusMate v1.0.0** across code formatting, Debug/Release compilation, `78` automated xUnit + Skia headless tests (`18` test suites), transitive NuGet vulnerability scans, `119 / 119` accessible `<Button>` audits, and outside-workspace standalone `CampusMate.app` launch cycles (`Launch 1` and `Launch 2`).  
> *(বাংলা সারসংক্ষেপ: এখানে কোনো অনুমান বা বানানো সংখ্যা নেই — প্রতিটি বিল্ড, `৭৮/৭৮` অটোমেটেড টেস্ট, `২৮` Skia স্ক্রিনশট, `.app`/`.zip`/`.dmg` যাচাই এবং ম্যানুয়াল টেস্টিংয়ের সীমা স্পষ্টভাবে আলাদা করে দেখানো হয়েছে।)*

---

## 1. Build, Formatting, Security & Automated Test Results (সোর্স বিল্ড ও টেস্ট ফলাফল)

| Verification Gate (পরীক্ষার ধাপ) | Exact Command Executed | Observed Result (বাস্তব ফলাফল) | বাংলা ব্যাখ্যা |
|---|---|---|---|
| **NuGet Restore** | `dotnet restore CampusMate.sln` | Exited `0` — all packages resolved cleanly | সব প্যাকেজ ত্রুটি ছাড়াই রিস্টোর হয়েছে |
| **Formatting Gate (`BUG-06`)** | `dotnet format CampusMate.sln --verify-no-changes` | **Exited `0`** (`0` style/whitespace diffs) | পুরো কোডে ফরম্যাটিং একদম পরিষ্কার |
| **Debug Build** | `dotnet build CampusMate.sln --no-restore` | **Succeeded (`0 Warning(s), 0 Error(s)`)** | কোনো ওয়ার্নিং বা এরর ছাড়াই ডিবাগ বিল্ড সফল |
| **Release Build** | `dotnet build CampusMate.sln -c Release --no-restore --no-incremental` | **Succeeded (`0 Warning(s), 0 Error(s)`)** | ফুল রিলিজ অপ্টিমাইজড বিল্ডও ০ এররে সম্পন্ন |
| **Vulnerability Scan** | `dotnet list CampusMate.sln package --vulnerable --include-transitive` | **`0` vulnerable packages** in App & Tests | ট্রানজিটিভসহ কোনো নিরাপত্তাহীন প্যাকেজ নেই |
| **Automated Suite (`xunit.v3` + Skia)** | `dotnet test CampusMate.sln --no-build` | **`Passed: 78, Failed: 0, Skipped: 0, Total: 78`** | ৭৮টির মধ্যে ৭৮টি টেস্টই সবুজ (`০`টি ফেইল) |

---

## 2. Test Coverage Breakdown Across Modules (কোন কোন বিষয় টেস্ট করা হয়েছে?)

- **Offline Authentication, Strict Validation & Persistent Preferences (`AuthAndPreferencesTests`, `StudentProfileManagementTests`, `MainViewModelTests`, `ThemeAndDashboardTests`):** Salted `PBKDF2-SHA256` (`100,000` iterations, fixed-time verification), Registration, dummy-value rejection (`"11"`, `"111111"`, `"---"`, `"test@a.1"`, weak digits-only passwords) while preserving Bangla combining vowel marks (`NonSpacingMark`/`SpacingCombiningMark`), Student ID/Email login, wrong-password blocking, legacy passwordless DB upgrade preserving courses intact, Sign Out / Lock route locking, Password change, corrupt `.prefs.json` fallback to `Light`, and Light/Dark theme persistence across fresh `ServiceProvider` restarts.
- **Cross-Module Real-Time Header Global Search (`GlobalSearchTests`):** Verified `IGlobalSearchService` across all `7` SQLite modules (`Courses`, `ClassSchedules`, `Attendances`, `Assignments`, `Exams`, `Notes`, `StudyTasks`), balanced result merging, literal SQL `%`/`_`/`\` escaping (`BUG-04`), Bangla UTF-8 matching (`"নরমালাইজেশন"`), `MainViewModel` live open/reopen/clear/close/module-navigation flow, automatic state cleanup on `Logout`, `SearchField` clear button visibility, and Skia overlay layout rendering in Dark + Light themes at `1200 × 760` and `920 × 600`.
- **Domain Math & Calculators (`AttendanceCalculatorTests`, `ProductivityCalculatorTests`):** Zero-denominator `"N/A"` formatting (`0 / 0`), weighted global Attendance (`Present / Total` with `Late` in denominator), half-open routine slot collision math (`9:00–10:30` + `10:30–12:00` allowed vs `10:00–11:30` blocked), assignment dynamic local `Overdue` derivation, exam upcoming countdowns, and Monday–Sunday week calculations across `2026-12-28` -> `2027-01-03`.
- **Isolated Real Temp SQLite DB (`DatabaseTests`, `AcademicCrudIntegrationTests`, `ProductivityModulesTests`):** Foreign keys enabled (`ForeignKeys=True`), `DeleteBehavior.Restrict` blocking parent course deletes when academic data exists, `DeleteBehavior.SetNull` preserving Notes when empty course deletes, composite `(CourseId, ClassDate)` uniqueness, `CHECK` constraints, `ExecuteInTransactionAsync` rollback recovery, and additive migrations `AddNotePinning` + `AddStudentAuthentication`.
- **QA Regression & Scalability (`QualityAssuranceTests`, `ThemeAndDashboardTests`, `MainViewModelTests`):** `BUG-01`–`BUG-08` regression checks, literal `%`/`_`/`\` search escaping (`BUG-04`), concurrent missing-row deletion (`BUG-03`), `[MethodImpl(NoInlining)]` GC `WeakReference` memory-leak proof (`BUG-08`), Bengali/Unicode persistence (`"নিশান রহমান Nishan"` / `"নরমালাইজেশন"`), `1,095`-row bulk load `< 2 s`, and two-container cold Session 1 -> Session 2 restart persistence.
- **Headless Skia Rendering & Visual Audit (`HeadlessUiRenderTests`):** Real XAML layout checks in Light & Dark themes (including `auth-register-light.png`, `auth-login-dark.png`, and `global-search-dark.png`), `920 × 600` minimum-size window rendering, `28` PNG screenshots in `docs/screenshots/`, and static XML AST verification that **`119 / 119` `<Button>` elements** across **`42` `.axaml` files** expose text or `AutomationProperties.Name`.
- **Production DB Safety (`~/Library/Application Support/CampusMate/campusmate.db`):** Confirmed untouched by tests (**`0` rows across all 8 user tables**, clean migrations intact).

---

## 3. Packaged `.app` Bundle & Standalone Launch Verification (আলাদা macOS বান্ডল যাচাই)

Tested by copying `CampusMate.app` completely outside the git repository (`/private/tmp/`) under an isolated `HOME` directory so student AppData stayed pristine:

- **Binary Format:** `Mach-O 64-bit executable arm64` inside `CampusMate.app/Contents/MacOS/CampusMate` (self-contained single-file `115 MB` `.app`).
- **Code Signature (`codesign --verify --deep --strict --verbose=2`):** Exit `0` (`valid on disk ; satisfies its Designated Requirement`, local ad-hoc certificate `-`).
- **Archive & Disk Image Verification:**
  - `CampusMate-1.0.0-osx-arm64.zip`: **`44 MB`**, `unzip -tqq` clean (`SHA-256: 62804cce7515d5af8aed52851a775cfdf16ef0f75a21583fdccf16d190924d59`).
  - `CampusMate-1.0.0-osx-arm64.dmg`: **`45 MB`**, `hdiutil verify` VALID (`SHA-256: 4586eb44c33f9c112ee80fbf28cffed1712d99c1239eeda3f41afdfe2e146b66`).
- **Launch 1 (First Clean Startup):** Created `campusmate.db` with `8` user tables + all `3` migrations (`InitialCreate`, `AddNotePinning`, `AddStudentAuthentication`), verified running (`LAUNCH1_RUNNING=1`), zero crashes (**`LAUNCH1_LOG_BYTES=0`**).
- **Launch 2 (Existing Database + Persistent Dark Theme Relaunch):** Launched cleanly (**`LAUNCH2_LOG_BYTES=0`**, `LAUNCH2_RUNNING=1`), preserving saved `campusmate.db.prefs.json` (`{"ThemeMode":"Dark"}`) and `3` applied migrations cleanly.

---

## 4. Honest Verification Separation Matrix (কোনটি প্রমাণিত আর কোনটি আপনার হাতে পরীক্ষা বাকি)

| Layer / Scope | Verified Evidence (English + বাংলা) |
|---|---|
| **Implemented & Compiled** | Offline Auth gate with strict anti-dummy validation, live Header Global Search (`GlobalSearchService`), persistent theme prefs, all `10` workspace modules, `8`-table SQLite schema, custom icons, Fluent Light/Dark styles, `BUG-01`–`BUG-12` fixes compile cleanly with `0` warnings. *(অফলাইন রেজিস্ট্রেশন/লগইন, গ্লোবাল সার্চ, স্থায়ী থিম ও ১০ মডিউল ০ ওয়ার্নিংয়ে কম্পাইল হয়েছে।)* |
| **Automated Unit, SQLite & Memory QA** | Auth hashing/upgrade, hardened validation rules, cross-module Global Search, persistent preferences, calculators, FK cascades, rollback, Bengali UTF-8, GC `WeakReference`, and `1,095`-row queries verified across `78 / 78` passing tests. *(লজিক, অথেনটিকেশন, গ্লোবাল সার্চ, ডাটাবেস, বাংলা সার্চ ও মেমোরি লিক ৭৮টি টেস্টে প্রমাণিত।)* |
| **Headless Skia & Binary Launch** | `28` genuine Light/Dark PNG captures, `920 × 600` responsiveness, `119 / 119` accessible buttons, and standalone Launch 1/Launch 2 verified (`LOG_BYTES=0`). *(অফলাইনে ২৮টি স্ক্রিনশট ও বাইনারি রান প্রমাণিত।)* |
| **Pending Human Manual Check** | Interactive mouse dragging, trackpad scrolling feel, live **macOS VoiceOver** screen-reader audio, and physical `Cmd+Q` -> Finder relaunch inside a live desktop window remain to be walked through personally using [09_MANUAL_TEST_CHECKLIST.md](../phase-09/09_MANUAL_TEST_CHECKLIST.md). *(নিজের হাতে মাউস ক্লিক, স্ক্রলিং ও VoiceOver একবার চালিয়ে দেখে নেওয়া বাকি আছে।)* |
