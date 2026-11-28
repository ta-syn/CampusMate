# 05 — University Viva Questions & Debugging Scenarios (Student & Course Management)

বিশ্ববিদ্যালয়ের **Viva / Practical Defense**-এর জন্য **২৫টি মূল Viva প্রশ্নোত্তর**, **১০টি প্র্যাকটিক্যাল প্রশ্ন**, **১০টি সংক্ষিপ্ত কোড-ব্যাখ্যা প্রশ্ন** ও **৫টি ডিবাগিং পরিস্থিতি** CampusMate-এর আসল কোডের ওপর ভিত্তি করে **English + বাংলা**-তে দেওয়া হলো।

---

## Part A: 25 Core Viva Questions & Answers

### 1. What is CRUD, and where is it implemented in Phase 05?
- **English:** CRUD stands for Create, Read, Update, and Delete. In Phase 05 it is implemented cleanly across `StudentService` (for the active `Student`) and `CourseService` (for `Courses`) backed by `CampusMateDbContext` and SQLite.
- **বাংলা:** ডাটাবেসে নতুন ডাটা তৈরি, পড়া, আপডেট এবং ডিলিট করাকে CRUD বলে — যা CampusMate-এ `StudentService` ও `CourseService`-এ ইমপ্লিমেন্টেড।

### 2. Why did you use SQLite for CampusMate?
- **English:** SQLite is serverless, requires zero external installation on macOS, stores everything in one portable file (`~/Library/Application Support/CampusMate/campusmate.db`), and natively supports ACID transactions and foreign keys with EF Core.
- **বাংলা:** আলাদা সার্ভার ছাড়াই এক ফাইলে পূর্ণ রিলেশনাল ডাটাবেস, transaction ও constraint পাওয়ার জন্য SQLite আদর্শ।

### 3. What is Entity Framework Core?
- **English:** EF Core is Microsoft's .NET Object-Relational Mapper (ORM) that maps our `Student` and `Course` C# classes to SQLite tables, compiles LINQ into parameterized SQL, tracks entity changes, and manages schema migrations.
- **বাংলা:** এটি C# অবজেক্ট ও SQLite টেবিলের মাঝে সেতুবন্ধন তৈরি করা অফিশিয়াল .NET ORM।

### 4. What is `DbContext`, and how do `StudentService` and `CourseService` obtain it?
- **English:** `CampusMateDbContext` represents a database session handling connections, queries, and `SaveChangesAsync()`. Services inject `IDbContextFactory<CampusMateDbContext>` and create a short-lived context via `await using` for each operation so desktop concurrency issues never happen.
- **বাংলা:** `DbContext` হলো ডাটাবেস সেশন ম্যানেজার; ডেস্কটপে নিরাপদ রাখতে প্রতি অপারেশনে Factory দিয়ে নতুন ক্ষণস্থায়ী context তৈরি করা হয়।

### 5. How does Student Profile data get saved without allowing duplicate active profiles?
- **English:** `ProfileViewModel.SaveProfileAsync` validates inputs, calls `StudentService.CreateProfileAsync`, which checks `await context.Students.AnyAsync()` first to block creating a second active profile, normalizes fields, and saves via `SaveChangesAsync()`.
- **বাংলা:** `StudentService.CreateProfileAsync` আগে দেখে ডাটাবেসে কোনো স্টুডেন্ট আছে কিনা; না থাকলে সেভ করে, আর থাকলে দ্বিতীয় প্রোফাইল তৈরি আটকায়।

### 6. How does Course Management work from UI to SQLite?
- **English:** `CoursesView` binds to `CoursesViewModel`, which handles add/edit/delete forms, live search/filter/sort triggers, and confirmation prompts, delegating actual SQLite reads/writes to `ICourseService` (`CourseService`).
- **বাংলা:** UI-এর বাটন ও ইনপুট `CoursesViewModel`-এর সাথে যুক্ত, আর ডাটাবেসের সব কাজ `CourseService` SQLite-এ সম্পন্ন করে।

