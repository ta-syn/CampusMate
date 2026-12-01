# 04 — University Viva Questions & Practice Reference (Database Engineering)

এই ডকুমেন্টটি বিশ্ববিদ্যালয়ের **Viva / Oral Defense** এবং হাতে-কলমে পরীক্ষার প্রস্তুতির জন্য তৈরি করা হয়েছে। প্রতিটি প্রশ্নের উত্তর **Model English Answer** এবং তার নিচে **সহজ বাংলা ব্যাখ্যা** দেওয়া আছে, যাতে কনসেপ্ট বুঝে আত্মবিশ্বাসের সাথে ইংরেজিতে উত্তর দেওয়া যায়।

---

## Part A: 20 Core Viva Questions & Answers

### Q1. Why did you choose SQLite instead of SQL Server or PostgreSQL for CampusMate?
- **English Answer:** "CampusMate is a single-user, offline-first desktop application for students. SQLite is serverless, stores the entire relational database inside one portable file, requires zero external installation on macOS, and supports ACID transactions, constraints, and EF Core natively."
- **সহজ বাংলা ব্যাখ্যা:** CampusMate একটি সিঙ্গেল-ইউজার অফলাইন ডেস্কটপ অ্যাপ। SQLite-এ আলাদা কোনো সার্ভার ইনস্টল করতে হয় না, এক ফাইলের মধ্যেই রিলেশনাল ডাটাবেস + transaction + constraint সব পাওয়া যায়।

### Q2. Where is the SQLite file stored on macOS, and why is it NOT inside the project or `bin/` folder?
- **English Answer:** "It is stored at `~/Library/Application Support/CampusMate/campusmate.db` via `DatabasePathProvider`. We avoid the project directory so student data is never committed to Git, and we avoid `bin/` or `obj/` so `dotnet clean` or rebuilds never erase user data."
- **সহজ বাংলা ব্যাখ্যা:** এটি ইউজারের `Library/Application Support/CampusMate/campusmate.db`-তে থাকে। প্রজেক্ট ফোল্ডারে রাখলে Git-এ আপলোড হওয়ার ভয়, আর `bin/`-এ রাখলে rebuild করার সময় ডাটা মুছে যেত।

### Q3. Why didn't `DatabasePathProvider` rely on `Environment.SpecialFolder.ApplicationData` on macOS?
- **English Answer:** "On macOS, .NET resolves `SpecialFolder.ApplicationData` to `~/.config` instead of Apple's standard `~/Library/Application Support`. So we explicitly check `OperatingSystem.IsMacOS()` and combine `UserProfile` with `Library/Application Support/CampusMate`."
- **সহজ বাংলা ব্যাখ্যা:** macOS-এ .NET-এর `ApplicationData` ডিফল্টভাবে `~/.config` দেয়। Apple-এর সঠিক নিয়ম মানতে `OperatingSystem.IsMacOS()` চেক করে `Library/Application Support` ব্যবহার করেছি।

### Q4. What is an ORM, and what role does Entity Framework Core play?
- **English Answer:** "An ORM maps C# domain classes (`Course`, `Exam`) to relational database tables. EF Core lets us write strongly-typed LINQ queries and handles change tracking, schema migrations, and parameterized SQL generation automatically."
- **সহজ বাংলা ব্যাখ্যা:** ORM হলো C# অবজেক্ট ও ডাটাবেস টেবিলের সেতু। EF Core হাতে SQL না লিখেই type-safe LINQ দিয়ে কাজ ও অটোমেটিক parameterized SQL তৈরি করে।

### Q5. Explain the difference between `CampusMateDbContext` and `DbSet<T>`.
- **English Answer:** "`CampusMateDbContext` inherits from `DbContext` and represents a database session handling connections, queries, and `SaveChangesAsync`. Each `DbSet<T>` property—such as `Courses` or `Assignments`—represents a table we can query and modify."
- **সহজ বাংলা ব্যাখ্যা:** `DbContext` হলো পুরো ডাটাবেস সেশন ও সেভ করার ম্যানেজার, আর `DbSet<T>` হলো তার ভেতরের এক-একটি নির্দিষ্ট টেবিলের গেটওয়ে।

