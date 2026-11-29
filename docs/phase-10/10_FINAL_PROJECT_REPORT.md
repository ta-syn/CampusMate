# 10 — Final University Project Report & Live Demo Script (English + বাংলা)

> **ইউনিভার্সিটি প্রজেক্ট রিপোর্ট টেমপ্লেট (সকল ২০টি অধ্যায়) + ১৬-ধাপের লাইভ ডেমো স্ক্রিপ্ট**  
> Complete submission report blueprint grounded strictly in real **CampusMate v1.0.0** code & verified test measurements — **zero fabricated research, survey numbers, or fake user quotes exist here**. Update Sections `1` and `20` with your name, student ID, supervisor name, and university citation style before printing or exporting to PDF.  
> *(বাংলা নোট: এই নথির প্রতিটি অধ্যায় আসল সোর্স কোড ও পরীক্ষিত ফলাফল অনুযায়ী সাজানো। প্রফেসরকে জমা দেওয়ার আগে শুধু ১ নম্বর অধ্যায়ে আপনার নাম-রোল ও শিক্ষকের নাম বসান, আর চাইলে পুরো রিপোর্ট বাংলা ও ইংরেজি দুভাবেই প্রিন্ট বা উপস্থাপন করতে পারবেন।)*

---

## Part 1: 20-Section Academic Report Blueprint (২০-অধ্যায়ের একাডেমিক প্রজেক্ট রিপোর্ট)

### 1. Title Page (শিরোনাম পাতা)
- **Project Title:** CampusMate — Student Life Manager (`v1.2.0`)
- **Platform & Tech Stack:** macOS Apple Silicon (`osx-arm64`) & Windows (`win-x64`), C#, `.NET 10.0 LTS`, Avalonia UI `12.2.0`, MVVM (`CommunityToolkit.Mvvm 8.4.2`), EF Core `10.0.15`, SQLite

### 2. Abstract (সারসংক্ষেপ)
- **English:** CampusMate is an offline-first cross-platform desktop application engineered in C# and Avalonia UI using strict 4-layer MVVM architecture and local SQLite persistence (`8` relational tables, `4` additive migrations). Protected by offline salted `PBKDF2-SHA256` registration/login/in-UI password rotation, WAL-safe SQLite backup/restore, `2`-second minimum async splash startup, tactile refresh spin feedback, platform-aware GitHub Release update checks (`.dmg` on macOS, `-setup.exe`/`.zip` on Windows), and the **Obsidian** Light/Dark/System (`Auto`) design system with live OS synchronization, it enables university students to upload a local device profile picture (`AvatarData BLOB`), search across all modules live via `Cmd+K` / `Ctrl+K` Global Search, and manage academic profiles, enrolled courses, weekly timetables, attendance analytics, assignment deadlines, exam schedules, lecture notes, and keyboard-accessible weekly study goals reliably within one unified interface verified by `108` automated tests (`19` suites), standalone macOS packaging (`CampusMate.app`), and cross-compiled `win-x64` single-file `CampusMate.exe` + Inno Setup packaging.
- **বাংলা:** CampusMate হলো একটি সম্পূর্ণ অফলাইন ডেস্কটপ অ্যাপ্লিকেশন যা C#, .NET 10, Avalonia UI, ৪-স্তরের MVVM আর্কিটেকচার এবং SQLite ডাটাবেস (`৮টি` রিলেশনাল টেবিল ও `৪টি` অ্যাডিটিভ মাইগ্রেশন) ব্যবহার করে macOS ও Windows-এর জন্য তৈরি। অফলাইন `PBKDF2-SHA256` রেজিস্ট্রেশন/লগইন ও সেটিংসে পাসওয়ার্ড বদল, WAL-নিরাপদ ব্যাকআপ/রিস্টোর, ২-সেকেন্ড অ্যাসিঙ্ক স্টার্টআপ স্প্ল্যাশ, ট্যাকটাইল স্পিন রিফ্রেশ, প্ল্যাটফর্ম-সচেতন GitHub Release আপডেট চেকার, ডিভাইস ছবি আপলোড, স্থায়ী অবসিডিয়ান থিম এবং `Cmd+K`/`Ctrl+K` হেডার গ্লোবাল সার্চসহ ইন্টারনেট ছাড়াই শিক্ষার্থীরা এখানে সব একাডেমিক কাজ নিরাপদে পরিচালনা করতে পারেন। প্রজেক্টটি `১০৮টি` অটোমেটেড টেস্ট, ইনস্টলযোগ্য macOS `.app`/`.dmg` এবং Windows `win-x64` প্যাকেজিং দিয়ে প্রমাণিত।

