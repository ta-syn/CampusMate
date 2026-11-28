# 10 — Final Project Learning Summary (All 20 Core Concepts Explained)

A structured beginner-to-intermediate study reference mapping every engineering concept used across **CampusMate v1.0.0** directly to exact project files and Viva questions.

---

## 1. Project Structure
- **Simple Explanation:** Separating Source Code (`CampusMate/`), Automated Tests (`CampusMate.Tests/`), Packaging Scripts (`scripts/`), and Docs (`docs/`) keeps code organized as it grows.
- **Used In:** Solution layout + sub-folders `Models/`, `Views/`, `ViewModels/`, `Services/`, `Data/`, `Infrastructure/`, `Assets/`.
- **Exact File:** [CampusMate.sln](../CampusMate.sln)
- **Code Example:** Folder namespaces (`namespace CampusMate.ViewModels;`, `namespace CampusMate.Services;`).
- **Why Needed:** Anyone inspecting the project locates UI vs logic vs SQLite files immediately without scrolling monolithic folders.
- **Viva Question:** *Why separate `CampusMate` and `CampusMate.Tests` into two projects?* (Prevents test libraries like `xunit` from shipping to users and enforces clean isolation.)

## 2. C# Basics (Records, Enums, Properties, Nullability)
- **Simple Explanation:** Strongly-typed data blueprints (`sealed class`, `record`, `enum`) plus compile-time `<Nullable>enable</Nullable>` prevent `NullReferenceException` surprises.
- **Used In:** Input DTOs, enums, entities, calculators.
- **Exact File:** [AcademicInputs.cs](../CampusMate/Models/AcademicInputs.cs)
- **Code Example:** `public sealed record CourseInput(string CourseCode, string CourseName, double CreditHours, string? InstructorName, string? Description);`
- **Why Needed:** `record` captures immutable validated inputs cleanly; `?` forces explicit handling of optional fields like `InstructorName`.
- **Viva Question:** *What does `<Nullable>enable</Nullable>` catch at compile time?* (Potential null dereferences before runtime crashes occur.)

## 3. Object-Oriented Programming (Encapsulation, Inheritance, Polymorphism, Abstraction)
- **Simple Explanation:** Bundling behavior with state, sharing base features via inheritance, coding against interfaces (abstraction), and letting subclasses customize hooks (polymorphism).
- **Used In:** `BaseViewModel` -> `PageViewModelBase` -> 10 concrete ViewModels, plus `INoteService` / `NoteService`.
- **Exact File:** [BaseViewModel.cs](../CampusMate/ViewModels/BaseViewModel.cs)
- **Code Example:** `public virtual void OnNavigatedFrom() { }` overridden via `public override void OnNavigatedFrom()` in `SettingsViewModel`.
- **Why Needed:** `NavigationService` cleans up *any* page polymorphically without knowing whether it's `SettingsViewModel` or `NotesViewModel`.
- **Viva Question:** *How does CampusMate demonstrate polymorphism?* (`OnNavigatedFrom()` on `BaseViewModel` + explicit `IThemeService` / `IDatabasePathProvider` interface swaps in tests.)

## 4. MVVM (Model-View-ViewModel)
- **Simple Explanation:** Divides UI markup (**View**), UI state/actions (**ViewModel**), and data/business rules (**Model/Services**) so views never touch SQLite directly.
- **Used In:** All 10 screens and all card/form controls.
- **Exact File:** [CoursesView.axaml](../CampusMate/Views/Courses/CoursesView.axaml) + [CoursesViewModel.cs](../CampusMate/ViewModels/CoursesViewModel.cs)
- **Code Example:** `<TextBlock Text="{Binding TotalCoursesCount}" />`
- **Why Needed:** Lets ViewModels and SQLite integration be automated-tested in xUnit without needing physical mouse clicks!
- **Viva Question:** *Can a View call `CampusMateDbContext` directly in MVVM?* (No — Views only bind to ViewModels, which call Services.)

## 5. XAML (`.axaml` Declarative UI & Styling)
- **Simple Explanation:** XML markup declaring panels (`Grid`, `StackPanel`, `UniformGrid`), reusable controls, theme color dictionaries, and compiled bindings (`x:DataType`).
- **Used In:** Windows, pages, components, theme tokens.
- **Exact File:** [Tokens.axaml](../CampusMate/Styles/Tokens.axaml) & [AppStyles.axaml](../CampusMate/Styles/AppStyles.axaml)
- **Code Example:** `<Border Classes="cm-card" Background="{DynamicResource CardSurfaceBrush}">`
- **Why Needed:** `{DynamicResource}` allows live Light/Dark theme switching without restarting the app or duplicating layouts.
- **Viva Question:** *Why use `{DynamicResource}` instead of `{StaticResource}` for theme colors?* (`DynamicResource` re-evaluates automatically when `RequestedThemeVariant` flips.)