### 7. What is MVVM, and how does Phase 05 strictly maintain it?
- **English:** Model–View–ViewModel separates UI XAML (`ProfileView`, `CoursesView`) from presentation state & commands (`ProfileViewModel`, `CoursesViewModel`) and data entities/services (`Student`, `Course`, `StudentService`, `CourseService`). Zero SQL exists inside `.axaml` or code-behind `.axaml.cs` files.
- **বাংলা:** UI, লজিক এবং ডাটা সম্পূর্ণ আলাদা রাখা হয়েছে; কোনো `.axaml.cs` ফাইলে ডাটাবেস কোড নেই।

### 8. What is Data Binding? Give one TwoWay and one Command binding example from CampusMate.
- **English:** Data Binding connects XAML UI properties directly to ViewModel properties. For example, `Text="{Binding CourseCodeInput, Mode=TwoWay}"` syncs user typing back into `CoursesViewModel`, while `Command="{Binding SaveCourseCommand}"` binds a button click to an `IAsyncRelayCommand`.
- **বাংলা:** XAML-এর সাথে ViewModel-এর প্রপার্টি/কমান্ড সরাসরি জুড়ে দেওয়াই Data Binding।

### 9. Why does `CoursesViewModel` use `ObservableCollection<CourseListItem>`?
- **English:** `ObservableCollection<T>` raises `CollectionChanged` notifications automatically whenever courses are added or cleared, causing Avalonia's `ItemsControl` to re-render the course cards instantly.
- **বাংলা:** তালিকায় আইটেম বদলালেই UI-তে কার্ডগুলো আপনা-আপনি আপডেট হওয়ার জন্য `ObservableCollection` ব্যবহৃত হয়েছে।

### 10. What is `INotifyPropertyChanged`?
- **English:** It is the core interface implemented by `BaseViewModel` (via `ObservableObject.SetProperty`) that tells the UI when a property like `IsFormOpen` or `CreditHoursError` changes so bound controls refresh automatically.
- **বাংলা:** ViewModel-এর প্রপার্টি বদলালে UI-কে জানানোর মেকানিজম হলো `INotifyPropertyChanged`।

### 11. What is `ICommand`, and why do we use both `RelayCommand` and `AsyncRelayCommand`?
- **English:** `ICommand` decouples button actions from UI code-behind via `Execute` and `CanExecute`. We use `RelayCommand` for instant UI state switches (`BeginAddCourse`) and `AsyncRelayCommand` for asynchronous SQLite work (`SaveCourseAsync`, `ConfirmDeleteAsync`).
- **বাংলা:** UI বাটনের কাজ কোড-বিহাইন্ড ছাড়া ViewModel-এ চালাতে `RelayCommand` ও async কাজের জন্য `AsyncRelayCommand` ব্যবহার করা হয়।

### 12. How is Dependency Injection used in Student Profile and Courses?
- **English:** `ServiceRegistration.ConfigureServices` registers `IStudentService` and `ICourseService` as Singletons and `ProfileViewModel`/`CoursesViewModel` as Transients, so constructor injection supplies services cleanly and tests can inject isolated temp SQLite files.
- **বাংলা:** DI-এর মাধ্যমে সার্ভিসগুলো ViewModel-এ স্বয়ংক্রিয়ভাবে ইনজেক্ট হয় এবং টেস্টে সহজে আলাদা temp ডাটাবেস ব্যবহার করা যায়।

### 13. Why do all database calls use `async` and `await`?
- **English:** Disk queries and writes run asynchronously off the UI thread (`ToListAsync`, `SaveChangesAsync`), preventing UI freezes on Avalonia's window dispatcher while keeping the app responsive.
- **বাংলা:** `async/await` ব্যবহার করলে ডাটাবেস পড়ার/লেখার সময় ডেস্কটপ UI আটকে (freeze) যায় না।