### Q6. Why do you register `AddDbContextFactory<CampusMateDbContext>` instead of a single `DbContext` instance?
- **English Answer:** "Unlike web requests, a desktop app stays open for hours. A single long-lived `DbContext` accumulates stale tracked entities and isn't thread-safe for concurrent async calls. Using `IDbContextFactory` lets services create a short-lived `DbContext` per operation and dispose it cleanly."
- **সহজ বাংলা ব্যাখ্যা:** ডেস্কটপ অ্যাপ অনেকক্ষণ চলে। একটা `DbContext` ধরে রাখলে মেমোরিতে পুরোনো ডাটা জমে ও concurrent async অপারেশনে ক্র্যাশ হয়। Factory ব্যবহার করলে প্রতিটি কাজের জন্য নতুন ক্ষণস্থায়ী context পাওয়া যায়।

### Q7. Why did you use Fluent API (`IEntityTypeConfiguration<T>`) instead of Data Annotations?
- **English Answer:** "Fluent API keeps entity classes clean POCO models while enabling advanced SQLite configuration like composite unique indexes, `CHECK` constraints, enum-to-string conversions, and explicit `DeleteBehavior` rules—all loaded automatically via `ApplyConfigurationsFromAssembly`."
- **সহজ বাংলা ব্যাখ্যা:** Entity ক্লাসে attribute জঞ্জাল না করে `Data/Configurations/` ফোল্ডারে Fluent API দিলে check constraint, composite unique index এবং delete behavior পরিষ্কারভাবে লেখা যায়।

### Q8. How are enums stored in SQLite in CampusMate, and why?
- **English Answer:** "We configured `.HasConversion<string>()` on enums like `AttendanceStatus`, `AssignmentStatus`, `TaskPriority`, `ExamType`, and `DayOfWeek`. Storing `"Present"` or `"Midterm"` as `TEXT` makes the database human-readable in `sqlite3` and safe against enum numeric reordering."
- **সহজ বাংলা ব্যাখ্যা:** `.HasConversion<string>()` দিয়ে enum সংখ্যা হিসেবে নয় বরং `"Present"` বা `"Midterm"` টেক্সট হিসেবে সেভ হয় — এতে ডাটাবেস দেখলেই বোঝা যায় ও ভবিষ্যতে enum অর্ডার বদলালেও সমস্যা হয় না।

### Q9. List the initial `8` tables in CampusMate (Phase 04) and explain which ones depend on `Courses`.
- **English Answer:** "In Phase 04, the initial 8 tables are `Students`, `Courses`, `ClassSchedules`, `Attendances`, `Assignments`, `Exams`, `Notes`, and `StudyTasks` (later expanded in Phases III–XII to **`10` SQLCipher-encrypted tables** by adding `Semesters` and `SyncTombstones` across `9` additive migrations). Four core tables have required foreign keys to `Courses` (`ClassSchedules`, `Attendances`, `Assignments`, `Exams`), `Notes` has an optional `CourseId`, and `Students` plus `StudyTasks` originated as standalone."
- **সহজ বাংলা ব্যাখ্যা:** Phase 04-এর ৮টি মূল টেবিল (`ClassSchedules`, `Attendances`, `Assignments`, `Exams` কোর্সের সাথে বাধ্যতামূলকভাবে যুক্ত; `Notes` ঐচ্ছিকভাবে যুক্ত) পরবর্তীতে Phases III–XII-এ `Semesters` ও `SyncTombstones` সহ **`১০`টি SQLCipher-এনক্রিপ্টেড টেবিলে** বিস্তৃত হয়েছে।

### Q10. Why did you choose `DeleteBehavior.Restrict` for most course relations and `DeleteBehavior.SetNull` for `Notes`?
- **English Answer:** "`Restrict` prevents accidentally wiping out all attendance logs, assignments, schedules, or exams when deleting a course. Meanwhile, `SetNull` allows a user to delete a course while preserving their written study notes with `CourseId` set to `NULL`."
- **সহজ বাংলা ব্যাখ্যা:** `Restrict` দিলে ভুল করে কোর্স ডিলিট করলে হাজিরা বা পরীক্ষার ইতিহাস মুছে যাবে না; আর `Notes`-এ `SetNull` থাকায় কোর্স মুছলেও লেখা নোট অক্ষত থাকবে।

