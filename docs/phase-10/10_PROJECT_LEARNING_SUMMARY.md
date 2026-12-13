# 10 — Final Project Learning Summary (All 20 Core Concepts — English + বাংলা)

> **বিগিনার থেকে ইন্টারমিডিয়েট C# / MVVM / SQLite / macOS প্যাকেজিং লার্নিং গাইড (সকল ২০টি টপিক)**
> Understand **what** every programming concept does, **where** it lives in CampusMate, **why** it is needed, **how** it looks in real code, and **how to answer** it confidently in a university Viva — explained in both clear **English** and সহজ **বাংলা**!

---

## 1. Project Structure (প্রজেক্ট কাঠামো)
- **English:** Separating Application Source (`CampusMate/`), Automated Tests (`CampusMate.Tests/`), Packaging (`scripts/`), and Docs (`docs/`) prevents test binaries and reports from shipping inside user apps.
- **বাংলা ব্যাখ্যা:** মূল অ্যাপ্লিকেশন কোড, টেস্ট প্রজেক্ট, প্যাকেজিং স্ক্রিপ্ট এবং ডকুমেন্টেশন আলাদা ফোল্ডারে রাখলে প্রজেক্ট বড় হলেও খুঁজে পাওয়া সহজ হয় এবং `xunit` টেস্ট ফাইল মূল অ্যাপের সাইজ বাড়ায় না।
- **Where Used & Exact File:** [CampusMate.sln](../../CampusMate.sln) (`Views/`, `ViewModels/`, `Services/`, `Models/`, `Data/`).
- **Code Example:** `namespace CampusMate.ViewModels;` / `namespace CampusMate.Services;`
- **Viva Q&A:** *Why keep `CampusMate.Tests` as a separate `.csproj`?* -> **EN:** Prevents test runners (`xunit.v3`) from shipping inside `CampusMate.app`. *(বাংলা: যাতে টেস্টের লাইব্রেরিগুলো আসল ইউজার অ্যাপের ভেতর ঢুকে অ্যাপ ভারী না করে।)*

## 2. C# Basics — Records, Enums, Properties & Nullability (C# মৌলিক ধারণা)
- **English:** C# uses strongly-typed classes, concise immutable `record` DTOs, safe `enum` constants, and `<Nullable>enable</Nullable>` so missing-data mistakes appear at compile time rather than crashing at runtime.
- **বাংলা ব্যাখ্যা:** `record` দিয়ে অপরিবর্তনীয় ডেটা পাঠানো হয়, `enum` দিয়ে বানান-ভুলমুক্ত নির্দিষ্ট তালিকা তৈরি হয়, আর `<Nullable>enable</Nullable>` কোড রান করার আগেই সম্ভাব্য `null` এরর ধরে ফেলে।
- **Where Used & Exact File:** [AcademicInputs.cs](../../CampusMate/Models/AcademicInputs.cs), [DatabaseEnums.cs](../../CampusMate/Models/DatabaseEnums.cs).
- **Code Example:** `public sealed record CourseInput(string CourseCode, string CourseName, double CreditHours, string? InstructorName, string? Description);`
- **Viva Q&A:** *What does `<Nullable>enable</Nullable>` prevent?* -> **EN:** Unexpected `NullReferenceException` crashes via compiler flow analysis. *(বাংলা: কম্পাইলার আগে থেকেই সতর্ক করে `null` জনিত ক্র্যাশ আটকে দেয়।)*