### 14. What does `SaveChangesAsync()` do internally?
- **English:** EF Core inspects its ChangeTracker for Added, Modified, and Deleted entities, generates parameterized SQL (`INSERT`, `UPDATE`, `DELETE`) inside an atomic transaction, executes it against SQLite, and syncs generated values like `Id`.
- **বাংলা:** ChangeTracker-এ থাকা পরিবর্তনগুলো দেখে Safe SQL চালিয়ে SQLite-এ স্থায়ীভাবে সংরক্ষণ করে।

### 15. How does form validation work at both UI and Service levels?
- **English:** `AcademicValidators` holds shared rules for both `ProfileViewModel`/`CoursesViewModel` (showing field errors via `FormField.ErrorMessage` without clearing user input) and `StudentService`/`CourseService` (throwing `InputValidationException` if invalid data ever reaches persistence).
- **বাংলা:** `AcademicValidators` UI এবং সার্ভিস উভয় জায়গাতেই একই নিয়মে চেক করে, এবং ভুল হলে ইউজারের টাইপ করা ডাটা না মুছে ফিল্ডের নিচে এরর দেখায়।

### 16. How do you prevent duplicate Course Codes even if typed in lowercase?
- **English:** SQLite `UNIQUE` indexes are case-sensitive by default, so `CourseService.EnsureUniqueCourseCodeAsync` compares `ToUpperInvariant()` across existing courses and throws `InputValidationException` when `"cse 3101"` conflicts with `"CSE 3101"`.
- **বাংলা:** SQLite-এর UNIQUE ইনডেক্সের পাশাপাশি `CourseService` `ToUpperInvariant()` দিয়ে case-insensitive ডুপ্লিকেট কোড আটকায়।

### 17. How does Course search, filtering, and sorting work?
- **English:** `CoursesViewModel` updates `SearchText`, `SelectedCreditFilter`, and `SelectedSortOption`, cancels any superseded query via `_queryCts`, and runs `CourseService.GetCoursesAsync`, which applies credit-hour `Where`, `EF.Functions.Like` across `CourseCode`/`CourseName`/`InstructorName`, and `OrderBy`.
- **বাংলা:** সার্চ, ক্রেডিট ফিল্টার ও সর্ট `CourseService`-এ LINQ query হিসেবে SQLite-এ চলে এবং ওভারল্যাপিং সার্চ `CancellationTokenSource` দিয়ে বাতিল হয়।

### 18. How do you update an existing course or student instead of creating a new row?
- **English:** In Edit mode, the ViewModel tracks `_editingCourseId` (or `ActiveStudent.Id`). The service loads that tracked row via `FirstOrDefaultAsync`, mutates properties + `UpdatedAt = DateTime.UtcNow` (leaving `CreatedAt` untouched), and calls `SaveChangesAsync()` so EF Core issues `UPDATE`.
- **বাংলা:** বিদ্যমান `Id` ধরে row লোড করে প্রপার্টি ও `UpdatedAt` বদলে সেভ করায় `UPDATE` চলে — নতুন row তৈরি হয় না।

### 19. How do you delete a record safely without silently destroying linked data?
- **English:** First, the View opens `<components:ConfirmationDialog />` requiring explicit user approval. Second, `CourseService.DeleteCourseAsync` checks related `ClassSchedules`, `Attendances`, `Assignments`, and `Exams` and respects `DeleteBehavior.Restrict`, refusing deletion with a descriptive error if related records exist (while `Notes` remain preserved via `SetNull`).
- **বাংলা:** ডিলিটের আগে কনফার্মেশন মডাল নেওয়া হয়, আর সম্পর্কিত একাডেমিক রেকর্ড থাকলে `DeleteBehavior.Restrict` তা মুছতে দেয় না।

### 20. How does data persist after restarting CampusMate?
- **English:** Records are saved to `~/Library/Application Support/CampusMate/campusmate.db` using WAL mode, and on startup `DatabaseInitializer.InitializeAsync()` runs `MigrateAsync()` only—never `EnsureDeleted()`—so saved Student and Course rows appear immediately when reopening the app.
- **বাংলা:** ডাটা অ্যাপের বাইরের Application Support ফোল্ডারে থাকে এবং startup-এ শুধু `MigrateAsync()` চলে বলে রিস্টার্টেও সব তথ্য অক্ষত থাকে।