### Q11. What unique constraints and check constraints protect data integrity?
- **English Answer:** "We enforce unique indexes on `Students.StudentId`, `Students.Email`, `Courses.CourseCode`, and a composite unique index on `(Attendances.CourseId, Attendances.ClassDate)`. We also enforce check constraints `CK_Courses_CreditHours` (`> 0 AND <= 10`) and `CK_ClassSchedules_TimeOrder` (`EndTime > StartTime`)."
- **সহজ বাংলা ব্যাখ্যা:** ডুপ্লিকেট Student ID, Email, Course Code এবং একই দিনে এক কোর্সে দুইবার অ্যাটেনডেন্স unique index দিয়ে আটকানো হয়েছে; আর ভুল credit বা উল্টো সময় check constraint দিয়ে আটকানো হয়েছে।

### Q12. Why did you avoid storing `AttendancePercentage` inside the `Courses` table?
- **English Answer:** "Attendance percentage is derived data. Storing it separately creates redundancy and risk of stale totals whenever an attendance row changes. Computing it via LINQ from `Attendances` keeps a single source of truth."
- **সহজ বাংলা ব্যাখ্যা:** Attendance percentage গণনাযোগ্য (derived) মান। এটি আলাদা কলামে রাখলে হিসাব অসামঞ্জস্যপূর্ণ হয়ে যাওয়ার ভয় থাকে; `Attendances` টেবিল থেকে গণনা করাই সঠিক নিয়ম।

### Q13. Explain the difference between `MigrateAsync()`, `EnsureCreated()`, and `EnsureDeleted()`.
- **English Answer:** "`MigrateAsync()` creates the database if missing and applies only pending migrations while preserving existing data and tracking history in `__EFMigrationsHistory`. `EnsureCreated()` bypasses migrations so future schema updates break, and `EnsureDeleted()` destroys the entire database—so we strictly forbid `EnsureDeleted()` at startup."
- **সহজ বাংলা ব্যাখ্যা:** `MigrateAsync()` ডাটা না মুছে ধাপে ধাপে আপডেট করে। `EnsureCreated()` ভবিষ্যতের migration সাপোর্ট করে না, আর `EnsureDeleted()` সব ডাটা মুছে ফেলে বলে তা সম্পূর্ণ নিষিদ্ধ।

### Q14. Why do you enable `ForeignKeys = true` in the SQLite connection string?
- **English Answer:** "SQLite disables foreign key enforcement by default for backwards compatibility. Setting `ForeignKeys = true` in `SqliteConnectionStringBuilder` guarantees `PRAGMA foreign_keys = ON` on every opened connection."
- **সহজ বাংলা ব্যাখ্যা:** SQLite-এ ডিফল্টভাবে foreign key check বন্ধ থাকে। Connection string-এ `ForeignKeys = true` দিলে প্রতিবার সংযোগ খুললেই নিয়মটি সক্রিয় থাকে।

### Q15. What is WAL mode (`PRAGMA journal_mode=WAL;`) and why does `DatabaseInitializer` enable it?
- **English Answer:** "Write-Ahead Logging allows concurrent reads alongside writes and improves crash safety in local desktop storage by recording changes in an append-only WAL file before checkpointing into the main `.db` file."
- **সহজ বাংলা ব্যাখ্যা:** WAL মোডে লেখার সময়ও UI নির্বিঘ্নে পড়তে পারে এবং হঠাৎ অ্যাপ বা বিদ্যুৎ বন্ধ হলেও ডাটা নষ্ট হওয়ার ঝুঁকি কমে।

