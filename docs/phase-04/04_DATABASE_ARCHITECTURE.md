# 04 — Database Architecture (CampusMate)

এই ডকুমেন্টে **CampusMate Phase 04 (Database Engineering)**-এর সম্পূর্ণ ডাটাবেস আর্কিটেকচার **English + বাংলা**-তে ব্যাখ্যা করা হয়েছে: কোন লেয়ার কী কাজ করে, MVVM-এর সাথে EF Core ও SQLite কীভাবে যুক্ত থাকে, আর কেন দীর্ঘজীবী (long-lived) `DbContext` বা ভারী Generic Repository ব্যবহার করা হয়নি।

---

## 1. Layered Architecture Overview (লেয়ারড আর্কিটেকচার)

CampusMate-এর ডাটাবেস স্তর পরিষ্কার ৪টি ধাপে বিভক্ত, যাতে UI কখনোই সরাসরি SQLite বা SQL-এর সাথে জড়িয়ে না যায়:

```mermaid
flowchart TD
    V["Views (AXAML) - SettingsView & Future Module Views"] --> VM["ViewModels - SettingsViewModel / Future Feature VMs"]
    VM --> SVC["Service Layer - IDatabaseInitializer & IDatabaseService"]
    SVC --> FAC["EF Core Factory - IDbContextFactory of CampusMateDbContext"]
    FAC --> CTX["CampusMateDbContext + 8 IEntityTypeConfiguration Classes"]
    CTX --> PROV["DatabasePathProvider - Platform Safe Path + Connection String"]
    CTX --> ERR["DatabaseErrorTranslator -> DatabaseOperationException"]
    PROV --> SQL["Local SQLite File (campusmate.db + WAL)"]
```

### প্রতিটি লেয়ারের ভূমিকা:
1. **Entities (`CampusMate/Models/`):** সাধারণ C# ক্লাস (`Student`, `Course`, `ClassSchedule`, `Attendance`, `Assignment`, `Exam`, `Note`, `StudyTask`) যা ডাটাবেস টেবিলের এক-একটি row-কে প্রতিনিধিত্ব করে, সাথে `DatabaseEnums.cs` ও `DatabaseHealthStatus.cs`।
2. **Data & Configuration Layer (`CampusMate/Data/`):**
   - `CampusMateDbContext`: EF Core-এর `DbContext`, যা ৮টি `DbSet<T>` ও Fluent API কনফিগারেশন লোড করে।
   - `Data/Configurations/*.cs`: প্রতিটি টেবিলের আলাদা `IEntityTypeConfiguration<T>` ক্লাস।
   - `DatabasePathProvider` (`IDatabasePathProvider`): macOS-এ `~/Library/Application Support/CampusMate/campusmate.db` পাথ ও connection string দেয়।
   - `CampusMateDbContextFactory`: `dotnet ef` CLI টুলকে design time-এ UI চালু না করেই migration তৈরি করতে সাহায্য করে।
   - `DatabaseErrorTranslator` & `DatabaseOperationException`: SQLite ও ফাইলের error-কে নিরাপদ, user-friendly exception-এ রূপান্তর করে।
3. **Service Layer (`CampusMate/Services/`):**
   - `DatabaseInitializer` (`IDatabaseInitializer`): অ্যাপ চালুর সময় নিরাপদে `MigrateAsync()` ও `PRAGMA journal_mode=WAL;` চালায় এবং `LastStatus` / `LastErrorMessage` সংরক্ষণ করে।
   - `DatabaseService` (`IDatabaseService`): connection স্বাস্থ্য পরীক্ষা (`CheckConnectionAsync`), টেবিল তালিকা (`GetTableNamesAsync`), এবং transaction-সহ কাজের (`ExecuteInTransactionAsync`) helper প্রদান করে।
4. **DI Composition Root (`CampusMate/Infrastructure/ServiceRegistration.cs`):**
   - `ConfigureServices(IServiceCollection services, string? customDatabaseFilePath = null)`-এর মাধ্যমে সব database service ও `IDbContextFactory<CampusMateDbContext>` রেজিস্টার করা হয়েছে।

---

## 2. Why `IDbContextFactory<CampusMateDbContext>` (ডেক্সটপ অ্যাপে কেন Factory?)

ASP.NET Core web অ্যাপে প্রতিটি HTTP request শেষ হলে একটি `Scoped` `DbContext` স্বয়ংক্রিয়ভাবে `Dispose()` হয়ে যায়। কিন্তু **Avalonia desktop অ্যাপ** ঘণ্টার পর ঘণ্টা খোলা থাকে! যদি একটি single long-lived `DbContext` ব্যবহার করা হয়:
- ChangeTracker-এ পুরোনো ও stale entity জমে মেমোরি বাড়বে।
- একাধিক async অপারেশন বা ভিউ একসাথে চালালে concurrency error (`A second operation was started on this context instance`) হবে।

তাই CampusMate-এ `AddDbContextFactory<CampusMateDbContext>(...)` ব্যবহার করা হয়েছে। প্রতিটি অপারেশনের সময় `await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);` দিয়ে সংক্ষিপ্ত আয়ুর (short-lived) একটি `DbContext` তৈরি হয় এবং কাজ শেষেই পরিষ্কারভাবে বন্ধ হয়ে যায়।

---

## 3. Why Clean Direct EF Core Services Instead of Generic Repository?