### 3. Introduction (ভূমিকা)
- **English:** Explains the everyday academic coordination problem faced by students juggling class schedules, attendance policies, deadlines, and notes across disconnected files, and introduces CampusMate's integrated desktop design ([10_FINAL_PROJECT_OVERVIEW.md](./10_FINAL_PROJECT_OVERVIEW.md)).
- **বাংলা:** শিক্ষার্থীরা সাধারণত রুটিন কাগজে, উপস্থিতির হিসাব এক্সেলে এবং নোট আলাদা ফোল্ডারে রাখে—ফলে তথ্যে অসঙ্গতি ও ডেডলাইন মিস হওয়ার ঝুঁকি থাকে। CampusMate সেই সমস্যাগুলো দূর করে সব একাডেমিক কার্যক্রমকে একটি একক, পরিষ্কার এবং টাইপ-সেফ ডেস্কটপ সিস্টেমে একত্রিত করে।

### 4. Problem Statement (মূল সমস্যা চিহ্নিতকরণ)
- **English:** Disconnected spreadsheets and sticky notes cause four recurring issues: accidental overlapping timetable slots, inaccurate attendance percentage math (especially `Late` classes and division-by-zero edge cases), orphaned lecture notes when course schedules drop, and stale manual overdue tracking.
- **বাংলা:** ছড়ানো-ছিটানো কাগজ ও এক্সেল শিটে চারটি বড় সমস্যা দেখা যায়: (১) একই সময়ে দুটি ক্লাস বসিয়ে ফেলা, (২) `Late` বা শূন্য ক্লাসের ক্ষেত্রে উপস্থিতির ভুল হিসাব, (৩) কোর্স পরিবর্তন করলে নোট হারিয়ে যাওয়া এবং (৪) সময়মতো Overdue অ্যাসাইনমেন্ট বা আসন্ন পরীক্ষার সতর্কতা না পাওয়া।

### 5. Project Objectives (প্রজেক্টের প্রধান লক্ষ্য)
1. Enforce clean 4-layer MVVM separation without SQL queries or domain math inside AXAML views.
2. Persist all academic data offline safely using SQLite (`WAL` mode + `ForeignKeys=True`) outside `/bin/`.
3. Compute live `Overdue`, weighted `Attendance %`, Exam countdowns, and `Study Progress %` dynamically without fake placeholders.
4. Deliver verified automated QA (`108/108` passing tests, GC leak proof, `1,095`-row performance), standalone Apple Silicon packaging (`CampusMate.app`), and cross-platform Windows (`win-x64`) packaging (`CampusMate.exe` + `-setup.exe`).
*(বাংলা লক্ষ্যসমূহ: পরিষ্কার ৪-লেয়ার MVVM বজায় রাখা, `Restrict` ও `SetNull` ফরেন-কি দিয়ে অফলাইন ডাটা রক্ষা করা, নির্ভুল ডায়নামিক ক্যালকুলেশন দেওয়া এবং স্বয়ংক্রিয় টেস্ট ও পোর্টেবল macOS `.app` ও Windows `.exe` বিল্ড তৈরি করা।)*

### 6. Scope (আওতা ও সীমাবদ্ধতা)
- **English:** Single-student personal local macOS (`osx-arm64`) & Windows (`win-x64`) desktop workspace with offline salted `PBKDF2-SHA256` authentication (`Register`, `Sign In`, `Sign Out / Lock`), persistent Obsidian Light/Dark/System (`Auto`) theming with live OS sync, and `10` workspace modules (`Dashboard` through `Settings`). Explicitly excludes cloud sync, external servers, fabricated telemetry, paid Apple/Authenticode signing certificates, and interactive physical Windows click-through pending manual test ([10_KNOWN_LIMITATIONS.md](./10_KNOWN_LIMITATIONS.md)).
- **বাংলা:** এটি একজন শিক্ষার্থীর ব্যক্তিগত অফলাইন macOS (`osx-arm64`) ও Windows (`win-x64`) ডেস্কটপ প্রজেক্ট, যাতে অফলাইন রেজিস্ট্রেশন/লগইন, স্থায়ী থিম ও ১০টি পূর্ণাঙ্গ মডিউল রয়েছে (ক্লাউড সিঙ্ক বা পেইড সাইনিং সার্টিফিকেট ছাড়া)।

