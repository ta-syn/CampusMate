# 10 — Comprehensive University Viva Preparation Guide (`220` Q&As & Scenarios — English + বাংলা)

Grounded strictly in verified **CampusMate (`1105976`)** code (`220` total items covering `SQLCipher`, `600k` PBKDF2, `.cmvault` sync, `PagerBar` SQL paging, and `176 / 176` passing tests). Every single question includes a **concise English Viva answer** plus **সহজ বাংলা ব্যাখ্যা (clear Bangla explanation)** so you can answer confidently in either language!

---

## Section A: 50 General Project Questions & Answers

> **বাংলা মূল ধারণা (Section A — প্রজেক্ট পরিচিতি ও মূল নিয়ম):** প্রজেক্টের লক্ষ্য, ১০টি মডিউল, অফলাইন SQLite (`campusmate.db`), `Restrict` বনাম `SetNull`, ডায়নামিক `Overdue`, ওয়েটেড অ্যাটেনডেন্স ও `BUG-01`–`BUG-12` সমাধানের ৫০টি সাধারণ ভাইভা প্রশ্ন।

### 1. What is CampusMate?
CampusMate is an offline-first macOS desktop application built with C#, .NET 10, Avalonia UI, MVVM, EF Core, and SQLite that compiles to `osx-arm64` self-contained single-file ([CampusMate.csproj](../../CampusMate/CampusMate.csproj)). *(বাংলা: এটি C#, .NET 10, Avalonia UI ও SQLite দিয়ে তৈরি একটি অফলাইন ডেস্কটপ অ্যাপ যা শিক্ষার্থীর কোর্স, রুটিন, অ্যাটেনডেন্স, অ্যাসাইনমেন্ট, পরীক্ষা, নোটস ও স্টাডি প্ল্যানার একত্রিত করে।)*

### 2. Why was CampusMate developed?
Students commonly scatter timetables, attendance logs, assignment deadlines, exam schedules, and lecture notes across spreadsheets and sticky notes. CampusMate unifies them into one relational SQLite application. *(বাংলা: ছড়িয়ে থাকা একাডেমিক তথ্য এক জায়গায় নিরাপদ রিলেশনাল ডাটাবেসে গুছিয়ে রাখতে এটি তৈরি হয়েছে।)*

### 3. Who are the target users?
University and college students needing a fast, offline, subscription-free desktop manager for courses, attendance, exams, deadlines, and notes. *(বাংলা: বিশ্ববিদ্যালয় ও কলেজের শিক্ষার্থীরা, যারা ইন্টারনেট ছাড়াই নিজেদের পড়াশোনা এক জায়গায় সাজিয়ে রাখতে চান।)*

### 4. What are the 10 modules inside CampusMate?
`Dashboard`, `Student Profile`, `Courses`, `Class Routine`, `Attendance`, `Assignments`, `Exams`, `Notes`, `Study Planner`, and `Settings` mapped via `AppSection` ([AppSection.cs](../../CampusMate/Models/AppSection.cs)). *(বাংলা: ড্যাশবোর্ড থেকে সেটিংস পর্যন্ত মোট ১০টি মডিউল `AppSection` ইনামে সংজ্ঞায়িত আছে।)*

### 5. Does CampusMate require an internet connection or cloud account?
No. Everything runs 100% locally offline on SQLite (`~/Library/Application Support/CampusMate/campusmate.db`) with local salted `PBKDF2-SHA256` student registration & sign-in — zero cloud dependency. *(বাংলা: না, ইন্টারনেট বা ক্লাউড ছাড়াই সম্পূর্ণ অফলাইনে আপনার ম্যাক-এ ডাটা ও অফলাইন লগইন পাসওয়ার্ড হ্যাশ সংরক্ষিত থাকে।)*

### 6. How are the 10 modules grouped in the sidebar?
Four sidebar groups inside `MainViewModel`: `MAIN` (Dashboard, Student Profile), `ACADEMICS` (Courses, Class Routine, Attendance), `PRODUCTIVITY` (Assignments, Exams, Notes, Study Planner), and `SYSTEM` (Settings), plus a sidebar footer displaying the signed-in student and `Sign Out / Lock` action. *(বাংলা: সাইডবার ৪টি সেকশনে সাজানো এবং ফুটারে লগইনকৃত ছাত্রের নাম ও লক/লগআউট বোতাম থাকে।)*

### 7. What happens on first application launch?
`App.axaml.cs` builds the DI container, restores `IThemeService` synchronously from `campusmate.db.prefs.json` (Light/Dark/System) before showing `MainWindow` (zero startup theme flash), opens `MainWindow` displaying the Obsidian `StartupLoadingPanel` immediately, and runs `InitializeDesktopShellAsync` (`Task.Run(() => initializer.InitializeAsync(...))` off the UI thread) to apply all `4` migrations + `PRAGMA journal_mode=WAL;` before attaching `MainViewModel` (`Register`, `SetPassword`, or `Login`). *(বাংলা: চালু হলেই সাথে সাথে লোডিং পর্দা দেখায় ও মূল UI থ্রেড আটকে না রেখে ব্যাকগ্রাউন্ডে ৪টি মাইগ্রেশন প্রস্তুত করে `Register` বা `Login` পর্দা খোলে।)*

### 8. Why does the empty Dashboard show `N/A` instead of `0%` for Attendance and Study Progress?
Zero classes or tasks produce an undefined `0 / 0` ratio, not zero performance. Showing `"N/A"` avoids mathematically false percentages ([AttendanceCalculator.cs](../../CampusMate/Services/AttendanceCalculator.cs), [ProductivityCalculator.cs](../../CampusMate/Services/ProductivityCalculator.cs)). *(বাংলা: ০-কে ০ দিয়ে ভাগ করা যায় না, তাই কোনো রেকর্ড না থাকলে মিথ্যা `0%` না দেখিয়ে সৎভাবে `N/A` দেখানো হয়।)*

### 9. How does CampusMate protect existing student data when deleting a course?
`ClassSchedules`, `Attendances`, `Assignments`, and `Exams` use `DeleteBehavior.Restrict`, blocking accidental parent deletion while optional `Notes` keep data safely via `DeleteBehavior.SetNull`. *(বাংলা: রুটিন বা অ্যাসাইনমেন্ট থাকা কোর্স ডিলিট `Restrict` দিয়ে আটকানো হয়, তবে নোটস `SetNull` হয়ে আলাদা টিকে থাকে।)*

### 10. Does deleting a Note delete its linked Course?
No. `Note` holds nullable `CourseId?`; deleting a note deletes only that row while keeping `Courses` untouched. *(বাংলা: না, কোনো নোট মুছে ফেললে শুধু ওই নোটটিই যায়—মূল কোর্স অক্ষত থাকে।)*

### 11. How are overdue Assignments detected without modifying database rows?
At read time, `AcademicDeadlinesCalculator` evaluates `!isSubmitted && DateOnly.FromDateTime(dueDate) < todayLocal` dynamically without storing stale flags in SQLite. *(বাংলা: ডাটাবেসে বাড়তি `Overdue` কলাম না রেখে পড়ার সময় আজকের তারিখের সাথে মিলিয়ে ডায়নামিকভাবে হিসাব করা হয়।)*

### 12. Does a past-due `Submitted` assignment ever show as Overdue?
Never. `IsSubmitted` is checked first and returns `"Submitted"` cleanly. *(বাংলা: না, `Submitted` হয়ে গেলে নির্ধারিত তারিখ পার হলেও তা কখনো লাল `Overdue` দেখায় না।)*

### 13. Why aren't Exam scores or Pass/Fail statuses stored in CampusMate `Exams`?
By design (`Exams` models exam dates, 7 categories, rooms, syllabus notes, and live upcoming countdowns vs completed history) without fabricating unrecorded exam grades. *(বাংলা: এখানে পরীক্ষার রুটিন, রুম ও কাউন্টডাউন রাখা হয়—অনুমান করে নকল পাস/ফেল বা গ্রেড বানানো হয় না।)*

### 14. What types of Exams are supported?
Seven types defined cleanly in `ExamType`: `Quiz`, `ClassTest`, `Midterm`, `Final`, `Practical`, `Presentation`, and `Other`. *(বাংলা: Quiz, ClassTest, Midterm, Final, Practical, Presentation ও Other—এই ৭ ধরনের পরীক্ষা সমর্থিত।)*

### 15. Can students save notes without selecting a Course?
Yes! `Note.CourseId` is nullable (`int?`), supporting both course lecture notes and `Independent Notes`. *(বাংলা: হ্যাঁ, `CourseId` নালযোগ্য (`int?`) হওয়ায় কোর্স ছাড়াও সাধারণ নোট সেভ করা যায়।)*

### 16. How does Note Pinning work?
`Notes.IsPinned` (`bool`) was added cleanly in `20261128164359_AddNotePinning` with index `IX_Notes_IsPinned_UpdatedAt` so important sheets stay pinned at top across restarts. *(বাংলা: পিন করা নোটগুলো মাইগ্রেশনের মাধ্যমে যুক্ত `IsPinned` কলামের কারণে অ্যাপ রিস্টার্টের পরও সবসময় তালিকার সবার উপরে থাকে।)*

### 17. How does the dirty-edit discard guard work in Notes?
`NotesViewModel` snapshots original fields and checks `HasUnsavedChanges` before discarding or switching notes, showing confirmation first. *(বাংলা: কিছু লিখে সেভ না করে নোট বদলাতে গেলে বা বন্ধ করতে চাইলে সতর্কবার্তা দিয়ে লেখা হারানো ঠেকায়।)*

### 18. How does the Weekly Study Planner organize days?
`ProductivityCalculator.GetMondayOfWeek` anchors weeks Monday–Sunday (`((int)date.DayOfWeek + 6) % 7`), seamlessly handling month and Dec->Jan year transitions (`2026-12-28`..`2027-01-03`). *(বাংলা: প্রতি সপ্তাহ সোমবার থেকে শুরু হয়ে রবিবার শেষ হয়—মাস বা বছর বদলালেও দিন গণনা একদম ঠিক থাকে।)*

### 19. Are completed Study Tasks ever flagged Overdue?
No. `ClassifyStudyTaskStatus` returns `StudyTaskDisplayStatus.Completed` before checking due dates. *(বাংলা: না, সম্পন্ন হওয়া টাস্ক কখনোই Overdue হিসেবে লাল চিহ্নিত হয় না।)*

### 20. How is Attendance percentage calculated?
`Present / (Present + Absent + Late) * 100`. **Late** counts toward total conducted classes in the denominator, NOT Present! *(বাংলা: মোট ক্লাসের মধ্যে `Late` যোগ হয় হরের (`Total`) অংশে, উপস্থিত (`Present`) লবে নয়।)*

### 21. Why is overall Attendance weighted instead of averaging course percentages?
Simple averaging treats a 1-class course equally with a 30-class course; CampusMate sums `(TotalPresent / TotalRecords) * 100` across all logs ([AttendanceCalculator.cs](../../CampusMate/Services/AttendanceCalculator.cs)). *(বাংলা: কম ক্লাসের কোর্স আর বেশি ক্লাসের কোর্স সমান ধরলে গড় ভুল হয়, তাই সব ক্লাসের মোট যোগফল দিয়ে ওয়েটেড % হিসাব করা হয়।)*

