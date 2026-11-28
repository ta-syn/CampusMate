# 07 — Code Explanation (Assignments, Exams & Dashboard — English + বাংলা)

> **Phase 07-এর প্রতিটি গুরুত্বপূর্ণ ফাইলের সহজ ব্যাখ্যা**  
> Documents exact file paths, responsibilities, enums, pure date calculators, validation constants, SQLite services, ViewModels, Views, and DI wiring introduced in Phase 07.

**বাংলা মূল ধারণা:**  
Phase 07-এ অ্যাসাইনমেন্ট ও পরীক্ষা মডিউল এমনভাবে তৈরি করা হয়েছে যাতে **"Overdue"** অবস্থা কখনোই ডাটাবেসে সেভ না হয়ে প্রতিদিন ক্যালেন্ডারের তারিখের সাথে স্বয়ংক্রিয়ভাবে হিসাব হয়, এবং সাবমিট করা অ্যাসাইনমেন্ট বা পুরোনো পরীক্ষা ড্যাশবোর্ডের জরুরি সংখ্যা নষ্ট না করে।

---

## 1. Domain Enums Updated ([DatabaseEnums.cs](../../CampusMate/Models/DatabaseEnums.cs))
- **What Changed:** Added `AssignmentStatus.Submitted = 5` (preserving legacy `Completed = 3` and `Overdue = 4` cleanly for Phase 04 tests) and `ExamType.ClassTest = 7`, `ExamType.Practical = 8` (retaining `LabTest = 4`).
- **Viva Takeaway:** Why Phase 07 workflows never store `"Overdue"` into SQLite while keeping enum backward compatibility.

## 2. Phase 07 Models & Projections ([AssignmentExamModels.cs](../../CampusMate/Models/AssignmentExamModels.cs))
- **Contains:** Validated `record` inputs (`AssignmentInput`, `ExamInput`), filter/sort enums, projected list DTOs (`AssignmentListItem`, `ExamListItem`), summary records, and in-app alert items (`DeadlineAlertItem`).

## 3. Shared Deadlines & Exam Countdown Engine ([AcademicDeadlinesCalculator.cs](../../CampusMate/Services/AcademicDeadlinesCalculator.cs))
```csharp
var dueDate = NormalizeToLocalDate(assignment.DueDate);
var daysDelta = dueDate.DayNumber - todayLocal.DayNumber;
```
- **Responsibility:** Pure math for local calendar normalization, `Overdue` vs `Submitted` derivation, `Due Today` / `Due Tomorrow` / `Due Soon`, exam countdown labels, and non-mutating reminders.
- **বাংলা ব্যাখ্যা:** `DateOnly.DayNumber` ব্যবহার করায় রাত ১২টার আগে-পরে বা টাইমজোনের কারণে পরীক্ষার বা অ্যাসাইনমেন্টের দিন ১ দিন এদিক-সেদিক হয় না।

## 4. Validation Constants ([AcademicValidators.Common.cs](../../CampusMate/Services/AcademicValidators.Common.cs))
- **Constants:** `AssignmentTitleMaxLength = 160`, `AssignmentDescriptionMaxLength = 2000`, `ExamTitleMaxLength = 160`, `ExamLocationMaxLength = 120`, `ExamNotesMaxLength = 1500`.
- **Policy:** Allows logging historical past deadlines (`Year >= 2000`) while blocking blank titles, missing courses, or manually choosing `AssignmentStatus.Overdue`.

## 5. Services & Course FK Guard ([AssignmentService.cs](../../CampusMate/Services/AssignmentService.cs) & [ExamService.cs](../../CampusMate/Services/ExamService.cs))
```csharp
var courseExists = await context.Courses.AnyAsync(c => c.Id == normalized.CourseId, cancellationToken);
if (!courseExists) throw new InputValidationException(...);
```
Both services open short-lived `CampusMateDbContext` via `IDbContextFactory`, guard parent courses explicitly, and translate SQLite errors via `DatabaseErrorTranslator`.

## 6. ViewModels, Views, DI & Live Dashboard
- **ViewModels:** `AssignmentsViewModel`, `ExamsViewModel`, `DashboardViewModel`, `MainViewModel`.
- **DI Wiring ([ServiceRegistration.cs](../../CampusMate/Infrastructure/ServiceRegistration.cs)):** Services registered `Singleton`, Page ViewModels registered `Transient` so navigating back refreshes live KPIs immediately!