### 7. Requirements Analysis (সিস্টেম চাহিদা বিশ্লেষণ)
- **English:** Functional requirements cover offline authentication (`PBKDF2-SHA256`, in-UI Change Password & anti-dummy rules), WAL-safe SQLite Backup & verified Restore (`DatabaseBackupService`), optional GitHub Releases update notification (`AppUpdateService` with strict allow-listed URLs), device profile picture upload (`AvatarData`), real-time cross-module Header Global Search (`Cmd+K`/`Ctrl+K`) across all `7` SQLite academic/productivity tables, validated CRUD across all modules, half-open interval routine conflict checks, composite `(CourseId, ClassDate)` attendance uniqueness, `SetNull` note protection, and keyboard-accessible Monday–Sunday weekly planning. Non-functional requirements guarantee `2`-second minimum async splash startup + safe error translation, persistent Obsidian Light/Dark/System dynamic theming & `AutoCheckUpdates` (`campusmate.db.prefs.json` + zero startup flash), `< 2 s` queries on `1,095+` rows, and `129/129` accessible button labels across `50` `.axaml` files.
- **বাংলা:** ফাংশনাল চাহিদায় রয়েছে অফলাইন লগইন, প্রতিটি মডিউলে নিরাপদ CRUD, ক্লাস টাইম ওভারল্যাপ প্রতিরোধ, ডুপ্লিকেট অ্যাটেনডেন্স রোধ ও সাপ্তাহিক স্টাডি বোর্ড; নন-ফাংশনাল চাহিদায় রয়েছে বাংলা ইউনিকোড সাপোর্ট, স্থায়ী থিম সুইচিং, দ্রুত পারফরম্যান্স (`< ২ সেকেন্ড`) ও স্ক্রিন-রিডার এক্সেসিবিলিটি।

### 8. Technology Selection (প্রযুক্তি নির্বাচনের যুক্তি)
- **English:** Documents concrete trade-off reasons for choosing `.NET 10.0 LTS` (vs EOL `.NET 8`), Avalonia `12.2.0` (native macOS UI vs Windows-only WPF), `CommunityToolkit.Mvvm 8.4.2`, EF Core `10.0.15`, SQLite, and `xunit.v3` ([10_TECHNOLOGY_STACK.md](./10_TECHNOLOGY_STACK.md)).
- **বাংলা:** WPF বা WinForms শুধু Windows-এ চলে বলে Mac-এ নেটিভ ডেস্কটপ UI বানানোর জন্য Avalonia UI বেছে নেওয়া হয়েছে। লং-টার্ম সাপোর্ট হিসেবে `.NET 10`, স্ট্রং-টাইপড ORM হিসেবে EF Core, অফলাইন এক-ফাইল ডাটাবেস হিসেবে SQLite এবং আধুনিক টেস্ট রানার হিসেবে `xunit.v3` ব্যবহৃত হয়েছে।

### 9. System Architecture (সিস্টেম আর্কিটেকচার)
- **English:** Presents the 4-layer dependency diagram (`Views -> ViewModels -> Services -> Data/Models`) from [10_SYSTEM_ARCHITECTURE.md](./10_SYSTEM_ARCHITECTURE.md), `Singleton` vs `Transient` DI wiring, `AuthView` workspace lock gate, explicit `ViewLocator`, and `BaseViewModel.OnNavigatedFrom()` cleanup (`ADR-01`–`22`).
- **বাংলা:** অ্যাপের ৪টি স্তর পুরোপুরি আলাদা: `Views` শুধু XAML পর্দা দেখায়, `ViewModels` বাটন কমান্ড ও প্রোপার্টি নিয়ন্ত্রণ করে, `Services` লজিক, পাসওয়ার্ড হ্যাশ ও গণনা চালায় এবং `Data/Models` SQLite টেবিলের সাথে যোগাযোগ করে। পেজ ছাড়ার সময় মেমোরি ও ইভেন্ট পরিষ্কার করার জন্য `OnNavigatedFrom()` ব্যবহার করা হয়েছে।

