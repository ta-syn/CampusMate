# 04 — Code Explanation (Database Layer Walkthrough)

এই ডকুমেন্টে **Phase 04**-এ যুক্ত বা আপডেট করা প্রতিটি মূল ফাইলের কোড সেকশন ধরে **English + বাংলা**-তে ব্যাখ্যা করা হয়েছে, সাথে *"এই কোডটি না থাকলে কী ঘটবে?"* (Impact analysis) এবং গুরুত্বপূর্ণ C# / EF Core ধারণা যুক্ত করা হয়েছে।

---

## 1. [DatabasePathProvider.cs](../../CampusMate/Data/DatabasePathProvider.cs)

### কোড কী করে:
- ডিফল্ট কনস্ট্রাক্টর `GetDefaultDatabaseFilePath()` কল করে macOS-এ `~/Library/Application Support/CampusMate/campusmate.db` এবং অন্যান্য OS-এ `LocalApplicationData/CampusMate/campusmate.db` ঠিক করে।
- ওভারলোডেড কনস্ট্রাক্টর `DatabasePathProvider(string databaseFilePath)` টেস্ট বা কাস্টম কনফিগারেশনের জন্য যেকোনো ফাইল পাথ গ্রহণ করে এবং `Path.GetFullPath(...)` দিয়ে normalize করে।
- `EnsureDirectoryExists()` ফোল্ডার না থাকলে `Directory.CreateDirectory(DatabaseDirectory)` দিয়ে তৈরি করে।
- `GetConnectionString()` তৈরি করে `SqliteConnectionStringBuilder`:
  - `Mode = SqliteOpenMode.ReadWriteCreate`
  - `ForeignKeys = true`
  - `DefaultTimeout = 5`

### এই ফাইল/লজিক না থাকলে কী হবে?
- macOS-এ `SpecialFolder.ApplicationData` ব্যবহার করলে ডাটাবেস `~/.config`-এ চলে যেত।
- `ForeignKeys = true` না দিলে SQLite বাই-ডিফল্ট `FOREIGN KEY` চেক করে না (`PRAGMA foreign_keys = OFF`)! তখন ভুল `CourseId` দিলেও error আসত না এবং `Restrict` কাজ করত না!

---

## 2. [CampusMateDbContext.cs](../../CampusMate/Data/CampusMateDbContext.cs) & [CampusMateDbContextFactory.cs](../../CampusMate/Data/CampusMateDbContextFactory.cs)

### `CampusMateDbContext`:
- কনস্ট্রাক্টর `DbContextOptions<CampusMateDbContext>` গ্রহণ করে base `DbContext`-এ পাঠায় — DI ও design-time উভয় ক্ষেত্রেই এটি অপরিহার্য।
- ৮টি `DbSet<T>` প্রপার্টি (`Students`, `Courses`, `ClassSchedules`, `Attendances`, `Assignments`, `Exams`, `Notes`, `StudyTasks`) EF Core কে জানায় কোন টেবিলগুলো ম্যানেজ করতে হবে।
- `OnModelCreating` ভেতরের `modelBuilder.ApplyConfigurationsFromAssembly(typeof(CampusMateDbContext).Assembly);` অটোমেটিক `Configurations/` ফোল্ডারের সব `IEntityTypeConfiguration<T>` লোড করে।

### `CampusMateDbContextFactory`:
- `IDesignTimeDbContextFactory<CampusMateDbContext>` ইমপ্লিমেন্ট করে।
- `dotnet ef migrations add ...` চালানোর সময় Avalonia UI চালু না করেই `CampusMateDbContext` তৈরি করে দেয়।
- **না থাকলে কী হবে?** CLI দিয়ে migration তৈরি করার সময় `Unable to create a 'DbContext' of type ''` error আসতে পারত বা পুরো Avalonia UI বুট হওয়ার চেষ্টা করত।

---

## 3. Fluent API Configurations (`CampusMate/Data/Configurations/*.cs`)

- **[CourseConfiguration.cs](../../CampusMate/Data/Configurations/CourseConfiguration.cs):**
  - `HasCheckConstraint("CK_Courses_CreditHours", "\"CreditHours\" > 0 AND \"CreditHours\" <= 10")` — ০ বা নেগেটিভ ক্রেডিট আওয়ার ইনসার্ট হওয়া আটকায়।
  - `HasIndex(c => c.CourseCode).IsUnique()` — একই কোর্স কোড দুবার সেভ করা আটকায়।
- **[ClassScheduleConfiguration.cs](../../CampusMate/Data/Configurations/ClassScheduleConfiguration.cs):**
  - `HasCheckConstraint("CK_ClassSchedules_TimeOrder", "\"EndTime\" > \"StartTime\"")` — শেষ হওয়ার সময় শুরুর সময়ের পরে হতে বাধ্য করে।
  - `Property(cs => cs.DayOfWeek).HasConversion<string>()` — Enum-কে SQLite-এ `"Monday"`-র মতো টেক্সট হিসেবে সেভ করে।
  - `OnDelete(DeleteBehavior.Restrict)` — ক্লাস রুটিন থাকলে কোর্স মুছতে দেয় না।
