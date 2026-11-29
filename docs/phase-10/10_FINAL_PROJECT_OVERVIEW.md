# 10 — Final Project Overview (CampusMate v1.2.0)

> **English + বাংলা দ্বিভাষিক প্রজেক্ট পরিচিতি**  
> **CampusMate — Student Life Manager** is an offline-first, cross-platform C# desktop application built across **10 structured engineering phases** for **macOS Apple Silicon (`osx-arm64`) & Windows (`win-x64`)** using **.NET `10.0` LTS**, **Avalonia UI `12.2.0`**, **MVVM (`CommunityToolkit.Mvvm 8.4.2`)**, **Entity Framework Core `10.0.15`**, and **SQLite (`WAL` mode + `ForeignKeys=True`)**.

**বাংলা ব্যাখ্যা (সহজ ভাষায়):**  
CampusMate হলো বিশ্ববিদ্যালয়ের শিক্ষার্থীদের জন্য তৈরি একটি পূর্ণাঙ্গ ডেস্কটপ অ্যাপ্লিকেশন। সাধারণত একজন শিক্ষার্থী ক্লাস রুটিন এক অ্যাপে, নোটস আরেক অ্যাপে, আর অ্যাটেনডেন্স বা অ্যাসাইনমেন্টের হিসাব কাগজে-কলমে বা স্প্রেডশিটে রাখে — ফলে সব ডাটা ছড়িয়ে-ছিটিয়ে থাকে। CampusMate এই **১০টি গুরুত্বপূর্ণ মডিউলকে** একটি শান্ত, সুন্দর ও অফলাইন SQLite ডাটাবেস-ভিত্তিক ডেস্কটপ অ্যাপের মধ্যে নিয়ে এসেছে।

---

## 1. Phase 01–10 Engineering Journey (১০ ধাপের পূর্ণ ইতিহাস)

| Phase | English Milestone Summary | বাংলা সারসংক্ষেপ |
|---|---|---|
| **Phase 01** | macOS Apple Silicon (`.NET 10` SDK + VS Code + Avalonia templates) setup & solution scaffold | macOS M-series সেটআপ এবং `.NET 10` + Avalonia সল্যুশন তৈরি |
| **Phase 02** | Strict 4-layer MVVM architecture, `NavigationService`, explicit `ViewLocator` & DI setup | পরিষ্কার ৪-স্তরের MVVM কাঠামো, নেভিগেশন ও DI কন্টেইনার তৈরি |
| **Phase 03** | Light & Dark `Fluent2` design token system, vector `PathIcon`s & reusable UI components | ডার্ক ও লাইট থিম, ভেক্টর আইকন এবং পুনঃব্যবহারযোগ্য UI কম্পোনেন্ট |
| **Phase 04** | EF Core `10.0.15` + SQLite `WAL` database engine, `8` entity configs, `InitialCreate` migration & error translator | SQLite ডাটাবেস, ৮টি টেবিল, প্রথম মাইগ্রেশন এবং নিরাপদ এরর হ্যান্ডলিং |
| **Phase 05** | Active Student Profile (single-profile rule) & Courses Management CRUD, search, filter, sort & FK guards | স্টুডেন্ট প্রোফাইল ও কোর্স ব্যবস্থাপনা, সার্চ, ফিল্টার ও ডাটা সুরক্ষা |
| **Phase 06** | Class Routine (overlap interval detection) & Weighted Attendance Tracker + live Dashboard integration | ক্লাস রুটিন (সময় সংঘর্ষ প্রতিরোধ) ও Weighted অ্যাটেনডেন্স হিসাব |
| **Phase 07** | Assignment Management (dynamic `Overdue`), Exam Countdowns & non-mutating Deadline Alerts | অ্যাসাইনমেন্ট ডেডলাইন, পরীক্ষার কাউন্টডাউন ও ইন-অ্যাপ রিমাইন্ডার |
| **Phase 08** | Notes (`IsPinned`, `SetNull`, dirty guard), Study Planner (`Mon–Sun` board, `N/A`-safe `%`), `AddNotePinning` migration & 8-KPI Dashboard | নোটস পিনিং, সোম–রবিবার স্টাডি প্ল্যানার ও ৮-KPI লাইভ ড্যাশবোর্ড |
| **Phase 09** | Deep QA audit fixing `BUG-01`–`BUG-09` (GC `WeakReference`, connection lifecycle, SQL `LIKE` escape, concurrency delete) + regression suite | গভীর QA পরীক্ষা, মেমোরি লিক ও SQL ওয়াইল্ডকার্ড বাগ সমাধান |
| **Phase 10** | Release metadata (`1.2.0`), custom icons (`CampusMate.icns` + `campusmate.ico`), offline PBKDF2-SHA256 Auth gate + Settings Change Password, WAL-safe Backup & Validated Restore, **`2s` minimum async startup splash** (`DefaultMinimumStartupSplashDuration`), tactile refresh spin (`RefreshSpinBehavior`), **Platform-Aware GitHub Release Update Checker** (`AppUpdateService` + `AppHeader` pill + Settings **`App Updates & Version`** card), `Cmd+K`/`Ctrl+K` Global Search + Study Planner keyboard arrows, modular `AcademicValidators.*.cs` & `Styles/Sections/*.axaml`, **Obsidian** Light/Dark/System design system (`campusmate.db.prefs.json` + zero-flash startup + OS sync + `:pointerover` contrast), device profile avatar upload (`AddStudentAvatar`), `2s` success auto-dismiss, `BUG-10`–`BUG-12`, **`108`-test verification** & **macOS (`osx-arm64`) + Windows (`win-x64`)** packaging (`package-macos.sh` + `package-windows.ps1` + Inno Setup) | ভার্সন `1.2.0`, ২-সেকেন্ড স্টার্টআপ স্প্ল্যাশ, ট্যাকটাইল স্পিন রিফ্রেশ, প্ল্যাটফর্ম-সচেতন GitHub রিলিজ আপডেট চেকার, অবসিডিয়ান থিম সিস্টেম, সেটিংসে পাসওয়ার্ড বদল ও WAL ব্যাকআপ/রিস্টোর, ডিভাইস ছবি আপলোড, ২-সেকেন্ড অটো-হাইড নোটিফিকেশন, `Cmd+K`/`Ctrl+K` গ্লোবাল সার্চ, কীবোর্ড স্ট্রিপ, ১০৮টি টেস্ট ও macOS + Windows রিলিজ প্যাকেজিং |