### 10. Database Design (ডাটাবেস ডিজাইন ও স্কিমা)
- **English:** Details the `8` SQLite table schemas (including salted `PasswordHash` / `PasswordSalt` + `AvatarData BLOB` columns on `Students`), database-level constraints (SQLite CHECK `CreditHours > 0 AND <= 10`, app validation `0.5–10`, `EndTime > StartTime`), unique indexes, WAL durability mode, and `4` additive migrations (`InitialCreate`, `AddNotePinning`, `AddStudentAuthentication`, `AddStudentAvatar`) from [10_DATABASE_GUIDE.md](./10_DATABASE_GUIDE.md).
- **বাংলা:** `Students`, `Courses`, `ClassSchedules`, `Attendances`, `Assignments`, `Exams`, `Notes`, ও `StudyTasks`—এই ৮টি টেবিল, `UNIQUE` ও `CHECK` কনস্ট্রেইন্ট এবং ডাটা না হারিয়ে `IsPinned` ও `PasswordHash`/`PasswordSalt` কলাম যোগ করার কোড-ফার্স্ট মাইগ্রেশন এখানে বর্ণিত।

### 11. Entity Relationship Explanation (ER ডায়াগ্রাম ও রিলেশনশিপ নীতি)
- **English:** Explains the relational model where `Courses` enforces `DeleteBehavior.Restrict` across `ClassSchedules`, `Attendances`, `Assignments`, and `Exams` to stop accidental history loss, while configuring `DeleteBehavior.SetNull` on optional `Notes` (`Note.CourseId?`).
- **বাংলা:** একটি কোর্সের অধীনে ক্লাস রুটিন, উপস্থিতি, অ্যাসাইনমেন্ট বা পরীক্ষা থাকলে `Restrict` নীতি ভুলে কোর্স মোছা আটকে দেয়। কিন্তু নোটস (`Notes`) কোর্সের বাইরেও দরকারি হওয়ায় `SetNull` নীতিতে কোর্স মুছলেও নোট `CourseId = null` হয়ে টিকে থাকে।

### 12. UI/UX Design (ডিজাইন সিস্টেম ও ভিজ্যুয়াল স্ক্রিনশট)
- **English:** Details the centralized **Obsidian** Light/Dark color tokens ([Tokens.axaml](../../CampusMate/Styles/Tokens.axaml), [ObsidianLight.axaml](../../CampusMate/Styles/Themes/ObsidianLight.axaml), [ObsidianDark.axaml](../../CampusMate/Styles/Themes/ObsidianDark.axaml)), custom SVG icons, branded `CampusMate.icns` badge, floating Global Search dropdown overlay, accessible color-blind-safe `StatusBadge` controls, shared segmented `ThemeSwitcher`, and verified Skia PNG screenshots (`28` captures including `auth-register-light.png`, `auth-login-dark.png`, `global-search-dark.png`, `dashboard-light.png`, `dashboard-dark.png`, `courses-dark.png`, `settings-patterns-dark.png`).
- **বাংলা:** `Tokens.axaml`-এ এক জায়গা থেকে লাইট ও ডার্ক থিম নিয়ন্ত্রিত হয় (`{DynamicResource}`), রঙের পাশাপাশি ডট ও টেক্সট ব্যবহার করে এক্সেসিবল ব্যাজ তৈরি হয়েছে এবং Skia ইঞ্জিন দিয়ে তোলা ২৮টি আসল স্ক্রিনশটে সব UI ও গ্লোবাল সার্চের প্রমাণ রয়েছে।