## 6. Data Binding & `INotifyPropertyChanged`
- **Simple Explanation:** Automatically synchronizes ViewModel properties and UI widgets in real time whenever state changes.
- **Used In:** All form inputs, search text boxes, loading spinners, feedback banners, KPI numbers.
- **Exact File:** [NotesViewModel.cs](../CampusMate/ViewModels/NotesViewModel.cs)
- **Code Example:** `public string SearchText { get => _searchText; set { if (SetProperty(ref _searchText, value)) TriggerQueryReload(); } }`
- **Why Needed:** Updating one C# property (`DashboardService` counts or `FeedbackMessage`) immediately updates bound UI elements cleanly.
- **Viva Question:** *What does `SetProperty(ref _field, value)` in `ObservableObject` actually do?* (Compares equality, skips no-op writes, assigns, and raises `PropertyChanged`.)

## 7. Commands (`IRelayCommand` & `AsyncRelayCommand`)
- **Simple Explanation:** Encapsulates clickable actions + `CanExecute` disable guards cleanly instead of raw C# `Button_Click` code-behind handlers.
- **Used In:** Save, Edit, Delete, Pin, Toggle Complete, Navigate, Theme switch buttons.
- **Exact File:** [StudyPlannerViewModel.cs](../CampusMate/ViewModels/StudyPlannerViewModel.cs)
- **Code Example:** `SaveTaskCommand = new AsyncRelayCommand(SaveTaskAsync, () => !IsSaving);`
- **Why Needed:** Prevents double-clicks while SQLite async writes run by automatically disabling bound buttons (`!IsSaving`).
- **Viva Question:** *How does `NotifyCanExecuteChanged()` prevent duplicate form saves?* (Triggers Avalonia buttons to re-evaluate `!IsSaving` -> disabled until save ends.)

## 8. Dependency Injection (Singleton vs Transient Lifetimes)
- **Simple Explanation:** An IoC container constructs and passes required services automatically into constructors instead of hardcoding `new CourseService()`.
- **Used In:** App startup (`App.axaml.cs`) and every test fixture (`ServiceRegistration.ConfigureServices`).
- **Exact File:** [ServiceRegistration.cs](../CampusMate/Infrastructure/ServiceRegistration.cs)
- **Code Example:** `services.AddSingleton<ICourseService, CourseService>(); services.AddTransient<CoursesViewModel>();`
- **Why Needed:** Swapping only `customDatabaseFilePath` lets tests use exact production wiring cleanly against temporary SQLite files.
- **Viva Question:** *Why make `INavigationService` Singleton and page ViewModels Transient?* (One global nav bar/route state vs fresh clean form state per page visit.)

## 9. Services Layer
- **Simple Explanation:** Stateless business & database coordinators sitting cleanly between ViewModels and EF Core `DbContext`.
- **Used In:** All domain entities (`Student`, `Course`, `ClassRoutine`, `Attendance`, `Assignment`, `Exam`, `Note`, `StudyPlanner`, `Dashboard`).
- **Exact File:** [DashboardService.cs](../CampusMate/Services/DashboardService.cs)
- **Code Example:** `public Task<DashboardSnapshot> GetDashboardSnapshotAsync(DateTime? nowOverride = null, CancellationToken cancellationToken = default)`
- **Why Needed:** Multiple ViewModels (`Dashboard`, `Attendance`, `Courses`) reuse identical validation, FK checks, and queries cleanly.
- **Viva Question:** *Why pass optional `DateTime? nowOverride` to service methods?* (Eliminates flaky system-clock test failures on overdue/week boundaries.)

## 10. SQLite (`WAL` Mode & `ForeignKeys=True`)
- **Simple Explanation:** Embedded single-file relational SQL engine built for zero-setup offline desktop storage.
- **Used In:** Persistent database at `~/Library/Application Support/CampusMate/campusmate.db`.
- **Exact File:** [DatabasePathProvider.cs](../CampusMate/Data/DatabasePathProvider.cs)
- **Code Example:** `new SqliteConnectionStringBuilder { DataSource = DatabaseFilePath, Mode = SqliteOpenMode.ReadWriteCreate, ForeignKeys = true, DefaultTimeout = 5 };`
- **Why Needed:** Ensures relational integrity constraints (`Restrict` / `SetNull`) actually execute in SQLite rather than silently accepting orphan rows.
- **Viva Question:** *Why enable `PRAGMA journal_mode=WAL;`?* (Write-Ahead Logging improves concurrency & crash resilience during desktop writes.)

