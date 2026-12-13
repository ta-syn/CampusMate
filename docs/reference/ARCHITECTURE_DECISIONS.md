# Architecture Decisions (ADR Log) — CampusMate

**Phase 02–08**-এ নেওয়া প্রতিটি গুরুত্বপূর্ণ কারিগরি সিদ্ধান্ত, কেন নেওয়া হয়েছে, বিকল্প কী ছিল, এর সুবিধা (Benefits) এবং সীমাবদ্ধতা (Trade-offs) **English + বাংলা**-তে নিচে লিপিবদ্ধ করা হলো।

---

## ADR-01: Use `CommunityToolkit.Mvvm` (`ObservableObject` & `RelayCommand<T>`)
- **Decision (সিদ্ধান্ত):** `BaseViewModel`-এ `CommunityToolkit.Mvvm`-এর `ObservableObject` এবং কমান্ডের জন্য `RelayCommand<AppSection>` ব্যবহার, সাথে `MainViewModel`-এ স্পষ্ট `SetProperty` লেখা।
- **Reason (কারণ):** Phase 01 থেকেই `CommunityToolkit.Mvvm` (`8.4.2`) ইনস্টলড আছে এবং এটি Microsoft-এর অফিশিয়াল প্যাকেজ।
- **Alternatives Considered (বিকল্প):** শূন্য থেকে নিজস্ব `INotifyPropertyChanged` + `RelayCommand` লেখা, অথবা ReactiveUI ব্যবহার করা।
- **Benefits (সুবিধা):** কোনো ভারী তৃতীয় পক্ষের ফ্রেমওয়ার্ক ছাড়াই নির্ভরযোগ্য `INotifyPropertyChanged` ও `ICommand` পাওয়া যায়, আবার `SetProperty` স্পষ্ট থাকায় beginner-রাও কোড পড়ে সহজে বুঝতে পারে।
- **Trade-offs (সীমাবদ্ধতা):** `CommunityToolkit.Mvvm` প্যাকেজের ওপর নির্ভরতা থাকে (যা আগেই প্রজেক্টে আছে)।

---

## ADR-02: Use `Microsoft.Extensions.DependencyInjection` (`10.0.15`) + Single Composition Root
- **Decision:** `App.axaml.cs`-কে একমাত্র Composition Root বানিয়ে `Infrastructure/ServiceRegistration.cs`-এ সব সার্ভিস ও ViewModel রেজিস্টার করা।
- **Reason:** ViewModel বা View যেন সরাসরি `new NavigationService(...)` করে tight coupling তৈরি না করে এবং প্রতিটি ক্লাসের dependency পরিষ্কার থাকে।
- **Alternatives Considered:** Manual `new` চেইন তৈরি করা, অথবা static global `App.Services` ব্যবহার করা।
- **Benefits:** Constructor injection পরিষ্কার থাকে, `CampusMate.Tests`-এ আসল DI configuration সরাসরি test করা যায়, এবং ভবিষ্যতে SQLite সার্ভিস যোগ করা সহজ।
- **Trade-offs:** একটি অতিরিক্ত NuGet package (`Microsoft.Extensions.DependencyInjection` `10.0.15`) যোগ হয়।

---

## ADR-03: Typed Factory Delegate (`Func<AppSection, BaseViewModel>`) in `NavigationService`
- **Decision:** `NavigationService`-এ সরাসরি `IServiceProvider` না দিয়ে `Func<AppSection, BaseViewModel>` inject করা।
- **Reason:** `IServiceProvider` সরাসরি inject করলে সেটি Service Locator anti-pattern হয়ে যায় এবং unit testing জটিল করে।
- **Alternatives Considered:** `IServiceProvider` inject করা, অথবা ১০টি ViewModel-ই constructor-এ নেওয়া।
- **Benefits:** অচেনা সেকশনে স্পষ্ট `ArgumentOutOfRangeException` পাওয়া যায়, `NavigationService` DI কন্টেইনার থেকে মুক্ত থাকে, এবং test-এ mock/fake করা সহজ।
- **Trade-offs:** নতুন পেজ যোগ হলে `ServiceRegistration.cs`-এর `switch`-এ একটি লাইন যোগ করতে হয়।

---

## ADR-04: Explicit Dictionary Mapping in `Infrastructure/ViewLocator.cs`
- **Decision:** String-replace reflection (`FullName.Replace("ViewModel", "View")`) বাদ দিয়ে explicit dictionary (`ViewMappings`) ব্যবহার করা।
- **Reason:** আমাদের Views আলাদা feature ফোল্ডারে (`Views/Courses/CoursesView.axaml`) থাকে, যেখানে simple string replace ভেঙে যেত।
- **Alternatives Considered:** Assembly-wide reflection দিয়ে নাম মিলিয়ে View খোঁজা।
- **Benefits:** Compile-time View reference পাওয়া যায়, reflection-এর জটিলতা থাকে না, AOT/trimming-বান্ধব, এবং missing View হলে লাল-বর্ডার যুক্ত স্পষ্ট error UI দেখানো ও test করা সহজ।
- **Trade-offs:** নতুন View/ViewModel যোগ করলে `ViewMappings`-এ ১ লাইন লিখতে হয়।

---

## ADR-05: Shared `PageViewModelBase` & `PageShellControl` for Initial 10 Pages
- **Decision:** কমন কার্ড UI-এর জন্য `Views/Shared/PageShellControl.axaml` ও `PageViewModelBase` ব্যবহার, তবে ১০টি মডিউলের প্রতিটির জন্য আলাদা concrete View এবং ViewModel রাখা।
- **Reason:** ১০ জায়গায় একই ৪৫ লাইনের XAML copy-paste না করেও সব ১০টি destination আসল `ViewLocator` mapping এবং DI ব্যবহার করছে।
- **Alternatives Considered:** সব ১০টি View-তে একই XAML copy-paste করা, অথবা সব ১০ পেজের জন্য মাত্র ১টি generic ViewModel বানানো।
- **Benefits:** XAML কোডের কোনো পুনরাবৃত্তি (duplication) নেই, এবং Phase 03+ থেকে প্রতিটি পেজ স্বাধীনভাবে নিজস্ব UI গড়ে নিতে পারবে।
- **Trade-offs:** Phase 02–03-এ `Views/Shared/PageShellControl.axaml` রাখা হয়েছিল; সব ১০টি আসল মডিউল সম্পন্ন হওয়ায় Phase 10 ফাইনাল ক্লিনআপে `PageShellControl` এবং অপ্রয়োজনীয় `SectionTag`, `PlannedPhase`, `PlannedCapabilities` প্রোপার্টিগুলো নিরাপদে সরিয়ে ফেলা হয়েছে।

---