### Q16. What is `CampusMateDbContextFactory` used for?
- **English Answer:** "It implements `IDesignTimeDbContextFactory<CampusMateDbContext>` so CLI tools like `dotnet ef migrations add` can instantiate the `DbContext` at design time without launching the Avalonia desktop window."
- **সহজ বাংলা ব্যাখ্যা:** `dotnet ef` কমান্ড চালানোর সময় যেন Avalonia UI না খুলেই টুলটি `DbContext` তৈরি করে migration বানাতে পারে সেজন্য এটি রাখা হয়েছে।

### Q17. How do you handle transactions and prevent partial saves?
- **English Answer:** "`IDatabaseService.ExecuteInTransactionAsync` opens an explicit transaction (`BeginTransactionAsync`), executes the caller's operations and `SaveChangesAsync`, and calls `CommitAsync`. If any exception occurs—such as a constraint error—it executes `RollbackAsync` so nothing is partially saved."
- **সহজ বাংলা ব্যাখ্যা:** একাধিক কাজের মাঝে কোনো একটায় ভুল হলে `RollbackAsync()` আগের সব পরিবর্তন বাতিল করে দেয়; ফলে আংশিক ডাটা সেভ হয় না।

### Q18. How does CampusMate prevent raw SQLite errors from reaching the UI?
- **English Answer:** "`DatabaseErrorTranslator` catches low-level `SqliteException`, `DbUpdateException`, and file-system exceptions, logs technical details via `Trace.TraceError`, and converts SQLite error codes (e.g., 5/6 locked, 14 cantopen, 19 unique/foreign-key/check) into a `DatabaseOperationException` with a safe `UserMessage`."
- **সহজ বাংলা ব্যাখ্যা:** লো-লেভেল error-গুলো টেকনিক্যাল লগে লিখে ব্যবহারকারীর জন্য সহজ `UserMessage`-সহ `DatabaseOperationException`-এ রূপান্তর করা হয়।

### Q19. Why does EF Core use parameterized SQL instead of string concatenation, and why is that important?
- **English Answer:** "LINQ queries compile user inputs into SQL parameters like `@p0`, separating data from SQL syntax. This makes SQL injection impossible while improving query plan caching."
- **সহজ বাংলা ব্যাখ্যা:** LINQ ইনপুটকে সরাসরি SQL-এ জোড়া না লাগিয়ে parameter হিসেবে পাঠায় — এতে SQL Injection হওয়ার কোনো পথ থাকে না।

### Q20. How do your automated tests avoid corrupting the user's real SQLite database?
- **English Answer:** "`ServiceRegistration.ConfigureServices` accepts an optional `customDatabaseFilePath`. Each `DatabaseTests` run passes an isolated GUID-named file inside the OS temp folder and cleans it up in `Dispose()`, keeping `~/Library/Application Support/CampusMate/campusmate.db` untouched."
- **সহজ বাংলা ব্যাখ্যা:** প্রতিটি টেস্ট টেম্পোরারি ফোল্ডারে আলাদা `.db` ফাইল বানিয়ে পরীক্ষা করে এবং শেষে মুছে ফেলে, তাই ব্যবহারকারীর আসল ডাটাবেসে হাত পড়ে না।

---

## Part B: 10 Short Practical Questions (Quick-Fire Viva — ইংরেজি ও বাংলা)