### 13. Module Descriptions (সকল ১০টি মডিউল, গ্লোবাল সার্চ ও Auth-এর সংক্ষিপ্ত বিবরণ)
- **English:** Summarizes user workflows across offline Auth (`Register`, `Sign In`, `Sign Out / Lock`), real-time Header Global Search (`GlobalSearchService` + `MainWindow` overlay), plus all `10` workspace sections ([10_COMPLETE_FEATURE_GUIDE.md](./10_COMPLETE_FEATURE_GUIDE.md)): `Dashboard`, `Student Profile`, `Courses`, `Class Routine`, `Attendance`, `Assignments`, `Exams`, `Notes`, `Study Planner`, and `Settings`.
- **বাংলা:** অফলাইন রেজিস্ট্রেশন ও লগইন ছাড়াও ড্যাশবোর্ডের ৮টি লাইভ কার্ড থেকে শুরু করে স্টুডেন্ট প্রোফাইল, কোর্স, রুটিন সংঘর্ষ যাচাই, অ্যাটেনডেন্স, অ্যাসাইনমেন্ট ডেডলাইন, পরীক্ষার কাউন্টডাউন, পিনযোগ্য নোটস, সাপ্তাহিক স্টাডি বোর্ড এবং স্থায়ী থিম/ডিবি সেটিংসের কাজ ব্যাখ্যা করে।

### 14. Implementation Details (গুরুত্বপূর্ণ কোড বাস্তবায়ন)
- **English:** Explains salted `PBKDF2-SHA256` hashing (`PasswordHasher`), atomic `IAppPreferencesService`, short-lived `IDbContextFactory` scopes, ViewModel `IsSaving` command locks, pure calculator classes, `AcademicValidators.BuildContainsLikePattern` SQL escaping (`BUG-04`), and `DatabaseErrorTranslator` SQLite error `19` handling.
- **বাংলা:** `PBKDF2` পাসওয়ার্ড হ্যাশিং, JSON থিম সেভ, প্রতিটি সার্ভিস কলে আলাদা ছোট `DbContext` ব্যবহার, ডাবল-ক্লিক ঠেকাতে `AsyncRelayCommand`, ডাটাবেস-মুক্ত ক্যালকুলেটর ক্লাস এবং সার্চে `%`/`_` ওয়াইল্ডকার্ড এস্কেপিং এখানে তুলে ধরা হয়েছে।

### 15. Testing Methodology (৫-স্তরের টেস্টিং কৌশল)
- **English:** Outlines the 5-tier testing pipeline: Pure Domain & Crypto Calculators, Isolated Temp SQLite & Preference Integration, Skia Headless Visual UI, Regression/GC/Unicode/Scale (`1,095` rows), and Standalone Packaged Launch 1/2 verification.
- **বাংলা:** শুধু ইউনিট টেস্ট নয়—`PBKDF2` নিরাপত্তা, আসল টেম্প SQLite ফাইলে CRUD, বিদেশি-চাবি (FK) যাচাই, `WeakReference` দিয়ে GC মেমোরি লিক পরীক্ষা, বাংলা ইউনিকোড সার্চ এবং আলাদা ফোল্ডারে `.app` রান করে পরীক্ষা করা হয়েছে।

### 16. Testing Results (বাস্তব টেস্টিং ফলাফল)
- **English:** Documents actual measured outcomes: **`108 / 108` passing tests**, `0` warnings/errors in Debug & Release, `0` vulnerable NuGet packages (`v1.2.0`), `1,095`-row queries well `< 2 s`, `codesign --verify --strict` Exit `0`, Launch 1/Launch 2 `LOG_BYTES=0`, `48.6 MB` `.dmg` (`123.1 MB` `.app`), and CI-published `win-x64` `-setup.exe` (`37.0 MB`) + `.zip` (`49.7 MB`) (`114.3 MB` `CampusMate.exe`) ([10_FINAL_TEST_REPORT.md](./10_FINAL_TEST_REPORT.md)).
- **বাংলা:** সর্বশেষ রানে ১০৮টি টেস্টের সব কটি পাস করেছে, কোনো বিল্ড ওয়ার্নিং বা নিরাপত্তাহীন প্যাকেজ নেই এবং প্যাকেজড অ্যাপ দুবার চালু হয়ে (`8` টেবিল, `4` মাইগ্রেশন ও শূন্য লগ এররে) ডাটা ধরে রেখেছে ও Windows `win-x64` পাবলিশ সফল হয়েছে।