### 21. Why did we create `CourseListItem` instead of binding raw `Course` directly in XAML?
- **English:** `CourseListItem` cleanly formats `CreditHoursLabel` (`"3 Credits"`), fallback text (`"Instructor not assigned"`), and local timestamp strings in C#, avoiding fragile XAML value converters and keeping compiled bindings fast and warning-free.
- **বাংলা:** nullable ইনস্ট্রাক্টর বা ক্রেডিট ফরম্যাটিং XAML কনভার্টার ছাড়াই পরিষ্কারভাবে দেখাতে `CourseListItem` ব্যবহৃত হয়েছে।

### 22. How do you prevent double submission when a user clicks Save rapidly?
- **English:** Both `ProfileViewModel` and `CoursesViewModel` track `IsSaving`, check `if (IsSaving) return false;`, set `IsSaving = true` before awaiting the service, disable Save/Cancel buttons in UI via `{Binding !IsSaving}`, and notify `CanExecuteChanged()`.
- **বাংলা:** `IsSaving` ফ্ল্যাগ ও `CanExecute` ব্যবহার করে সেভ চলার সময় বাটন disabled রাখা হয়।

### 23. Why do automated tests pass a custom path to `ServiceRegistration.ConfigureServices`?
- **English:** Passing a unique GUID `.db` file inside the OS temp directory guarantees tests verify real SQLite migrations, constraints, and persistence while keeping the student's live `campusmate.db` untouched.
- **বাংলা:** টেস্ট যেন আসল ইউজারের ডাটাবেস নষ্ট না করে সেজন্য temp ফোল্ডারে আলাদা `.db` ফাইল দেওয়া হয়।

### 24. What does `AsNoTracking()` do, and where did you use it?
- **English:** `AsNoTracking()` tells EF Core not to cache change-tracking snapshots for read-only queries (`GetActiveProfileAsync`, `GetCoursesAsync`, `GetCourseByIdAsync`), reducing memory overhead and speeding up list rendering.
- **বাংলা:** শুধু পড়ার কুয়েরিতে ChangeTracker বন্ধ রেখে পারফরম্যান্স বাড়ায়।

### 25. Why were zero new EF Core migrations needed in Phase 05?
- **English:** Phase 04's `InitialCreate` schema already defined every required column, constraint, and unique index for both `Students` and `Courses`, so Phase 05 connected directly to the verified existing schema.
- **বাংলা:** Phase 04-এই `Students` ও `Courses`-এর পূর্ণ স্কিমা তৈরি করা ছিল, তাই অপ্রয়োজনীয় মাইগ্রেশন লাগেনি।

---

## Part B: 10 Practical Questions (ব্যবহারিক প্রশ্নোত্তর — English + বাংলা)