## 3. Object-Oriented Programming (OOP — 4 Pillars in Real Code)
- **English:** **Encapsulation** hides private fields (`_courseService`), **Abstraction** exposes interfaces (`ICourseService`), **Inheritance** shares metadata (`PageViewModelBase : BaseViewModel`), and **Polymorphism** invokes `previousPage?.OnNavigatedFrom()` uniformly on route exits.
- **বাংলা ব্যাখ্যা:** `private` ফিল্ড দিয়ে ডেটা সুরক্ষিত রাখা (Encapsulation), ইন্টারফেস দিয়ে চুক্তি তৈরি (Abstraction), বেস ক্লাস থেকে গুণাবলি নেওয়া (Inheritance) এবং একই ফাংশন নামে ভিন্ন পেজে ভিন্ন পরিষ্কার-কাজ করা (Polymorphism)—এই ৪ স্তম্ভই এখানে সক্রিয়।
- **Where Used & Exact File:** [BaseViewModel.cs](../../CampusMate/ViewModels/BaseViewModel.cs), [PageViewModelBase.cs](../../CampusMate/ViewModels/PageViewModelBase.cs).
- **Code Example:** `public virtual void OnNavigatedFrom() { }` overridden via `public override void OnNavigatedFrom()` in [SettingsViewModel.cs](../../CampusMate/ViewModels/SettingsViewModel.cs).
- **Viva Q&A:** *Where is runtime polymorphism applied in CampusMate?* -> **EN:** Overriding `OnNavigatedFrom()` on `BaseViewModel` and swapping interfaces (`IThemeService`) in tests. *(বাংলা: `BaseViewModel`-এর `OnNavigatedFrom()` ওভাররাইড ও ইন্টারফেস রিপ্লেসমেন্টে।)*

## 4. MVVM Architecture (Model–View–ViewModel)
- **English:** Keeps AXAML **Views** strictly visual, keeps C# **ViewModels** managing state and button commands, and delegates rules/SQLite work to **Services/Models**.
- **বাংলা ব্যাখ্যা:** পর্দার ডিজাইন (`View`), পর্দার লজিক ও স্টেট (`ViewModel`) এবং ডেটা ও ব্যবসায়িক নিয়ম (`Model/Service`) পুরোপুরি আলাদা রাখা হয়েছে, ফলে View কখনো সরাসরি ডাটাবেসে SQL চালায় না।
- **Where Used & Exact File:** All 10 screens — e.g. [CoursesView.axaml](../../CampusMate/Views/Courses/CoursesView.axaml) & [CoursesViewModel.cs](../../CampusMate/ViewModels/CoursesViewModel.cs).
- **Code Example:** `<TextBlock Text="{Binding TotalCoursesCount}" />`
- **Viva Q&A:** *Why shouldn't a View write EF Core queries directly?* -> **EN:** Mixing SQL with XAML breaks automated unit/headless testing and scatters validation. *(বাংলা: UI-এর ভেতর SQL লিখলে কোড এলোমেলো হয় এবং সহজে অটোমেটেড টেস্ট করা যায় না।)*

## 5. XAML (`.axaml` Declarative UI & Dynamic Styling)
- **English:** XML-based declarative UI markup defining responsive grids, semantic styling classes, Light/Dark resource dictionaries, and build-verified `x:DataType` bindings.
- **বাংলা ব্যাখ্যা:** `.axaml` হলো Avalonia-এর UI লেখার ভাষা যা দিয়ে গ্রিড, কার্ড ও বাটন সাজানো হয় এবং `{DynamicResource}` ব্যবহার করে রিস্টার্ট ছাড়াই থিম বদলানো যায়।
- **Where Used & Exact File:** [Tokens.axaml](../../CampusMate/Styles/Tokens.axaml) & [AppStyles.axaml](../../CampusMate/Styles/AppStyles.axaml).
- **Code Example:** `<Border Classes="cm-card" Background="{DynamicResource CardSurfaceBrush}">`
- **Viva Q&A:** *Difference between `{DynamicResource}` and `{StaticResource}`?* -> **EN:** `DynamicResource` updates live on theme switch; `StaticResource` resolves once at load. *(বাংলা: থিম বদলালে `DynamicResource` সাথে সাথে রঙ বদলায়, কিন্তু `StaticResource` বদলায় না।)*

## 6. Data Binding & `INotifyPropertyChanged`
- **English:** Automatically pushes updated C# ViewModel values into bound AXAML controls whenever `SetProperty` detects a change.
- **বাংলা ব্যাখ্যা:** C# কোডে কোনো প্রোপার্টির মান বদলালে হাতে কোড লিখে টেক্সটবক্স আপডেট করতে হয় না—`SetProperty` নিজেই UI-কে সিগন্যাল পাঠিয়ে পর্দা আপডেট করে দেয়।
- **Where Used & Exact File:** Search inputs, error labels, and summary counters inside [NotesViewModel.cs](../../CampusMate/ViewModels/NotesViewModel.cs).
- **Code Example:** `public string SearchText { get => _searchText; set { if (SetProperty(ref _searchText, value)) TriggerQueryReload(); } }`
- **Viva Q&A:** *What does `SetProperty` in `ObservableObject` do internally?* -> **EN:** Checks equality, assigns field if changed, and fires `PropertyChanged`. *(বাংলা: মান সত্যিই বদলেছে কি না দেখে নতুন মান বসায় ও UI-তে পরিবর্তন ঘোষণা করে।)*

