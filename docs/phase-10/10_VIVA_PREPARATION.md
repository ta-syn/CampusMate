# 10 — Comprehensive University Viva Preparation Guide (`225` Q&As & Scenarios)

Grounded strictly in the actual **CampusMate v1.0.0** source code. Every item includes a **concise Viva answer** followed by a **technical explanation**.

---

## Section A: 50 General Project Questions & Answers

### 1. What is CampusMate?
CampusMate is an offline-first macOS desktop application built with C#, .NET 10, Avalonia UI, MVVM, EF Core, and SQLite that unifies university academic tracking and study planning. *Tech detail:* It compiles cleanly for `osx-arm64` as a self-contained single-file bundle ([CampusMate.csproj](../CampusMate/CampusMate.csproj)).

### 2. Why was CampusMate developed?
Students commonly scatter timetables, attendance logs, assignment deadlines, exam schedules, and lecture notes across disconnected spreadsheets and notes apps. CampusMate unifies them into one strongly-typed relational SQLite application.

### 3. Who are the target users?
University and college students wanting an offline, zero-subscription desktop productivity manager with strict relational course links.

### 4. What are the 10 modules inside CampusMate?
`Dashboard`, `Student Profile`, `Courses`, `Class Routine`, `Attendance`, `Assignments`, `Exams`, `Notes`, `Study Planner`, and `Settings` — mapped via `AppSection` ([AppSection.cs](../CampusMate/Models/AppSection.cs)).

### 5. Does CampusMate require an internet connection or cloud account?
No. All features run 100% locally offline using `~/Library/Application Support/CampusMate/campusmate.db`.

### 6. How are the 10 modules grouped in the sidebar?
Four logical groups inside `MainViewModel`: `MAIN` (Dashboard, Student Profile), `ACADEMICS` (Courses, Class Routine, Attendance), `PRODUCTIVITY` (Assignments, Exams, Notes, Study Planner), and `SYSTEM` (Settings).

### 7. What happens on first application launch?
`App.axaml.cs` builds the DI container, calls `DatabaseInitializer.InitializeAsync()` to create the database directory, applies pending EF Core migrations (`InitialCreate`, `AddNotePinning`), sets `PRAGMA journal_mode=WAL;`, and opens `MainWindow` on `Dashboard`.

### 8. Why does the empty Dashboard show `N/A` instead of `0%` for Attendance and Study Progress?
Zero classes or tasks have undefined ratios (`0 / 0`), not zero performance. Showing `"N/A"` avoids mathematically false percentages ([AttendanceCalculator.cs](../CampusMate/Services/AttendanceCalculator.cs), [ProductivityCalculator.cs](../CampusMate/Services/ProductivityCalculator.cs)).

### 9. How does CampusMate protect existing student data when deleting a course?
Courses owning `ClassSchedules`, `Attendances`, `Assignments`, or `Exams` use `DeleteBehavior.Restrict`, blocking accidental deletion safely. Only empty courses (or courses with optional `Notes`, via `SetNull`) can be deleted cleanly.

### 10. Does deleting a Note delete its linked Course?
No. `Note` holds the nullable foreign key `CourseId?`. Deleting a note removes only that note row while keeping `Courses` untouched.

### 11. How are overdue Assignments detected without modifying database rows?
At read time, `AcademicDeadlinesCalculator` checks `!isSubmitted && DateOnly.FromDateTime(dueDate) < todayLocal`, dynamically computing `"Overdue"` without writing stale flags to SQLite.

### 12. Does a past-due `Submitted` assignment ever show as Overdue?
Never. `IsSubmitted` is checked first and returns `"Submitted"` cleanly.

### 13. Why aren't Exam scores or Pass/Fail statuses stored in CampusMate `Exams`?
By design (`Exams` tracks exam schedules, 7 types, venue, notes, and upcoming calendar countdowns vs historical completed dates) without fabricating unrecorded exam grades.

### 14. What types of Exams are supported?
Seven categories defined in `ExamType`: `Quiz`, `ClassTest`, `Midterm`, `Final`, `Practical`, `Presentation`, and `Other`.

### 15. Can students save notes without selecting a Course?
Yes! `Note.CourseId` is nullable (`int?`), letting students store both course-linked lecture notes and `Independent Notes`.

### 16. How does Note Pinning work?
`Notes.IsPinned` is a boolean column added safely via migration `20261128164359_AddNotePinning` with a composite `(IsPinned, UpdatedAt)` SQLite index so pinned exam sheets stay prioritized cleanly across restarts.

### 17. How does the dirty-edit discard guard work in Notes?
`NotesViewModel` keeps snapshots (`_originalTitle`, `_originalContent`, `_originalCourseId`, `_originalIsPinned`) and checks `HasUnsavedChanges` before canceling edits or switching notes, requesting confirmation first.

### 18. How does the Weekly Study Planner organize days?
`ProductivityCalculator.GetMondayOfWeek` anchors weeks strictly from **Monday to Sunday** (`((int)date.DayOfWeek + 6) % 7`), seamlessly handling month transitions (`Nov 30` -> `Dec 6`) and year boundaries (`Dec 28, 2026` -> `Jan 3, 2027`).

### 19. Are completed Study Tasks ever flagged Overdue?
No. `ClassifyStudyTaskStatus` evaluates `if (isCompleted) return StudyTaskDisplayStatus.Completed;` before checking dates.

### 20. How is Attendance percentage calculated?
`Present / (Present + Absent + Late) * 100`. Notice **Late** counts toward total classes conducted in the denominator, NOT as Present in the numerator.

### 21. Why is overall Attendance calculated using weighted totals instead of averaging course percentages?
Averaging percentages treats a 1-class course equally with a 30-class course, skewing reality. CampusMate sums `(TotalPresent / TotalRecords) * 100` across all rows ([AttendanceCalculator.cs](../CampusMate/Services/AttendanceCalculator.cs)).

### 22. How does Class Routine detect schedule conflicts?
Same `Course`/user timetable on the **same `DayOfWeek`** uses half-open overlap math: `newStart < existingEnd && newEnd > existingStart` (while excluding `editingScheduleId` when updating an existing slot).

### 23. Are back-to-back classes (`09:00–10:30` and `10:30–12:00`) allowed?
Yes! Strict `<` and `>` mean touching boundaries (`10:30 < 10:30` is false) are permitted seamlessly.