## ADR-06: Singleton Shell & Services vs. Transient Page ViewModels
- **Decision:** `MainViewModel`, `INavigationService`, `IAppInfoService` → **Singleton**; ১০টি Page ViewModel → **Transient**।
- **Reason:** অ্যাপ shell ও navigation state পুরো সেশন জুড়ে একটাই থাকে, কিন্তু প্রতিবার নতুন কোনো পেজে গেলে ফ্রেশ ViewModel তৈরি হওয়া নিরাপদ।
- **Alternatives Considered:** সব Page ViewModel-কেই Singleton হিসেবে রাখা।
- **Benefits:** এক পেজ থেকে আরেক পেজে গিয়ে ফিরে এলে পুরোনো অসম্পূর্ণ ফর্ম ডাটা আটকে থাকে না এবং পরের Phase-এ ফ্রেশ SQLite কুয়েরি লোড করা সহজ হবে।
- **Trade-offs:** পেজের সাময়িক UI state পেজ বদলালে reset হয়ে যায় (যা future DB persistence দিয়ে সংরক্ষণ করাই সঠিক নিয়ম)।

---

## ADR-07: Lightweight xUnit Test Project (`CampusMate.Tests`)
- **Decision:** `Avalonia.Headless`-এর ভারী সেটআপ ছাড়াই হালকা `xunit` প্রজেক্টে ২৭টি unit test লেখা।
- **Reason:** Phase 02-তে Navigation, DI lifetime, `BaseViewModel`, এবং `ViewLocator` fallback দ্রুত ও নির্ভরযোগ্যভাবে যাচাই করা প্রয়োজন ছিল।
- **Alternatives Considered:** কোনো automated test না রাখা, অথবা ভারী headless UI test harness বসানো।
- **Benefits:** মাত্র `~0.12s`-এ ২৭টি test পাস হয়, কোনো বাড়তি UI test dependency লাগে না, এবং প্রতিটি commit-এর আগে regression ধরা পড়ে।
- **Trade-offs:** UI-র আসল visual rendering ও mouse click যাচাই করতে `dotnet run` দিয়ে ডেস্কটপ অ্যাপ চালিয়ে দেখতে হয়।

---

## ADR-08 (Phase 04): Local SQLite + EF Core `10.0.15` With `IDbContextFactory`
- **Decision:** সার্ভারলেস লোকাল স্টোরেজের জন্য **SQLite** + `Microsoft.EntityFrameworkCore.Sqlite` (`10.0.15`) ব্যবহার, এবং দীর্ঘস্থায়ী desktop অ্যাপে `AddDbContext` না দিয়ে `AddDbContextFactory<CampusMateDbContext>` রেজিস্টার করা।
- **Reason:** ডেস্কটপ অ্যাপ দীর্ঘ সময় খোলা থাকে; single long-lived `DbContext` রাখলে ChangeTracker bloated হয় এবং concurrent async calls-এ threading conflict হয়।
- **Alternatives Considered:** Scoped `DbContext` বা ভারী `IRepository<T>` + `IUnitOfWork` wrapper লেখা।
- **Benefits:** প্রতিটি সার্ভিস অপারেশনে short-lived, thread-safe `DbContext` মেলে ও `await using`-এ সাথে সাথে `DisposeAsync()` হয়; পাশাপাশি `DbSet<T>` দিয়ে কোড সহজ থাকে।
- **Trade-offs:** প্রতিটি সার্ভিস মেথডে `_contextFactory.CreateDbContextAsync(ct)` কল করতে হয়।

---

## ADR-09 (Phase 04): Explicit macOS Application Support Path & `ForeignKeys = True` + WAL Mode
- **Decision:** `DatabasePathProvider` `OperatingSystem.IsMacOS()` চেক করে `~/Library/Application Support/CampusMate/campusmate.db` পাথ নেয়, `ForeignKeys = true` সেট করে, এবং `DatabaseInitializer` শুধু `MigrateAsync()` + `PRAGMA journal_mode=WAL;` চালায় (**কখনোই** `EnsureDeleted()` নয়)।
- **Reason:** macOS-এ `.NET` `SpecialFolder.ApplicationData` ডিফল্ট `~/.config` রিটার্ন করে; আর SQLite-এ ডিফল্টভাবে foreign keys বন্ধ থাকে।
- **Alternatives Considered:** প্রজেক্ট ফোল্ডার বা `bin/`-এ `.db` রাখা, অথবা `EnsureCreated()`/`EnsureDeleted()` ব্যবহার করা।
- **Benefits:** Rebuild বা `dotnet clean` করলেও স্টুডেন্ট ডাটা হারায় না, `MigrateAsync()` ধাপে ধাপে স্কিমা আপগ্রেড করে, এবং WAL মোডে দ্রুত concurrent read/write হয়।
- **Trade-offs:** ব্যাকআপ নেওয়ার সময় `-wal` ও `-shm` ফাইলগুলোর কথা মাথায় রেখে অ্যাপ বন্ধ করে কপি করা নিরাপদ।

---

## ADR-10 (Phase 04): `DeleteBehavior.Restrict` for Academic Records vs `DeleteBehavior.SetNull` for `Notes`
- **Decision:** `ClassSchedules`, `Attendances`, `Assignments`, ও `Exams`-এ `DeleteBehavior.Restrict`, কিন্তু ঐচ্ছিক `Notes.CourseId`-তে `DeleteBehavior.SetNull`।
- **Reason:** কোনো কোর্সে হাজিরা, রুটিন, অ্যাসাইনমেন্ট বা পরীক্ষা থাকলে ভুলবশত `Course` ডিলিট করে দিলে সব ইতিহাস হারানো আটকাতে হবে; তবে `Notes` কোর্স মুছলেও রেখে দেওয়া ভালো।
- **Alternatives Considered:** সর্বত্র `Cascade` delete দেওয়া।
- **Benefits:** শক্তিশালী ডাটা সুরক্ষা ও স্পষ্ট user error (`DatabaseErrorKind.ForeignKeyConstraint`)।
- **Trade-offs:** যে কোর্সে অ্যাসাইনমেন্ট/অ্যাটেনডেন্স আছে, সেটিকে সরাসরি ডিলিট করার আগে ভবিষ্যতের CRUD UI-তে linked রেকর্ড সরানো বা confirm প্রবাহ দেখাতে হবে।

---