বিগিনার-ফ্রেন্ডলি ও maintainable রাখার জন্য ভারী `IRepository<T> + IUnitOfWork` wrapper বসানো হয়নি:
- `DbContext` ও `DbSet<T>` নিজেরাই যথাক্রমে **Unit of Work** এবং **Repository** প্যাটার্ন বাস্তবায়ন করে।
- অপ্রয়োজনীয় wrapper স্তর বসালে ছাত্রছাত্রীদের জন্য LINQ `.Include(...)` ও `MigrateAsync()` বোঝা কঠিন হয়ে যেত।
- ভবিষ্যতের Phase 05+ মডিউলে প্রতিটি ডোমেইন সার্ভিস (যেমন `CourseService`, `AttendanceService`) সরাসরি `IDbContextFactory<CampusMateDbContext>` ও `IDatabaseService.ExecuteInTransactionAsync(...)` ব্যবহার করে পরিষ্কার ও testable কোড লিখতে পারবে।

---

## 4. Startup Initialization Sequence (`App.axaml.cs`)

অ্যাপ চালুর সময় [App.axaml.cs](../../CampusMate/App.axaml.cs)-এ নিচের ধাপগুলো চলে:
1. `ServiceRegistration.ConfigureServices(services)` কল করে DI container তৈরি হয়।
2. `IClassicDesktopStyleApplicationLifetime` পাওয়া গেলে `InitializeDatabaseSafely(_serviceProvider)` রান করে (ডিজাইন-টাইম XAML previewer যাতে অযথা ডিস্কে ফাইল না লেখে)।
3. `IDatabaseInitializer.InitializeAsync()` কল হয়:
   - ডিরেক্টরি না থাকলে তৈরি করে (`EnsureDirectoryExists()`),
   - `MigrateAsync()` দিয়ে শুধু নতুন/বাকি থাকা migration চালায় (**কখনোই** `EnsureDeleted()` চালায় না),
   - `PRAGMA journal_mode=WAL;` চালু করে,
   - `LastStatus` আপডেট করে (যেমন Phase 04-এ `Connected · 8 tables · 1 migration(s)` -> পরবর্তীতে Phases III–XIII-এ **SQLCipher AES-256**, `10 tables` ও `10 migrations` পর্যন্ত বিস্তৃত হয়েছে), যা [SettingsViewModel](../../CampusMate/ViewModels/SettingsViewModel.cs) সরাসরি **Settings** পেজে দেখায়।
4. কোনো সমস্যা হলে `DatabaseOperationException` ধরে `LastErrorMessage` সেট ও লগ করা হয় — অ্যাপ হঠাৎ crash করে না।

---

## 5. Related Files & Docs
- [CampusMateDbContext.cs](../../CampusMate/Data/CampusMateDbContext.cs)
- [ServiceRegistration.cs](../../CampusMate/Infrastructure/ServiceRegistration.cs)
- [DatabaseInitializer.cs](../../CampusMate/Services/DatabaseInitializer.cs)
- [DatabaseService.cs](../../CampusMate/Services/DatabaseService.cs)
- [DATABASE_SCHEMA.md](../reference/DATABASE_SCHEMA.md)
- [DATABASE_RELATIONSHIPS.md](../reference/DATABASE_RELATIONSHIPS.md)
- [05_DATABASE_INTEGRATION.md](../phase-05/05_DATABASE_INTEGRATION.md) — Phase 05 থেকে `StudentService` ও `CourseService` সরাসরি এই আর্কিটেকচার ও `IDbContextFactory<CampusMateDbContext>` ব্যবহার করে পূর্ণ CRUD পরিচালনা করছে।
- [06_DATABASE_INTEGRATION.md](../phase-06/06_DATABASE_INTEGRATION.md) — Phase 06 থেকে `ClassRoutineService`, `AttendanceService` এবং `DashboardService` একই `IDbContextFactory<CampusMateDbContext>` প্যাটার্নে রুটিন, উপস্থিতি ও লাইভ ড্যাশবোর্ড কুয়েরি চালাচ্ছে (বিদ্যমান `ClassSchedules` ও `Attendances` টেবিল ও `IX_Attendances_CourseId_ClassDate` ইউনিক ইনডেক্স ব্যবহার করে)।
- [07_DATABASE_INTEGRATION.md](../phase-07/07_DATABASE_INTEGRATION.md) — Phase 07 থেকে `AssignmentService` ও `ExamService` কোনো বাড়তি মাইগ্রেশন ছাড়াই বিদ্যমান `Assignments` এবং `Exams` টেবিলে CRUD, SQL `LIKE` সার্চ, এবং `CourseId` রেফারেনশিয়াল অখণ্ডতা পরিচালনা করছে।
- [08_DATABASE_INTEGRATION.md](../phase-08/08_DATABASE_INTEGRATION.md) — Phase 08 থেকে additive migration `20261128164359_AddNotePinning` (`Notes.IsPinned` + `(IsPinned, UpdatedAt)` index) যুক্ত করে `NoteService` ও `StudyPlannerService` সব ৮টি টেবিল চালু রেখেছে (`2 migration(s)`)।
- [09_DATABASE_TESTING.md](../phase-09/09_DATABASE_TESTING.md) ও [09_DATA_INTEGRITY_REPORT.md](../phase-09/09_DATA_INTEGRITY_REPORT.md) — Phase 09 QA অডিটে `GetDbConnection()` ownership বাগ (`BUG-01`) ও `LIKE` wildcard escaping (`BUG-04`) ঠিক করে সম্পূর্ণ SQLite Integrity ও >1,000-row পারফরম্যান্স যাচাই করা হয়েছে।