### 22. How does Class Routine detect schedule conflicts?
Slots on the same `DayOfWeek` test half-open overlap `newStart < existingEnd && newEnd > existingStart` (excluding self ID while editing). *(বাংলা: একই দিনে নতুন ক্লাসের শুরু আগের শেষের আগে এবং নতুন শেষ আগের শুরুর পরে পড়লে কনফ্লিক্ট ধরে আটকে দেয়।)*

### 23. Are back-to-back classes (`09:00–10:30` and `10:30–12:00`) allowed?
Yes! Strict `<` and `>` mean touching boundary minutes (`10:30`) never trigger false overlaps. *(বাংলা: হ্যাঁ, `10:30` শেষ হয়ে সাথে সাথে `10:30`-এ পরের ক্লাস শুরু হতে কোনো বাধা নেই।)*

### 24. What prevents duplicate attendance records on the same course and date?
Both SQLite (`IX_Attendances_CourseId_ClassDate` unique index) and `AttendanceViewModel` auto-switching the form into Update mode! *(বাংলা: ডাটাবেসে ইউনিক ইনডেক্স এবং UI ফর্ম আপডেট মোডে চলে গিয়ে ডুপ্লিকেট এন্ট্রি আটকায়।)*

### 25. Why does CampusMate store only one Student account?
It is designed as a single-student personal offline workspace, enforcing single-profile + salted `PBKDF2-SHA256` password protection while checking unique `StudentId` and `Email`. *(বাংলা: এটি ব্যক্তিগত স্টুডেন্ট অ্যাপ, তাই একবারে একজনের অ্যাকাউন্ট রেখেই পাসওয়ার্ড সুরক্ষা, `StudentId` ও `Email` ভ্যালিডেশন মানা হয়।)*

### 26. Can the user switch between Obsidian Light, Dark, and System themes without restarting?
Yes! The shared `ThemeSwitcher` (`Light | Dark | Auto`) calls `ThemeService.SetTheme()`, mapping `Light`, `Dark`, and `System` to `ThemeVariant.Light`, `ThemeVariant.Dark`, and `ThemeVariant.Default` (with live OS theme listener hooks) across all `{DynamicResource}` styles. *(বাংলা: হ্যাঁ, অ্যাপ বন্ধ না করেই এক ক্লিকে অবসিডিয়ান লাইট, ডার্ক বা OS-এর সাথে অটো-সিঙ্ক (`Auto`) মোডে যাওয়া যায়।)*

### 27. Does the chosen Light/Dark/System theme persist after restarting CampusMate?
Yes! `ThemeService` delegates persistence cleanly to `AppPreferencesService`, saving `ThemeMode` inside `campusmate.db.prefs.json` beside `campusmate.db`, loading before `MainWindow` renders (zero flash), and defaulting safely to `AppThemeMode.System` if missing or corrupt. *(বাংলা: হ্যাঁ, `campusmate.db.prefs.json`-এ থিম পছন্দ সেভ থাকে এবং রিস্টার্টের সময় কোনো ফ্ল্যাশ ছাড়াই সরাসরি আপনার পছন্দের অবসিডিয়ান থিমে অ্যাপ খোলে।)*

### 28. How does `Global search... (⌘K)` in the top header work?
`AppHeader` binds `SearchField.Text` (`TwoWay`) to `MainViewModel.GlobalSearchText` (`Cmd+K` on macOS / `Ctrl+K` on Windows/Linux focuses & reopens results via `MainWindow.HandleShortcut` when signed in). Typing triggers a `120 ms` debounced `CancellationTokenSource` calling `GlobalSearchService.SearchAsync(...)`, which runs SQLite `EF.Functions.Like(..., ESCAPE '\')` queries across all `7` academic/productivity tables (`Courses`, `ClassSchedules`, `Attendances`, `Assignments`, `Exams`, `Notes`, `StudyTasks`), merges up to `21` balanced hits into an elevated `MainWindow` dropdown overlay with `StatusBadge` tones, jumps directly into the selected module on click, dismisses via `Esc`/backdrop/`Clear`, and resets cleanly on `Logout`. *(বাংলা: হেডারের গ্লোবাল সার্চ ১২০ মিলিসেকেন্ড ডিবাউন্স ও SQL ওয়াইল্ডকার্ড এস্কেপিংসহ ৭টি SQLite টেবিলে `Cmd+K` বা ক্লিকে খুঁজে ব্যালেন্সড রেজাল্ট দেখায়, ক্লিক করলে সরাসরি সেই মডিউলে নেয় এবং লগআউটে পরিষ্কার হয়।)*

### 29. Where is the production SQLite database stored on macOS?
`~/Library/Application Support/CampusMate/campusmate.db`, safely outside source code and `.app` binaries. *(বাংলা: অ্যাপ ফোল্ডারের বাইরে ম্যাক-এর `Application Support/CampusMate/` ফোল্ডারে থাকে যাতে বিল্ড করলে ডাটা না হারায়।)*

### 30. What is the release version and target architecture of CampusMate?
`v1.2.0+` (`main 1105976`), self-contained single-file executables targeting both Apple Silicon macOS (`osx-arm64`) and Windows 64-bit (`win-x64`). *(বাংলা: ভার্সন `1.2.0+`, macOS (`osx-arm64`) ও Windows (`win-x64`) উভয়ের জন্য সেলফ-কন্টেইন্ড সিঙ্গেল-ফাইল।)*

### 31. Does CampusMate use custom branding assets?
Yes! Custom [CampusMate.icns](../../CampusMate/Assets/CampusMate.icns) (macOS Finder/Dock Retina iconset) and [campusmate.ico](../../CampusMate/Assets/campusmate.ico) (`Window.Icon`) feature the matte-obsidian & brushed-platinum **Titanium Obsidian Cap** emblem matching the app UI. *(বাংলা: হ্যাঁ, ডিফল্ট Avalonia লোগো বদলে Obsidian থিমের সাথে মানানসই নিজস্ব ম্যাট-ব্ল্যাক ও ব্রাশড প্লাটিনাম গ্র্যাজুয়েশন ক্যাপ আইকন ব্যবহার করা হয়েছে।)*

### 32. Does CampusMate expose raw database exceptions to end users?
No. `DatabaseErrorTranslator` translates SQLite exceptions into readable `DatabaseOperationException.UserMessage` strings rendered inside `FeedbackBanner`. *(বাংলা: না, কঠিন SQL ত্রুটি না দেখিয়ে সহজ বোধগম্য বার্তা ব্যানারে দেখানো হয়।)*

### 33. What happens if database initialization fails on startup?
`App.axaml.cs` catches `DatabaseOperationException`, logs safely via trace listeners without crashing startup, and surfaces `LastErrorMessage` in Settings. *(বাংলা: ফোল্ডার লক থাকলেও অ্যাপ ক্র্যাশ না করে নিরাপদ স্ট্যাটাস Settings পেজে দেখিয়ে দেয়।)*

### 34. How many Dashboard KPIs are displayed live?
`8` live KPI cards in `UniformGrid Columns="4"` (`Courses`, `Today's Classes`, `Attendance`, `Pending`, `Overdue`, `Upcoming Exams`, `Study Notes`, `Study Progress`). *(বাংলা: ৪ কলাম ও ২ সারিতে ড্যাশবোর্ডে মোট ৮টি লাইভ সূচক কার্ড দেখানো হয়।)*

### 35. How many automated tests pass?
**`176`** passing tests (`0` failed, `0` skipped) across **`29` test suites (`31` `.cs` files)** in `CampusMate.Tests` (covering **live SQLCipher** `.dbkey`, `0600` ACLs, `v2$` `600k` PBKDF2 + lockouts & Recovery Key, bi-directional **`.cmvault` E2EE merge sync (`SyncId` + `SyncTombstone`)**, SQL `PagerBar` paging, `EF.CompileAsyncQuery`, multi-semester & GPA/CGPA, attendance skip math, Pomodoro, `.ics`, Risk Radar, AI Copilot URI guard, `Cmd+K`/`>` Command Palette, `2s` startup splash, GC leaks, Skia rendering, & zero-PII Diagnostics). *(বাংলা: মোট ১৭৬টি অটোমেটেড টেস্টের সবগুলোই কোনো স্কিপ ছাড়াই পাস করে।)*

### 36. How are UI & form visuals tested automatically without manual screenshots?
`Avalonia.Headless.XUnit` (`12.2.0`) with Skia (`UseHeadlessDrawing = false`) opens real `MainWindow`, verifies Auth, Global Search overlay, and all 10 routes across Light/Dark + multi-theme ShareBox captures + `920 × 600` resize, generating `32` PNGs. *(বাংলা: Skia ইঞ্জিন দিয়ে Auth, Global Search ও মূল UI-এর Light/Dark, শেয়ারবক্স থিম এবং ছোট স্ক্রিনের ৩২টি আসল PNG স্ক্রিনশট অটো-যাচাই হয়।)*

### 37. What major memory leak was caught and fixed during QA?
`BUG-02` & `BUG-08`: `SettingsViewModel` leaked via `ThemeChanged`, AND implementing `IDisposable` caused root DI `_disposables` to retain transient VMs. Replacing with `BaseViewModel.OnNavigatedFrom()` freed pages cleanly (`WeakReference`). *(বাংলা: `IDisposable` Root DI-তে মেমোরি আটকে রাখছিল—`OnNavigatedFrom()` দিয়ে পেজ ছাড়ামাত্র মেমোরি ফ্রি করা হয়েছে।)*

### 38. What SQL search bug was caught and fixed?
`BUG-04`: Raw `%`, `_`, `\` inside search terms matched SQLite `LIKE` wildcards. `AcademicValidators.BuildContainsLikePattern` now escapes `\`, `%`, `_` (`ESCAPE '\'`). *(বাংলা: আগে `%` লিখলে সব তথ্য চলে আসত—এখন `ESCAPE '\'` দিয়ে `"100%"` ও `"CSE_3101"` অক্ষরে অক্ষরে খোঁজা যায়।)*

### 39. Why was `IDashboardPreviewService` removed?
It was dead unused Phase 03 sample preview code left over after SQLite `DashboardService` went live (`BUG-05`). *(বাংলা: এটি পুরোনো নমুনা কোড ছিল—লাইভ ডাটাবেস ড্যাশবোর্ড চালু হওয়ায় বাড়তি ডেড কোড হিসেবে সরানো হয়েছে।)*

### 40. How was `BUG-03` concurrent deletion fixed across all 8 ViewModels?
Checked the `bool` returned from `Delete*Async` before deciding `ShowSuccess` vs `ShowError` + list reload. *(বাংলা: রেকর্ড আগেই মুছে গেলে যেন মিথ্যা সবুজ মেসেজ না দেখায়, সেজন্য `bool` ফলাফল যাচাই করা হয়।)*

### 41. What macOS code-signing lesson was learned in Phase 10 (`BUG-12`)?
Multi-file `.dll`s in `Contents/MacOS/` fail `codesign --verify --deep --strict`. Using `-p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true` passes `Exit 0`. *(বাংলা: ছড়ানো `.dll` ফাইল সাইনিংয়ে আটকে যেত; সিঙ্গেল-ফাইল পাবলিশ করলে `codesign` সম্পূর্ণ সফল হয়।)*