### 24. What prevents duplicate attendance records on the same course and date?
Both SQLite (`IX_Attendances_CourseId_ClassDate` unique index) and `AttendanceViewModel` (auto-switching the form into Update mode cleanly when an existing date is selected).

### 25. Why does CampusMate allow only a single Student Profile?
CampusMate is a single-student personal offline workspace. `StudentService` enforces single-profile rules cleanly while still checking `StudentId` and `Email` uniqueness.

### 26. Can the user switch between Dark and Light themes without restarting?
Yes! `ThemeService.SetTheme()` updates `Application.Current.RequestedThemeVariant` immediately across all `{DynamicResource}` styles and notifies subscribers.

### 27. Does the chosen Light/Dark theme persist after restarting `v1.0.0`?
Not yet — in `v1.0.0` theme preference is session-scoped and resets to Light cleanly on launch (honestly documented in Settings and [10_KNOWN_LIMITATIONS.md](./10_KNOWN_LIMITATIONS.md)).

### 28. What is the purpose of the `Global search...` input in the top header?
It displays a `Planned` placeholder pill (`IsSearchEnabled="False"`). Full real SQLite `LIKE` search is implemented inside Courses, Attendance, Assignments, Exams, Notes, and Study Planner.

### 29. Where is the production SQLite file stored on macOS?
`~/Library/Application Support/CampusMate/campusmate.db`, cleanly separated from git source folders and `/Applications/CampusMate.app`.

### 30. What is the version number and target architecture of the release?
`1.0.0`, published self-contained single-file for Apple Silicon macOS (`osx-arm64`).

### 31. Does CampusMate use custom branding assets?
Yes! We generated [CampusMate.icns](../CampusMate/Assets/CampusMate.icns), [campusmate.ico](../CampusMate/Assets/campusmate.ico), and `campusmate-icon.png` matching our `#6557E8` Indigo graduation cap badge.

### 32. Does CampusMate expose raw database exceptions to end users?
No. `DatabaseErrorTranslator` translates SQLite exceptions into readable `DatabaseOperationException.UserMessage` strings rendered inside `FeedbackBanner`.

### 33. What happens if database initialization fails on startup (e.g., locked/unwriteable folder)?
`App.axaml.cs` catches `DatabaseOperationException`, logs technical details cleanly to trace listeners without crashing startup, and surfaces `LastErrorMessage` on Settings.

### 34. How many Dashboard KPIs are displayed live?
`8` live KPI cards in a balanced `UniformGrid Columns="4"` (`Enrolled Courses`, `Today's Classes`, `Overall Attendance`, `Pending Assignments`, `Overdue Assignments`, `Upcoming Exams`, `Study Notes`, `Study Progress`).

### 35. How many automated tests exist and pass cleanly?
**`68`** passing automated tests (`0` failed, `0` skipped) across `16` test files in `CampusMate.Tests`.

### 36. How are UI & form visuals tested automatically without human screenshots?
`Avalonia.Headless.XUnit` (`12.2.0`) with Skia rendering (`UseHeadlessDrawing = false`) opens real `MainWindow` XAML, navigates all 10 routes across Light & Dark themes, resizes to `920 × 600`, and saves `25` genuine PNG screenshots into `docs/screenshots/`.

### 37. What major memory leak was caught and fixed during Phase 09 QA?
`BUG-02` & `BUG-08`: Transient `SettingsViewModel` leaked via `ThemeService.ThemeChanged`, and implementing `IDisposable` caused root Microsoft DI `_disposables` to retain pages forever. Moving cleanup to `BaseViewModel.OnNavigatedFrom()` fixed both cleanly (verified via GC `WeakReference`).

### 38. What SQL search bug was caught and fixed in Phase 09 QA?
`BUG-04`: Raw `%`, `_`, `\` inside search text acted as SQLite `LIKE` wildcards. `AcademicValidators.BuildContainsLikePattern` now escapes `\`, `%`, `_` cleanly before passing `ESCAPE '\'`.

### 39. Why was `IDashboardPreviewService` removed in Phase 09?
It was dead Phase 03 sample preview code unused since live SQLite `DashboardService` launched (`BUG-05`). Removing it cleaned DI while keeping the live `DashboardMetric` record.

### 40. How was `BUG-03` concurrent deletion fixed across all 8 ViewModels?
`ConfirmDeleteAsync` / `DeleteProfileAsync` previously ignored the `bool` returned by `Delete*Async`, showing false success toasts on already-deleted records. Now `false` triggers `ShowError` + list refresh cleanly.

### 41. What macOS code-signing lesson was learned in Phase 10 (`BUG-12`)?
Multi-file `.dll` drops inside `Contents/MacOS/` fail Apple `codesign --verify --deep --strict`. Publishing single-file self-contained (`PublishSingleFile=true` + `IncludeNativeLibrariesForSelfExtract=true`) passes `codesign --verify --strict` cleanly (`Exit 0`).

### 42. Is `CampusMate.app` notarized by Apple?
No — it carries a local ad-hoc signature (`-`). Users open it cleanly offline using **Right-click -> Open** without disabling system Gatekeeper.

### 43. How should a user back up CampusMate data safely?
Quit the app (`Cmd+Q`) and copy `~/Library/Application Support/CampusMate/campusmate.db` using `sqlite3 ... ".backup ..."` cleanly ([10_BACKUP_AND_DATA_SAFETY.md](./10_BACKUP_AND_DATA_SAFETY.md)).

### 44. Are personal developer databases ever bundled into `releases/`?
No! `scripts/package-macos.sh` strips any `*.db*` / `*.pdb` files, `.gitignore` ignores `releases/` & `*.db`, and production `campusmate.db` sits outside the repository in `Application Support`.

### 45. Does CampusMate support Bengali & Unicode text?
Yes! Tested cleanly in `QualityAssuranceTests.UnicodeAndBengaliText_AndBoundaryLimits_PersistSearchAndDisplayCleanly` (UTF-8 SQLite storage + Bengali `LIKE` search `"নরমালাইজেশন"`).

### 46. How does CampusMate avoid N+1 database query loops?
Services use eager `.Include(x => x.Course)` joins and single-pass `.GroupBy(...)` dictionary aggregations rather than running queries inside `foreach` loops.

### 47. Does CampusMate work on Windows out-of-the-box with the macOS `.app` release?
No. `.app` and `.dmg` run strictly on macOS Apple Silicon (`osx-arm64`). Compiling a Windows `.exe` requires targeting `win-x64` on a compatible SDK/host and testing on Windows.

