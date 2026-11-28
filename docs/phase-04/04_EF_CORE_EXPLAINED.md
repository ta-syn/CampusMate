# 04 — Entity Framework Core Explained (CampusMate)

এই ডকুমেন্টে **Entity Framework Core (EF Core)** কীভাবে কাজ করে, ORM কী, `DbContext`, `DbSet<T>`, Fluent API, Enum Conversion এবং LINQ-টু-SQL প্রক্রিয়াটি **CampusMate**-এর প্রকৃত কোড উদাহরণসহ **English + বাংলা**-তে বোঝানো হয়েছে।

---

## 1. What Is an ORM & Why Use EF Core?

- **ORM (Object-Relational Mapper):** C#-এর অবজেক্ট (`Course`, `Assignment`) ও রিলেশনাল ডাটাবেসের টেবিল/সারি (`Courses`, `Assignments`)-এর মধ্যে সেতুবন্ধন তৈরি করে।
- আপনি হাতে `INSERT INTO Courses (...) VALUES (...)` বা `SqliteDataReader` না লিখে সাধারণ C# কোড লেখেন (`context.Courses.Add(course)`), আর EF Core সেটিকে নিরাপদ parameterized SQL-এ রূপান্তর করে (যাতে **SQL Injection** অসম্ভব হয়)।
- **Target Version in CampusMate:** `.NET 10.0` (`10.0.404`) + EF Core `10.0.15` (`Microsoft.EntityFrameworkCore.Sqlite` & `Design`) + `dotnet-ef 10.0.15`।

---

## 2. Core Building Blocks in CampusMate

### A. Entity Class -> Database Table
প্রতিটি Entity (`CampusMate/Models/*.cs`) হলো সাধারণ POCO ক্লাস। যেমন `Course`:
- প্রতিটি public property (`CourseCode`, `CourseName`, `CreditHours`) হলো এক-একটি কলাম।
- `Id` হলো Primary Key (`INTEGER PRIMARY KEY AUTOINCREMENT`)।
- `ICollection<Assignment> Assignments` হলো **Collection Navigation Property** যা বলে "একটি কোর্সের একাধিক অ্যাসাইনমেন্ট থাকতে পারে"।

### B. `CampusMateDbContext` & `DbSet<T>`
[CampusMateDbContext.cs](../../CampusMate/Data/CampusMateDbContext.cs) `DbContext` থেকে inherit করে এবং ৮টি টেবিলের গেটওয়ে দেয়:
```csharp
public DbSet<Student> Students => Set<Student>();
public DbSet<Course> Courses => Set<Course>();
public DbSet<ClassSchedule> ClassSchedules => Set<ClassSchedule>();
public DbSet<Attendance> Attendances => Set<Attendance>();
public DbSet<Assignment> Assignments => Set<Assignment>();
public DbSet<Exam> Exams => Set<Exam>();
public DbSet<Note> Notes => Set<Note>();
public DbSet<StudyTask> StudyTasks => Set<StudyTask>();
```
`OnModelCreating` মেথডের ভেতর:
```csharp
modelBuilder.ApplyConfigurationsFromAssembly(typeof(CampusMateDbContext).Assembly);
```
এক লাইনেই `CampusMate/Data/Configurations/` ফোল্ডারের ৮টি `IEntityTypeConfiguration<T>` ক্লাস স্বয়ংক্রিয়ভাবে খুঁজে নিয়ে প্রয়োগ করে!

---

## 3. Why Fluent API Instead of Data Annotations?

Entity ক্লাসের ভেতর `[Required]`, `[MaxLength(120)]` লিখলে Entity-তে ডাটাবেস-নির্ভর attribute জমে যায়, আর composite unique index বা `DeleteBehavior.Restrict` ও `CHECK` constraint সব Data Annotation দিয়ে ভালোভাবে লেখা যায় না।
তাই CampusMate-এ সব নিয়ম আলাদা **Fluent API Configuration** ক্লাসে রাখা হয়েছে (যেমন `CourseConfiguration.cs`, `AttendanceConfiguration.cs`):
- Entity ক্লাস (`Course.cs`) একদম পরিষ্কার C# থাকে।
- **Value Conversion:** `.HasConversion<string>()` ব্যবহার করে enum মান (`AttendanceStatus.Present`, `DayOfWeek.Monday`) সংখ্যা (`1`, `2`) নয় বরং পড়ার উপযোগী text (`"Present"`, `"Monday"`) হিসেবে সেভ হয়।
- **Database Check Constraints:** `HasCheckConstraint("CK_Courses_CreditHours", "\"CreditHours\" > 0 AND \"CreditHours\" <= 10")` ও `HasCheckConstraint("CK_ClassSchedules_TimeOrder", "\"EndTime\" > \"StartTime\"")` সরাসরি SQLite লেভেলে ভুল ডাটা আটকায়।

---

## 4. Design-Time Factory (`CampusMateDbContextFactory`)

আপনি যখন টার্মিনালে `dotnet ef migrations add InitialCreate` চালান, তখন `dotnet ef` পুরো Avalonia UI উইন্ডো ওপেন করতে চায় না। সে খুঁজে দেখে প্রজেক্টে `IDesignTimeDbContextFactory<CampusMateDbContext>` ইমপ্লিমেন্ট করা কোনো ক্লাস আছে কিনা।
[CampusMateDbContextFactory.cs](../../CampusMate/Data/CampusMateDbContextFactory.cs) exactly সে কাজটিই করে — ডিজাইন টাইমে `DatabasePathProvider` থেকে connection string নিয়ে একটি `CampusMateDbContext` তৈরি করে দেয়।

---

## 5. Tracking vs `AsNoTracking()` & Loading Related Data

1. **Tracking Queries (ডিফল্ট):** আপনি যখন কোনো entity আপডেট বা ডিলিট করবেন:
   ```csharp
   var course = await context.Courses.FindAsync([id], ct);
   course!.InstructorName = "Dr. Karim";
   await context.SaveChangesAsync(ct); // ChangeTracker নিজেই UPDATE SQL চালাবে
   ```
2. **Read-Only Display Queries (`AsNoTracking`):** শুধু UI-তে তালিকা দেখাতে চাইলে (যেমন Dashboard বা Course লিস্ট):
   ```csharp
   var courses = await context.Courses
       .AsNoTracking()
       .OrderBy(c => c.CourseCode)
       .ToListAsync(ct);
   ```
   এতে EF Core মেমোরিতে snapshot কপি রাখে না — দ্রুত চলে এবং মেমোরি সাশ্রয় করে।
3. **Eager Loading (`.Include`):** কোর্সের সাথে তার schedules বা assignments একসাথে আনতে:
   ```csharp
   var loadedCourse = await context.Courses
       .Include(c => c.Assignments)
       .SingleAsync(c => c.Id == courseId, ct);
   ```
4. **Parameterized LINQ Security:** `context.Courses.Where(c => c.CourseCode == userInput)` সবসময় `@p0` SQL parameter পাঠায়; তাই SQL Injection হওয়ার কোনো সুযোগ নেই।