- **[AttendanceConfiguration.cs](../../CampusMate/Data/Configurations/AttendanceConfiguration.cs):**
  - `HasIndex(a => new { a.CourseId, a.ClassDate }).IsUnique()` — Composite Unique Index; এক কোর্সের এক তারিখে একাধিক হাজিরা আটকায়।
- **[NoteConfiguration.cs](../../CampusMate/Data/Configurations/NoteConfiguration.cs):**
  - `.IsRequired(false).OnDelete(DeleteBehavior.SetNull)` — নোট কোনো কোর্স ছাড়াও থাকতে পারে (`int? CourseId`), এবং linked কোর্স ডিলিট হলেও নোট মুছে না গিয়ে `CourseId = NULL` হয়।

---

## 4. [DatabaseInitializer.cs](../../CampusMate/Services/DatabaseInitializer.cs)

- `await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);` — সংক্ষিপ্ত আয়ুর `DbContext` খোলে।
- `await context.Database.MigrateAsync(cancellationToken);` — ডাটাবেস তৈরি/আপডেট করে (**কখনোই** `EnsureDeleted()` চালায় না)।
- `await context.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", cancellationToken);` — concurrent read/write ও crash resilience বাড়ায়।
- `CountUserTablesAsync` চালায়:
  `SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' AND name NOT LIKE '__EFMigrations%';`
  *(নোট: `name NOT LIKE '__EFMigrations%'` না দিলে EF Core 10-এর `__EFMigrationsHistory` ও `__EFMigrationsLock` টেবিলও গোনায় চলে আসত!)*

---

## 5. [DatabaseService.cs](../../CampusMate/Services/DatabaseService.cs) & [DatabaseErrorTranslator.cs](../../CampusMate/Data/DatabaseErrorTranslator.cs)

- **`CheckConnectionAsync` ও `GetTableNamesAsync`:** সংযোগ, applied/pending migrations ও টেবিলের তালিকা রিটার্ন করে।
- **`ExecuteInTransactionAsync`:** `BeginTransactionAsync` -> `operation(context)` -> `SaveChangesAsync` -> `CommitAsync`; আর ব্যর্থ হলে `RollbackAsync(CancellationToken.None)` চালিয়ে partial write ঠেকায়।
- **`DatabaseErrorTranslator.Translate`:** `Trace.TraceError` দিয়ে আসল error লগ করে, আর ভেতরের `SqliteException` বা `IOException`-কে `DatabaseOperationException`-এ রূপান্তর করে যাতে UI-তে সহজ ও নিরাপদ বার্তা যায়।

---

## 6. [ServiceRegistration.cs](../../CampusMate/Infrastructure/ServiceRegistration.cs), [App.axaml.cs](../../CampusMate/App.axaml.cs) & [SettingsViewModel.cs](../../CampusMate/ViewModels/SettingsViewModel.cs)

- **`ServiceRegistration`:** `AddDbContextFactory<CampusMateDbContext>` রেজিস্টার করে; `customDatabaseFilePath` দিলে টেস্টের জন্য temp DB ব্যবহার করে।
- **`App.axaml.cs`:** কেবল desktop runtime (`IClassicDesktopStyleApplicationLifetime`) চললে `InitializeDatabaseSafely` কল করে, যেন এক্সেপশন হলে shell window ভেঙে না যায়।
- **`SettingsViewModel` + `SettingsView.axaml`:** `IDatabasePathProvider` ও `IDatabaseInitializer` থেকে পাওয়া লাইভ SQLite ফাইল পাথ এবং `LastStatus` (`Connected · 8 tables · 1 migration(s)`) Settings টেবিলে প্রদর্শন করে।

---

## 7. Key C# & EF Core Concepts Used Here

| Concept | Example in CampusMate | Meaning (সহজ ব্যাখ্যা) |
|---|---|---|
| `sealed class / record` | `DatabaseHealthStatus`, `Student` | Inheritance বন্ধ করে কোড পরিষ্কার ও দ্রুত রাখে; `record` value-based data carrier |
| `await using` | `await using var context = ...` | Async ব্লক শেষ হওয়া মাত্রই SQLite connection-সহ `DbContext` নিরাপদে `DisposeAsync()` করে |
| `CancellationToken` | `InitializeAsync(CancellationToken ct = default)` | লম্বা অপারেশন মাঝপথে বাতিল করার আধুনিক .NET পদ্ধতি |
| `Func<CampusMateDbContext, Task>` | `ExecuteInTransactionAsync` parameter | Delegate যা caller-এর async কোডকে একটি shared transaction-এর ভেতর চালায় |
| Nullable (`?` & `null!`) | `Course? Course` vs `Course Course { get; set; } = null!;` | Optional সম্পর্ক (`int?`) বনাম mandatory navigation যা EF Core populate করবে (`null!`) |