1. **What NuGet packages enable SQLite in CampusMate?** `Microsoft.EntityFrameworkCore.Sqlite` (`10.0.15`) & `Microsoft.EntityFrameworkCore.Design` (`10.0.15`). *(বাংলা: মূল রানটাইম ও ডিজাইন-টাইম মাইগ্রেশন প্যাকেজ।)*
2. **Which table tracks applied EF Core migrations?** `__EFMigrationsHistory` (and EF Core 10 also creates `__EFMigrationsLock`). *(বাংলা: কোন মাইগ্রেশন চালানো হয়েছে তা এই সিস্টেম টেবিলে লেখা থাকে।)*
3. **Why did we filter `name NOT LIKE '__EFMigrations%'` when counting tables?** So system migration tables (`__EFMigrationsHistory`, `__EFMigrationsLock`) aren't counted among our 8 user tables. *(বাংলা: সিস্টেম টেবিল বাদ দিয়ে আসল ৮টি ইউজার টেবিল গুনতে।)*
4. **Can a `Note` exist without a `Course`?** Yes — `Note.CourseId` is `int?` (nullable) with `OnDelete(DeleteBehavior.SetNull)`. *(বাংলা: হ্যাঁ, `CourseId` নালযোগ্য হওয়ায় স্বাধীন নোট রাখা যায়।)*
5. **What prevents two attendance records on the same day for the same course?** Unique composite index `IX_Attendances_CourseId_ClassDate` on `(CourseId, ClassDate)`. *(বাংলা: কম্পোজিট ইউনিক ইনডেক্স একই তারিখে ডুপ্লিকেট এন্ট্রি আটকায়।)*
6. **What happens if someone tries to save `CreditHours = 0`?** SQLite rejects it via `CK_Courses_CreditHours`, translated to `DatabaseErrorKind.ConstraintViolation`. *(বাংলা: ডাটাবেস চেক কনস্ট্রেইন্ট ০ বা ঋণাত্মক ক্রেডিট প্রত্যাখ্যান করে।)*
7. **Where is database initialization triggered at runtime?** `App.OnFrameworkInitializationCompleted()` inside `InitializeDatabaseSafely` (only when `ApplicationLifetime` is `IClassicDesktopStyleApplicationLifetime`). *(বাংলা: অ্যাপ চালু হওয়ার সাথে সাথেই নিরাপদে ইনিশিয়ালাইজ হয়।)*
8. **Why wasn't a Generic Repository (`IRepository<T>`) created?** `DbContext` + `DbSet<T>` already implement Unit of Work and Repository cleanly; adding heavy wrappers adds complexity without benefit for a beginner-friendly MVVM desktop app. *(বাংলা: EF Core আগে থেকেই রিপোজিটরি প্যাটার্ন দেয়, তাই অযথা কোড বাড়ানো হয়নি।)*
9. **What should `AsNoTracking()` be used for in future modules?** Read-only queries (displaying lists/dashboards) where we don't edit entities, reducing memory overhead. *(বাংলা: শুধু পড়ার ও প্রদর্শনের সময় মেমোরি সাশ্রয়ের জন্য।)*
10. **How can we inspect the live `.db` file from macOS Terminal?** Using `/usr/bin/sqlite3 "$HOME/Library/Application Support/CampusMate/campusmate.db"`. *(বাংলা: টার্মিনালে `sqlite3` দিয়ে সরাসরি টেবিল দেখা যায়।)*

---

## Part C: 5 Example SQL Queries (For `sqlite3` Practice)

```sql
-- 1. সব কোর্স কোড অনুসারে সাজিয়ে দেখা
SELECT Id, CourseCode, CourseName, CreditHours FROM Courses ORDER BY CourseCode;

-- 2. একটি নির্দিষ্ট কোর্সের চলমান বা বাকি থাকা অ্যাসাইনমেন্ট দেখা
SELECT a.Title, c.CourseCode, a.DueDate, a.Status, a.Priority
FROM Assignments a
INNER JOIN Courses c ON a.CourseId = c.Id
WHERE a.Status <> 'Submitted' AND a.Status <> 'Completed'
ORDER BY a.DueDate ASC;

-- 3. প্রতিটি কোর্সের অ্যাটেনডেন্স সারসংক্ষেপ (Total ও Present সংখ্যা)
SELECT c.CourseCode,
       COUNT(att.Id) AS TotalClasses,
       SUM(CASE WHEN att.Status = 'Present' THEN 1 ELSE 0 END) AS PresentCount
FROM Courses c
LEFT JOIN Attendances att ON att.CourseId = c.Id
GROUP BY c.Id, c.CourseCode;

-- 4. আসন্ন পরীক্ষাগুলো দেখা
SELECT e.Title, c.CourseCode, e.ExamType, e.ExamDate, e.Location
FROM Exams e
INNER JOIN Courses c ON e.CourseId = c.Id
ORDER BY e.ExamDate ASC;

-- 5. অসম্পূর্ণ StudyTasks তালিকা দেখা
SELECT Title, Priority, DueDate FROM StudyTasks WHERE IsCompleted = 0 ORDER BY DueDate ASC;
```