1. **Where do you change max length rules for `CourseCode`?** -> `AcademicValidators.CourseCodeMaxLength` AND `CourseConfiguration.cs` (both `24`). *(বাংলা: ভ্যালিডেটর এবং ফ্লুয়েন্ট কনফিগ দুই জায়গায়ই সীমা ২৪।)*
2. **Which command triggers adding a new course from `CoursesView.axaml`?** -> `BeginAddCourseCommand`. *(বাংলা: ফর্ম খোলার জন্য এই রিলে কমান্ড কল হয়।)*
3. **Which property controls whether `CourseForm` shows `"Add Course"` vs `"Save Changes"`?** -> `CoursesViewModel.IsEditMode` (`_editingCourseId.HasValue`). *(বাংলা: এডিট আইডি আছে কি না তা দেখে শিরোনাম বদলায়।)*
4. **How do you clear active search and credit filters programmatically?** -> Call `CoursesViewModel.ClearFilters()` (or `ClearFiltersCommand`). *(বাংলা: এক ক্লিকেই সব সার্চ ও ফিল্টার রিসেট করে।)*
5. **What happens if a user enters `12` or `0.2` for `CreditHours`?** -> `AcademicValidators.ValidateCourse` flags `CreditHoursError`: `"Credit hours must be between 0.5 and 10."`. *(বাংলা: ০.৫-এর কম বা ১০-এর বেশি হলে সাথে সাথে লাল বার্তা দেখায়।)*
6. **Where is the delete confirmation note about linked records generated?** -> `CoursesViewModel.RequestDeleteCourseAsync` calling `GetRestrictedRelatedRecordCountAsync`. *(বাংলা: ডিলিটের আগেই সংযুক্ত রেকর্ডের সংখ্যা গুনে জানায়।)*
7. **How can a developer inspect saved courses directly from macOS terminal?** -> `sqlite3 "$HOME/Library/Application Support/CampusMate/campusmate.db" "SELECT * FROM Courses;"`. *(বাংলা: সরাসরি টার্মিনাল থেকে SQL দিয়ে দেখা যায়।)*
8. **Why is `Students` guaranteed to stay a single active profile when UI allows creating one?** -> `StudentService.CreateProfileAsync` checks `context.Students.AnyAsync()` and throws `InputValidationException` if a row exists. *(বাংলা: সার্ভিস স্তরেও দ্বিতীয় প্রোফাইল তৈরি আটকে দেওয়া হয়।)*
9. **Which component renders `FullNameError` automatically under the TextBox?** -> `<components:FormField ErrorMessage="{Binding FullNameError}">` styled in `AppStyles.axaml`. *(বাংলা: `FormField` নিজেই লাল এরর টেক্সট রেন্ডার করে।)*
10. **What happens to `Notes` if their linked course has no exams/assignments/attendance/schedules and is deleted?** -> SQLite `DeleteBehavior.SetNull` sets `Note.CourseId = NULL` and preserves the note. *(বাংলা: নোট না মুছে কোর্সবিহীন নোট হয়ে টিকে থাকে।)*

---

## Part C: 10 Short Code-Explanation Questions (কোড ব্যাখ্যা — English + বাংলা)

1. **Explain `CourseInput` (`record`) in `AcademicInputs.cs`:** Immutable C# data-transfer record carrying trimmed/validated course values from ViewModel to `CourseService`. *(বাংলা: ভিউমডেল থেকে সার্ভিসে অপরিবর্তনীয় ইনপুট পাঠানোর প্যাকেট।)*
2. **Explain `if (SetProperty(ref _searchText, value ?? string.Empty))`:** Updates backing field only when text actually changes, raises `PropertyChanged`, and triggers live query reload cleanly. *(বাংলা: সার্চ লেখা বদলালেই সাথে সাথে ফিল্টার চালায়।)*
3. **Explain `EF.Functions.Like(c.CourseCode, pattern)`:** Translates directly to SQLite `LIKE` for case-insensitive partial matching inside SQL instead of fetching all rows first. *(বাংলা: সব ডেটা র‍্যামে না এনে সরাসরি SQLite-এ সার্চ চালায়।)*
4. **Explain `query = query.Where(...);` chaining in `CourseService.GetCoursesAsync`:** Deferred execution — EF Core combines filter, search, and sort into one SQL query executed only at `ToListAsync()`. *(বাংলা: সব শর্ত একত্রিত করে একবারেই একটি SQL চালায়।)*
5. **Explain `BeginEditCommand = new RelayCommand(BeginEdit, () => HasProfile && !IsLoading && !IsSaving);`:** Ties button availability directly to ViewModel state so Edit stays disabled when empty or saving. *(বাংলা: প্রোফাইল না থাকলে বা সেভ চলাকালীন এডিট বাটন অক্ষম রাখে।)*
6. **Explain `Dispatcher.UIThread.CheckAccess()` in `ThemeService.cs`:** Safely updates `RequestedThemeVariant` immediately on UI thread or posts to dispatcher if constructed on a background worker thread. *(বাংলা: থিম পরিবর্তন সর্বদা মূল UI থ্রেডে চালানো নিশ্চিত করে।)*
7. **Explain `await using var context = await _contextFactory.CreateDbContextAsync(ct);`:** Ensures each async service call creates and disposes its own isolated `DbContext` cleanly. *(বাংলা: প্রতিবার নিরাপদ শর্ট-লাইভড ডাটাবেস সেশন ব্যবহার করে।)*
8. **Explain `UpdateDialogVisibility()` in `ConfirmationDialog.axaml.cs`:** Synchronizes both `IsVisible` and `IsHitTestVisible` with `IsOpen` so closed dialogs never paint backdrops or intercept mouse clicks. *(বাংলা: বন্ধ থাকা ডায়ালগ যেন মাউস ক্লিক আটকে না দেয় তা নিশ্চিত করে।)*
9. **Explain `ApplyFieldErrors(ex.FieldErrors)`:** Maps service-side `InputValidationException` dictionary entries directly onto ViewModel inline `*Error` properties. *(বাংলা: প্রতিটি ঘরের এরর আলাদা আলাদা লাল লেবেলে দেখায়।)*
10. **Explain `CreatedAt = now; UpdatedAt = now;` in `Create` vs `existing.UpdatedAt = DateTime.UtcNow;` in `Update`:** Preserves original creation timestamp across edits while updating modification time. *(বাংলা: তৈরির আসল সময় অপরিবর্তিত রেখে কেবল পরিবর্তনের সময় আপডেট করে।)*