## ADR-11 (Phase 05): Single Active Student Profile Rule & Shared UI/Service Validation
- **Decision:** `StudentService` সরাসরি `Students` টেবিলে একক active profile নিয়ম (`AnyAsync()` চেক + case-insensitive `StudentId`/`Email` চেক) এনফোর্স করে এবং ViewModels ও Services দুজনেই `AcademicValidators` শেয়ার করে।
- **Reason:** কেবল UI-তে ভ্যালিডেশন রাখলে সার্ভিস স্তরে অসঙ্গতি তৈরি হয়, আর SQLite default `UNIQUE` collation case-sensitive (`BINARY`) হওয়ায় ডুপ্লিকেট এড়াতে case-insensitive চেক প্রয়োজন।
- **Alternatives Considered:** শুধুমাত্র ViewModel-এ ভ্যালিডেশন লেখা বা `FluentValidation`-এর মতো থার্ড-পার্টি লাইব্রেরি যুক্ত করা।
- **Benefits:** শূন্য অতিরিক্ত প্যাকেজ, zero duplicated validation rules, এবং ব্যর্থ হলে ইনপুট ডাটা না হারিয়ে inline এরর।
- **Trade-offs:** ভবিষ্যতে multi-user প্রোফাইল সাপোর্ট করতে চাইলে `StudentService.CreateProfileAsync`-এর একক প্রোফাইল চেকটি তুলতে হবে।

---

## ADR-12 (Phase 05): In-Page Overlay `ConfirmationDialog` & Case-Insensitive Course Queries
- **Decision:** Delete কনফার্মেশনের জন্য OS child modal window না খুলে page-overlay `ConfirmationDialog` ব্যবহার করা হয়েছে, এবং `CourseService` query-তে `EF.Functions.Like` ও query cancellation (`_queryCts`) ব্যবহার করেছে।
- **Reason:** In-page overlay Avalonia macOS ও `Avalonia.Headless` UI টেস্ট উভয় জায়গায় সমানভাবে চলে এবং স্ক্রল অফসেট নির্বিশেষে কেন্দ্রে থাকে।
- **Alternatives Considered:** আলাদা `Window.ShowDialog(owner)` তৈরি করা বা পুরো কোর্স লিস্ট মেমোরিতে ফিল্টার করা।
- **Benefits:** নির্ভুল headless testing, Obsidian Light/Dark/System theme সমন্বয়, এবং SQLite স্তরেই দ্রুত সার্চ ও সর্টিং।
- **Trade-offs:** আলাদা OS উইন্ডো হিসেবে ড্র্যাগ করা যায় না (যা এই ধরনের quick confirmation-এর জন্য প্রয়োজনীয়ও নয়)।

---

## ADR-13 (Phase 06): Pure Shared `AttendanceCalculator` & Half-Open Overlap Formula
- **Decision:** সময় সংঘর্ষের জন্য strict interval check `newStart < existingEnd && newEnd > existingStart` এবং উপস্থিতির জন্য weighted formula `(TotalPresent / (Present + Absent + Late)) × 100` একটি কেন্দ্রীয় static ক্লাসে (`AttendanceCalculator`) রাখা হয়েছে।
- **Reason:** back-to-back ক্লাস (`10:30`–এ শেষ ও `10:30`–এ শুরু) যেন মিথ্যা conflict না দেখায় এবং `AttendanceViewModel` ও `DashboardViewModel` সবসময় হুবহু এক weighted percentage হিসাব করে।
- **Alternatives Considered:** `ViewModel`-এর ভেতরে আলাদা আলাদা শতাংশ বা unweighted গড় গণনা করা।
- **Benefits:** শূন্য কোড ডুপ্লিকেশন, zero divide-by-zero (`"N/A"`), এবং সরাসরি pure unit-testing।
- **Trade-offs:** ভবিষ্যতে বিশ্ববিদ্যালয় `Excused`-কে আলাদা গুনতে চাইলে এই এক জায়গায় নীতি আপডেট করলেই পুরো অ্যাপে কার্যকর হবে।

---

## ADR-14 (Phase 06): Responsive 7-Day Grouped Routine Cards & Auto-Detect Update Mode for Attendance
- **Decision:** ক্র্যাশ-প্রবণ সংকীর্ণ ম্যাট্রিক্স গ্রিডের বদলে Saturday–Friday ৭ দিনের রেসপন্সিভ কার্ড-গ্রুপ (`WeekdayScheduleGroup`), আর Attendance ফর্মে বিদ্যমান `(CourseId, ClassDate)` পেলে স্বয়ংক্রিয় Update Mode চালু করা হয়েছে।
- **Reason:** ডেস্কটপ উইন্ডো `920px` পর্যন্ত ছোট হলেও প্রতিদিনের ক্লাস স্পষ্ট পড়া যায়, এবং ভুল ডাবল-ক্লিকে ডুপ্লিকেট হাজিরা তৈরি না হয়ে সরাসরি নিরাপদ আপডেট হয়।
- **Alternatives Considered:** Fixed `7×12` timetable matrix বা শুধু duplicate error দেখিয়ে ব্যবহারকারীকে আবার ফর্ম বন্ধ করতে বলা।
- **Benefits:** অনেক ভালো desktop readability, চমৎকার UX এবং composite unique index `IX_Attendances_CourseId_ClassDate`-এর সাথে নিখুঁত সামঞ্জস্য।
- **Trade-offs:** সপ্তাহের পুরো ৭ দিনের টেবিল স্ক্রল করে দেখতে হয় (আজকের ক্লাস কার্ড সবার ওপরে থাকায় তা কোনো অসুবিধা করে না)।

---

## ADR-15 (Phase 07): Computed Dynamic `Overdue` Status vs Stored Workflow Status (`Pending` / `InProgress` / `Submitted`)
- **Decision:** `Assignments.Status` শুধুমাত্র প্রকৃত কাজের ধাপ (`Pending`, `InProgress`, `Submitted`) সংরক্ষণ করে; `Overdue`, `Due Today`, `Due Tomorrow`, এবং `Due Soon` (`AcademicDeadlinesCalculator`) দিয়ে লোকাল ক্যালেন্ডার তারিখ (`DateOnly.DayNumber`) থেকে তাৎক্ষণিকভাবে হিসাব করা হয়।
- **Reason:** সময় পার হওয়ার সাথে সাথে কোনো ডাটাবেস আপডেট ছাড়াই সঠিক Overdue অবস্থা দেখানো যায়, পূর্বের workflow (`Pending` vs `InProgress`) হারিয়ে যায় না, এবং একবার `Submitted` হলে কখনোই Overdue হিসেবে গণ্য হয় না।
- **Alternatives Considered:** ডাটাবেসে `Overdue` স্ট্রিং সেভ করা অথবা স্টার্টআপে batch `UPDATE` চালানো।
- **Benefits:** Zero stale DB states, backward compatibility with Phase 04 `AssignmentStatus`, and deterministic local/UTC date comparison.
- **Trade-offs:** ফিল্টারিং (`AssignmentFilterOption.Overdue`) সার্ভিস লেভেলে তারিখ তুলনা করে প্রয়োগ হয়।

---