### 48. What prevents double-submissions when saving slowly?
ViewModels set `IsSaving = true` (`NotifyCanExecuteChanged()` on `AsyncRelayCommand`s) and early-return `if (IsSaving) return false;` until `finally`.

### 49. What accessibility measures are verified across views?
All `110 / 110` `<Button>` elements across `38` `.axaml` files expose readable text or `AutomationProperties.Name`, `StatusBadge` pairs color with dots + labels, and controls define `:focus-visible` outlines and `TabIndex`.

### 50. What still awaits human manual verification after Phase 10?
Interactive mouse/keyboard walkthrough inside the macOS window ([09_MANUAL_TEST_CHECKLIST.md](./09_MANUAL_TEST_CHECKLIST.md)), physical `Cmd+Q` -> reopen inspection, and live **macOS VoiceOver** narration testing.

---

## Section B: 30 C# Questions & Answers

1. **What is C#?** A modern, strongly-typed, object-oriented language running on `.NET` ([CampusMate.csproj](../CampusMate/CampusMate.csproj) compiles C# under `net10.0`).
2. **What is a `class` vs `record`?** A `class` (`Student`, `CourseService`) represents mutable domain entities/services; `record` (`CourseInput`, `DashboardMetric`) creates concise immutable value-equality DTOs ([AcademicInputs.cs](../CampusMate/Models/AcademicInputs.cs)).
3. **Why mark classes `sealed` in CampusMate (`public sealed class CourseService`)?** Prevents unintended inheritance, communicates clear terminal design, and allows JIT devirtualization optimizations.
4. **What is a constructor and why check `ArgumentNullException.ThrowIfNull`?** Runs on object creation to guarantee dependencies aren't null at startup rather than failing mid-method (`CoursesViewModel` constructor).
5. **What is an `interface`?** A contract (`ICourseService`, `IThemeService`) declaring method/property signatures without implementation, enabling DI and test doubles.
6. **What is an `enum`?** Named integral constants (`AppSection`, `AttendanceStatus`, `TaskPriority`, `ExamType`, `SemanticTone`) preventing typo-prone magic strings in C#.
7. **What are properties (`get; set;`) vs fields?** Fields (`_courseService`) stay `private` internal storage; properties expose controlled validation/change-notification access (`SearchText`).
8. **What does `=>` expression-bodied syntax mean?** Shorthand for single-expression methods/properties (`public bool IsDarkTheme => CurrentTheme == AppThemeMode.Dark;`).
9. **What access modifiers does CampusMate use?** `public` (cross-layer API), `private` (internal ViewModel fields/helpers), `protected` (`PageViewModelBase` constructor), `internal` (assembly-only utilities where needed).
10. **What collections are used in CampusMate?** `List<T>`, `IReadOnlyList<T>` (immutable query outputs), `ObservableCollection<T>` (notifying XAML `ItemsControl` adds/removes), and `Dictionary<int, List<T>>` (fast `GroupBy` lookups).
11. **Why use `IReadOnlyList<T>` instead of `List<T>` in service return types?** Prevents ViewModels from accidentally mutating service caches without persisting to SQLite.
12. **What is `<Nullable>enable</Nullable>`?** Turns on compiler flow-analysis distinguishing non-null `string` from nullable `string?` (`InstructorName`).
13. **What is `string.IsNullOrWhiteSpace` vs `string.IsNullOrEmpty`?** `IsNullOrWhiteSpace` also rejects `"   \n  "`, catching blank-space form submissions inside `AcademicValidators`.
14. **Why use `DateOnly` and `TimeOnly` instead of `DateTime` everywhere?** `ClassSchedule` uses `TimeOnly` (daily timetable independent of calendar dates) and `Attendance` uses `DateOnly` (no timezone hour-shift bugs!).
15. **What is `CancellationToken`?** Cooperative abort token passed from debounced ViewModel searches (`_queryCts.Token`) through Services into EF Core `.ToListAsync(ct)`.
16. **What does `async` / `await` accomplish without blocking?** Pauses awaiting SQLite I/O and resumes on the Avalonia UI thread without freezing scrolling/rendering.
17. **What does `static` mean on `AttendanceCalculator` and `AcademicValidators`?** Methods operate purely on arguments without needing per-instance memory (`AttendanceCalculator.CalculatePercentage(...)`).
18. **What are extension methods?** `ConfigureServices(this IServiceCollection services)` (`ServiceRegistration`) lets callers chain fluent setup syntax directly onto `IServiceCollection`.
19. **What is a `delegate` / `Func<AppSection, BaseViewModel>`?** A typed function reference allowing `NavigationService` to resolve ViewModels lazily without coupling directly to `IServiceProvider`.
20. **What is pattern matching (`switch` expression & `is { } status`)?** Concise conditional branching (`section switch { ... }` in `ServiceRegistration`; `if (databaseInitializer.LastStatus is { } status)` in `SettingsViewModel`).
21. **Why specify `StringComparison.Ordinal` in `BuildContainsLikePattern`?** Performs exact byte-level character replacement cleanly without locale culture surprises.
22. **What is `try / catch / finally`?** Handles recoverable errors (`InputValidationException`), while `finally { IsSaving = false; }` guarantees loading flags always reset cleanly.
23. **Why never swallow exceptions silently with empty `catch { }` in app services?** Hiding errors causes silent data loss or misleading UI states (`DatabaseErrorTranslator` converts errors meaningfully instead).
24. **What is `[Collection(...)]` attribute in C#/.NET?** Metadata inspected by test runners (`[Collection("AvaloniaUiState")]`) or EF/reflection (`AssemblyInformationalVersionAttribute` in `AppInfoService`).
25. **Why use `WeakReference<SettingsViewModel>` in `QualityAssuranceTests`?** Tracks an object without preventing garbage collection so automated tests prove navigated pages actually free memory (`BUG-08`).
26. **What does `await using` do?** Deterministically calls `DisposeAsync()` on unmanaged objects (`CampusMateDbContext`, `DbCommand`) even if exceptions occur.
27. **Why did `BUG-01` remove `await using` around `GetDbConnection()`?** Because `DbContext` already owns that `DbConnection` and disposes it when `context` disposes; disposing early broke subsequent EF calls.
28. **What is string interpolation (`$"v{Version}"`)?** Clean readable formatting embedded inside C# expressions ([MainViewModel.cs](../CampusMate/ViewModels/MainViewModel.cs)).
29. **What is `ArgumentNullException.ThrowIfNull(arg)`?** Modern .NET guard failing loudly at construction time if DI wiring omits a dependency.
30. **Why use `decimal` or `double` cleanly for credits & percentages?** `double` models half-credits (`1.5`, `3.0`) and floating ratios (`(double)present / total * 100.0`) preventing integer `2 / 8 == 0` truncation.

