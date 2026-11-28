# 07 — Database & EF Core Integration Guide (Assignments & Exams — English + বাংলা)

> **Phase 07 ডাটাবেস ও EF Core ইন্টিগ্রেশন গাইড**  
> Explains how Assignment & Exam Management connect seamlessly to the existing Phase 04 SQLite schema (`~/Library/Application Support/CampusMate/campusmate.db`) using `CampusMateDbContext` and `IDbContextFactory`.  
> *(বাংলা সারসংক্ষেপ: Phase 07-এ নতুন কোনো ঝুঁকিপূর্ণ মাইগ্রেশন ছাড়াই বিদ্যমান `Assignments` ও `Exams` টেবিল এবং `Restrict` ফরেন-কি নীতি ব্যবহার করে সম্পূর্ণ অফলাইন CRUD বাস্তবায়ন করা হয়েছে।)*

---

## 1. Reused Foreign Keys & Storage Policies (পুনর্ব্যবহৃত টেবিল ও সম্পর্ক)

| Parent | Child Table | Foreign Key | Delete Behavior | Indexes & Column Mapping (EN + বাংলা) |
|---|---|---|---|---|
| `Courses` | `Assignments` | `CourseId` (`int`) | `DeleteBehavior.Restrict` | Index `(CourseId, DueDate)`; enums mapped to readable SQLite `TEXT` *(কোর্স ডিলিট থেকে সুরক্ষিত)* |
| `Courses` | `Exams` | `CourseId` (`int`) | `DeleteBehavior.Restrict` | Index `(CourseId, ExamDate)`; `ExamType` (`Quiz`, `ClassTest`, `Midterm`, `Final`, `Practical`, `Presentation`, `Other`) mapped to `TEXT` *(বৈধ কোর্স নিশ্চিত করে)* |

### Why No Extra Schema Migration Was Required in Phase 07 (কেন আলাদা মাইগ্রেশন লাগেনি?)
1. Phase 04 (`InitialCreate`) already provisioned all required columns for both `Assignments` and `Exams`.
2. Enum fields (`MaxLength(20)` / `MaxLength(24)`) convert via `.HasConversion<string>()` to SQLite `TEXT`, so introducing `AssignmentStatus.Submitted`, `ExamType.ClassTest`, and `ExamType.Practical` caused **zero schema drift** and **zero risk to student files**.
3. Intentionally keeping `Exams.ExamDate` as a pure calendar date avoided inventing clock-time columns or noisy schema resets. *(বাংলা: টাইপ হিসেবে `TEXT` থাকায় নতুন ইনাম মানগুলো মাইগ্রেশন ছাড়াই নিরাপদে সেভ হয়।)*

---

## 2. Async EF Core Patterns & Connection Discipline (EF Core-এর সঠিক নিয়ম)

| Pattern Applied | File / Method Scope | Engineering Reason (English + বাংলা) |
|---|---|---|
| `await using var context = await _contextFactory.CreateDbContextAsync(ct)` | Every `AssignmentService` & `ExamService` call | Short-lived thread-safe contexts avoid stale EF cache & concurrency issues. *(প্রতিটি কাজে আলাদা ছোট কন্টেক্সট)* |
| `.AsNoTracking().Include(a => a.Course)` | Read, filter & summary calls | Fetches Course columns via SQL `JOIN` with zero snapshot memory waste. *(পড়ার সময় মেমোরি সাশ্রয়)* |
| `await context.Courses.AnyAsync(c => c.Id == normalized.CourseId, ct)` | `Create*Async` & `Update*Async` | Validates parent Course explicitly before saving child rows. *(অকারণ অনাথ রেকর্ড আটকানো)* |
| Tracked `FirstOrDefaultAsync(x => x.Id == id, ct)` | `Update*Async` & `Delete*Async` | Tracks only modified/deleted target entity safely. *(এডিট/ডিলিটে পরিবর্তন শনাক্ত করা)* |
| `EF.Functions.Like(..., pattern, "\\")` (`BUG-04`) | Search filtering across Title/Notes/Course | Parameterized case-insensitive search with safe `%`/`_`/`\` escaping! *(নিরাপদ ও নির্ভুল সার্চ)* |
| `DatabaseErrorTranslator.Translate(ex, context)` | Service exception handlers | Turns SQLite constraint/lock codes into readable UI messages. *(সহজ এরর অনুবাদ)* |