## 7. Commands (`IRelayCommand` & `AsyncRelayCommand`)
- **English:** Connects XAML buttons declaratively to ViewModel methods plus `CanExecute` disabled rules instead of code-behind click handlers.
- **বাংলা ব্যাখ্যা:** বাটনে ক্লিক করলে কী কাজ হবে এবং ডেটা সেভ চলাকালীন বাটন সাময়িকভাবে অক্ষম (`IsSaving`) থাকবে কি না তা কমান্ডের মাধ্যমে সরাসরি ViewModel থেকেই নিয়ন্ত্রণ করা হয়।
- **Where Used & Exact File:** Save, Delete, Pin, Complete/Reopen buttons in [StudyPlannerViewModel.cs](../../CampusMate/ViewModels/StudyPlannerViewModel.cs).
- **Code Example:** `SaveTaskCommand = new AsyncRelayCommand(SaveTaskAsync, () => !IsSaving);`
- **Viva Q&A:** *Why call `NotifyCanExecuteChanged()` when `IsSaving` toggles?* -> **EN:** Forces UI buttons to re-evaluate `!IsSaving` immediately to block double-clicks. *(বাংলা: যাতে সেভ হওয়ার সময় ইউজার দুবার ক্লিক করতে না পারেন।)*

## 8. Dependency Injection (`Singleton` vs `Transient`)
- **English:** Registers services and ViewModels once in a central Composition Root and injects contracts through constructors rather than creating tight `new Service()` dependencies everywhere.
- **বাংলা ব্যাখ্যা:** ক্লাসগুলোকে শক্তভাবে বেঁধে না রেখে সেন্ট্রাল কন্টেইনারে ঠিক করে দেওয়া হয় কোনটি পুরো অ্যাপে একবার তৈরি হবে (`Singleton`, যেমন থিম/নেভিগেশন) আর কোনটি প্রতিবার পেজ খোলার সময় নতুন ফ্রেশ ফর্ম নিয়ে আসবে (`Transient`)।
- **Where Used & Exact File:** [ServiceRegistration.cs](../../CampusMate/Infrastructure/ServiceRegistration.cs).
- **Code Example:** `services.AddSingleton<ICourseService, CourseService>(); services.AddTransient<CoursesViewModel>();`
- **Viva Q&A:** *Why register `MainViewModel` as `Singleton` and pages as `Transient`?* -> **EN:** Keeps one persistent shell/sidebar while every visited page opens fresh state cleanly. *(বাংলা: সাইডবার একবার থাকবে, আর প্রতিটি পেজ নতুন পরিষ্কার ফর্ম নিয়ে খুলবে।)*

## 9. Services Layer & Determinism
- **English:** Stateless business services coordinate validation, EF Core persistence, and pure calculators so multiple ViewModels share identical domain behavior.
- **বাংলা ব্যাখ্যা:** ফর্মের কোড থেকে আলাদা হয়ে সব ডাটাবেস কুয়েরি ও বিজনেস নিয়ম `Services` স্তরে থাকে, ফলে Dashboard ও আলাদা মডিউলে সবসময় একই সঠিক হিসাব পাওয়া যায়।
- **Where Used & Exact File:** [DashboardService.cs](../../CampusMate/Services/DashboardService.cs) & 10 sibling services.
- **Code Example:** `public Task<DashboardSnapshot> GetDashboardSnapshotAsync(DateTime? nowOverride = null, CancellationToken cancellationToken = default)`
- **Viva Q&A:** *Why accept optional `DateTime? nowOverride`?* -> **EN:** Lets tests freeze deterministic calendar dates without modifying system clocks. *(বাংলা: টেস্টের সময় যেকোনো নির্দিষ্ট তারিখ বসিয়ে ডেডলাইন পরীক্ষা করার জন্য।)*