---

## Section C: 25 OOP Questions & Answers

1. **What are the 4 pillars of OOP?** Encapsulation, Abstraction, Inheritance, Polymorphism — all applied actively in CampusMate.
2. **How does `BaseViewModel` implement Inheritance?** Subclasses (`MainViewModel`, `PageViewModelBase`, `DashboardViewModel`..`SettingsViewModel`) inherit `SetProperty`, `OnPropertyChanged`, and `OnNavigatedFrom()`.
3. **How does `PageViewModelBase` reduce code duplication?** Centralizes common metadata (`Section`, `Title`, `Subtitle`, `SectionTag`, `Description`) once rather than copying them across 10 ViewModels.
4. **How is Encapsulation applied inside Services & ViewModels?** Private backing fields (`_themeService`, `_student`, `_courses`) + `private set` prevent external views from corrupting state arbitrarily.
5. **Why does `ProfileViewModel` declare constructor `public`, while internal helpers are `private`?** Keeps the public API surface minimal and clear while hiding form/validation plumbing.
6. **How is Abstraction achieved in `Services/`?** ViewModels accept interfaces (`ICourseService`, `INoteService`, `IDashboardService`) cleanly decoupled from EF Core implementation details.
7. **Give an example of Polymorphism in CampusMate.** Calling `previousPage?.OnNavigatedFrom()` in `NavigationService` runs custom cleanup inside `SettingsViewModel` or `NotesViewModel` through the single `BaseViewModel` reference.
8. **Why prefer Composition over Inheritance for `AttendanceViewModel` using `CourseService` & `AttendanceService`?** `AttendanceViewModel` *has-a* service rather than *is-a* service, keeping hierarchies shallow and clean.
9. **What is Dependency Inversion Principle (SOLID 'D')?** High-level ViewModels depend on abstractions (`IDatabaseService`, `INavigationService`), not concrete SQLite classes.
10. **What is Single Responsibility Principle (SOLID 'S')?** `DashboardService` gathers snapshots, `AttendanceCalculator` computes percentages, `DatabaseErrorTranslator` maps SQL errors, `DashboardView` only renders XAML.
11. **What is Open/Closed Principle (SOLID 'O')?** Adding a 9th table or 11th route extends `IEntityTypeConfiguration<T>` assembly scanning and `ViewLocator` dictionary cleanly without rewriting core loops.
12. **How does `ServiceRegistration` demonstrate Interface Segregation?** Split small service interfaces (`IStudentService`, `ICourseService`, `IAttendanceService`, `INoteService`, `IStudyPlannerService`) instead of one giant god-interface.
13. **What is the difference between an `abstract` class (`PageViewModelBase`) and an `interface` (`ICourseService`)?** Abstract classes share fields & constructors (`abstract class PageViewModelBase`); interfaces define multiple behavioral contracts (`INoteService`).
14. **Why mark navigation DTOs/Inputs as `record` instead of normal mutable classes?** Guarantees validated inputs passed into `CreateCourseAsync(input)` stay immutable from ViewModel down to SQLite save.
15. **What is Method Overloading vs Method Overriding?** Overloading shares a name with distinct parameters (`DatabasePathProvider()` vs `DatabasePathProvider(string path)`); overriding replaces a `virtual` base method (`override void OnNavigatedFrom()`).
16. **How are `Navigation Properties` used in OOP Entity Models (`Course.Notes`, `Note.Course`)?** Model relational database joins cleanly as C# object references & collections (`ICollection<Assignment>`).
17. **What happens if a subclass fails to call `: base(...)` in `PageViewModelBase`?** Compile error (`CSE` compiler guarantees base invariants like `Section` & `Title` always initialize).
18. **Why does `ThemeService` have two constructors?** Default runtime constructor (`public ThemeService()`) vs test-callback constructor (`ThemeService(Action<AppThemeMode>?)`) enabling pure headless unit testing!
19. **What is Object Lifetime Management in OOP/DI?** Ensuring Singleton objects stay clean and stateless/global while Transient ViewModels release event hooks in `OnNavigatedFrom()` for Garbage Collection.
20. **Why avoid static mutable global state (`static List<Course>`)?** Static lists cause cross-test pollution and race conditions; DI services + SQLite store state deterministically.
21. **How is `virtual` used safely in CampusMate?** Only where controlled extension makes sense (`BaseViewModel.OnNavigatedFrom()`), while most concrete ViewModels are `sealed`.
22. **What is a Data Transfer Object (DTO) vs Domain Entity?** `Note` maps 1:1 to SQLite `Notes` table; `CourseListItem` & `NoteInput` shape data cleanly for specific UI lists or validated creation calls.
23. **How does `DatabaseInitializer` apply the Facade pattern?** Hides multi-step directory creation + migration application + `WAL` pragma + connection checks behind one simple `InitializeAsync()` call.
24. **Why does `CourseConfiguration` implement `IEntityTypeConfiguration<Course>`?** Encapsulates each table's schema/indexes cleanly per class instead of jamming 300 lines into `CampusMateDbContext.OnModelCreating`.
25. **Why does `ViewLocator` use a dictionary lookup instead of `Activator.CreateInstance` naming magic?** Type-safe explicit mapping fails fast cleanly and stays friendly to linker trimming/AOT.

---

## Section D: 25 MVVM & Avalonia Questions & Answers