### 42. Is `CampusMate.app` notarized by Apple?
No — it uses local ad-hoc signing (`-`). First launch on modern macOS (Sequoia `15+`) uses **`Done` -> System Settings -> Privacy & Security -> `Open Anyway`** once cleanly without disabling Gatekeeper (`macOS 12–14` also supports `Right-click -> Open`). *(বাংলা: না, এটি লোকাল অ্যাড-হক সাইন করা; প্রথমবার `Done` চেপে `Privacy & Security -> Open Anyway` দিয়ে চালু করলে Gatekeeper বন্ধ না করেই চলে।)*

### 43. How does a user back up & restore CampusMate data safely?
Click **Settings -> Export Backup...** right inside CampusMate for an online WAL-consistent `.db` backup via `SqliteConnection.BackupDatabase(...)` (or quit `Cmd+Q` first and run CLI `sqlite3 "$DB" ".backup '$OUT'"`), and **Restore Backup...** performs header magic check (`SQLite format 3\0`), temp-copy `PRAGMA quick_check`, CampusMate table check, rollback protection, `InitializeAsync()`, and post-restore session lock ([10_BACKUP_AND_DATA_SAFETY.md](./10_BACKUP_AND_DATA_SAFETY.md)). *(বাংলা: অ্যাপ থেকেই WAL-নিরাপদ `.db` ব্যাকআপ নেওয়া যায় এবং রিস্টোরের আগে ফাইল যাচাই ও স্বয়ংক্রিয় লগআউট লক নিশ্চিত হয়।)*

### 44. Are personal developer databases ever bundled into `releases/`?
No. `package-macos.sh` deletes `*.db*` / `*.pdb`, `.gitignore` ignores `releases/`, and `campusmate.db` sits outside the repo. *(বাংলা: না, স্ক্রিপ্ট নিজ দায়িত্বে যেকোনো `.db` ফাইল বাদ দিয়ে শুধু পরিষ্কার অ্যাপ বান্ডল করে।)*

### 45. Does CampusMate support Bengali & Unicode text?
Yes! Verified in `QualityAssuranceTests.UnicodeAndBengaliText_AndBoundaryLimits_PersistSearchAndDisplayCleanly` (UTF-8 SQLite save + `"নরমালাইজেশন"` search). *(বাংলা: হ্যাঁ, বাংলা ইউনিকোড সেভ করা ও বাংলা লিখে সার্চ করা উভয়ই টেস্টে প্রমাণিত।)*

### 46. How does CampusMate avoid N+1 database query loops?
Services use eager `.Include(x => x.Course)` joins and single-pass `.GroupBy(...)` dictionaries rather than querying inside `foreach`. *(বাংলা: লুপের ভেতরে বারবার ডাটাবেসে না গিয়ে একসাথে `.Include` ও `.GroupBy` ব্যবহার করা হয়।)*

### 47. Does the macOS `.app` release run natively on Windows?
No. `.app` and `.dmg` run strictly on Apple Silicon macOS (`osx-arm64`). Building for Windows requires targeting `win-x64` cleanly. *(বাংলা: না, এটি শুধু Apple Silicon ম্যাক-এর জন্য বিল্ড ও যাচাই করা; উইন্ডোজের জন্য আলাদা `win-x64` বিল্ড লাগবে।)*

### 48. What prevents double-submissions during async saves?
`IsSaving = true` updates command `CanExecute` (`!IsSaving`) alongside `if (IsSaving) return false;` until `finally`. *(বাংলা: সেভ চলাকালীন `IsSaving` ফ্ল্যাগ বাটন লক করে রাখে যাতে ডাবল-ক্লিক না হয়।)*

### 49. What accessibility measures are verified across views?
All **`220 / 220` `<Button>` elements across `54` `.axaml` files** (`Views`, `Components` & styles) expose commands/text or `AutomationProperties.Name`, `StatusBadge` pairs color + dots + labels, `Cmd+K`/`>` opens Command Palette, `TryLeavePage` prevents losing unsaved edits, `Left`/`Right`/`Home`/`End` navigate Study Planner weekly strips, and controls set `2px` `FocusRingBrush` `:focus-visible` + sequential `TabIndex`. *(বাংলা: ২২০টি বাটনেই অ্যাক্সেসিবল নাম/হ্যান্ডলার, `২px` ফোকাস রিং, `Cmd+K` এবং অ্যারো-কি নেভিগেশন রয়েছে।)*

### 50. What still awaits human manual verification after Phase 10?
Hands-on clicking inside the desktop window ([09_MANUAL_TEST_CHECKLIST.md](../phase-09/09_MANUAL_TEST_CHECKLIST.md)), physical `Cmd+Q` -> reopen check, and live **macOS VoiceOver** testing. *(বাংলা: কোড ও অটোমেশন শেষ—শুধু নিজের হাতে মাউস দিয়ে ক্লিক করে ও VoiceOver চালিয়ে দেখা বাকি।)*

---

## Section B: 30 C# Questions & Answers

> **বাংলা মূল সারাংশ:** `class` বনাম `record`, `interface`, `<Nullable>enable</Nullable>`, `DateOnly`/`TimeOnly`, `CancellationToken`, `async/await`, `WeakReference` ও `await using` নিয়ে ৩০টি প্রশ্ন।

1. **What is C#?** Strongly-typed object-oriented language running on `.NET 10` ([CampusMate.csproj](../../CampusMate/CampusMate.csproj)). *(বাংলা: আধুনিক ও টাইপ-সেফ অবজেক্ট-ওরিয়েন্টেড প্রোগ্রামিং ভাষা।)*
2. **What is a `class` vs `record`?** `class` (`Student`, `CourseService`) holds mutable entities/services; `record` (`CourseInput`, `DashboardMetric`) gives concise immutable value-equality DTOs. *(বাংলা: `class` পরিবর্তনযোগ্য ও কাজের লজিকের জন্য, `record` হালকা ও অপরিবর্তনীয় ডেটা পাঠাতে।)*
3. **Why mark services `sealed`?** Prevents unintended subclassing and lets JIT devirtualize method calls. *(বাংলা: অপ্রয়োজনীয় ইনহেরিট্যান্স থামায় এবং রানটাইমে গতি বাড়ায়।)*
4. **Why check `ArgumentNullException.ThrowIfNull` in constructors?** Fails fast at object creation if DI omits a dependency rather than crashing later. *(বাংলা: কোনো ডিপেনডেন্সি `null` এলে সাথে সাথেই ত্রুটি ধরে দেয়।)*
5. **What is an `interface`?** Behavioral contract (`ICourseService`, `IThemeService`) enabling DI swapping and headless unit testing. *(বাংলা: বাস্তব কোড ছাড়া কাজের চুক্তিপত্র, যা DI ও টেস্টিং সহজ করে।)*
6. **What is an `enum`?** Named typed constants (`AppSection`, `AttendanceStatus`, `ExamType`) replacing typo-prone magic strings. *(বাংলা: নির্দিষ্ট ধ্রুবক নামের তালিকা, ফলে বানান ভুল হয় না।)*
7. **Properties (`get; set;`) vs private fields?** Fields (`_courseService`) hide internal storage; properties expose validated/observable access (`SearchText`). *(বাংলা: `private` ফিল্ড তথ্য লুকিয়ে রাখে, আর প্রোপার্টি নিয়ন্ত্রিতভাবে তা ব্যবহার করতে দেয়।)*
8. **What does `=>` expression-bodied syntax mean?** Concise single-expression property/method (`public bool IsDarkTheme => CurrentTheme == AppThemeMode.Dark;`). *(বাংলা: এক লাইনের ছোট মেথড বা প্রোপার্টি লেখার সংক্ষিপ্ত উপায়।)*
9. **Which access modifiers does CampusMate use?** `public` (cross-layer), `private` (internal ViewModel state), `protected` (`PageViewModelBase`), `internal` (assembly helpers). *(বাংলা: কোডের সুরক্ষা সীমা নির্ধারণের ৪টি স্তর প্রয়োজন অনুযায়ী ব্যবহৃত।)*
10. **Which collections are used?** `List<T>`, `IReadOnlyList<T>`, `ObservableCollection<T>` (live XAML item notifications), and `Dictionary<int, List<T>>` (`GroupBy`). *(বাংলা: স্থির তালিকা, পরিবর্তনশীল অবজারভেবল তালিকা ও দ্রুত খোঁজার ডিকশনারি ব্যবহৃত হয়েছে।)*
11. **Why return `IReadOnlyList<T>` from services?** Stops ViewModels from mutating shared lists directly without persisting to SQLite. *(বাংলা: যাতে UI লেয়ার ডাটাবেস সেভ ছাড়া তালিকা বদলে ফেলতে না পারে।)*
12. **What does `<Nullable>enable</Nullable>` do?** Compiler flow-analysis distinguishes non-null `string` from optional `string?` (`InstructorName?`). *(বাংলা: `null` হওয়ার ঝুঁকি কম্পাইলের সময়ই সতর্কবার্তায় ধরে দেয়।)*
13. **`string.IsNullOrWhiteSpace` vs `string.IsNullOrEmpty`?** `IsNullOrWhiteSpace` also rejects `"   \n  "` inside `AcademicValidators`. *(বাংলা: শুধু স্পেস বা ফাঁকা এন্টার দিলেও সেটিকে খালি হিসেবে ধরে বাতিল করে।)*
14. **Why use `DateOnly` and `TimeOnly` instead of `DateTime` everywhere?** Daily timetable times and calendar dates avoid UTC timezone hour-shift bugs! *(বাংলা: জন্মতারিখ, ক্লাস টাইম বা ডেডলাইনে টাইমজোনের কারণে যেন তারিখ বদলে না যায়।)*
15. **What is `CancellationToken`?** Cooperative abort token passed from `_queryCts` into EF Core `.ToListAsync(ct)`. *(বাংলা: দ্রুত টাইপ করলে পুরোনো অসমাপ্ত সার্চ কোয়েরি মাঝপথে বন্ধ করার সিগন্যাল।)*
16. **How do `async` / `await` prevent UI freezes?** Yield back to Avalonia's UI thread while awaiting SQLite I/O. *(বাংলা: ডিস্ক বা ডাটাবেস কাজের সময় উইন্ডো জমে না গিয়ে স্মুথ থাকে।)*
17. **What does `static` mean on calculators (`AttendanceCalculator`)?** Pure argument-based formulas needing zero instance allocation. *(বাংলা: অবজেক্ট না বানিয়েই সরাসরি হিসাব-নিকাশের ফাংশন চালানো যায়।)*
18. **What are extension methods?** `ConfigureServices(this IServiceCollection services)` chains cleanly onto `IServiceCollection`. *(বাংলা: বিদ্যমান ক্লাসে বাইরে থেকে নতুন ফ্লুয়েন্ট মেথড যোগ করা।)*
19. **What is `Func<AppSection, BaseViewModel>` delegate?** Typed factory letting `NavigationService` request pages lazily without referencing `IServiceProvider`. *(বাংলা: সেকশন অনুযায়ী সঠিক ViewModel বানিয়ে দেওয়ার টাইপ-সেফ ফাংশন।)*
20. **What is pattern matching (`switch` & `is { }`)?** Clean declarative branching (`section switch { ... }` & `if (databaseInitializer.LastStatus is { } s)`). *(বাংলা: কোড ছোট ও পড়তে সহজ করার আধুনিক শর্ত যাচাই পদ্ধতি।)*
21. **Why pass `StringComparison.Ordinal` in `BuildContainsLikePattern`?** Deterministic exact character replacement without locale rules. *(বাংলা: দেশের ভাষা-সেটিং ভেদে যেন এস্কেপ অক্ষরে হেরফের না হয়।)*
22. **Purpose of `try / catch / finally`?** Handles `InputValidationException`, while `finally { IsSaving = false; }` always unlocks buttons. *(বাংলা: ত্রুটি ধরার পাশাপাশি `finally` নিশ্চিত করে লোডিং স্পিনার কখনো আটকে থাকবে না।)*
23. **Why avoid empty `catch { }` blocks?** Silent catch hides bugs; `DatabaseErrorTranslator` logs/translates safely instead. *(বাংলা: ত্রুটি লুকিয়ে রাখলে ডাটা হারাতে পারে; তাই সঠিক এরর বার্তা অনুবাদ করা হয়।)*
24. **What are `[Collection("...")]` & assembly attributes?** Runtime/build metadata inspected by xUnit (`[Collection]`) and `AppInfoService`. *(বাংলা: ক্লাস বা অ্যাসেম্বলির ওপর লাগানো অতিরিক্ত তথ্য যা টেস্ট ও অ্যাপ রিড করে।)*
25. **Why use `WeakReference<SettingsViewModel>` in GC tests?** Observes object survival without pinning it in memory. *(বাংলা: গারবেজ কালেকশন পেজটিকে মেমোরি থেকে সত্যিই মুছতে পারল কি না তা মাপার জন্য।)*
26. **What does `await using` do?** Calls `DisposeAsync()` automatically when exiting scope, even after exceptions. *(বাংলা: কাজ শেষে ফাইল বা ডাটাবেস কমান্ড নিরাপদে বন্ধ হওয়া নিশ্চিত করে।)*
27. **Why did `BUG-01` stop wrapping `GetDbConnection()` in `await using`?** `DbContext` owns that connection; disposing early caused `ObjectDisposedException`. *(বাংলা: কারণ `DbContext` আগে থেকেই কানেকশনটির মালিক, তাই বাইরে থেকে বন্ধ করলে পরবর্তী কোয়েরি ভেঙে যায়।)*
28. **What is string interpolation (`$"v{Version}"`)?** Clean inline formatting inside C# strings ([MainViewModel.cs](../../CampusMate/ViewModels/MainViewModel.cs)). *(বাংলা: স্ট্রিংয়ের ভেতরে `{}` দিয়ে সরাসরি ভ্যারিয়েবল বসানোর সহজ উপায়।)*
29. **Why guard with `ArgumentNullException.ThrowIfNull(arg)`?** Modern one-line null guard throwing exact parameter name on failure. *(বাংলা: কোডের শুরুতেই স্পষ্ট প্যারামিটার নামসহ নাল চেক করার আধুনিক নিয়ম।)*
30. **Why use `double` cleanly for credits & ratios?** Handles `1.5` credits and `(double)present / total * 100.0`, preventing integer `2 / 8 == 0` truncation. *(বাংলা: পূর্ণসংখ্যার ভাগে ভগ্নাংশ হারিয়ে `0` হয়ে যাওয়া ঠেকাতে `double` ব্যবহৃত হয়।)*