---

## Part D: 5 Example EF Core LINQ Queries (C# LINQ উদাহরণ — Phase 05+ Reference)

*(বাংলা নির্দেশনা: নিচের ৫টি বাস্তব C# LINQ উদাহরণ দেখাচ্ছে কীভাবে ট্র্যাকিং ছাড়া লিস্ট পড়া, `.Include` দিয়ে JOIN করা, গ্রুপ করে উপস্থিতি গোনা এবং `ExecuteInTransactionAsync` দিয়ে নিরাপদ রোলব্যাক করা হয়।)*

```csharp
// 1. Read-only course list using AsNoTracking()
var courses = await context.Courses
    .AsNoTracking()
    .OrderBy(c => c.CourseCode)
    .ToListAsync(ct);

// 2. Load a course with its schedules and assignments (.Include)
var courseDetail = await context.Courses
    .Include(c => c.ClassSchedules)
    .Include(c => c.Assignments)
    .SingleOrDefaultAsync(c => c.CourseCode == "CSE 3101", ct);

// 3. Calculate attendance counts without storing calculated columns in DB
var attendanceStats = await context.Attendances
    .Where(a => a.CourseId == courseId)
    .GroupBy(_ => 1)
    .Select(g => new { Total = g.Count(), Present = g.Count(x => x.Status == AttendanceStatus.Present) })
    .FirstOrDefaultAsync(ct);

// 4. Filter upcoming uncompleted assignments due within 7 days
var dueSoon = await context.Assignments
    .AsNoTracking()
    .Include(a => a.Course)
    .Where(a => a.Status != AssignmentStatus.Submitted && a.Status != AssignmentStatus.Completed && a.DueDate <= DateTime.UtcNow.AddDays(7))
    .OrderBy(a => a.DueDate)
    .ToListAsync(ct);

// 5. Atomic save with rollback protection using IDatabaseService
await databaseService.ExecuteInTransactionAsync(ctx =>
{
    ctx.StudyTasks.Add(new StudyTask { Title = "Solve past midterm papers", Priority = TaskPriority.High });
    return Task.CompletedTask;
}, ct);
```

---

## Part E: 5 Common Beginner Database Mistakes & Solutions (সাধারণ ৫টি ভুল ও সমাধান)

| # | Common Mistake (সাধারণ ভুল) | Why It Breaks (কেন সমস্যা হয়?) | Solution in CampusMate (সঠিক সমাধান) |
|---|---|---|---|
| 1 | Storing `campusmate.db` inside `bin/` or source folder | Rebuilds wipe data; Git commits personal DB files *(বিল্ড করলে ডাটা মুছে যেতে পারে)* | Store in `~/Library/Application Support/CampusMate/campusmate.db` via `DatabasePathProvider` |
| 2 | Calling `EnsureDeleted()` + `EnsureCreated()` in `App.axaml.cs` | Destroys all user data on every restart & breaks migrations *(সব ডাটা হারিয়ে যায়)* | Use `context.Database.MigrateAsync()` inside `DatabaseInitializer` |
| 3 | Registering `DbContext` as `Singleton` in desktop DI | Stale ChangeTracker cache + concurrency exceptions *(পুরোনো ক্যাশ ও থ্রেড ত্রুটি)* | Register `AddDbContextFactory<CampusMateDbContext>` and use `await using` per operation |
| 4 | Forgetting `ForeignKeys = true` in SQLite connection string | SQLite silently ignores invalid foreign keys & `Restrict` rules *(সম্পর্ক রক্ষা করে না)* | Explicitly set `ForeignKeys = true` in `SqliteConnectionStringBuilder` |
| 5 | Testing against the real user `.db` file | Tests pollute or delete real student records *(আসল ডাটাবেস নষ্ট হয়)* | Pass an isolated temp DB path into `ServiceRegistration.ConfigureServices(services, tempPath)` |