## ADR-16 (Phase 07): Calendar-Day Exam Countdown Without Speculative Exam Clock Times
- **Decision:** বিদ্যমান Phase 04 `Exams` টেবিলে কোনো নতুন কলাম ও মাইগ্রেশন না বাড়িয়ে `Exam.ExamDate` কে লোকাল ক্যালেন্ডার তারিখ হিসেবে সংরক্ষণ করা হয়েছে এবং `AcademicDeadlinesCalculator` `"Exam today"`, `"Exam tomorrow"`, `"Exam in X days"`, ও `"Exam date passed"` হিসাব করে।
- **Reason:** বর্তমান স্কিমায় পরীক্ষা শুরুর ঘণ্টা/মিনিট কলাম নেই; ক্যালেন্ডার দিনের ভিত্তিতে Countdown নির্ভুল ও সৎ থাকে এবং কোনো অতীত পরীক্ষার জন্য পাস/ফেল বা নম্বর অনুমান করা হয় না।
- **Alternatives Considered:** অতিরিক্ত migration চালিয়ে `ExamTime` কলাম যোগ করা বা অনুমান করে `09:00 AM` ধরে নেওয়া।
- **Benefits:** শূন্য ঝুঁকিপূর্ণ স্কিমা পরিবর্তন, বিদ্যমান user DB-র পূর্ণ নিরাপত্তা, এবং clean calendar-day testing।
- **Trade-offs:** নির্দিষ্ট ঘণ্টার পরীক্ষা সময় (`hh:mm tt`) ভবিষ্যতে চাইলে পরের ফেজে একটি nullable `ExamTime` যোগ করা যাবে।

---

## ADR-17 (Phase 08): SQLite-Persisted `Note.IsPinned` Additive Migration & Dirty-Edit Discard Guard
- **Decision:** `Notes` টেবিলে কোনো তথ্য না মুছে additive EF Core migration (`20261128164359_AddNotePinning`) দিয়ে `IsPinned` (`DEFAULT 0`) ও `(IsPinned, UpdatedAt)` composite index যোগ করা হয়েছে, পাশাপাশি `NotesViewModel`-এ `_original*` snapshot ও `_pendingDiscardAction` যুক্ত করা হয়েছে।
- **Reason:** কেবল মেমোরিতে পিন রাখলে অ্যাপ বন্ধ করলেই পিন হারিয়ে যেত; আর টাইপ করার মাঝখানে Cancel/Edit ক্লিকে কোড না বাঁচালে ডাটা হারাতো। `Note.CourseId`-তে আগে থেকেই `DeleteBehavior.SetNull` থাকায় কোর্স ডিলিট হলেও নোট অক্ষত থাকে।
- **Alternatives Considered:** মেমোরিতে পিন সংরক্ষণ বা একটি JSON সেটিংস ফাইলে আইডি রাখা।
- **Benefits:** প্রকৃত SQLite-ব্যাকড পিনিং, দ্রুত index-assisted রিড, এবং নিরাপদ dirty-editor সুরক্ষা।
- **Trade-offs:** Phase 07-এর পর থেকে ব্যবহারকারীর ডাটাবেসে `MigrateAsync()` স্বয়ংক্রিয়ভাবে `2` migration apply করবে।

---

## ADR-18 (Phase 08): Modulo Monday-Start Week Math (`DateOnly`), Dynamic Overdue StudyTasks & Zero-Safe Completion (`N/A`)
- **Decision:** `ProductivityCalculator`-এ কেন্দ্রীয় `GetMondayOfWeek` (`((int)day + 6) % 7`), `ClassifyStudyTaskStatus` (যেখানে `Completed` আগে যাচাই হয়), ও `(Completed / Total) × 100` (`Total == 0 -> N/A`) রাখা হয়েছে; পাশাপাশি ড্যাশবোর্ডে সৎ ৪-কলাম `8` KPI গ্রিড করা হয়েছে এবং কোনো কাল্পনিক "Hours Studied" মেট্রিক যোগ করা হয়নি।
- **Reason:** `DayOfWeek.Sunday = 0` না ঘুরালে মাস/বছর পরিবর্তনের সপ্তাহ ভুল হতো; এবং কাল্পনিক অধ্যয়নের সময় দেখালে তা ডাটা-সততা লঙ্ঘন করতো।
- **Alternatives Considered:** ৬টি KPI-তে নোট/স্টাডি প্ল্যানার বাদ রাখা অথবা কাল্পনিক স্টাডি ঘণ্টা দেখানো।
- **Benefits:** শূন্য divide-by-zero, নির্ভুল মাস/বছর-অতিক্রমী Mon–Sun ক্যালেন্ডার এবং শতভাগ সৎ ড্যাশবোর্ড।
- **Trade-offs:** `UniformGrid Columns="4"` করার কারণে ছোট উইন্ডোতে KPI সারিতে ৪টি করে ২ সারি হয় (`4×2`)।

---

## ADR-19 (Phase 09): `BaseViewModel.OnNavigatedFrom()` Lifecycle Hook Over Root-DI `IDisposable`
- **Decision:** `SettingsViewModel` ও CTS-ব্যবহারকারী Transient ViewModels-এ সরাসরি `IDisposable` না রেখে [BaseViewModel.cs](../../CampusMate/ViewModels/BaseViewModel.cs)-এ `OnNavigatedFrom()` যুক্ত করে `NavigationService.NavigateTo()`-এ কল করা হয়েছে।
- **Reason:** `Microsoft.Extensions.DependencyInjection`-এ root `ServiceProvider` থেকে resolved হওয়া প্রতিটি Transient `IDisposable` অবজেক্ট `_disposables` তালিকায় ধরে রাখে — ফলে অ্যাপ বন্ধ না হওয়া পর্যন্ত মেমোরি মুক্ত হতো না (`BUG-08`, যা আমাদের `WeakReference` টেস্ট সরাসরি ধরেছে)।
- **Alternatives Considered:** প্রতিটি পেজ নেভিগেশনে আলাদা `IServiceScope` তৈরি ও সংরক্ষণ করা।
- **Benefits:** শূন্য root-DI memory retention, তাৎক্ষণিক event unsubscribe ও CTS cancel, এবং beginner-friendly কোড।
- **Trade-offs:** ভবিষ্যতে কোনো ViewModel সরাসরি `IServiceProvider` ছাড়া ব্যবহার করলে caller-কে `OnNavigatedFrom()` কল করতে হবে।

---