---

## Section C: 25 OOP Questions & Answers

> **বাংলা মূল সারাংশ:** Encapsulation, Abstraction, Inheritance, Polymorphism ও SOLID নীতিমালা CampusMate-এ যেভাবে ব্যবহৃত হয়েছে তার ২৫টি প্রশ্ন।

1. **What are the 4 pillars of OOP?** Encapsulation, Abstraction, Inheritance, Polymorphism — all visible cleanly in CampusMate. *(বাংলা: এনক্যাপসুলেশন, অ্যাবস্ট্রাকশন, ইনহেরিট্যান্স এবং পলিমরফিজম।)*
2. **How does `BaseViewModel` use Inheritance?** `MainViewModel`, `PageViewModelBase`, and all 10 page VMs inherit `SetProperty`, `OnPropertyChanged`, and `OnNavigatedFrom()`. *(বাংলা: কমন প্রোপার্টি ও মেথড সব পেজে না লিখে একটি মূল ক্লাস থেকে উত্তরাধিকার সূত্রে পাওয়া হয়।)*
3. **How does `PageViewModelBase` avoid duplication?** Centralizes `Section`, `Title`, `Subtitle`, and `Description` once cleanly. *(বাংলা: প্রতিটি পেজের শিরোনাম ও সেকশন তথ্য একবারই বেস ক্লাসে লেখা।)*
4. **How is Encapsulation applied?** Private backing fields (`_themeService`, `_student`, `_courses`) + `private set` shield state from direct view mutation. *(বাংলা: অভ্যন্তরীণ ডাটা `private` রেখে শুধু নিরাপদ মেথড বা প্রোপার্টি দিয়ে ব্যবহার করতে দেওয়া হয়।)*
5. **Why `public` constructor + `private` helpers?** Minimal clear public contract while hiding validation/mapping internals. *(বাংলা: বাইরের কোড শুধু আসল কাজটুকু দেখবে, ভেতরের জটিলতা নয়।)*
6. **How is Abstraction applied in `Services/`?** ViewModels depend cleanly on `ICourseService`, `INoteService`, avoiding SQL/EF details. *(বাংলা: ViewModel শুধু ইন্টারফেসের মেথড জানে, SQL কীভাবে চলছে তা জানার দরকার পড়ে না।)*
7. **Give a real Polymorphism example in CampusMate.** `NavigationService` executes `previousPage?.OnNavigatedFrom()` uniformly on any page subclass. *(বাংলা: একই `OnNavigatedFrom()` কল করলে Settings ইভেন্ট ছাড়ে আর Notes সার্চ টোকেন বন্ধ করে।)*
8. **Why prefer Composition (`AttendanceViewModel` having services) over multi-level Inheritance?** Keeps hierarchies shallow while reusing `ICourseService` + `IAttendanceService`. *(বাংলা: দীর্ঘ ইনহেরিট্যান্সের বদলে একাধিক সার্ভিস ইনজেক্ট করে কাজ করা সহজ ও নমনীয়।)*
9. **What is Dependency Inversion Principle (SOLID 'D')?** High-level ViewModels depend on abstractions (`IDatabaseService`), not concrete SQLite types. *(বাংলা: উচ্চ স্তরের ক্লাস সরাসরি কনক্রিট ডাটাবেসের ওপর নির্ভর না করে ইন্টারফেসের ওপর নির্ভর করে।)*
10. **What is Single Responsibility Principle (SOLID 'S')?** `DashboardService` aggregates, `AttendanceCalculator` computes math, `DatabaseErrorTranslator` maps errors, XAML renders UI. *(বাংলা: প্রতিটি ক্লাস ঠিক একটি নির্দিষ্ট দায়িত্বই পালন করে।)*
11. **What is Open/Closed Principle (SOLID 'O')?** Adding tables/routes registers new `IEntityTypeConfiguration<T>` & `ViewLocator` lines without rewriting loops. *(বাংলা: পুরোনো মূল কোড না ভেঙে নতুন টেবিল বা মডিউল সহজে যোগ করা যায়।)*
12. **How does `ServiceRegistration` show Interface Segregation?** Small focused contracts (`IStudentService`, `ICourseService`, `INoteService`) instead of one god-interface. *(বাংলা: বিশাল এক ইন্টারফেসের বদলে প্রতিটি মডিউলের জন্য আলাদা ছোট ইন্টারফেস রাখা।)*
13. **`abstract` class (`PageViewModelBase`) vs `interface` (`ICourseService`)?** Abstract classes share fields/constructors; interfaces define multi-implementable capability contracts. *(বাংলা: অ্যাবস্ট্রাক্ট ক্লাস ফিল্ড ও কোড শেয়ার করে; ইন্টারফেস শুধু মেথডের চুক্তি দেয়।)*
14. **Why `record` DTOs for service inputs?** Immutable validated packets ensure `CourseInput` cannot mutate midway to SQLite. *(বাংলা: ভ্যালিডেশনের পর ডাটাবেসে সেভ হওয়া পর্যন্ত যেন কোনো মান না বদলায়।)*
15. **Method Overloading vs Method Overriding?** Overloading varies parameters (`DatabasePathProvider()` vs `(string path)`); overriding customizes `virtual` base behavior (`override void OnNavigatedFrom()`). *(বাংলা: একই ক্লাসে ভিন্ন প্যারামিটারে নাম এক হলে ওভারলোডিং, আর বেস ক্লাসের মেথড বদলালে ওভাররাইডিং।)*
16. **How do OOP Navigation Properties model joins?** `Course.Notes` and `Note.Course` turn foreign keys into natural C# references. *(বাংলা: ডাটাবেসের ফরেন-কি সম্পর্কগুলো C#-এ সরাসরি অবজেক্ট ও লিস্ট হিসেবে পাওয়া যায়।)*
17. **What if a subclass forgets `: base(...)` in `PageViewModelBase`?** Compile error ensures every page defines `Section` and `Title`. *(বাংলা: কম্পাইল এরর দেয়, ফলে পেজের নাম বা সেকশন ছাড়া নতুন পেজ বানানো অসম্ভব।)*
18. **Why does `ThemeService` have two constructors?** Production constructor wires `Application.Current`; test constructor injects a callback lambda cleanly! *(বাংলা: একটি আসল অ্যাপ চালাতে, আরেকটি উইন্ডো ছাড়াই ইউনিট টেস্ট করতে।)*
19. **How does CampusMate manage OOP lifetimes cleanly?** Singletons stay alive cleanly; Transient VMs release listeners in `OnNavigatedFrom()` for GC. *(বাংলা: গ্লোবাল সার্ভিস একবার থাকে আর প্রতিটি পেজ বন্ধ হওয়ার পর মেমোরি খালি করে।)*
20. **Why ban global `static List<Course>`?** Causes cross-test contamination and thread races; DI + SQLite persist deterministically. *(বাংলা: গ্লোবাল স্ট্যাটিক লিস্ট রাখলে টেস্টগুলো একে অন্যের ডাটা নষ্ট করবে।)*
21. **Why restrict `virtual` usage?** Mark concrete services/ViewModels `sealed`, opening `virtual` strictly on `OnNavigatedFrom()`. *(বাংলা: শুধু যে মেথড সত্যিই ওভাররাইড দরকার তা বাদে বাকি ক্লাস `sealed` রাখা নিরাপদ।)*
22. **DTO vs Domain Entity?** `Note` maps 1:1 to SQLite; `NoteInput` / `NoteListItem` tailor UI creation & display without exposing raw entities. *(বাংলা: এন্টিটি ডাটাবেসের সাথে যুক্ত, আর DTO শুধু পর্দায় দেখানো বা ইনপুট নেওয়ার জন্য।)*
23. **Where is the Facade pattern used?** `DatabaseInitializer` hides directory setup, migrations, `WAL` pragma, and status checks behind one `InitializeAsync()`. *(বাংলা: ডাটাবেস চালুর জটিল ধাপগুলো একক সহজ মেথডের ভেতর লুকানো আছে।)*
24. **Why `IEntityTypeConfiguration<T>` classes?** Keeps per-table fluent config isolated (`CourseConfiguration`) rather than crowding `CampusMateDbContext`. *(বাংলা: প্রতিটি টেবিলের নিয়ম আলাদা ক্লাসে রাখায় `DbContext` ছোট ও পরিচ্ছন্ন থাকে।)*
25. **Why explicit dictionary lookup inside `ViewLocator`?** Safer and linker/AOT-friendlier than reflection string-matching magic. *(বাংলা: নাম মিলিয়ে রিফ্লেকশনের চেয়ে ডিকশনারিতে সরাসরি ম্যাপিং দ্রুত ও নির্ভুল।)*