## 10. SQLite (`WAL` Mode & `ForeignKeys=True`)
- **English:** Lightweight, serverless embedded SQL engine storing all student tables inside one portable OS AppData file outside compilation output directories.
- **বাংলা ব্যাখ্যা:** আলাদা ডাটাবেস সার্ভার ছাড়াই এক ফাইলে পুরো রিলেশনাল ডাটাবেস থাকে; আর `WAL` মোড ও `ForeignKeys=True` চালু থাকায় ডাটা নষ্ট হয় না ও রিলেশন নিয়ম কঠোরভাবে মানা হয়।
- **Where Used & Exact File:** [DatabasePathProvider.cs](../../CampusMate/Data/DatabasePathProvider.cs) (`~/Library/Application Support/CampusMate/campusmate.db` on macOS; `%LocalAppData%\CampusMate\campusmate.db` on Windows).
- **Code Example:** `new SqliteConnectionStringBuilder { DataSource = DatabaseFilePath, Mode = SqliteOpenMode.ReadWriteCreate, ForeignKeys = true, DefaultTimeout = 5 };`
- **Viva Q&A:** *Why enable `PRAGMA journal_mode=WAL;`?* -> **EN:** Improves concurrent read/write stability and crash recovery on local SQLite files. *(বাংলা: রাইট করার সময়ও রিড দ্রুত রাখে ও হঠাৎ অ্যাপ বন্ধ হলে ডাটাবেস নিরাপদ রাখে।)*

## 11. Entity Framework Core (`DbContext`, Fluent API & Factory)
- **English:** Maps C# entities to SQLite tables using typed Fluent configuration classes and short-lived `IDbContextFactory` scopes instead of error-prone raw SQL strings.
- **বাংলা ব্যাখ্যা:** C# অবজেক্ট আর SQLite টেবিলের মাঝে সেতু হিসেবে কাজ করে EF Core; আর `IDbContextFactory` দিয়ে প্রতিটি কাজের পর কানেকশন দ্রুত বন্ধ করা হয়।
- **Where Used & Exact File:** [CampusMateDbContext.cs](../../CampusMate/Data/CampusMateDbContext.cs), [CourseConfiguration.cs](../../CampusMate/Data/Configurations/CourseConfiguration.cs).
- **Code Example:** `builder.HasIndex(c => c.CourseCode).IsUnique();`
- **Viva Q&A:** *Why inject `IDbContextFactory` instead of one `Singleton` `DbContext`?* -> **EN:** Prevents stale change-tracker caches and thread conflicts across desktop navigation. *(বাংলা: লম্বা সময় একই `DbContext` ধরে রাখলে পুরোনো ক্যাশ ও থ্রেড কনফ্লিক্ট হতে পারে।)*

## 12. CRUD Operations & Safe Concurrent Deletes (`BUG-03`)
- **English:** Complete Create, `.AsNoTracking()` Read, verified Edit, and boolean-checked Delete flows ensuring already-deleted records never display misleading green success banners.
- **বাংলা ব্যাখ্যা:** নতুন তথ্য যোগ (`Create`), দ্রুত পড়া (`AsNoTracking` `Read`), আপডেট (`Update`) এবং ডিলিট (`Delete`) করার আগে রেকর্ডটি সত্যিই ছিল কি না তা `bool` দিয়ে যাচাই করা হয় (`BUG-03`)।
- **Where Used & Exact File:** All 8 domain modules, e.g. [NoteService.cs](../../CampusMate/Services/NoteService.cs).
- **Code Example:** `context.Notes.Add(entity); await context.SaveChangesAsync(cancellationToken);`
- **Viva Q&A:** *Why pass `.AsNoTracking()` on list reads?* -> **EN:** Skips change-tracking snapshot memory overhead on read-only cards. *(বাংলা: শুধু দেখানোর সময় EF-এর অতিরিক্ত ট্র্যাকিং মেমোরি বাঁচিয়ে দ্রুত ডেটা আনে।)*