## ADR-20 (Phase 09): Escaped SQL `LIKE` Wildcards & Dead Phase 03 Preview Service Retirement
- **Decision:** [AcademicValidators.Common.cs](../../CampusMate/Services/AcademicValidators.Common.cs) (partial `AcademicValidators.*.cs`)-এ `BuildContainsLikePattern` যোগ করে ৬টি search সার্ভিসে `%`, `_`, ও `\` escape করা হয়েছে, পাশাপাশি অব্যবহৃত `IDashboardPreviewService` / `DashboardPreviewService` DI থেকে সরানো হয়েছে।
- **Reason:** Escape ছাড়া `"100%"` বা `"CSE_3101"` সার্চে `_` ও `%` wildcard হিসেবে কাজ করতো (`BUG-04`), এবং Phase 06 থেকে live SQLite `DashboardService` চালু হওয়ায় Phase 03-এর sample preview service dead code হিসেবে পড়ে ছিল (`BUG-05`)।
- **Alternatives Considered:** SQL `LIKE` ছাড়া সব রো মেমোরিতে এনে `.Contains(...)` চালানো।
- **Benefits:** নিখুঁত SQL-স্তরের আক্ষরিক অনুসন্ধান এবং পরিষ্কার DI container (`DashboardMetric` DTO অক্ষুণ্ণ রেখে)।
- **Trade-offs:** প্রতিটি search query-তে `"\\"` escape character পাস করতে হয়।

---

## ADR-21 (Phase 10): Self-Contained Single-File `osx-arm64` `.app` Packaging & Ad-Hoc Signing (`BUG-12`)
- **Decision:** [package-macos.sh](../../scripts/package-macos.sh) স্ক্রিপ্টে `-p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true` ব্যবহার করে `CampusMate.app` তৈরি ও ad-hoc `codesign --force --deep --sign -` করা হয়েছে, এবং `.gitignore`-এ `releases/` আলাদা রাখা হয়েছে।
- **Reason:** Multi-file প্রকাশে `.dll` ফাইলগুলো `Contents/MacOS/`-এ থাকায় strict `codesign --verify --deep --strict` ব্যর্থ হচ্ছিল (`BUG-12`)। Single-file বাইনারি ব্যবহার করায় কোনো pre-installed `.NET 10 SDK` ছাড়াই `CampusMate.app` সরাসরি চলে ও signature verify `Exit 0` দেয়।
- **Alternatives Considered:** Framework-dependent publish বা multi-file `Contents/MacOS/`.
- **Benefits:** শূন্য runtime dependency, পরিষ্কার `117 MB` `.app` বান্ডল, `46 MB` `.zip`, ও `46 MB` verified `.dmg` (created via `diskutil image create from` with HFS+ fallback)।
- **Trade-offs:** Apple Developer Program সার্টিফিকেট না থাকায় কেবল local ad-hoc signing হয়েছে (`Done` -> `Privacy & Security -> Open Anyway` একবার প্রয়োজন); এবং শুধু `osx-arm64` পরীক্ষা করা হয়েছে।

---

## ADR-22 (Phase 10): `v1.0.0` Release Metadata, Branded Icons, Offline `PBKDF2-SHA256` Auth, Strict Validation, Live Global Search, Device Profile Avatar & Obsidian Design System (`Light` / `Dark` / `System`)
- **Decision:** [CampusMate.csproj](../../CampusMate/CampusMate.csproj)-এ `Version 1.0.0` + `RuntimeIdentifiers osx-arm64` সেট করা হয়েছে, কাস্টম `CampusMate.icns` / `campusmate.ico` (`Exclude="Assets\*.icns"`) যুক্ত হয়েছে; এবং ফাইনাল রিলিজে অফলাইন `PBKDF2-SHA256` রেজিস্ট্রেশন/লগইন/লগআউট (`AuthService`, `PasswordHasher`, `AuthView`, `20261128185430_AddStudentAuthentication` মাইগ্রেশন), অফলাইন ডিভাইস প্রোফাইল ছবি আপলোড (`20261128205739_AddStudentAvatar` `AvatarData BLOB`, `AvatarImageCodec` `<=256px` PNG রিসাইজ, `IProfileImagePicker` / `ProfileImagePickerService`, reusable `StudentAvatar`), **Obsidian** মিনিমালিস্ট ব্ল্যাক/গ্রাফাইট/সিলভার ডিজাইন সিস্টেম (`ObsidianLight.axaml` `#F7F7F8`/`#18181B`, `ObsidianDark.axaml` `#09090B`/`#E4E4E7`, `ThemeSwitcher`, explicit `/template/ ContentPresenter` `:pointerover`/`:pressed` contrast rules, `ThemeService` OS `System` লাইভ সিঙ্ক + `App.axaml.cs` zero-flash প্রি-উইন্ডো ইনিশিয়ালাইজেশন, `AppPreferencesService` `campusmate.db.prefs.json`), কঠোর `AcademicValidators` অ্যান্টি-ডামি ও বাংলা-নিরাপদ নিয়ম, এবং `GlobalSearchService` + `MainWindow` ড্রপডাউন ওভারলে (`7` SQLite মডিউলে রিয়েল-টাইম সার্চ) যুক্ত করা হয়েছে।
- **Reason:** Production `1.0.0` অ্যাপে ভুয়া ডেভ-টেক্সট (`BUG-10`), ডিফল্ট আইকন (`BUG-11`), আনলকড সরাসরি ড্যাশবোর্ড, ডামি ইনপুট (`"111111"`), নিষ্ক্রিয় হেডার গ্লোবাল সার্চ, স্টার্টআপ থিম ফ্ল্যাশ, Fluent2 `:pointerover` সাদা-ওপর-সাদা বাটন কনট্রাস্ট বাগ, OS ডার্ক মোড সিঙ্ক না থাকা এবং প্রোফাইল পিকচার যোগ করার অভাব দূর করা জরুরি ছিল।
- **Benefits:** চূড়ান্ত অ্যাপে ব্র্যান্ডেড আইকন, সঠিক `v1.0.0` লেবেল, ইন্টারনেট ছাড়াই কঠোর ভ্যালিডেশনসহ সুরক্ষিত অফলাইন লগইন/লক, পোর্টেবল ডিভাইস প্রোফাইল অবতার (প্রোফাইল ও সাইডবার ফুটারে লাইভ সিঙ্ক), সব বাটনে পরিষ্কার hover কনট্রাস্ট, সব মডিউলে দ্রুত গ্লোবাল সার্চ, এবং শূন্য-ফ্ল্যাশ Obsidian Light / Dark / Auto (OS-সিঙ্কড) থিম পাওয়া যায়।

---