### 17. Limitations (সৎ সীমাবদ্ধতাসমূহ)
- **English:** Honestly reports single-account offline storage without cloud/Forgot-Password email reset, unsigned/ad-hoc distribution (Gatekeeper `Open Anyway` on macOS, SmartScreen `More info -> Run anyway` on Windows), unencrypted non-password SQLite tables protected via OS ACLs, and interactive physical Windows PC + VoiceOver walkthrough pending manual check ([10_KNOWN_LIMITATIONS.md](./10_KNOWN_LIMITATIONS.md)). *(Note: In-Settings Change Password, WAL-safe Backup/Restore, `Cmd+K`/`Ctrl+K` Global Search, Study Planner keyboard arrows, Tactile Refresh Spin & Windows/macOS cross-platform support are all implemented and verified!)*
- **বাংলা:** একক অফলাইন অ্যাকাউন্ট (ক্লাউড/ইমেইল পাসওয়ার্ড রিসেট ছাড়া), পেইড কোড-সাইনিং না থাকা এবং আসল Windows পিসি ও VoiceOver ম্যানুয়াল চেক বাকি থাকার কথা স্পষ্টভাবে উল্লেখ করা হয়েছে।

### 18. Future Improvements (ভবিষ্যৎ উন্নয়ন পরিকল্পনা)
- **English:** Recommends supporting optional multi-profile switching, paid Apple Developer ID notarization & Windows Authenticode signing, `osx-x64`/`linux-x64` packages if requested, and completing live VoiceOver / Narrator audio review.
- **বাংলা:** ভবিষ্যতে একাধিক ইউজার প্রোফাইল সুইচিং, পেইড Apple/Windows কোড-সাইনিং ও লাইভ স্ক্রিন-রিডার অডিও টেস্ট যুক্ত করা সহজ হবে।

### 19. Conclusion (উপসংহার)
- **English:** Summarizes clean technical completion across architecture, relational integrity, automated QA verification, Apple Silicon standalone delivery, and comprehensive bilingual learning documentation.
- **বাংলা:** CampusMate একটি বাস্তবসম্মত, পরিচ্ছন্ন কোড কাঠামো, শক্তিশালী রিলেশনাল সুরক্ষা, পূর্ণাঙ্গ অটোমেটেড টেস্ট এবং বাংলা-ইংরেজি ডকুমেন্টেশনসহ বিশ্ববিদ্যালয়ে জমা ও ভাইভা প্রদর্শনের জন্য সম্পূর্ণ প্রস্তুত।