---

## Section D: 25 MVVM & Avalonia Questions & Answers

> **বাংলা মূল সারাংশ:** Avalonia `.axaml`, `ViewLocator`, কম্পাইল্ড বাইন্ডিং, `{DynamicResource}`, থিম টোকেন, কমান্ড বাইন্ডিং ও Skia হেডলেস টেস্ট নিয়ে ২৫টি প্রশ্ন।

1. **What is Avalonia UI?** Cross-platform .NET UI framework rendering native/Skia XAML UIs on macOS, Linux, and Windows. *(বাংলা: ম্যাক, উইন্ডোজ ও লিনাক্সে চলার উপযোগী .NET ডেস্কটপ UI ফ্রেমওয়ার্ক।)*
2. **Why choose Avalonia over WPF or WinForms?** WPF/WinForms work only on Windows; CampusMate targets Apple Silicon macOS (`osx-arm64`). *(বাংলা: WPF শুধু উইন্ডোজে চলে, কিন্তু আমাদের প্রজেক্ট Apple Silicon Mac-এ চালানোর জন্য।)*
3. **What is `.axaml`?** Avalonia's declarative XML markup defining visual trees, styles, templates, and bindings. *(বাংলা: Avalonia-র UI ডিজাইন ও বাইন্ডিং লেখার XAML ফাইল এক্সটেনশন।)*
4. **Name the 3 parts of MVVM.** **Model** (Entities/Services), **View** (`.axaml`), **ViewModel** (observable properties & commands). *(বাংলা: মডেল (ডেটা), ভিউ (ডিজাইন) ও ভিউ-মডেল (লজিক ও স্টেট)।)*
5. **What is `DataContext`?** Links a View (`DashboardView`) cleanly to its ViewModel (`DashboardViewModel`) via `ViewLocator`. *(বাংলা: কোন View কোন ViewModel থেকে তথ্য দেখাবে তা ঠিক করে দেয়।)*
6. **How does `ViewLocator` resolve screens?** Checks `param is BaseViewModel`, instantiates the registered View constructor from a static dictionary. *(বাংলা: ViewModel দেখে স্বয়ংক্রিয়ভাবে তার সাথে মেলানো `.axaml` পেজ তৈরি করে দেখায়।)*
7. **What are Compiled Bindings (`x:DataType`)?** Validates `{Binding ...}` paths at compile time rather than failing silently at runtime! *(বাংলা: কম্পাইল করার সময়ই বাইন্ডিং নামের বানান ভুল ধরে ফেলে।)*
8. **How does `ObservableObject` refresh UI?** Implements `INotifyPropertyChanged`; `SetProperty` emits `PropertyChanged` events cleanly. *(বাংলা: প্রোপার্টির মান বদলালে সাথে সাথেই XAML কন্ট্রোল আপডেট করতে জানায়।)*
9. **`List<T>` vs `ObservableCollection<T>` in XAML?** `IReadOnlyList` suffices on full collection replacement; `ObservableCollection` emits individual item add/remove updates. *(বাংলা: পুরো তালিকা বদলালে `List`, আর তালিকা থেকে একটি আইটেম যোগ/বাদ করলে `ObservableCollection` কাজে লাগে।)*
10. **`{DynamicResource}` vs `{StaticResource}`?** `StaticResource` resolves once (`IconSun`); `DynamicResource` updates live (`CardSurfaceBrush`) when themes switch. *(বাংলা: থিম বদলালে `DynamicResource` সাথে সাথে রঙ বদলায়, `StaticResource` নয়।)*
11. **How do Obsidian Light, Dark, and System themes switch live?** `Tokens.axaml` includes `ThemeDictionaries` (`ObsidianLight.axaml` / `ObsidianDark.axaml`); updating `RequestedThemeVariant` (or receiving live OS `System` appearance events) repaints dynamic brushes instantly with zero flash. *(বাংলা: `Tokens.axaml`-এ অবসিডিয়ান দুই থিমের রঙ রাখা আছে—`Light`, `Dark` বা OS `Auto` বদলালেই পুরো অ্যাপের রঙ সাথে সাথে বদলে যায়।)*
12. **Why separate `PrimaryButtonTextBrush` per theme?** Obsidian Dark `#E4E4E7` silver primary buttons invert to `#09090B` black text for maximum contrast, whereas Obsidian Light `#18181B` dark primary buttons invert to white `#FFFFFF`. *(বাংলা: অবসিডিয়ান ডার্কে উজ্জ্বল সিলভার বোতামে কালো লেখা এবং লাইটে গাঢ় কালো বোতামে সাদা লেখা সর্বোচ্চ কনট্রাস্ট দেয়।)*
13. **`UserControl` vs `TemplatedControl` (`ContentControl`)?** `UserControl` (`CourseCard`) bundles fixed UI; `ContentControl` (`PageContainer`, `FormField`) wraps arbitrary inner `{TemplateBinding Content}`. *(বাংলা: নির্দিষ্ট কার্ড বানাতে `UserControl`, আর ভেতরে অন্য ডিজাইন বসাতে `ContentControl` ব্যবহার হয়।)*
14. **How do CSS-like `Classes` toggles work?** `Classes.active="{Binding IsSelected}"` applies `AppStyles.axaml` rules declaratively without C# brush logic. *(বাংলা: শর্ত সাপেক্ষে CSS-এর মতো বাটনের রঙ বা বর্ডার বদলানো যায়।)*
15. **Why use `PathIcon` (`StreamGeometry`) over emojis?** Crisp at Retina DPI and follows theme `Foreground` color cleanly. *(বাংলা: ভেক্টর আইকন যেকোনো রেজল্যুশনে ফাটে না ও থিমের সাথে রঙ মেলায়।)*
16. **Why retain half-typed form inputs on validation failure?** Lets users fix one red error field without retyping Title or Notes! *(বাংলা: ফর্ম ভুল হলে পুরো লেখা মুছে না দিয়ে শুধু ভুল ঘরটি ঠিক করার সুযোগ দেয়।)*
17. **What keeps UI responsive during disk reads?** `await` yields back to `Dispatcher.UIThread` cleanly while SQLite runs asynchronously. *(বাংলা: ডাটাবেস লোডিংয়ের সময় স্ক্রিন ফ্রিজ না হয়ে কাজ চলতে থাকে।)*
18. **What does `CommandParameter` pass?** Supplies clicked record or `AppSection` cleanly to a ViewModel `ICommand` in XAML. *(বাংলা: কোন কার্ডে বা কোন মেনুতে ক্লিক হয়েছে তা কোড ছাড়াই XAML থেকে কমান্ডে পাঠায়।)*
19. **Why set `x:Name="ShellWindow"` on `MainWindow`?** Lets nested `ItemsControl` rows bind upward cleanly to `#ShellWindow.((vm:MainViewModel)DataContext).NavigateCommand`. *(বাংলা: সাইডবারের ছোট আইটেমগুলো যাতে মূল উইন্ডোর নেভিগেশন কমান্ড খুঁজে পায়।)*
20. **How does responsive layout handle `920 × 600` windows?** `MinWidth="920"`, `MinHeight="600"`, responsive grids, and `ScrollViewer`s prevent clipped buttons (`HeadlessUiRenderTests`). *(বাংলা: ছোট ল্যাপটপ স্ক্রিনেও কোনো লেখা বা বাটন কেটে না যাওয়ার জন্য মিনিমাম সাইজ ও গ্রিড ব্যবহার।)*
21. **How does `ThemeService` protect UI threads?** `Dispatcher.UIThread.CheckAccess()` / `Post()` ensures `RequestedThemeVariant` changes only on the UI thread. *(বাংলা: অন্য থ্রেড থেকে কল করলেও নিরাপদে মূল UI থ্রেডে গিয়ে থিম বদলায়।)*
22. **Why keep `.axaml.cs` code-behind nearly empty?** Ensures 100% of navigation and CRUD behaviors stay testable inside ViewModels cleanly! *(বাংলা: কোড-বিহাইন্ডে লজিক থাকলে অটো-টেস্ট করা কঠিন; ViewModel-এ থাকায় সহজে টেস্ট হয়।)*
23. **How do Skia UI tests capture PNGs without a physical display?** `Avalonia.Headless` sets `UseHeadlessDrawing = false` (Skia engine) and calls `CaptureRenderedFrame()`. *(বাংলা: মনিটরে উইন্ডো না খুলেও Skia গ্রাফিক্স ইঞ্জিনের মাধ্যমে আসল পিক্সেল ছবি তৈরি করে।)*
24. **Why build custom `ConfirmationDialog` overlays instead of native OS popups?** Uniform Light/Dark theme consistency AND automated testing via `ConfirmDeleteCommand`! *(বাংলা: সব OS-এ একই ডিজাইন থাকে ও টেস্ট কোড দিয়ে বাটন চেক করা যায়।)*
25. **Why annotate buttons with `AutomationProperties.Name`?** Enables macOS **VoiceOver** / Windows **Narrator** narration (`220 / 220` accessible buttons verified across `54` `.axaml` files). *(বাংলা: দৃষ্টিপ্রতিবন্ধী ও কিবোর্ড ব্যবহারকারীদের স্ক্রিন-রিডারে প্রতিটি বাটনের নাম স্পষ্ট পড়ে শোনাতে।)*

---

## Section E: 25 Database & EF Core Questions & Answers

> **বাংলা মূল সারাংশ:** `IDbContextFactory`, ৮টি SQLite টেবিল, `WAL` মোড, `ForeignKeys=True`, `MigrateAsync`, `Restrict` বনাম `SetNull`, `.AsNoTracking()`, ও `LIKE` এস্কেপিং (`BUG-04`) সম্পর্কে ২৫টি প্রশ্ন।