## ADR-23 (Post-Audit `v1.0.0` Hardening): In-Settings Change Password, Online WAL Backup & Verified Restore, `Cmd+K`/Arrow Navigation, Modularization & Async Splash Startup
- **Decision:** Settings মডিউলে ইনলাইন **Change Password** ফর্ম (`PBKDF2-SHA256`, `OnNavigatedFrom()`-এ নীরব সিক্রেট ক্লিনআপ) ও `DatabaseBackupService` (`SqliteConnection.BackupDatabase` + `"SQLite format 3\0"` হেডার/`PRAGMA quick_check`/স্কিমা যাচাই/রোলব্যাক স্ন্যাপশট/পুনরুদ্ধার-পরবর্তী লগআউট), `MainWindow.HandleShortcut` (`Cmd+K`/`Ctrl+K`), `StudyPlannerView` সাপ্তাহিক স্ট্রিপে `Left`/`Right`/`Home`/`End` কীবোর্ড নেভিগেশন, `AcademicValidators.*.cs` (৪টি partial ফাইল) + `Styles/Sections/*.axaml` (৪টি ফোকাসড স্টাইল ফাইল) বিভাজন, `TopLevelResolver` এক্সট্র্যাকশন এবং `App.InitializeDesktopShellAsync` নন-ব্লকিং অ্যাসিঙ্ক স্টার্টআপ স্প্ল্যাশ যুক্ত করা হয়েছে।
- **Reason:** ব্যাকএন্ড `ChangePasswordAsync` থাকলেও UI-তে তা আনলক করা, WAL মোডে চলমান অবস্থাতেই নিরাপদ `.db` ব্যাকআপ/রিস্টোর দেওয়া, কীবোর্ড-নির্ভর পাওয়ার ইউজারদের জন্য `Cmd+K` ও স্টাডি প্ল্যানার অ্যারো-কি দেওয়া, বড় ৯০০–১১০০ লাইনের ফাইল মডুলার রাখা এবং UI থ্রেড `.GetAwaiter().GetResult()` ব্লক দূর করা ছিল মূল অডিটের শীর্ষ সুপারিশ (#1–#4)।
- **Benefits:** প্রজেক্টের কোনো পুরোনো ফিচার না ভেঙে পুরো স্যুইট (`106/106` চূড়ান্ত আপডেট-পরবর্তী পরীক্ষায়) পাস করেছে এবং `.app` ঠান্ডা স্টার্টআপ (`Launch 1/2`, `LOG_BYTES=0`) আরও মসৃণ হয়েছে।

---

## ADR-24 (Post-`v1.0.0` UX & Maintenance): 2-Second Minimum Startup Splash & Privacy-Safe GitHub Release Update Checker
- **Decision:** [App.axaml.cs](../../CampusMate/App.axaml.cs)-এ `DefaultMinimumStartupSplashDuration = 2s` (DB/Auth-এর সাথে সমান্তরাল `Task.Delay`) যুক্ত করা হয়েছে, এবং [AppUpdateService.cs](../../CampusMate/Services/AppUpdateService.cs) + [AppUpdateModels.cs](../../CampusMate/Models/AppUpdateModels.cs) + [ExternalLauncherService.cs](../../CampusMate/Services/ExternalLauncherService.cs)-এর মাধ্যমে `https://api.github.com/repos/ta-syn/CampusMate/releases/latest` চেক করে `AppHeader` (`Update vX.Y.Z` বাটন) ও **Settings -> App Updates & Version** কার্ড যোগ করা হয়েছে (ডকুমেন্টেশন: [10_APP_UPDATES_AND_STARTUP_GUIDE.md](../phase-10/10_APP_UPDATES_AND_STARTUP_GUIDE.md))।
- **Reason:** দ্রুত SSD-তে স্প্ল্যাশ স্ক্রিন চোখের পলকে মিলিয়ে যাচ্ছিল, এবং নতুন ভার্সন রিলিজ হলে পুরোনো ব্যবহারকারীরা (যেমন `v1 -> v2`) যেন অ্যাপের ভেতর থেকেই নিরাপদে আপডেট নোটিশ পান ও `.dmg` ডাউনলোড করতে পারেন — আবার অফলাইন বা প্রাইভেসির সাথে আপস না করে।
- **Alternatives Considered:** স্বয়ংক্রিয় ব্যাকগ্রাউন্ড বাইনারি-প্রতিস্থাপন বা আনভ্যালিডেটেড `Process.Start` শেল কল।
- **Benefits:** `AutoCheckUpdates` (ডিফল্ট `true`, `.prefs.json`-এ সংরক্ষিত ও অফ করা যায়), কঠোর `IsTrustedGitHubReleaseUri` allow-list (`github.com/ta-syn/CampusMate/releases` ছাড়া সব ব্লক), Avalonia `TopLevel.Launcher` ব্রাউজার ওপেন, `/Applications`-এ অ্যাপ বদলালেও `campusmate.db` সুরক্ষা, এবং `AppUpdateTests` (`StubHttpMessageHandler` দিয়ে অফলাইন টেস্টসহ `108/108` পাস)।
- **Trade-offs:** ad-hoc macOS বান্ডল হওয়ায় ব্যবহারকারী `.dmg` নামিয়ে ড্র্যাগ-রিপ্লেস করবেন; কোনো অঘোষিত ব্যাকগ্রাউন্ড অটো-ইনস্টলার চালানো হয়নি।

---

## ADR-25 (Post-`v1.1.0` UX Polish & Multi-Platform): Tactile Refresh Spin Feedback & Cross-Platform Windows (`win-x64`) + macOS (`osx-arm64`) Support
- **Decision:** [Icons.axaml](../../CampusMate/Styles/Icons.axaml)-এ পরিষ্কার ঘড়ির কাঁটার দিকে বৃত্তাকার `IconRefresh`, [RefreshSpinBehavior.cs](../../CampusMate/Infrastructure/RefreshSpinBehavior.cs) (`0° -> 360°` স্পিন + `KeepSpinning` লুপ), ও সব বাটনে `:pressed` ট্যাকটাইল স্কেল (`ButtonAndChoiceStyles.axaml`) যুক্ত করা হয়েছে; এবং একই সাথে [CampusMate.csproj](../../CampusMate/CampusMate.csproj) (`osx-arm64;win-x64;win-arm64`), [AppUpdateService.cs](../../CampusMate/Services/AppUpdateService.cs) (`SelectPreferredAsset` ওএস/আর্কিটেকচার ভিত্তিক ম্যাচিং), `MainViewModel`/`SettingsViewModel` ডাইনামিক `Cmd+K`/`Ctrl+K` ও `%LocalAppData%` লেবেল, [package-windows.ps1](../../scripts/package-windows.ps1) + [installer-windows.iss](../../scripts/installer-windows.iss), এবং [.github/workflows/ci.yml](../../.github/workflows/ci.yml) + [.github/workflows/release.yml](../../.github/workflows/release.yml) (`build-macos` + `build-windows` -> একত্র `SHA256SUMS.txt`)-এ Windows (`win-x64`) সাপোর্ট যোগ করা হয়েছে।
- **Reason:** রিফ্রেশ ও চেক-আপডেট বাটনে ভিজ্যুয়াল প্রতিক্রিয়া নিশ্চিত করা এবং macOS-এর পাশাপাশি Windows শিক্ষার্থীরাও যেন আলাদা `.NET` ছাড়াই Setup Wizard (`-setup.exe`) বা পোর্টেবল `.zip` দিয়ে চালাতে পারেন ও নিজস্ব প্ল্যাটফর্মের আপডেট পান।
- **Alternatives Considered:** macOS-only সীমাবদ্ধ রাখা বা আলাদা Electron/Windows প্রজেক্টে কোড পুনর্লিখন।
- **Benefits:** একই `Avalonia 12.2` + `.NET 10` কোডবেসে উভয় প্ল্যাটফর্মে নেটিভ UI, আলাদা ইউজার ডাটা ফোল্ডার (`Application Support` বনাম `%LocalAppData%\CampusMate`), এবং `108 / 108` পাসিং টেস্ট + Windows `win-x64` সিঙ্গেল-ফাইল `CampusMate.exe` (`~109 MB` dry-run) + ডুয়াল-OS GitHub CI প্রমাণিত হয়েছে।
- **Trade-offs:** পেইড EV সার্টিফিকেট না থাকায় Windows প্রথমবার SmartScreen-এ **`More info -> Run anyway`** এবং আসল Windows পিসিতে হাতে মাউস-কীবোর্ড চেক বাকি আছে।

---

## ADR-26 (Phases I–II): Shared `WorkspacePageViewModelBase`, `FilterableQueryCoordinator`, & OWASP `600k` `PBKDF2`
- **Decision:** `8`টি বড় পেজ ViewModel-এর ডুপ্লিকেট লজিক `WorkspacePageViewModelBase` ও `FilterableQueryCoordinator`-এ আনা হয়েছে, `DatabaseErrorTranslator.ExecuteAsync` দিয়ে একীভূত ত্রুটি অনুবাদ চালু করা হয়েছে, এবং [PasswordHasher.cs](../../CampusMate/Services/PasswordHasher.cs)-কে `v2$` **600,000-iter `PBKDF2-SHA256`**, `5`-attempt/`30s` লকআউট, ও 24-char **Recovery Key**-তে উন্নীত করা হয়েছে।
- **Benefits:** কোড ডুপ্লিকেশন নাটকীয়ভাবে কমেছে এবং `BUG-01..15` সহ সকল UI/ফর্ম/রিমাইন্ডার বাগ সমাধান হয়েছে।

---

## ADR-27 (Phases III–VI): Academic Intelligence (`Semester`, GPA/CGPA, Skip Math, Calendar, Pomodoro, `.ics`, Charts & Advisor)
- **Decision:** মাল্টি-সেমিস্টার (`Semester`), `AIUB`/`UGC`/`US` GPA/CGPA গ্রেডবুক, মাল্টি-সেশন `(CourseId, ClassDate, SessionType)` + `Excused` অ্যাটেনডেন্স ও **"Can I Skip / Must Attend"** ক্যালকুলেটর, ৩0-দিনের **Monthly Calendar Grid**, **Pomodoro Focus Timer HUD**, **Markdown Notes + Flashcards**, `.ics` টু-ওয়ে ইম্পোর্ট/এক্সপোর্ট, **৪টি ভেক্টর চার্ট**, **Academic Risk Radar**, ও opt-in **BYOK/Local Ollama AI Copilot** যুক্ত করা হয়েছে।
- **Benefits:** CampusMate সাধারণ CRUD ট্র্যাকার থেকে পূর্ণাঙ্গ অ্যাকাডেমিক ওয়ার্কস্পেসে উন্নীত হয়েছে।

---

## ADR-28 (Phases VII–IX): Modal Overlays, Atomic Batch Transactions, `.prefs.json` Bell Persistence & Bi-Directional `.cmvault` Sync
- **Decision:** মডাল/ড্রয়ার ফর্ম, `StudyPlannerService` অ্যাটমিক ব্যাচ (`CompleteDueTasksBatchAsync`, `ClearCompletedTasksAsync`), `.prefs.json`-এ `ReminderPersistedState` (`30`-দিন প্রুনিং), এবং `EncryptedVaultService.MergeEncryptedVaultAsync` AES-256-GCM সিঙ্ক চালু করা হয়েছে।

---

## ADR-29 (Phase X): Live **SQLCipher AES-256** (`2.1.11`) Encryption, Per-Workspace `.dbkey`, `FileSecurityHelper` (`0600`) & `12` `CHECK` Constraints
- **Decision:** `Microsoft.EntityFrameworkCore.Sqlite.Core` (`10.0.15`) + `SQLitePCLRaw.bundle_e_sqlcipher` (`2.1.11`) + `[ModuleInitializer]` `Batteries_V2.Init()` ব্যবহার করে লাইভ ডেটাবেস এনক্রিপশন (`SqliteCipherHelper` lossless auto-upgrade), `SqliteHardeningInterceptor`, `12` DB `CHECK` constraint, ও `FileSecurityHelper` (`0600` POSIX / Windows ACLs) যুক্ত করা হয়েছে।
- **Trade-offs:** Unattended স্টার্টআপের জন্য `.dbkey` OS ইউজার ACLs-এ সুরক্ষিত থাকে, আর পোর্টেবল `.db` ব্যাকআপ স্ট্যান্ডার্ড SQLite থাকে (এনক্রিপ্টেড পোর্টেবিলিটির জন্য `.cmvault` ব্যবহৃত হয়)।

---

## ADR-30 (Persistent Auth Session): Optional `KeepMeSignedIn` Session Restoration Beside Explicit Sign Out / Lock
- **Decision:** [IAppPreferencesService.cs](../../CampusMate/Services/IAppPreferencesService.cs), [AuthService.cs](../../CampusMate/Services/AuthService.cs), [AuthViewModel.cs](../../CampusMate/ViewModels/AuthViewModel.cs), এবং [SettingsViewModel.cs](../../CampusMate/ViewModels/SettingsViewModel.cs)-এ `KeepMeSignedIn` (ডিফল্ট `true`) সেশন সুরক্ষা যুক্ত করা হয়েছে, যাতে অ্যাপ বন্ধ করে পুনরায় খুললে ব্যবহারকারীকে প্রতিবার নতুন করে পাসওয়ার্ড টাইপ করতে না হয়; তবে ম্যানুয়াল **Sign Out / Lock** অথবা ব্যাকআপ রিস্টোর করলে সেভ করা সেশন সাথে সাথে ক্লিয়ার হয়ে অ্যাপ পুনরায় লক হয়।
- **Reason:** ডেস্কটপ ডেইলি-ড্রাইভার অ্যাপ হিসেবে প্রতিবার উইন্ডো বন্ধ করে খুললেই পুনরায় লগইন চাওয়া অপ্রয়োজনীয় ঘর্ষণ তৈরি করছিল, আবার লক/সিকিউরিটি কনট্রোল ব্যবহারকারীর হাতেই থাকা জরুরি।

---

## ADR-31 (10-Theme Design System): Exact 10 ShareBox Palettes (`Series 22.1–22.10`), Dynamic `ResourceDictionary` Swapping & Live Chart Invalidation
- **Decision:** ডিফল্ট **Obsidian (`22.6`)** প্যালেট ([ObsidianLight.axaml](../../CampusMate/Styles/Themes/ObsidianLight.axaml) / [ObsidianDark.axaml](../../CampusMate/Styles/Themes/ObsidianDark.axaml)) হুবহু অক্ষুণ্ণ রেখে [ThemeCatalog.cs](../../CampusMate/Services/ThemeCatalog.cs), [ThemeResourceDictionaryBuilder.cs](../../CampusMate/Infrastructure/ThemeResourceDictionaryBuilder.cs), [ThemeResourceHelper.cs](../../CampusMate/Infrastructure/ThemeResourceHelper.cs), এবং [ColorThemePicker.axaml](../../CampusMate/Views/Components/ColorThemePicker.axaml) যুক্ত করা হয়েছে — যা ShareBox রেফারেন্সের **১০টি থিম** (`Royal Indigo` থেকে `Midnight Ocean`) Light ও Dark উভয় পোলারিটিতে সাপোর্ট করে।
- **Benefits:** রিস্টার্ট বা পেজ রিলোড ছাড়াই হেডার Flyout, `AuthView`, `SettingsView` (১০টি কার্ড), Command Palette, ৪টি চার্ট এবং Markdown নোটস তাৎক্ষণিকভাবে রঙে রূপান্তরিত হয়, `campusmate.db.prefs.json`-এ সংরক্ষিত থাকে, এবং [TenThemesSystemTests.cs](../../CampusMate.Tests/TenThemesSystemTests.cs)-এ স্কিয়া পিক্সেল ভেরিফিকেশনসহ প্রমাণিত (`183/183` পাসিং টেস্ট)।

---

## ADR-30 (Phase XI): Real SQL Pagination (`PagedResult<T>` + `PagerBar`), `EF.CompileAsyncQuery`, & Strict `latest-recommended` Analyzers
- **Decision:** `SqliteQueryExtensions` (`ExecutePagedAsync` / `SlicePaged`) ও `<components:PagerBar />`, `CampusMateCompiledQueries` (`EF.CompileAsyncQuery`), cached `JsonSerializerOptions`, `IDisposable` ক্লিনআপ, এবং `Directory.Build.props`-এ `<EnableNETAnalyzers>true</EnableNETAnalyzers>` (`latest-recommended`, `<Deterministic>true</Deterministic>`) চালু করা হয়েছে (**0 warnings**)।

---

## ADR-31 (Phase XII): `Guid SyncId` + `SyncTombstone` Sync Semantics, Dirty-Form `TryLeavePage` Guards, Onboarding & Diagnostics
- **Decision:** ৮টি সিঙ্কযোগ্য এনটিটিতে `Guid SyncId` ও `SyncTombstones` টেবিল, `DatabaseService.CompactAndOptimizeAsync`, zero-PII `BuildDiagnosticsReportAsync`, ৫+ মডিউলে `TryLeavePage` dirty-form কনফার্মেশন এবং ৪-ধাপের Dashboard `ShowFirstRunChecklist` যুক্ত হয়ে **`176 / 176` টেস্ট** পাস করেছে (`1105976`)।

---

## ADR-32 (Glassmorphism Studio): Parameterized 10-Theme Translucent Surfaces, Async Skia Backdrop, `ModalSurfaceBrush` & OS Desktop Transparency
- **Decision:** [GlassThemeModels.cs](../../CampusMate/Models/GlassThemeModels.cs), [GlassBackdropRenderer.cs](../../CampusMate/Infrastructure/GlassBackdropRenderer.cs), [GlassBackdropView.cs](../../CampusMate/Views/Components/GlassBackdropView.cs), [WallpaperImagePickerService.cs](../../CampusMate/Services/WallpaperImagePickerService.cs), এবং [ThemeResourceDictionaryBuilder.cs](../../CampusMate/Infrastructure/ThemeResourceDictionaryBuilder.cs) যুক্ত করে সম্পূর্ণ **Glassmorphism Studio** তৈরি করা হয়েছে — যা `10`টি ShareBox থিম × Light/Dark মোডে `8`টি ব্যাকড্রপ (`AuroraPrism`, `EmeraldBotanical`, `SunsetHorizon`, `OceanDepths`, `MinimalistSilk`, `CustomImage`, `OsDesktopClear`, `OsDesktopAcrylic`), `3`টি প্রিসেট, live `Blur (0–40px)` / `Transparency (12–85% Clear)` / `Clarity (50–130%)` স্লাইডার, ও প্রোটেক্টেড `ModalSurfaceBrush` (`0.80/0.82` opacity floor) প্রদান করে।
- **Benefits & Guardrails:** `PaletteSignature` চেক অযথা `MergedDictionaries` রিবিল্ড এড়ায়; `CustomImage` বাছাই না করলে স্টেল ওয়ালপেপার ড্র হয় না; এবং [GlassThemeSystemTests.cs](../../CampusMate.Tests/GlassThemeSystemTests.cs) ও `HeadlessUiRenderTests` সহ **`198 / 198` টেস্ট** গ্রিন হয়েছে।

---

## ADR-33 (Workspace Framing & Identity): Desktop `Fill Screen ↔ Restore Size` Toggle & Topbar `StudentAvatar` Profile Pill
- **Decision:** `OsDesktopClear` / `OsDesktopAcrylic` ব্যবহারকালে macOS সবুজ Fullscreen বাটনের আলাদা কালো Space সমস্যা এড়াতে `MainWindow` (`ToggleFillDesktopWorkspace` / `IsDesktopScreenFilled`) ও [SettingsViewModel.cs](../../CampusMate/ViewModels/SettingsViewModel.cs)-এ একটি ডুয়াল-স্টেট **`Fill Screen ↔ Restore Size`** টগল বাটন যোগ করা হয়েছে, এবং [AppHeader.axaml](../../CampusMate/Views/Components/AppHeader.axaml)-এর Profile বাটনে জেনেরিক আইকনের বদলে লাইভ সিঙ্কড `20×20` [StudentAvatar.axaml](../../CampusMate/Views/Components/StudentAvatar.axaml) যুক্ত করা হয়েছে।
- **Benefits:** macOS ও Windows উভয় ডেস্কটপেই ব্যবহারকারীর নিজের ডেস্কটপ স্পেস বজায় রেখে অ্যাপকে সম্পূর্ণ স্ক্রিনে নেওয়া এবং ১ ক্লিকে আগের সাইজে ফেরানো যায়, আর সাইডবারের মতো হেডারেও ছাত্র/ছাত্রীর নিজস্ব প্রোফাইল ছবি বা ইনিশিয়ালস তাৎক্ষণিকভাবে দেখা যায়।