---

## 2. Core Engineering Pillars (কেন এই ডিজাইনটি পেশাদার?)

1. **Local-First Security & Scoped Update Privacy (সম্পূর্ণ অফলাইন ডাটা ও প্রাইভেসি-নিরাপদ আপডেট চেক):**  
   - **English:** Zero telemetry, zero analytics, and zero cloud accounts. Local student sign-in is protected using salted `PBKDF2-SHA256` (`100,000` iterations) inside `~/Library/Application Support/CampusMate/campusmate.db` (macOS) or `%LocalAppData%\CampusMate\campusmate.db` (Windows), with Light/Dark/System theme & `AutoCheckUpdates` preferences saved cleanly alongside it in `campusmate.db.prefs.json`. Only an optional read-only anonymous HTTPS `GET` to GitHub Releases checks whether a newer OS installer exists ([10_APP_UPDATES_AND_STARTUP_GUIDE.md](./10_APP_UPDATES_AND_STARTUP_GUIDE.md)).  
   - **বাংলা:** ইন্টারনেট বা ক্লাউড ছাড়াই আপনার সব একাডেমিক ডাটা ও পাসওয়ার্ড হ্যাশ সরাসরি ম্যাকের লোকাল ফোল্ডারে নিরাপদে সংরক্ষিত থাকে; কেবল ঐচ্ছিক প্রাইভেসি-নিরাপদ GitHub Releases চেক নতুন ভার্সনের খবর দেয়।
2. **Honest Derived Calculations (সৎ ও নির্ভুল গণনা — কোনো নকল সংখ্যা নয়):**  
   - **English:** `Attendance %`, `Study Progress %`, `Overdue` flags, and Exam countdowns are computed live from real rows using deterministic pure calculators; `0` items yield `"N/A"` rather than false `0%`.  
   - **বাংলা:** অ্যাটেনডেন্স, পড়াশোনার অগ্রগতি বা Overdue অবস্থা ডাটাবেসে নকল ফ্ল্যাগ হিসেবে সেভ না করে প্রতিবার আসল রেকর্ড থেকে হিসাব করা হয়; ক্লাস না থাকলে মিথ্যা `0%` না দেখিয়ে `N/A` দেখায়।
3. **Referential Safety (সম্পর্কিত ডাটা সুরক্ষা):**  
   - **English:** Deleting a Course with attached Schedules, Attendance, Assignments, or Exams is blocked via SQLite `DeleteBehavior.Restrict`, while linked Notes safely convert to Standalone notes via `DeleteBehavior.SetNull`.  
   - **বাংলা:** কোনো কোর্সের অধীনে ক্লাস বা পরীক্ষা থাকলে ভুল করে কোর্স ডিলিট করা যায় না; আর খালি কোর্স ডিলিট হলেও তার সাথে থাকা নোটগুলো না মুছে "Independent Note" হিসেবে বেঁচে থাকে।
4. **Understandable Beginner-Friendly C# Code:**  
   - **English:** Clean interfaces, `IDbContextFactory<CampusMateDbContext>` short-lived scopes, compiled `x:DataType` bindings, and clear helper classes avoid magic reflection or complex abstractions.  
   - **বাংলা:** ইউনিভার্সিটির শিক্ষার্থী হিসেবে যেন ভাইভা বোর্ডে প্রতিটি লাইন বুঝে ব্যাখ্যা করতে পারেন, সেজন্য অপ্রয়োজনীয় জটিল প্যাটার্ন এড়িয়ে পরিষ্কার C# কোড লেখা হয়েছে।