## 11. Entity Framework Core (ORM, `DbContext`, Fluent Configs)
- **Simple Explanation:** Maps C# entity classes (`Course`, `Note`) cleanly to SQLite tables and translates strongly-typed LINQ into parameterized SQL.
- **Used In:** `CampusMateDbContext` + 8 Fluent API `IEntityTypeConfiguration<T>` classes.
- **Exact File:** [CourseConfiguration.cs](../CampusMate/Data/Configurations/CourseConfiguration.cs)
- **Code Example:** `builder.HasIndex(c => c.CourseCode).IsUnique();`
- **Why Needed:** Eliminates error-prone manual SQL string formatting while tracking structural schema changes safely.
- **Viva Question:** *Why inject `IDbContextFactory<CampusMateDbContext>` instead of one Singleton `DbContext`?* (Short-lived contexts avoid stale tracked entities and disposal races in async UI apps.)

## 12. CRUD Operations
- **Simple Explanation:** Create, Read, Update, and Delete persistent entities safely across UI forms and SQLite.
- **Used In:** All 8 core domain services & ViewModels.
- **Exact File:** [NoteService.cs](../CampusMate/Services/NoteService.cs)
- **Code Example:** `context.Notes.Add(entity); await context.SaveChangesAsync(cancellationToken);`
- **Why Needed:** Ensures edits preserve existing IDs/timestamps, reads stay non-blocking via `.AsNoTracking()`, and deletes return clean `bool` status (`BUG-03`).
- **Viva Question:** *Why use `.AsNoTracking()` on read queries?* (Skips EF ChangeTracker overhead on list views so reads are faster and consume less memory.)

## 13. Relationships (`Restrict` vs `SetNull` & Indexes)
- **Simple Explanation:** Enforces meaningful business behavior when parent records change or delete (`Courses` -> children).
- **Used In:** `Course` owns `ClassSchedules`, `Attendances`, `Assignments`, `Exams` (`Restrict`) and optional `Notes` (`SetNull`).
- **Exact File:** [NoteConfiguration.cs](../CampusMate/Data/Configurations/NoteConfiguration.cs)
- **Code Example:** `.OnDelete(DeleteBehavior.SetNull);`
- **Why Needed:** Stops accidental course deletion from wiping exam history while allowing independent study notes to survive gracefully.
- **Viva Question:** *Why use `SetNull` on `Notes` instead of `Cascade` or `Restrict`?* (Student study notes remain valuable as uncategorized/independent notes even if a course drops.)

## 14. Code-First Migrations
- **Simple Explanation:** Version-controlled incremental schema evolution files upgrading SQLite tables safely without losing student records.
- **Used In:** `InitialCreate` + `AddNotePinning`.
- **Exact File:** [20261128164359_AddNotePinning.cs](../CampusMate/Data/Migrations/20261128164359_AddNotePinning.cs)
- **Code Example:** `migrationBuilder.AddColumn<bool>(name: "IsPinned", table: "Notes", ... defaultValue: false);`
- **Why Needed:** Existing student databases automatically receive new columns (`IsPinned`) cleanly on startup via `MigrateAsync()` without deleting old rows.
- **Viva Question:** *What happens if a developer calls `EnsureDeleted()` in `App.axaml.cs`?* (All existing user data is wiped on every update — strictly forbidden in CampusMate!)

## 15. LINQ (Language-Integrated Query & Grouping)
- **Simple Explanation:** Composable, strongly-typed C# queries (`Where`, `OrderBy`, `GroupBy`, `Select`, `EF.Functions.Like`) translated safely into SQL or single-pass memory lookups.
- **Used In:** Searching, sorting, Dashboard KPI aggregation, course-wise Attendance summaries.
- **Exact File:** [NoteService.cs](../CampusMate/Services/NoteService.cs) & [AttendanceService.cs](../CampusMate/Services/AttendanceService.cs)
- **Code Example:** `query = query.Where(n => EF.Functions.Like(n.Title, pattern, esc) || EF.Functions.Like(n.Content, pattern, esc));`
- **Why Needed:** Parameterizes user search input safely against SQL injection AND eliminates wildcard false matches via escaped `LIKE` (`BUG-04`).
- **Viva Question:** *How does CampusMate prevent N+1 queries on Dashboard/Attendance summaries?* (Uses eager `.Include` / bulk loads + in-memory `.GroupBy` lookup instead of querying SQLite per course inside a loop.)