1. **What is Avalonia UI?** An open-source cross-platform .NET desktop framework rendering hardware/Skia XAML UIs cleanly across macOS, Linux, and Windows.
2. **Why choose Avalonia UI instead of WPF or WinForms?** WPF and WinForms only run on Windows; this project targets macOS Apple Silicon (`osx-arm64`).
3. **What is `.axaml`?** Avalonia's XAML markup extension declaring UI visual trees, styles, templates, and bindings.
4. **What are the three components of MVVM?** **Model** (Entities + Services), **View** (`.axaml` visuals), **ViewModel** (observable state + commands + binding bridge).
5. **What does `DataContext` do?** Connects a View (`MainWindow`, `DashboardView`) to its ViewModel instance (`MainViewModel`, `DashboardViewModel`) automatically via `ViewLocator`.
6. **How does `ViewLocator` work in CampusMate?** Checks `param is BaseViewModel`, looks up the mapped View constructor in a static dictionary, and creates the `Control` without code-behind switching logic.
7. **What are Compiled Bindings (`x:DataType="vm:CoursesViewModel"`)?** Instruct the Avalonia XAML compiler to type-check `{Binding Title}` at build time rather than failing silently at runtime!
8. **How does `ObservableObject` (CommunityToolkit.Mvvm) notify the UI?** Implements `INotifyPropertyChanged`; `SetProperty` emits change events triggering XAML elements to repaint cleanly.
9. **Difference between `List<T>` and `ObservableCollection<T>` in UI binding?** Assigning a new `List<T>` works when replaced wholesale (`ItemsSource="{Binding Notes}"`), whereas `ObservableCollection<T>` emits item-level add/remove notifications automatically.
10. **What is `{DynamicResource}` vs `{StaticResource}`?** `{StaticResource}` (`IconSun`, spacing) resolves once at load; `{DynamicResource}` (`AppBackgroundBrush`, `PrimaryBrush`) updates live when `ThemeVariant` changes!
11. **How does CampusMate switch themes cleanly across the entire app?** `Tokens.axaml` defines `ThemeDictionaries` (`Default`/`Light` and `Dark`); toggling `app.RequestedThemeVariant` refreshes every dynamic brush automatically.
12. **Why create separate `PrimaryButtonTextBrush` tokens per theme?** Bright `#8B7CFF` Dark accent buttons need dark text (`#0F131E`) for contrast, whereas `#6557E8` Light buttons need crisp white text (`#FFFFFF`).
13. **What is the difference between a `UserControl` and a `TemplatedControl` (`ContentControl`)?** `UserControl` (`CourseCard.axaml`) encapsulates fixed child markup; `ContentControl` + `ControlTemplate` (`FormField.cs`, `PageContainer.cs`) wraps arbitrary nested XAML via `{TemplateBinding Content}`.
14. **How do `Classes` styling selectors work (`Classes.active="{Binding IsSelected}"`)?** Toggle CSS-like classes in XAML (`AppStyles.axaml`) cleanly without writing brush assignment loops in C#.
15. **Why use `PathIcon` + vector `StreamGeometry` (`Icons.axaml`) instead of emojis?** Renders razor-sharp at any macOS Retina DPI and inherits `Foreground` theme brushes dynamically.
16. **Why preserve form inputs when validation fails?** Clear error UX never wipes half-typed forms — `SaveCourseAsync` keeps modal state open and writes field errors cleanly under `FormField.ErrorMessage`.
17. **What prevents UI thread freezes on SQLite queries?** `await` yields back to `Dispatcher.UIThread` during EF Core async disk operations, updating views cleanly upon completion.
18. **What is the difference between `CommandParameter` and calling a method directly?** `<Button Command="{Binding NavigateCommand}" CommandParameter="{Binding Section}" />` binds button actions declaratively in XAML cleanly.
19. **What is the purpose of `x:Name="ShellWindow"` inside `MainWindow.axaml`?** Allows items nested inside `ItemsControl` `DataTemplate`s (`NavigationItemViewModel`) to bind up cleanly to parent `MainViewModel.NavigateCommand` (`#ShellWindow.((vm:MainViewModel)DataContext).NavigateCommand`).
20. **How do `MainWindow` minimum sizes prevent layout clipping?** `MinWidth="920"` and `MinHeight="600"` paired with responsive grids & `ScrollViewer`s ensure usable spacing even at small laptop window sizes (verified in `HeadlessUiRenderTests`).
21. **How do `Dispatcher.UIThread.CheckAccess()` and `Post()` keep `ThemeService` thread-safe?** Guarantees `Application.Current.RequestedThemeVariant` always mutates on Avalonia's UI thread even if invoked off-thread.
22. **Why store `MainWindow` code-behind (`.axaml.cs`) nearly empty (`InitializeComponent()`)?** Keeps 100% of navigation, commands, and logic inside testable ViewModels rather than untestable UI event handlers.
23. **How do headless Skia UI tests work without opening physical macOS windows?** `TestAppBuilder` configures `Avalonia.Headless` with `UseHeadlessDrawing = false` (Skia engine) so `window.CaptureRenderedFrame()` produces genuine PNG images!
24. **Why use `ConfirmationDialog` overlays instead of native blocking OS dialogs?** Consistent cross-platform Light/Dark design tokens AND full MVVM testability via `ConfirmDeleteCommand` / `CancelDeleteCommand`.
25. **Why use `AutomationProperties.Name` on every icon-only and interactive button?** Enables macOS accessibility / screen readers (`110 / 110` buttons verified across `38` `.axaml` files).

---

## Section E: 25 Database & EF Core Questions & Answers