1. **What is SQLite?** Embedded serverless relational SQL engine storing all tables in one portable OS file. *(বাংলা: আলাদা সার্ভার ছাড়াই এক ফাইলে পুরো রিলেশনাল ডাটাবেস রাখার ইঞ্জিন।)*
2. **What is EF Core?** Microsoft's typed ORM translating C# LINQ and entity changes into safe parameterized SQL. *(বাংলা: C# অবজেক্ট ও LINQ দিয়ে নিরাপদ SQL চালানোর ব্রিজ।)*
3. **`DbContext` vs `DbSet<T>`?** `CampusMateDbContext` represents a unit-of-work session; `DbSet<Course>` represents the `Courses` table. *(বাংলা: `DbContext` হলো পুরো সেশন, আর `DbSet<T>` হলো ভেতরের এক একটি টেবিল।)*
4. **Why register `IDbContextFactory<CampusMateDbContext>` instead of singleton `DbContext`?** Opens short-lived scoped contexts (`await using var context = ...`) per method, preventing stale tracking caches & thread hazards. *(বাংলা: প্রতিটি কাজে আলাদা শর্ট-লাইভড কন্টেক্সট খোলায় পুরোনো ক্যাশ বা থ্রেড ক্র্যাশ হয় না।)*
5. **List all `10` SQLCipher tables (`Initial 8` + Phases III–XII expansion).** `Students`, `Semesters`, `Courses`, `ClassSchedules`, `Attendances`, `Assignments`, `Exams`, `Notes`, `StudyTasks`, `SyncTombstones`. *(বাংলা: প্রাথমিক ৮টি ও পরবর্তীতে যুক্ত `Semesters` + `SyncTombstones` সহ মোট ১০টি SQLCipher টেবিল।)*
6. **Where is `campusmate.db` saved and why NOT in `bin/`?** `~/Library/Application Support/CampusMate/campusmate.db` (`%LocalAppData%\CampusMate\` on Windows), preventing accidental deletion during `dotnet clean` or app upgrades. *(বাংলা: `bin/` ফোল্ডার ডিলিট হলে বা কোড আপডেট করলে যেন শিক্ষার্থীর ডাটা মুছে না যায়।)*
7. **Why enable `ForeignKeys = true` & `SqliteHardeningInterceptor`?** SQLite disables FK checks by default; `SqliteHardeningInterceptor` enforces `PRAGMA foreign_keys = ON`, `busy_timeout = 5000`, `synchronous = NORMAL`, `temp_store = MEMORY`, and `secure_delete = ON`. *(বাংলা: SQLite-এ ফরেন-কি ও নিরাপত্তা PRAGMA প্রতিটি কানেকশনে চালু রাখা হয়।)*
8. **Why enable `PRAGMA journal_mode=WAL;` & SQLCipher AES-256?** Write-Ahead Logging protects crash durability and concurrent reads, while `SQLitePCLRaw.bundle_e_sqlcipher` (`2.1.11`) + `.dbkey` encrypts the live database on disk! *(বাংলা: WAL ক্র্যাশ প্রতিরোধ করে এবং SQLCipher লাইভ ডাটাবেস এনক্রিপ্ট করে রাখে।)*
9. **What are the `9` additive EF Core migrations in `CampusMate/Data/Migrations/`?** Tracked in `__EFMigrationsHistory`: `InitialCreate`, `AddNotePinning`, `AddStudentAuthentication`, `AddStudentAvatar`, `AddPhaseTwoPerfAndSecurity`, `AddPhaseThreeAcademicIntelligence`, `AddPhaseFourRichWorkspace`, `AddPhaseTenCheckConstraintsAndIndexes`, and `AddPhaseTwelveSyncIdsAndTombstones`. *(বাংলা: ডাটা না মুছে ধাপে ধাপে স্কিমা ও এনক্রিপশন/সিঙ্ক কলাম যোগ করার ৯টি মাইগ্রেশন।)*
10. **`MigrateAsync()` vs `EnsureCreated()` vs `EnsureDeleted()`?** `EnsureCreated` skips migration history; `EnsureDeleted` destroys data; **`MigrateAsync()`** upgrades existing populated user DBs safely! *(বাংলা: `MigrateAsync()` আগের সেভ করা ডাটা না মুছে নিরাপদভাবে নতুন কলাম যোগ করে।)*
11. **Course deletion rules (`Restrict` vs `SetNull`)?** Linked Schedules, Attendance, Assignments, Exams block deletion (`Restrict`); optional `Notes` retain content with `CourseId = null` (`SetNull`). *(বাংলা: একাডেমিক রেকর্ড থাকলে ডিলিট আটকায়, আর শুধু নোট থাকলে তা আলাদা নোট হিসেবে বেঁচে থাকে।)*
12. **Which `UNIQUE` constraints guard data?** `Students.StudentId`, `Students.Email`, `Courses.CourseCode` (`COLLATE NOCASE`), and `Attendances.(CourseId, ClassDate)`. *(বাংলা: একই আইডি, ইমেইল, কোর্স কোড বা একই তারিখে দুইবার উপস্থিতি ঢুকতে দেয় না।)*
13. **Which `CHECK` constraints enforce integrity inside SQLite?** `CreditHours > 0 AND CreditHours <= 10` (with app validator `MinCreditHours = 0.5`) and `EndTime > StartTime`. *(বাংলা: C# ভ্যালিডেশনের বাইরেও ডাটাবেস লেভেলে ভুল ক্রেডিট বা সময় ঠেকায়।)*
14. **How do Enums store cleanly in SQLite?** As human-readable strings (`HasConversion<string>()`) rather than raw integers. *(বাংলা: `0, 1, 2` সংখ্যার বদলে পরিষ্কার `"Midterm"` বা `"Submitted"` টেক্সট হিসেবে সেভ হয়।)*
15. **How do multi-step failures avoid half-saved data?** `DatabaseService.ExecuteInTransactionAsync` invokes `RollbackAsync()` immediately on failure. *(বাংলা: মাঝপথে কোনো এরর হলে ট্রানজেকশন রোলব্যাক করে সব আগের অবস্থায় ফিরিয়ে দেয়।)*
16. **How did `BUG-01` fix EF Core connection lifetimes?** Stopped putting borrowed `GetDbConnection()` in `await using` so `DbContext` keeps ownership cleanly. *(বাংলা: শুধু `DbCommand`-এ `await using` রেখে মূল কানেকশন আগেভাগে বন্ধ হওয়া থামানো হয়েছে।)*
17. **When is `.AsNoTracking()` applied?** Across all read-only queries (`GetNotesAsync`, `GetDashboardSnapshotAsync`) to skip snapshot memory overhead. *(বাংলা: শুধু স্ক্রিনে দেখানোর সময় ব্যবহার হয়, ফলে মেমোরি ও সময় কম লাগে।)*
18. **When are entities tracked instead?** Inside `Update*Async` and `Delete*Async` so `SaveChangesAsync()` writes tracked column diffs cleanly. *(বাংলা: এডিট বা ডিলিট করার সময় EF-কে পরিবর্তন চিনতে ট্র্যাকিং চালু রাখা হয়।)*
19. **Why use `.Include(x => x.Course)`?** Loads `CourseCode` / `CourseName` in a single SQL `JOIN`, preventing slow N+1 loops! *(বাংলা: লুপে আলাদা কুয়েরি না চালিয়ে এক SQL JOIN-এ কোর্সের নাম নিয়ে আসে।)*
20. **How did `BUG-04` harden SQL `LIKE` search?** `BuildContainsLikePattern` escapes `\`, `%`, `_` cleanly (with `\` escaped **first**) + `EF.Functions.Like(col, pattern, "\\")`. *(বাংলা: `%` ও `_` ওয়াইল্ডকার্ড এস্কেপ করায় `"100%"` খুঁজলে একদম সঠিক নোটই আসে।)*
21. **Can EF Core LINQ suffer SQL injection?** No — parameters bind cleanly as `@__pattern_0`; zero `FromSqlRaw` string concatenation exists. *(বাংলা: প্যারামিটারাইজড LINQ হওয়ায় ইনপুট বক্সে SQL লিখে হ্যাক করা সম্ভব নয়।)*
22. **Why `DateTime.UtcNow` for audit timestamps vs local dates for deadlines?** UTC gives consistent global creation/edit logs while local dates match the student's actual macOS calendar day! *(বাংলা: তৈরির সময় UTC-তে একরকম থাকে, আর পরীক্ষার বা কাজের তারিখ আপনার ম্যাকের আজকের দিনের সাথে মেলে।)*
23. **How does `DatabaseErrorTranslator` distinguish SQLite errors?** Inspects `SqliteErrorCode` (`19` constraint -> distinguishes `UNIQUE`, `FOREIGN KEY`, `CHECK`; `5/6` -> `DatabaseLocked`). *(বাংলা: এরর কোড দেখে বলে দেয় সমস্যা কি ডুপ্লিকেট আইডি নাকি ফরেন-কি।)*
24. **Why add composite index `Notes.(IsPinned, UpdatedAt)`?** Sorts pinned sheets first and most recent notes next directly inside SQLite index scans. *(বাংলা: পিন করা ও নতুন নোট আলাদা করে খুব দ্রুত সাজিয়ে দেখাতে সাহায্য করে।)*
25. **Why commit `CampusMateDbContextModelSnapshot.cs`?** EF Core compares future entity edits against that snapshot cleanly to generate minimal migrations. *(বাংলা: ভবিষ্যতে নতুন কলাম যোগ করলে EF এই স্ন্যাপশট দেখে পার্থক্য বুঝতে পারে।)*

---

## Section F: 20 Software Testing Questions & Answers

> **বাংলা মূল সারাংশ:** ইউনিট, আসল টেম্প SQLite ইন্টিগ্রেশন, Skia ভিজ্যুয়াল UI, `WeakReference` (`NoInlining`), `1,095`-রো স্কেল টেস্ট ও `BUG-12` কোড-সাইনিং যাচাই নিয়ে ২০টি প্রশ্ন।

1. **Why test thoroughly when compilation succeeds with 0 warnings?** Compilers verify syntax, NOT division-by-zero (`2 / 8`), memory leaks (`BUG-08`), SQL wildcards (`BUG-04`), concurrent deletes (`BUG-03`), or macOS `codesign` errors (`BUG-12`). *(বাংলা: কম্পাইলার সিনট্যাক্স দেখে—গাণিতিক ভুল, মেমোরি লিক বা UI কেটে যাওয়া কম্পাইলার ধরতে পারে না।)*
2. **QA vs QC/Testing?** **QA** prevents bugs through clean architecture/formatting gates; **QC** detects defects via test runs and screenshot reviews. *(বাংলা: QA বাগ হতে না দেওয়ার নিয়ম, আর QC হলো চালিয়ে পরীক্ষা করে বাগ ধরা।)*
3. **What is Unit Testing?** Fast DB-free verification of pure static methods (`AttendanceCalculator`, `ProductivityCalculator`, `AcademicValidators`, `PasswordHasher`). *(বাংলা: ডাটাবেস বা পর্দা ছাড়াই একক ফাংশনের হিসাব দ্রুত যাচাই করা।)*
4. **What is Integration Testing?** Exercising `ViewModel -> Service -> EF Core -> Temp SQLite` layers working together end-to-end. *(বাংলা: সব স্তর একসাথে আসল টেম্প ডাটাবেসসহ ঠিকমতো কাজ করছে কি না দেখা।)*
5. **What is Regression Testing?** Re-running all **`176`** tests after every change so fixes never break old features. *(বাংলা: নতুন কোড বসানোর পর আগের ফিচারগুলো অক্ষত আছে কি না তা পুনরায় পরীক্ষা।)*
6. **What is E2E Testing?** Executing full student workflows -> container teardown -> Session 2 cold restart verifying persistence (`QualityAssuranceTests`). *(বাংলা: অ্যাপ শুরু থেকে ডাটা সেভ, বন্ধ এবং পুনরায় চালিয়ে সব ডেটা ফেরত আসা পর্যন্ত পূর্ণ পরীক্ষা।)*
7. **What is an Assertion?** Executable verification (`Assert.Equal`, `Assert.ThrowsAsync`, `Assert.False`) proving behavior matches expectation. *(বাংলা: বাস্তব ফলাফল প্রত্যাশার সাথে মিলল কি না তা কোডে নিশ্চিত করার যাচাই।)*
8. **What is Boundary Value Analysis (BVA)?** Testing exact edge limits: `CreditHours` (`0` vs `0.5` vs `10` vs `10.1`), `Note.Title` (`160` vs `161`), Mon–Sun week end (`Dec 28..Jan 3`). *(বাংলা: সর্বোচ্চ বা সর্বনিম্ন সীমার ঠিক ভেতরের ও ঠিক বাইরের মান দিয়ে পরীক্ষা করা।)*
9. **What is Edge Case / Negative Testing?** Feeding invalid blanks, `"---"` punctuation notes, `"100%"` SQL wildcards, missing IDs (`999`), and `EndTime <= StartTime`. *(বাংলা: ভুল ইনপুট বা ব্যতিক্রমী পরিস্থিতি দিলে অ্যাপ নিরাপদভাবে আটকায় কি না দেখা।)*
10. **Why real temporary SQLite files over EF `InMemoryDatabase`?** EF `InMemory` silently ignores `ForeignKeys=True`, `CHECK`, `UNIQUE`, transactions, and SQLite `LIKE` wildcards! *(বাংলা: `InMemory` ফরেন-কি বা `LIKE` ওয়াইল্ডকার্ড চেক করে না, তাই আসল SQLite ফাইলেই টেস্ট করা হয়।)*
11. **How do tests avoid polluting `campusmate.db`?** Passing isolated temp GUID paths inside `Path.GetTempPath()` deleted cleanly inside `Dispose()`. *(বাংলা: প্রতিটি টেস্ট আলাদা টেম্পোরারি ফাইলে চলে, আসল অ্যাপের ডাটাবেসে কখনো হাত দেয় না।)*
12. **What does `[Collection("AvaloniaUiState")]` protect?** Serializes UI/theme fixtures mutating global `Application.Current` so parallel workers never race. *(বাংলা: একই সাথে থিম বদলানো দুটি টেস্ট যেন একে অপরের ফলাফল গুলিয়ে না ফেলে।)*
13. **Why pass `TestContext.Current.CancellationToken` (`xUnit1051`)?** Lets xUnit abort hung async queries cleanly. *(বাংলা: টেস্ট বাতিল করলে ডাটাবেস কাজও সাথে সাথে নিরাপদে থেমে যায়।)*
14. **Why `[MethodImpl(MethodImplOptions.NoInlining)]` on the GC leak test?** Stops JIT stack frames from holding hidden references to `SettingsViewModel` while asserting `!weakRef.TryGetTarget(out _)`. *(বাংলা: কম্পাইলার অপ্টিমাইজেশনের কারণে যেন টেস্ট ফাংশনের স্ট্যাকে পেজটি আটকে না থাকে।)*
15. **How do debounced search tests stay deterministic without `Thread.Sleep`?** Tests `await vm.PendingQueryTask` directly on ViewModels! *(বাংলা: অনুমান করে অপেক্ষা না করে সরাসরি সার্চের অ্যাসিঙ্ক টাস্ক শেষ হওয়ার অপেক্ষা করে।)*
16. **How did tests eliminate midnight flakiness?** Methods accept optional `DateTime? nowOverride` locking fixed dates cleanly. *(বাংলা: ঘড়ির কাঁটা রাত ১২টা পার হয়ে যেন টেস্ট ফেইল না করে সেজন্য স্থির তারিখ পাঠানো হয়।)*
17. **What does `1,095`-row scale test verify?** Seeds `1,095+` rows across 6 tables and proves searches & 8-module Dashboard snapshot run under `< 2,000 ms`. *(বাংলা: হাজারের বেশি ডাটা থাকলেও অ্যাপ ২ সেকেন্ডের কম সময়ে দ্রুত চলে কি না তা প্রমাণ করে।)*
18. **What did visual PNG inspection catch that builds missed?** Clipped filter labels (`Phase 07`) and stale caption copy (`BUG-09` inside `settings-patterns-dark.png`). *(বাংলা: কোড ঠিক থাকলেও ছবির স্ক্রিনশট দেখে কাটা লেখা ও পুরোনো কপি ধরা পড়ে।)*
19. **Why separate Skia/Launch automation from Manual Testing?** Skia proves rendering/bindings cleanly, whereas physical mouse drag, trackpad feel, and VoiceOver audio still require human execution ([09_MANUAL_TEST_CHECKLIST.md](../phase-09/09_MANUAL_TEST_CHECKLIST.md)). *(বাংলা: অটো-টেস্ট রেন্ডারিং দেখায়, আর মানুষের মাউস-ফিল ও VoiceOver অডিও হাতে চালিয়েই দেখতে হয়।)*
20. **What caught `BUG-12` during Phase 10?** Executing `codesign --verify --deep --strict` directly on the assembled `.app` bundle cleanly! *(বাংলা: শুধু `dotnet publish` সফল হলেই থেমে না গিয়ে অ্যাপলের সাইনিং টুল চালানোয় বাগটি ধরা পড়ে।)*

---

## Section G: 15 Project Architecture Questions & Answers

> **বাংলা মূল সারাংশ:** ৪-স্তরের ডিপেনডেন্সি, `Func<AppSection, BaseViewModel>`, কেন্দ্রীয় ভ্যালিডেশন, `OnNavigatedFrom()`, অ্যাসেট অপ্টিমাইজেশন ও এক্সটেনসিবিলিটি নিয়ে ১৫টি প্রশ্ন।

1. **Describe the 4 layers of CampusMate's architecture.** `Views` (AXAML) -> `ViewModels` -> `Services` -> `Data/Models` (strictly downward dependencies). *(বাংলা: ভিউ -> ভিউমডেল -> সার্ভিস -> ডাটা/মডেল—সব নির্ভরতা শুধু ওপর থেকে নিচে নামে।)*
2. **How do modules share `Courses` cleanly?** `ICourseService` owns courses while Routine, Attendance, Assignments, Exams, Notes, and Dashboard consume via FKs & services. *(বাংলা: কোর্সের ডুপ্লিকেট না করে এক জায়গার কোর্স তথ্য বাকি মডিউলগুলোতে ফরেন-কি দিয়ে শেয়ার হয়।)*
3. **Why inject `Func<AppSection, BaseViewModel>` into `NavigationService` instead of `IServiceProvider`?** Eliminates the Service Locator anti-pattern and documents every valid route explicitly. *(বাংলা: অস্পষ্ট সার্ভিস-লোকেটর এড়িয়ে নির্দিষ্ট ১০টি পেজ স্পষ্টভাবে ম্যাপ করে দেওয়া।)*
4. **How does `DashboardService` keep numbers synchronized with modules?** Shares pure calculators and queries live SQLite tables via `IDbContextFactory` cleanly. *(বাংলা: আলাদা করে সূত্র না লিখে মডিউলের ক্যালকুলেটরগুলোই ড্যাশবোর্ডে শেয়ার করে।)*
5. **Where do shared validation rules live and why?** Inside static `AcademicValidators` so UI forms, backend services, and tests enforce identical bounds. *(বাংলা: এক কেন্দ্রীয় জায়গায় নিয়ম থাকায় UI ও ডাটাবেস সেভ—দুই জায়গাতেই সমান সুরক্ষা মেলে।)*
6. **Why isolate `Calculators` from SQLite services?** Pure functions need zero `DbContext`, making math crystal-clear and millisecond-testable. *(বাংলা: ডাটাবেস ছাড়া হিসাবের ফাংশনগুলো আলাদা রাখায় দ্রুত ও নির্ভুল ইউনিট টেস্ট হয়।)*
7. **Why avoid business logic in `.axaml.cs`?** Code-behind stays `InitializeComponent()` only so 100% logic tests inside `CampusMate.Tests` cleanly. *(বাংলা: UI ফাইলের ভেতর কোড রাখলে অটোমেটেড টেস্ট করা যায় না।)*
8. **How does the shared Component Kit prevent XAML duplication?** Reusable wrappers (`PageContainer`, `FormField`) and semantic cards (`SectionHeader`, `StatusBadge`, `FeedbackBanner`, `ConfirmationDialog`, `SummaryCard`) live once in `Views/Components/`. *(বাংলা: একই ব্যানার, কার্ড বা কনফার্ম ডায়ালগ বারবার না লিখে একবার বানিয়ে সব পেজে ব্যবহার।)*
9. **Purpose of the 22 ADRs (`ADR-01`–`22`)?** Document *why* decisions won, rejected alternatives, and trade-offs ([ARCHITECTURE_DECISIONS.md](../reference/ARCHITECTURE_DECISIONS.md)). *(বাংলা: কোন প্রযুক্তি কেন নেওয়া হলো ও কী বাদ দেওয়া হলো তার লিখিত যুক্তি।)*
10. **How does `OnNavigatedFrom()` balance DI lifetimes?** Cleans Transient VM listeners deterministically without root DI holding `IDisposable` references (`BUG-08`). *(বাংলা: `IDisposable` ছাড়াই পেজ ছাড়ার মুহূর্তে ইভেন্ট ও টোকেন নিরাপদে বন্ধ করে।)*
11. **What executes on clean exit (`App.axaml.cs`)?** `desktop.Exit` calls `_serviceProvider.Dispose()`, disposing singletons gracefully. *(বাংলা: অ্যাপ বন্ধ করার সময় সব সিঙ্গেলটন রিসোর্স নিয়ম মেনে ডিস্পোজ হয়।)*
12. **Why `Design` package with `<PrivateAssets>all</PrivateAssets>`?** Keeps design-time EF migration scaffolding tools out of `CampusMate.app`. *(বাংলা: শুধু ডেভেলপমেন্টের মাইগ্রেশন টুল যেন ইউজার অ্যাপের সাইজ না বাড়ায়।)*
13. **Why strip DevTools conditionally (`#if DEBUG`)?** Ships Avalonia DevTools during development while stripping them cleanly from Release (`CampusMate.app`). *(বাংলা: ডিবাগ মোডে ইনস্পেক্টর পাওয়া যায়, কিন্তু রিলিজে তা অটোমেটিক বাদ পড়ে।)*
14. **Why exclude `.icns` from `AvaloniaResource` while keeping `campusmate.ico`?** macOS Finder reads `Contents/Resources/CampusMate.icns`; Avalonia embeds `campusmate.ico` for `Window.Icon` with zero duplicate `.dll` bloat. *(বাংলা: একই আইকন দুবার `.dll`-এ ঢুকে ফাইল ভারী হওয়া ঠেকানো হয়েছে।)*
15. **How easy is adding an 11th feature later?** Add `AppSection`, entity + configuration + migration, Service, ViewModel : `PageViewModelBase`, View `.axaml`, and 1 line each in `ServiceRegistration` & `ViewLocator`. *(বাংলা: কাঠামোটি মডুলার হওয়ায় আগের কোড না ভেঙে সহজেই ১১তম ফিচার যোগ করা সম্ভব।)*

---

## Section H: 15 Practical Coding Questions (With Clean CampusMate Solutions)

> **বাংলা মূল নির্দেশনা:** নিচের ১৫টি ব্যবহারিক কোডিং প্রশ্ন Viva-তে সাদা কাগজে বা লাইভ এডিটরে কোড লিখে দেখানোর জন্য দেওয়া হয়েছে। প্রতিটি সমাধান CampusMate-এর প্রকৃত আর্কিটেকচার ও লজিক (যেমন `DateTime.Today`, ওয়েটেড অ্যাটেনডেন্স, `ESCAPE '\'`, এবং `CancellationToken`) অনুসরণ করে।

1. **Weighted Attendance % for `P=7, A=2, L=1` and `0,0,0`:**
   `AttendanceCalculator.CalculatePercentage(7, 2, 1)` -> `7 / 10.0 * 100 = 70.0` (`"70%"`); `(0,0,0)` -> `null` (`"N/A"`). *(বাংলা: `Late` মোট ১০ ক্লাসের মধ্যে যোগ হয়, আর ০-তে ভাগ করলে `null`/`N/A` আসে।)*
2. **Half-open Class Routine overlap formula:**
   `newStart < existingEnd && newEnd > existingStart` on same `DayOfWeek` excluding `schedule.Id == editingId`. *(বাংলা: নিজের আইডি বাদ দিয়ে একই দিনের সময়ের সীমা পরস্পরকে কাটে কি না দেখে।)*
3. **Never flag `Submitted` assignments as `Overdue`:**
   ```csharp
   if (status == AssignmentStatus.Submitted) return AssignmentDisplayStatus.Submitted;
   var today = DateOnly.FromDateTime(nowLocal);
   return DateOnly.FromDateTime(dueDate) < today ? AssignmentDisplayStatus.Overdue : ...;
   ```
   *(বাংলা: প্রথমেই `Submitted` পরীক্ষা করে রিটার্ন দেয়, তারপর কেবল তারিখ মিলিয়ে `Overdue` নির্ণয় করে।)*
4. **Zero-safe Study Progress % without integer truncation:**
   `total == 0 ? null : Math.Round((double)completed / total * 100.0, 1);` *(বাংলা: `(double)` কাস্ট না করলে `2/8` পূর্ণসংখ্যায় `0` হয়ে যেত।)*
5. **Monday of the week containing `DateOnly date`:**
   `date.AddDays(-(((int)date.DayOfWeek + 6) % 7))` (`2027-01-03` Sunday -> `2026-12-28` Monday). *(বাংলা: যেকোনো দিনের সপ্তাহের শুরুর সোমবার হিসাব করার নির্ভরযোগ্য সূত্র।)*
6. **Escape SQLite `LIKE` wildcards cleanly (`BUG-04`):**
   ```csharp
   var escaped = searchText.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
   return $"%{escaped}%";
   ```
   *(বাংলা: আগে `\` ডাবল করে তারপর `%` ও `_` এস্কেপ করতে হয়।)*
7. **Unsubscribe event on leaving Transient ViewModel safely:**
   `public override void OnNavigatedFrom() => _themeService.ThemeChanged -= OnThemeChanged;` *(বাংলা: `IDisposable` ছাড়াই পেজ ছাড়ার মুহূর্তে ইভেন্ট বিচ্ছিন্ন করে।)*
8. **Safe concurrent Delete handling (`BUG-03`):**
   ```csharp
   var deleted = await _noteService.DeleteNoteAsync(target.Id, ct);
   await LoadAsync(ct);
   if (deleted) ShowSuccess("Deleted."); else ShowError("Record no longer found in SQLite.");
   ```
   *(বাংলা: সত্যিই মুছলে সবুজ, না পেলে লাল সতর্কবার্তা দেখিয়ে তালিকা রিফ্রেশ করে।)*
9. **Configure `DeleteBehavior.SetNull` in EF Core:**
   `builder.HasOne(n => n.Course).WithMany(c => c.Notes).HasForeignKey(n => n.CourseId).OnDelete(DeleteBehavior.SetNull);` *(বাংলা: কোর্স মুছে গেলেও নোটের `CourseId` নাল করে ডাটা বাঁচায়।)*
10. **Configure composite Unique Index in EF Core:**
    `builder.HasIndex(a => new { a.CourseId, a.ClassDate }).IsUnique();` *(বাংলা: এক কোর্সের এক তারিখে একাধিক অ্যাটেনডেন্স রো ঢোকা আটকায়।)*
11. **Prevent ViewModel double-clicks in async saves:**
    `if (IsSaving) return false; IsSaving = true; ... finally { IsSaving = false; }` + `NotifyCanExecuteChanged()`. *(বাংলা: প্রথম ক্লিকের কাজ শেষ না হওয়া পর্যন্ত দ্বিতীয় ক্লিক আটকে রাখে।)*
12. **Switch theme safely from any thread:**
    Check `Dispatcher.UIThread.CheckAccess()`, update `RequestedThemeVariant` immediately or via `Dispatcher.UIThread.Post(...)`. *(বাংলা: UI থ্রেড নিশ্চিত করে তবেই থিম প্রোপার্টি বদলায়।)*
13. **Open short-lived `DbContext` via factory:**
    ```csharp
    await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
    return await context.Courses.AsNoTracking().ToListAsync(cancellationToken);
    ```
    *(বাংলা: কাজ শেষে কন্টেক্সট স্বয়ংক্রিয়ভাবে ডিস্পোজ করে মেমোরি বাঁচায়।)*
14. **Build macOS `campusmate.db` AppData path safely:**
    `Path.Combine(Environment.GetFolderPath(SpecialFolder.UserProfile), "Library", "Application Support", "CampusMate", "campusmate.db")` *(বাংলা: প্রজেক্ট ফোল্ডারের বাইরে স্থায়ী সিস্টেম ফোল্ডারে রাখে।)*
15. **Write non-inlined GC `WeakReference` memory leak test:**
    Allocate & navigate inside `[MethodImpl(MethodImplOptions.NoInlining)]`, run `GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();`, assert `Assert.False(weakRef.TryGetTarget(out _))`. *(বাংলা: নেভিগেট করে চলে যাওয়ার পর পেজটি সত্যিই মেমোরি থেকে মুছেছে কি না প্রমাণ করে।)*

---

## Section I: 15 Real Debugging Scenarios (From Phases 01–10)

> **বাংলা মূল সারাংশ:** প্রজেক্ট তৈরি করার সময় ধরা পড়া ১৫টি আসল বাগ ও সমস্যার কারণ এবং প্রকৃত সমাধান নিচে সংক্ষেপে দেওয়া হলো।

1. **Searching `"CSE_3101"` matches `"CSE-3101"` (`BUG-04`):** `_` acted as single-char SQL wildcard -> Fixed via `BuildContainsLikePattern` (`ESCAPE '\'`). *(বাংলা: `_` এস্কেপ না করায় যেকোনো অক্ষর ম্যাচ করত।)*
2. **Escaping `%` BEFORE `\` double-escapes `\%` to `\\%`:** Always `.Replace("\\", "\\\\")` **first**, then `%` and `_`. *(বাংলা: ডাবল এস্কেপ এড়াতে আগে `\` প্রতিস্থাপন বাধ্যতামূলক।)*
3. **`WeakReference` survives even after `-= ThemeChanged` (`BUG-08`):** Root DI held Transient `IDisposable` VMs -> Fixed using `BaseViewModel.OnNavigatedFrom()`. *(বাংলা: `IDisposable` রাখায় DI কন্টেইনার রেফারেন্স ধরে রাখছিল।)*
4. **Follow-up DB check risks `ObjectDisposedException` (`BUG-01`):** Remove `await using` around borrowed `context.Database.GetDbConnection()`. *(বাংলা: মালিকানাধীন কানেকশন বাইরে থেকে ডিস্পোজ করা বন্ধ করা হয়েছে।)*
5. **Concurrent delete shows false green Success (`BUG-03`):** Inspect returned `bool deleted` cleanly before choosing banner tone. *(বাংলা: ডিলিটের রিটার্ন মান দেখে সঠিক লাল/সবুজ ব্যানার দেখায়।)*
6. **`codesign --verify --strict` rejects multi-file `.dll` drops (`BUG-12`):** Enable `PublishSingleFile=true` + `IncludeNativeLibrariesForSelfExtract=true`. *(বাংলা: সিঙ্গেল-ফাইল করায় সাইনিং ত্রুটি শূন্যে নেমে আসে।)*
7. **Launching `.app` from `/tmp/...` triggers macOS sandbox warnings:** `/tmp` symlinks to `/private/tmp`; resolve canonical path first. *(বাংলা: ম্যাক-এ `/tmp`-এর আসল পথ `/private/tmp` ব্যবহার করলে ওয়ার্নিং আসে না।)*
8. **`dotnet test --no-build` runs stale code after `-c Release`:** Rebuild Debug (`dotnet build CampusMate.sln`) before Debug tests. *(বাংলা: রিলিজের পর ডিবাগ টেস্ট চালাতে হলে আগে ডিবাগ বিল্ড আপডেট করতে হয়।)*
9. **Dashboard card reads `"All 6 Core Modules Active"` above 8 modules (`BUG-10`):** Visual audit caught copy discrepancy -> updated to `8`. *(বাংলা: UI পর্যালোচনায় সংখ্যা ঠিক করে `8` করা হয়েছে।)*
10. **Settings screenshot exposes stale *"no persistence yet"* text (`BUG-09`):** Inspect generated Skia PNG pixels directly; update caption. *(বাংলা: স্ক্রিনশট চোখে দেখে পুরোনো ভুয়া লেখা সরানো হয়েছে।)*
11. **`Sort: Due Date` clips horizontally in `AssignmentsView` (`Phase 07` PNG audit):** Split cramped 6-column row into 2 responsive rows. *(বাংলা: এক সারিতে চাপ বেশি থাকায় ২ সারিতে ভাগ করে কাটা লেখা ঠিক করা হয়।)*
12. **Fast typing crashes or flashes error banners on canceled searches:** Catch `OperationCanceledException` silently. *(বাংলা: পুরোনো বাতিল হওয়া সার্চকে এরর হিসেবে দেখানো বন্ধ করা হয়।)*
13. **Parallel xUnit tests flake on global theme variant:** Serialize App-state tests via `[Collection("AvaloniaUiState")]`. *(বাংলা: থিম-নির্ভর টেস্টগুলো একে একে চালিয়ে ফ্লেকি ভাব দূর করা হয়।)*
14. **`MSB3277` logging assembly warning between EF 10 and 8.0:** Pin `Microsoft.Extensions.Logging.Abstractions` `10.0.15` in Tests. *(বাংলা: সঠিক প্যাকেজ ভার্সন পিন করে ওয়ার্নিং ০-তে আনা হয়েছে।)*
15. **White text unreadable on light-violet dark accent button (`Phase 03` audit):** Add theme-specific `PrimaryButtonTextBrush` tokens. *(বাংলা: দুই থিমের বোতামের কনট্রাস্ট অনুযায়ী টেক্সটের রঙ আলাদা করা হয়েছে।)*