---

## Part D: 5 Debugging Scenarios (বাস্তব ডিবাগিং কেস)

| # | Symptom (সমস্যা) | Root Cause (আসল কারণ) | Diagnosis & Fix (সমাধান — EN + বাংলা) |
|---|---|---|---|
| 1 | Confirmation dialog dark backdrop stays visible over the entire Profile/Courses page when closed | Binding `IsVisible` on `<UserControl>` using `AncestorType` looked above the UserControl instead of at itself | Move `IsVisible` binding onto inner `<Border>` AND set `IsVisible = IsOpen; IsHitTestVisible = IsOpen;` in `.axaml.cs` *(বন্ধ ডায়ালগ ক্লিক আটকানো দূর হয়)* |
| 2 | Creating course `"cse 3101"` succeeds even though `"CSE 3101"` exists | SQLite `UNIQUE` index uses case-sensitive `BINARY` collation by default | Compare `.ToUpperInvariant()` in `CourseService.EnsureUniqueCourseCodeAsync` before `SaveChangesAsync()` *(বড়-ছোট হাতের অক্ষরে ডুপ্লিকেট রোধ)* |
| 3 | Parallel unit tests fail on `Dispatcher.VerifyAccess()` in `ThemeService` | Previous `[AvaloniaFact]` initialized `Application.Current` on UI thread while `[Fact]` ran on worker thread | Check `Dispatcher.UIThread.CheckAccess()` in `ThemeService.SetTheme` and post via `Dispatcher.UIThread.Post` *(থ্রেড-সেফ থিম আপডেট)* |
| 4 | Deleting a course throws `DatabaseOperationException` (`ForeignKeyConstraint`) | The course owns `Assignments`, `Exams`, `Attendances`, or `ClassSchedules` under `DeleteBehavior.Restrict` | Expected safety guard! Display `ex.UserMessage` inside `FeedbackBanner` and keep data safe *(ভুলবশত ডেটা মোছা আটকায়)* |
| 5 | ComboBox text (`"Sort: Course Code (A–Z)"`) truncates with `-` at default window width | `Grid` column width too narrow for long sort text | Shorten option labels (`"Sort: Code (A–Z)"`) and widen `1.25*` sort column in `CoursesView.axaml` *(কাটা লেখা ঠিক করা হয়)* |