## 16. `async` / `await` & `CancellationToken`
- **Simple Explanation:** Executes disk/SQLite I/O off the UI thread so the desktop window stays fluid while typing, canceling superseded searches cleanly.
- **Used In:** Every service method & async ViewModel command (`TriggerQueryReload`).
- **Exact File:** [CourseService.cs](../CampusMate/Services/CourseService.cs) & [CoursesViewModel.cs](../CampusMate/ViewModels/CoursesViewModel.cs)
- **Code Example:** `catch (OperationCanceledException) { return; }`
- **Why Needed:** Fast typing fires rapid searches; canceling stale queries prevents out-of-order UI results without throwing spurious error banners.
- **Viva Question:** *Why must `BaseViewModel.OnNavigatedFrom()` cancel and dispose `_queryCts`?* (Avoids background queries completing against pages the user already navigated away from.)

## 17. Input Validation & Domain Calculators
- **Simple Explanation:** Validates formatting, uniqueness, lengths, credits (`0.5–10`), dates, and time intervals deterministically in one shared static boundary before DB writes.
- **Used In:** Forms + services across every domain entity.
- **Exact File:** [AcademicValidators.cs](../CampusMate/Services/AcademicValidators.cs) & [AttendanceCalculator.cs](../CampusMate/Services/AttendanceCalculator.cs)
- **Code Example:** `newStart < existingEnd && newEnd > existingStart` (`HasTimeOverlap`).
- **Why Needed:** Centralizing rules keeps UI forms & backend service guarantees 100% identical while preserving user input drafts on errors.
- **Viva Question:** *Why do both ViewModel forms and Service methods enforce validation rules?* (UI validation gives instant red field hints; Service validation protects integrity regardless of caller.)

## 18. Exception Handling (`DatabaseErrorTranslator`)
- **Simple Explanation:** Translates cryptic SQLite/EF Core errors (`SQLite Error 19`) into clear semantic exceptions (`DatabaseOperationException`) shown cleanly inside `FeedbackBanner`.
- **Used In:** Database services + ViewModels + startup `App.axaml.cs`.
- **Exact File:** [DatabaseErrorTranslator.cs](../CampusMate/Data/DatabaseErrorTranslator.cs)
- **Code Example:** `catch (InputValidationException ex) { ApplyFieldErrors(ex.Errors); }`
- **Why Needed:** Students see *"Another course already uses code CSE 3101"* instead of raw stack traces, and invalid paths never crash startup silently.
- **Viva Question:** *Why catch `InputValidationException` separately from `DatabaseOperationException`?* (Validation maps errors to specific fields cleanly; DB errors surface banner alerts.)

## 19. Automated & Regression Testing
- **Simple Explanation:** Repeatable Unit, real-temp-SQLite Integration, Headless Skia UI, GC `WeakReference`, Unicode, E2E restart, and Performance tests (`68` cases).
- **Used In:** All 16 suites inside `CampusMate.Tests`.
- **Exact File:** [QualityAssuranceTests.cs](../CampusMate.Tests/QualityAssuranceTests.cs)
- **Code Example:** `Assert.False(settingsWeakRef.TryGetTarget(out _));`
- **Why Needed:** Proves bug fixes (`BUG-01`–`BUG-12`) stay fixed permanently and guarantees formulas match edge cases like `0 / 0 -> "N/A"`.
- **Viva Question:** *Why test against temporary real SQLite files instead of EF Core `InMemoryDatabase`?* (`InMemory` skips foreign keys, CHECK constraints, unique indexes, and SQLite `LIKE` wildcards.)

## 20. Release Builds & macOS Packaging
- **Simple Explanation:** Compiles optimized binaries (`-c Release`), embeds versioned metadata/icons, strips dev diagnostics & DBs, publishes self-contained `osx-arm64`, wraps `.app` bundle, ad-hoc signs, and verifies archives.
- **Used In:** Production configuration & reproducible shell packaging.
- **Exact File:** [CampusMate.csproj](../CampusMate/CampusMate.csproj) & [package-macos.sh](../scripts/package-macos.sh)
- **Code Example:** `dotnet publish ... -c Release -r osx-arm64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true`
- **Why Needed:** Evaluators can launch `CampusMate.app` directly on Apple Silicon Macs without installing `.NET 10 SDK` first (`codesign --verify --strict` valid!).
- **Viva Question:** *Why choose self-contained single-file packaging over framework-dependent?* (Bundles the `.NET 10` runtime inside one signed `Mach-O` arm64 executable so `CampusMate.app` runs independently and passes strict bundle signature checks.)