## 13. Relational Integrity (`Restrict` vs `SetNull`)
- **English:** Deleting a `Course` with active `ClassSchedules`, `Attendances`, `Assignments`, or `Exams` fails safely (`Restrict`), while deleting an empty course detaches linked `Notes` harmlessly (`SetNull`).
- **বাংলা ব্যাখ্যা:** রুটিন বা অ্যাসাইনমেন্ট থাকা অবস্থায় কেউ ভুল করে কোর্স ডিলিট করতে চাইলে `Restrict` বাধা দেয়; কিন্তু নোটস আলাদা করে রাখা যায় বলে কোর্স মুছলেও `SetNull` নোটগুলোকে `Independent Note` হিসেবে বাঁচিয়ে রাখে।
- **Where Used & Exact File:** [NoteConfiguration.cs](../../CampusMate/Data/Configurations/NoteConfiguration.cs), [AssignmentConfiguration.cs](../../CampusMate/Data/Configurations/AssignmentConfiguration.cs).
- **Code Example:** `.OnDelete(DeleteBehavior.SetNull);`
- **Viva Q&A:** *Why `SetNull` for Notes and `Restrict` for Exams?* -> **EN:** Notes support `CourseId?` (`null`) independently, whereas an Exam requires a valid Course. *(বাংলা: নোট কোর্স ছাড়াও রাখা যায়, কিন্তু পরীক্ষা কোর্স ছাড়া অর্থহীন।)*

## 14. Additive Code-First Migrations
- **English:** Incremental C# migration scripts evolve the live SQLite schema (`InitialCreate` -> `AddNotePinning` -> `AddStudentAuthentication` -> `AddStudentAvatar`) safely without deleting student data.
- **বাংলা ব্যাখ্যা:** নতুন ফিচার (`IsPinned`, `PasswordHash`/`PasswordSalt`, কিংবা প্রোফাইল ছবি `AvatarData`) যোগ করতে গিয়ে পুরোনো শিক্ষার্থীর ডাটাবেস মুছে না ফেলে নিরাপদ মাইগ্রেশন স্ক্রিপ্ট চালানো হয়।
- **Where Used & Exact File:** `InitialCreate`, [20261128164359_AddNotePinning.cs](../../CampusMate/Data/Migrations/20261128164359_AddNotePinning.cs), [20261128185430_AddStudentAuthentication.cs](../../CampusMate/Data/Migrations/20261128185430_AddStudentAuthentication.cs), and [20261128205739_AddStudentAvatar.cs](../../CampusMate/Data/Migrations/20261128205739_AddStudentAvatar.cs).
- **Code Example:** `migrationBuilder.AddColumn<string>(name: "PasswordHash", table: "Students", nullable: true, ...);`
- **Viva Q&A:** *Why is `EnsureDeleted()` forbidden on production launch?* -> **EN:** It wipes the user's entire local SQLite database! *(বাংলা: এটি চালালে ছাত্রের সেভ করা সব ডাটা চিরতরে মুছে যাবে।)*

## 15. Parameterized LINQ & Escaped `LIKE` (`BUG-04`)
- **English:** Strongly-typed LINQ filters, single-pass `.GroupBy()` summaries (no N+1 SQL loops), and escaped `LIKE` queries keep search immune to SQL injection and `%`/`_` wildcards.
- **বাংলা ব্যাখ্যা:** নিরাপদ LINQ কুয়েরি ও `BuildContainsLikePattern` দিয়ে `%` বা `_` এস্কেপ করায় `"100%"` বা বাংলা শব্দ খুঁজলে নির্ভুল ফলাফল আসে ও SQL ইনজেকশন অসম্ভব হয়।
- **Where Used & Exact File:** [NoteService.cs](../../CampusMate/Services/NoteService.cs), [AttendanceService.cs](../../CampusMate/Services/AttendanceService.cs).
- **Code Example:** `query = query.Where(n => EF.Functions.Like(n.Title, pattern, esc) || EF.Functions.Like(n.Content, pattern, esc));`
- **Viva Q&A:** *How does CampusMate avoid N+1 loops on Attendance summaries?* -> **EN:** Uses eager `.Include` + single-pass `.GroupBy` dictionary lookups instead of per-course SQL queries. *(বাংলা: লুপে বারবার কুয়েরি না চালিয়ে একসাথে ডেটা এনে `.GroupBy` দিয়ে ভাগ করে।)*