1. **What is SQLite?** An embedded, serverless relational database engine storing an entire multi-table SQL database cleanly in one cross-platform file.
2. **What is Entity Framework Core (EF Core)?** Microsoft's ORM bridging strongly-typed C# models (`Course`, `Note`) cleanly to relational SQL (`Sqlite`).
3. **What is a `DbContext` vs `DbSet<T>`?** `CampusMateDbContext` represents a unit-of-work DB session; each `DbSet<T>` (`DbSet<Course>`) maps to a SQLite table supporting LINQ queries and writes.
4. **Why register `AddDbContextFactory<CampusMateDbContext>` instead of scoped/singleton `DbContext`?** Desktop ViewModels outlive single transactions; opening short-lived `await using var context = await _contextFactory.CreateDbContextAsync()` per method eliminates stale tracking & concurrent thread hazards.
5. **What are the 8 user tables in CampusMate?** `Students`, `Courses`, `ClassSchedules`, `Attendances`, `Assignments`, `Exams`, `Notes`, `StudyTasks`.
6. **Where is SQLite stored and why NOT inside `CampusMate/bin`?** `~/Library/Application Support/CampusMate/campusmate.db` — keeping it in `bin/` or source causes accidental wipes during `dotnet clean` or git pushes!
7. **Why enforce `ForeignKeys = true` inside `SqliteConnectionStringBuilder`?** SQLite disables foreign key checks by default on old connections unless turned on explicitly per connection!
8. **Why turn on `PRAGMA journal_mode=WAL;`?** Write-Ahead Logging ensures safer crash recovery and concurrent read responsiveness while writing changes.
9. **What is `InitialCreate` vs `AddNotePinning`?** Two Code-First migrations cleanly recorded in `__EFMigrationsHistory` that build schema version 1 (`8` tables) and additively append `Notes.IsPinned` (`version 2`).
10. **How does `MigrateAsync()` differ from `EnsureCreated()` and `EnsureDeleted()`?** `EnsureCreated` skips `__EFMigrationsHistory` so future upgrades fail; `EnsureDeleted` destroys data; **`MigrateAsync()`** upgrades existing populated user DBs non-destructively!
11. **What happens cleanly when `Courses` are deleted?** Child `ClassSchedules`, `Attendances`, `Assignments`, and `Exams` block deletion via **`DeleteBehavior.Restrict`**; linked `Notes` convert safely to independent notes via **`DeleteBehavior.SetNull`**.
12. **What unique constraints protect data quality?** `Students.StudentId`, `Students.Email`, `Courses.CourseCode` (case-insensitive `COLLATE NOCASE`), and composite `Attendances.(CourseId, ClassDate)`.
13. **What SQLite CHECK constraints exist at DB level?** `Course.CreditHours > 0 AND CreditHours <= 10` and `ClassSchedule.EndTime > StartTime` (matching C# rules inside SQLite itself!).
14. **How do Enums persist cleanly in SQLite (`AssignmentStatus`, `ExamType`, `TaskPriority`, `AttendanceStatus`)?** Stored as readable strings (`HasConversion<string>()`) rather than fragile integers so database inspection remains self-explanatory.
15. **What happens during a failed multi-step write?** `DatabaseService.ExecuteInTransactionAsync` rolls back (`RollbackAsync`) every intermediate change cleanly so half-written states never commit.
16. **How did `BUG-01` fix EF Core connection management?** Stopped wrapping `context.Database.GetDbConnection()` in `await using` so `DbContext` keeps ownership of its connection lifecycle safely.
17. **What is `.AsNoTracking()` and when does CampusMate use it?** Used on all read/display queries (`GetNotesAsync`, `GetDashboardSnapshotAsync`) so EF skips change-snapshot memory allocation.
18. **When does CampusMate track entities instead of using `AsNoTracking()`?** Inside `Update*Async` / `Delete*Async` methods where `SaveChangesAsync()` persists modified rows (`FirstOrDefaultAsync(x => x.Id == id)`).
19. **What is Eager Loading (`.Include(x => x.Course)`) and why use it?** Loads parent `Course` columns inside the same SQL `JOIN`, preventing lazy-loading or N+1 SQL loops when displaying `CourseCode` on cards.
20. **How does `BUG-04` prevent SQL `LIKE` wildcard leakage?** `BuildContainsLikePattern` escapes `\`, `%`, `_` cleanly and invokes `EF.Functions.Like(col, pattern, "\\")`, keeping literal queries parameterized against SQL injection too!
21. **Can `Microsoft.Data.Sqlite` suffer SQL injection via EF Core LINQ?** Not with parameterized LINQ (`Where`, `EF.Functions.Like`) because user strings bind as `@__pattern_0` parameters instead of raw string concatenation (`FromSqlRaw` is completely unused).
22. **Why store UTC `DateTime.UtcNow` in `CreatedAt`/`UpdatedAt` while normalizing schedules/due dates to local calendar days?** Timestamps reflect absolute audit ordering globally, while local deadlines match the student's actual macOS calendar day!
23. **How does `DatabaseErrorTranslator` distinguish SQLite errors?** Inspects `SqliteException.SqliteErrorCode` (`19` constraint -> inspects `SqliteExtendedErrorCode` / constraint message for `UNIQUE`, `FOREIGN KEY`, `CHECK`; `5/6` -> `DatabaseLocked`).
24. **Why is `Notes.(IsPinned, UpdatedAt)` indexed together?** Supports fast pre-sorted retrieval of pinned cheat sheets followed by recently updated notes without scanning full table payloads.
25. **Why keep `CampusMateDbContextModelSnapshot.cs` under Git?** EF Core diffs any future model change against that snapshot to generate minimal additive migrations cleanly.

---

## Section F: 20 Software Testing Questions & Answers

1. **Why is software testing mandatory even when `dotnet build` shows 0 warnings/errors?** Compilers verify syntax and types, NOT business formulas (`2 / 8 == 0`), memory leaks (`BUG-08`), SQL wildcard bugs (`BUG-04`), concurrent deletes (`BUG-03`), or macOS `codesign` errors (`BUG-12`).
2. **What is the difference between QA and QC/Testing?** **QA** is proactive design/process discipline (MVVM separation, validators, formatting checks); **QC/Testing** detects defects in implemented code via automated and manual runs.
3. **What is Unit Testing?** Fast, zero-IO verification of isolated logic (`AttendanceCalculator`, `ProductivityCalculator`, `AcademicDeadlinesCalculator`, `AcademicValidators`).
4. **What is Integration Testing?** Testing ViewModel + Service + EF Core + real temporary SQLite files working together end-to-end.
5. **What is Regression Testing?** Re-running all `68` tests after every fix (`BUG-01`–`BUG-12`) to prove old Phases 01–08 features didn't break.
6. **What is End-to-End (E2E) Testing?** Testing a full multi-module student workflow across creation -> queries -> Dashboard aggregation -> full container disposal -> Session 2 reload (`QualityAssuranceTests`).
7. **What is an Assertion?** A check (`Assert.Equal`, `Assert.ThrowsAsync<InputValidationException>`, `Assert.False`) confirming expected behavior programmatically.
8. **What is Boundary Value Analysis (BVA)?** Testing inputs right at and just beyond limits (`CreditHours` `0` vs `0.5` vs `10` vs `10.1`; `Note.Title` `160` vs `161` chars; week boundary `2026-12-28 .. 2027-01-03`).
9. **What is Edge Case & Negative Testing?** Deliberately feeding blanks, `"---"` punctuation-only notes, Bengali/Unicode (`"নিশান রহমান"`), `"100%"` SQL wildcards, invalid IDs (`999`), and `EndTime <= StartTime`.
10. **Why test against real temporary SQLite files instead of EF Core `InMemoryDatabase`?** EF `InMemory` silently skips `ForeignKeys=True`, `CHECK`, `UNIQUE`, transactions, and SQLite `LIKE` wildcard matching!
11. **How does CampusMate isolate tests from destroying `campusmate.db`?** Passing unique GUID file paths in `Path.GetTempPath()/CampusMateTests/` to `ServiceRegistration.ConfigureServices` and deleting them in `Dispose()`.
12. **What does `[Collection("AvaloniaUiState")]` prevent?** Serializes tests touching global `Application.Current` so parallel xUnit workers never race on `RequestedThemeVariant`.
13. **What does `TestContext.Current.CancellationToken` (`xUnit1051`) do?** Allows aborted test runs to cancel async DB operations immediately cleanly.
14. **Why did `QualityAssuranceTests` use `[MethodImpl(MethodImplOptions.NoInlining)]` on the GC leak test?** Prevents JIT debug/release stack frame optimization from keeping a temporary local `SettingsViewModel` reference alive during `GC.Collect()`!
15. **How does `PendingQueryTask` keep async search tests deterministic without `Thread.Sleep`?** Exposes the current filter task on ViewModels so xUnit tests deterministically `await vm.PendingQueryTask`.
16. **How did CampusMate prevent flaky time-of-day/midnight test failures?** Methods accept optional `DateTime? nowOverride`, locking tests to deterministic dates (`2026-11-28`, `2026-12-30`).
17. **What does `LargeDatasetPerformance_HandlesOverOneThousandRecordsPromptly` verify?** Seeds `1,095` rows across 6 tables and proves `NoteService` search + 8-table `DashboardService` load well under `2,000 ms` (`~1 s` full run).
18. **What did visual screenshot inspection catch that automated builds missed?** Clipped sort labels (`Phase 07`) and stale settings text (`BUG-09`, caught directly by inspecting `settings-patterns-dark.png`).
19. **Why distinguish "Headless Skia & Packaged Launch Verified" from "Manually Tested"?** Automated tests prove rendered XAML frames and SQLite/persistence without logging human mouse drag, trackpad feel, or VoiceOver traversal.
20. **What caught `BUG-12` during Phase 10?** Running `codesign --verify --deep --strict` directly against the assembled `.app` bundle instead of assuming `dotnet publish` alone guaranteed valid macOS bundle signatures!

---

## Section G: 15 Project Architecture Questions & Answers

1. **Describe the 4 layers of CampusMate's architecture.** `Views` (AXAML) -> `ViewModels` (UI State/Commands) -> `Services` (Business Logic/EF Core) -> `Data/Models` (SQLite, Configurations, Entities).
2. **How do modules share course data without duplicating tables?** `ICourseService` owns `Courses`, while Routine, Attendance, Assignment, Exam, Note, and Dashboard inject `ICourseService` / read SQLite `Courses` cleanly via FKs.
3. **Why inject `Func<AppSection, BaseViewModel>` into `NavigationService` instead of `IServiceProvider`?** Prevents the Service Locator anti-pattern and documents every valid navigation target explicitly in one `switch`.
4. **How does `DashboardService` gather data from 8 modules cleanly?** Uses short-lived `CampusMateDbContext` via `IDbContextFactory` (and/or pure calculators), keeping all KPI math uniform with module tabs!
5. **Where do shared validation rules live and why?** Inside `AcademicValidators` cleanly separate from UI controls so ViewModels, Services, and future interfaces enforce the exact same contracts.
6. **Why separate `Calculators` (`AttendanceCalculator`, `AcademicDeadlinesCalculator`, `ProductivityCalculator`) from DB services?** Allows complex time-interval, weighted-attendance, deadline, and week math to be 100% pure, static, and instant to unit-test!
7. **Why avoid placing business logic inside `.axaml.cs` code-behind?** Code-behind stays empty (`InitializeComponent()`) so automated tests exercise 100% of logic via ViewModels cleanly.
8. **How is the UI Component Kit designed to prevent XAML duplication?** Reusable wrappers (`PageContainer`, `FormField`) and semantic cards (`SectionHeader`, `StatusBadge`, `FeedbackBanner`, `ConfirmationDialog`, `SummaryCard`) live once in `Views/Components/`.
9. **What role do the 22 Architecture Decision Records (`ADR-01`–`ADR-22`) play?** Document the *why*, alternatives rejected, and trade-offs of every major technical choice cleanly ([ARCHITECTURE_DECISIONS.md](./ARCHITECTURE_DECISIONS.md)).
10. **How does `BaseViewModel.OnNavigatedFrom()` integrate with DI lifetimes?** Keeps Transient ViewModels free of root-DI `IDisposable` retention while executing deterministic unsubscription/cancellation on route change (`ADR-19`).
11. **What happens cleanly on app exit (`App.axaml.cs`)?** `desktop.Exit` calls `_serviceProvider.Dispose()`, disposing singletons safely cleanly.
12. **Why store `Design` package with `<PrivateAssets>all</PrivateAssets>`?** Keeps design-time EF migration generators out of published runtime binaries cleanly (`CampusMate.app`).
13. **Why keep `<IncludeAssets Condition="'$(Configuration)' != 'Debug'">None</IncludeAssets>` on `AvaloniaUI.DiagnosticsSupport`?** Ships DevTools in Debug builds while stripping dev inspectors cleanly from Release builds (`Program.cs` also wraps `.WithDeveloperTools()` in `#if DEBUG`).
14. **Why generate both `CampusMate.icns` and `campusmate.ico` excluding `.icns` from `AvaloniaResource`?** Windows/Avalonia `Window.Icon` loads embedded `campusmate.ico`, while macOS Finder loads `Contents/Resources/CampusMate.icns` without duplicating 113 KB inside `CampusMate.dll`.
15. **How easy is adding an 11th sidebar feature (`e.g., Calendar Export`) later?** Add enum entry to `AppSection`, entity + `IEntityTypeConfiguration` + migration, Service interface/class, ViewModel inheriting `PageViewModelBase`, View `.axaml`, and 1 line each in `ServiceRegistration` & `ViewLocator`.

---

## Section H: 15 Practical Coding Questions (With Clean CampusMate Solutions)

1. **Compute weighted Attendance % safely for `P=7, A=2, L=1` and `0,0,0`:**
   `AttendanceCalculator.CalculatePercentage(7, 2, 1)` -> `7 / 10.0 * 100 = 70.0` (`"70%"`); `(0,0,0)` -> `null` (`"N/A"`).
2. **Write the exact overlap condition preventing Class Routine collisions:**
   `newStart < existingEnd && newEnd > existingStart` on the same `DayOfWeek` excluding `schedule.Id == editingId`.
3. **Write a pure check ensuring `Submitted` assignments are never `Overdue`:**
   ```csharp
   if (status == AssignmentStatus.Submitted) return AssignmentDisplayStatus.Submitted;
   var today = DateOnly.FromDateTime(nowLocal);
   return DateOnly.FromDateTime(dueDate) < today ? AssignmentDisplayStatus.Overdue : ...;
   ```
4. **Calculate Study Task completion % without integer truncation or division-by-zero:**
   `total == 0 ? null : Math.Round((double)completed / total * 100.0, 1);`
5. **Compute Monday of the week containing any `DateOnly date` (Sunday = 0):**
   `date.AddDays(-(((int)date.DayOfWeek + 6) % 7))` (`2027-01-03` Sunday -> `(-((0+6)%7)) = -6` -> `2026-12-28` Monday!).
6. **Escape SQLite `LIKE` wildcards safely in search strings:**
   ```csharp
   var escaped = searchText.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
   return $"%{escaped}%";
   ```
7. **Unsubscribe an event on leaving a Transient ViewModel without root-DI leaks:**
   Override `BaseViewModel.OnNavigatedFrom()` -> `_themeService.ThemeChanged -= OnThemeChanged;` (called by `NavigationService.NavigateTo`).
8. **Write a safe delete confirmation flow checking returned `bool` (`BUG-03`):**
   ```csharp
   var deleted = await _noteService.DeleteNoteAsync(target.Id, ct);
   await LoadAsync(ct);
   if (deleted) ShowSuccess("Deleted."); else ShowError("Record no longer found in SQLite.");
   ```
9. **Configure an optional Foreign Key preserving child rows on parent deletion:**
   ```csharp
   builder.HasOne(n => n.Course).WithMany(c => c.Notes).HasForeignKey(n => n.CourseId).OnDelete(DeleteBehavior.SetNull);
   ```
10. **Configure a composite Unique Index preventing duplicate daily course attendance:**
    ```csharp
    builder.HasIndex(a => new { a.CourseId, a.ClassDate }).IsUnique();
    ```
11. **Prevent concurrent ViewModel double-clicks cleanly in an async save method:**
    Set `IsSaving = true;` + `SaveCommand.NotifyCanExecuteChanged()` + guard `if (IsSaving) return false;` + `finally { IsSaving = false; ... }`.
12. **Switch `Application.Current.RequestedThemeVariant` safely from any caller:**
    Check `Dispatcher.UIThread.CheckAccess()`, mutate immediately on UI thread or `Dispatcher.UIThread.Post(...)`.
13. **Open a short-lived `DbContext` using `IDbContextFactory<CampusMateDbContext>` cleanly:**
    ```csharp
    await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
    return await context.Courses.AsNoTracking().ToListAsync(cancellationToken);
    ```
14. **Resolve platform-appropriate `campusmate.db` path outside `/bin/`:**
    On macOS combine `Environment.GetFolderPath(SpecialFolder.UserProfile)`, `"Library"`, `"Application Support"`, `"CampusMate"`, `"campusmate.db"`.
15. **Write a `WeakReference` memory leak xUnit check for navigated-away pages:**
    Allocate & navigate in a `[MethodImpl(MethodImplOptions.NoInlining)]` helper returning `WeakReference<SettingsViewModel>`, call `GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();`, assert `Assert.False(weakRef.TryGetTarget(out _))`.

---

## Section I: 15 Real Debugging Scenarios (From Phases 01–10)

1. **Searching `"CSE_3101"` returns `"CSE-3101"` (`BUG-04`):** `_` acted as single-char SQL wildcard. Fix via `BuildContainsLikePattern` (`ESCAPE '\'`).
2. **Escaping `%` BEFORE `\` double-escapes `\%` to `\\%`:** Always `.Replace("\\", "\\\\")` **first**, then `%` and `_`!
3. **`WeakReference` stays alive even after `-= ThemeChanged` (`BUG-08`):** Root Microsoft DI tracks Transient `IDisposable` objects in `_disposables`. Remove `IDisposable` from transient VMs; use `BaseViewModel.OnNavigatedFrom()`.
4. **`CanConnectAsync()` / follow-up queries risk `ObjectDisposedException` (`BUG-01`):** Remove `await using` around borrowed `context.Database.GetDbConnection()`.
5. **Confirming Delete after concurrent removal shows green Success (`BUG-03`):** Always branch on `bool deleted = await DeleteAsync(...)` before calling `ShowSuccess` vs `ShowError`.
6. **`codesign --verify --strict` fails on `System.Xml.XPath.XDocument.dll` (`BUG-12`):** Multi-file `.dll`s inside `Contents/MacOS/` fail Apple strict verification. Switch to `-p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true`.
7. **Launching app from `/tmp/...` triggers `sandbox_extension_issue_file_to_process` warnings:** macOS `/tmp` symlinks to `/private/tmp`; resolve canonical realpath (`os.path.realpath`).
8. **Running `dotnet test --no-build` after Release build runs stale Debug code:** Build target config explicitly (`dotnet build` before `--no-build`, or pass `-c Release`).
9. **Dashboard card reads `"All 6 Core Modules Active"` above 8 modules (`BUG-10`):** Visual & text audit mismatch fixed cleanly in `DashboardView.axaml`.
10. **Settings screenshot shows stale *"no persistence yet"* text (`BUG-09`):** Inspect generated Skia PNG pixels directly; update stale XAML descriptions.
11. **`Sort: Due Date` clipped horizontally in `AssignmentsView` (`Phase 07` PNG audit):** Split dense single-row filter toolbars into responsive 2-row headers.
12. **Async search crashes or flashes error banners during rapid typing:** Cancel prior `_queryCts` and swallow `OperationCanceledException` cleanly.
13. **xUnit parallel runner flakes on global `Application.Current.RequestedThemeVariant`:** Group UI/App-level fixtures under `[Collection("AvaloniaUiState")]`.
14. **`MSB3277` warning between EF Core 10 and transitive logging `8.0.0`:** Pin `Microsoft.Extensions.Logging.Abstractions` `10.0.15` in `CampusMate.Tests.csproj`.
15. **White text invisible on light-violet dark button (`Phase 03` Contrast audit):** Define distinct `PrimaryButtonTextBrush` tokens per theme (`#0F131E` Dark vs `#FFFFFF` Light).