### 20. References *(Adapt Formatting to Department Guidelines / অফিশিয়াল রেফারেন্স)*
- Microsoft .NET 10.0 LTS & Entity Framework Core 10 Documentation (https://learn.microsoft.com/en-us/ef/core/)
- Avalonia UI `12.2` Documentation & Fluent2 Theme Architecture (https://docs.avaloniaui.net/)
- SQLite Documentation — `WAL` Mode & Foreign Key Constraints (https://www.sqlite.org/pragma.html)
- xUnit v3 & `Avalonia.Headless.XUnit` Documentation

---

## Part 2: 16-Step Live University Demonstration Script (`10–12 Minutes` — প্রফেসরকে দেখানোর গাইড)

| Step | What the Professor Sees (প্রফেসর কী দেখবেন?) | Action & Internal Behavior (কী করবেন ও ভেতরে কী ঘটে?) | Concept Proven (প্রমাণিত ধারণা) |
|---|---|---|---|
| **01** | Finder launch with branded icon & Login/Register | Open `CampusMate.app` -> `MigrateAsync` runs (`4` migrations + `WAL`), theme restores cleanly, offline Registration/Login screen appears *(ব্র্যান্ডেড আইকনে অ্যাপ ওপেন ও অফলাইন লগইন/রেজিস্ট্রেশন)* | Standalone `.NET 10` packaging, `PBKDF2-SHA256` auth |
| **02** | Honest empty Dashboard after Sign In | Unlock via Register/Sign In -> point out `Connected · 8 tables · 4 migrations` & `"N/A"` metrics *(শূন্য ভুয়া সংখ্যা ছাড়া পরিষ্কার ড্যাশবোর্ড)* | Auth gate -> zero fake placeholder metrics |
| **03** | **Student Profile & Live Header Sync** | Open **Student Profile** -> edit Department/Semester & save; show initials (`MN`), preserved password hash & updated sidebar footer without deleting profile *(প্রোফাইল আপডেট ও সাইডবার ফুটার সিঙ্ক)* | Single-profile invariant, unique email/ID, `SyncAuthenticatedStudent` |
| **04** | **Courses** | Add `CSE 3101`, `CSE 3205`, empty `CSE 4000`; test `< 0.5` credit error (e.g. `0`) vs `"100%"` literal search *(ভ্যালিডেশন ও ওয়াইল্ডকার্ড সেফ সার্চ)* | Draft-preserving validation, `BUG-04` SQL escape |
| **05** | **Class Routine** | Add `9:00–10:30`; test overlapping `10:00–11:00` (blocked!) then back-to-back `10:30–12:00` *(কনফ্লিক্ট আটকানো বনাম পরপর ক্লাস)* | `newStart < existingEnd && newEnd > existingStart` |
| **06** | **Attendance** | Mark Present, Absent, Late; reselect same date showing auto-Update *(ওয়েটেড হিসাব ও ডুপ্লিকেট রোধ)* | Composite key `(CourseId, ClassDate)`, weighted `%` |
| **07** | **Assignments** | Add past-due Pending (`Overdue` badge) + quick-Submit another *(স্বয়ংক্রিয় Overdue ও Submit)* | Dynamic local-calendar `Overdue` derivation |
| **08** | **Exams** | Add upcoming Midterm (+3 days) & past Quiz (-2 days) *(কাউন্টডাউন বনাম অতীতের তারিখ)* | Chronological split without fabricated grades |
| **09** | **Notes** | Create Pinned course note + Independent note -> open Reader -> dirty cancel guard *(পিন ও সেভ ছাড়া বের হওয়ায় সতর্কতা)* | Optional `CourseId`, `IsPinned`, snapshot guard |
| **10** | **Study Planner** | Toggle task **Complete**, check Progress Bar %, step Weekly Mon–Sun arrows *(সপ্তাহ পরিবর্তন ও প্রগ্রেস %)* | Zero-safe `(Completed / Total) * 100`, week math |
| **11** | **Dashboard Overview** | Return to **Dashboard** -> inspect all `8` live KPIs & urgent alerts *(সব মডিউলের লাইভ একত্রিত রূপ)* | Multi-table SQLite `DashboardService` summary |
| **12** | **Persistent Obsidian Theme & OS Sync** | Switch live between `Light`, `Dark`, and `Auto (System)` in `ThemeSwitcher` (`AppHeader` / `Settings` / `AuthView`) without restarting (persisted automatically to `campusmate.db.prefs.json`) *(রিস্টার্ট ছাড়াই লাইভ থিম বদল, OS সিঙ্ক ও সংরক্ষণ)* | `{DynamicResource}` `ThemeVariant` + `AppPreferencesService` |
| **13** | **Foreign Key Safety Demo** | Try deleting linked `CSE 3101` (blocked!); delete empty `CSE 4000` (Note remains cleanly!) *(`Restrict` ও `SetNull` লাইভ প্রমাণ)* | `DeleteBehavior.Restrict` vs `SetNull` |
| **14** | **Settings & Sign Out / Lock** | Open **Settings** (`Version 1.0.0`, `Account Security -> Protected`, DB path), then click **Sign Out / Lock** in sidebar footer *(সেটিংস দেখা ও লগআউট/লক)* | `IAppInfoService`, `IDatabasePathProvider`, `Logout()` |
| **15** | **Quit App (`Cmd+Q`)** | Exit cleanly (`desktop.Exit` disposes `ServiceProvider`) *(অ্যাপ সম্পূর্ণ বন্ধ করা)* | Safe lifecycle & WAL durability |
| **16** | **Reopen to Prove Auth & Saved Theme** | Relaunch `CampusMate.app` -> opens straight to **Sign In** cleanly in the saved theme with zero flash; log back in & confirm all records/pins reload cleanly *(সেভ থাকা থিমসহ শূন্য ফ্ল্যাশে লগইন ও সব ডাটা ফেরত)* | Persistent SQLite + PBKDF2 Auth + `.prefs.json` |