## 16. `async` / `await` & Cooperative Cancellation
- **English:** Runs disk SQLite queries asynchronously off the UI thread while canceling outdated debounced searches (`_queryCts`) cleanly on rapid typing or navigation exit.
- **বাংলা ব্যাখ্যা:** টাইপ করার সময় পুরোনো অসমাপ্ত সার্চ বাতিল করে এবং SQLite I/O-এর সময় UI হ্যাং না হয়ে সাবলীলভাবে কাজ চালিয়ে যায়।
- **Where Used & Exact File:** Services & filter ViewModels ([CoursesViewModel.cs](../../CampusMate/ViewModels/CoursesViewModel.cs)).
- **Code Example:** `catch (OperationCanceledException) { return; }`
- **Viva Q&A:** *Why ignore `OperationCanceledException` during typing?* -> **EN:** Canceling a superseded search keystroke is normal flow, not an error. *(বাংলা: দ্রুত টাইপ করলে আগের সার্চ বাতিল হওয়াই স্বাভাবিক, এটি কোনো ত্রুটি নয়।)*

## 17. Shared Input Validation & Pure Calculators
- **English:** Pure static classes (`AcademicValidators.*.cs` — see [AcademicValidators.Common.cs](../../CampusMate/Services/AcademicValidators.Common.cs), [AttendanceCalculator.cs](../../CampusMate/Services/AttendanceCalculator.cs)) verify inputs once and execute uniform schedule/attendance/deadline formulas across ViewModels, Services, and Tests.
- **বাংলা ব্যাখ্যা:** ডাটাবেসে ঢোকার আগেই ভুল ইমেইল, খালি ঘর বা সময়ের সংঘর্ষ (`9:00–10:30` বনাম `10:00–11:00`) আটকে দেয় এবং সব জায়গায় একই সঠিক হিসাব নিশ্চিত করে।
- **Where Used & Exact File:** `AcademicValidators`, `AttendanceCalculator`, `AcademicDeadlinesCalculator`, `ProductivityCalculator`.
- **Code Example:** `newStart < existingEnd && newEnd > existingStart`
- **Viva Q&A:** *Why are touching back-to-back classes (`10:30` & `10:30`) valid?* -> **EN:** Strict `<` and `>` mean equal boundary moments do not overlap. *(বাংলা: `10:30 < 10:30` মিথ্যা হওয়ায় পরপর দুটি ক্লাস সংঘর্ষ হিসেবে ধরা হয় না।)*

## 18. Structured Error Translation (`DatabaseErrorTranslator`)
- **English:** Converts raw SQLite exceptions (`SqliteErrorCode 19`, `5`, `6`) into domain exceptions with human-readable `UserMessage` strings rendered inside `FeedbackBanner`.
- **বাংলা ব্যাখ্যা:** জটিল কোড-ক্র্যাশ বা SQL এরর সরাসরি স্ক্রিনে না দেখিয়ে ইউজারকে সহজ ভাষায় জানায় ঠিক কী করতে হবে (যেমন: "এই স্টুডেন্ট আইডি আগে থেকেই আছে")।
- **Where Used & Exact File:** [DatabaseErrorTranslator.cs](../../CampusMate/Data/DatabaseErrorTranslator.cs).
- **Code Example:** `catch (InputValidationException ex) { ApplyFieldErrors(ex.Errors); }`
- **Viva Q&A:** *What happens if `campusmate.db` folder is read-only at startup?* -> **EN:** Startup continues cleanly, logs safely, and Settings surfaces the friendly error banner. *(বাংলা: অ্যাপ ক্র্যাশ না করে নিরাপদ এরর স্ট্যাটাস Settings-এ দেখিয়ে দেয়।)*

## 19. Automated QA, SQLCipher, 10-Theme & Glassmorphism Skia, Sync & Regression Testing (`198 / 198`)
- **English:** Isolated GUID temp-**SQLCipher** integration tests, OWASP `v2$` `600k` PBKDF2 + 5-attempt lockouts (login & 24-char Recovery Key), **`KeepMeSignedIn` cold-restart persistence**, **all 10 ShareBox Light & Dark themes + Glassmorphism Studio** (`TenThemesSystemTests` & `GlassThemeSystemTests` Skia pixel checks, `CustomImage` bounds, `ModalSurfaceBrush` contrast floor), AES-256-GCM **`.cmvault` E2EE Merge Sync** (`SyncId` + `SyncTombstone`), SQL `PagerBar` pagination, compiled queries, atomic batch transactions, `.prefs.json` persistent notifications, dirty-form `TryLeavePage` guards, zero-PII Diagnostics, platform-aware SHA-256 verified GitHub update checking (`AppUpdateTests`), `Cmd+K` / `>` Command Palette, `2s` startup splash, `[MethodImpl(NoInlining)]` GC `WeakReference` checks, `1,095`-row scaling benchmarks, and headless Skia pixel audits lock quality permanently across **`31` test suites / `33` test `.cs` files (`198 / 198` passing)**.
- **বাংলা ব্যাখ্যা:** আসল ডাটাবেসে হাত না দিয়েই টেম্প SQLCipher ডাটাবেসে **১৯৮টি টেস্ট** চালানো হয়েছে—যা ১০টি ShareBox থিম + **Glassmorphism Studio** (Light & Dark Skia পিক্সেলসহ), ৬০০k PBKDF2, লকআউট, `KeepMeSignedIn`, `.cmvault` সিঙ্ক + Tombstone, SQL পেজিং, compiled queries, ব্যাকআপ/রিস্টোর, আপডেট চেকার, মেমোরি লিক না থাকা (`WeakReference`), বাংলা সার্চ ও **৩৮টি স্ক্রিনশট** ঠিক থাকা প্রমাণ করে।
- **Where Used & Exact File:** All **`31` suites (`33` `.cs` files)** under `CampusMate.Tests/`, e.g. [GlassThemeSystemTests.cs](../../CampusMate.Tests/GlassThemeSystemTests.cs), [TenThemesSystemTests.cs](../../CampusMate.Tests/TenThemesSystemTests.cs), [PhaseTenDatabaseAndSecurityTests.cs](../../CampusMate.Tests/PhaseTenDatabaseAndSecurityTests.cs), [PhaseTwelveSyncIdsUxAndReadinessTests.cs](../../CampusMate.Tests/PhaseTwelveSyncIdsUxAndReadinessTests.cs), [AppUpdateTests.cs](../../CampusMate.Tests/AppUpdateTests.cs), & [QualityAssuranceTests.cs](../../CampusMate.Tests/QualityAssuranceTests.cs).
- **Code Example:** `Assert.False(settingsWeakRef.TryGetTarget(out _));`
- **Viva Q&A:** *Why apply `[Collection("AvaloniaUiState")]` on UI test fixtures?* -> **EN:** Serializes suites mutating `Application.Current.RequestedThemeVariant`. *(বাংলা: যাতে প্যারালাল টেস্ট চলার সময় গ্লোবাল থিম বদলে একে অপরকে বিভ্রান্ত না করে।)*

## 20. Self-Contained Multi-Platform Release Builds (`osx-arm64` & `win-x64`)
- **English:** Compiles `.NET 10` for **macOS (`osx-arm64`)** (`.app`, ad-hoc `codesign --verify --strict` Exit `0`, `.zip`, `.dmg`) and **Windows (`win-x64`)** (`CampusMate.exe` single-file binary, `.zip`, and Inno Setup `-setup.exe`).
- **বাংলা ব্যাখ্যা:** `.NET SDK` ছাড়াই যেন macOS (`osx-arm64`) ও Windows (`win-x64`) পিসিতে অ্যাপ চলে, সেজন্য সিঙ্গেল-ফাইল `CampusMate.app`/`.dmg` এবং `CampusMate.exe`/`-setup.exe` প্যাকেজিং তৈরি ও যাচাই করা হয়েছে।
- **Where Used & Exact File:** [CampusMate.csproj](../../CampusMate/CampusMate.csproj), [package-macos.sh](../../scripts/package-macos.sh), [package-windows.ps1](../../scripts/package-windows.ps1) & [installer-windows.iss](../../scripts/installer-windows.iss).
- **Code Example:** `dotnet publish ... -c Release -r osx-arm64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true`
- **Viva Q&A:** *Why switch from multi-file publish to `PublishSingleFile=true` (`BUG-12`)?* -> **EN:** Loose `.dll` drops in `Contents/MacOS/` failed strict Apple `codesign --verify`, while single-file embeds everything into one verifiable executable! *(বাংলা: ফোল্ডারে ছড়ানো `.dll` ফাইল অ্যাপলের কঠোর সাইনিং টেস্টে আটকে যেত, সিঙ্গেল-ফাইল সেই সমস্যা পুরোপুরি সমাধান করে।)*
