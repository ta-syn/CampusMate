# 08 — Complete File-by-File Code Explanation (English + বাংলা)

> **Phase 08-এর প্রতিটি নতুন ও আপডেট হওয়া ফাইলের বিস্তারিত বাংলা + ইংরেজি ব্যাখ্যা**  
> Explains entity schema changes, additive SQLite migrations, pure calculators, input validators, EF Core services, interactive ViewModels, AXAML UI components, and 8-KPI Dashboard updates cleanly.  
> *(বাংলা সারসংক্ষেপ: Phase 08-এ `Notes` ও `Study Planner` ফিচার যুক্ত করতে ঠিক কোন কোন C# এবং AXAML ফাইল তৈরি বা আপডেট করা হয়েছে, এবং প্রতিটি ফাইল ভেতর থেকে কী কাজ করে তা এখানে সহজভাবে বোঝানো হলো।)*

---

## 1. [Note.cs](../../CampusMate/Models/Note.cs)
- **English:** Maps SQLite's `Notes` table and adds `IsPinned` (`bool`) alongside `Id`, optional `int? CourseId`, `Title`, `Content`, `CreatedAt`, `UpdatedAt`, and navigation `Course`.
- **বাংলা:** এটি ডাটাবেসের `Notes` টেবিলের মডেল। `CourseId` নালযোগ্য (`int?`) রাখায় শিক্ষার্থী কোর্স-ভিত্তিক লেকচার নোট ও কোর্সবিহীন `Independent Note`—দুটিই সেভ করতে পারে, আর `IsPinned` জরুরি নোট উপরে পিন করে রাখে।

## 2. [NoteConfiguration.cs](../../CampusMate/Data/Configurations/NoteConfiguration.cs) & [20261128164359_AddNotePinning.cs](../../CampusMate/Data/Migrations/20261128164359_AddNotePinning.cs)
- **English:** Configures `IsPinned` (`HasDefaultValue(false)`), optional FK `DeleteBehavior.SetNull`, and composite index `IX_Notes_IsPinned_UpdatedAt` via an additive migration that keeps all Phase 04–07 user data safe.
- **বাংলা:** পুরোনো ব্যবহারকারীর ডাটাবেস না মুছেই নতুন `IsPinned` কলাম যোগ করা হয়েছে, আর `SetNull` নিয়ম নিশ্চিত করে যেন কোনো খালি কোর্স ডিলিট করলেও তার সাথে থাকা নোট হারিয়ে না যায়।

## 3. [ProductivityModels.cs](../../CampusMate/Models/ProductivityModels.cs)
- **English:** Defines immutable DTO records (`NoteInput`, `StudyTaskInput`, `NoteListItem`, `StudyTaskListItem`, `StudyPlannerDayColumn`, `NoteSummaryMetrics`, `StudyPlannerSummaryMetrics`) and filter/sort enums separate from raw EF entities.
- **বাংলা:** ডাটাবেসের আসল এন্টিটি সরাসরি UI-তে না পাঠিয়ে নিরাপদ ও অপরিবর্তনীয় `record` দিয়ে ফর্ম ইনপুট ও কার্ড প্রদর্শনের ডেটা আদান-প্রদান করা হয়।

## 4. [ProductivityCalculator.cs](../../CampusMate/Services/ProductivityCalculator.cs)
- **English:** Zero-DB static helper exposing zero-safe `CalculateCompletionPercentage` (`null` -> `"N/A"` on `0`), `ClassifyStudyTaskStatus` (`isCompleted` checked before `Overdue`), `GetMondayOfWeek` (`((int)date.DayOfWeek + 6) % 7`), and $O(N)$ `BuildWeeklyPlannerDays`.
- **বাংলা:** ডাটাবেস ছাড়াই গণনার কাজ করে—যেমন `0/0` হলে ক্র্যাশ এড়াতে `"N/A"` দেখানো, সম্পন্ন টাস্ককে কখনো Overdue না বলা এবং রবিবার থেকেও সঠিকভাবে সোমবার খুঁজে ৭ দিনের বোর্ড তৈরি করা।

## 5. [AcademicValidators.TasksAndNotes.cs](../../CampusMate/Services/AcademicValidators.TasksAndNotes.cs)
- **English:** Enforces `NoteTitleMaxLength = 160`, `NoteContentMaxLength = 10000`, `StudyTaskTitleMaxLength = 160`, `StudyTaskDescriptionMaxLength = 1000`, rejects punctuation-only `"---"` dividers (`!content.Any(char.IsLetterOrDigit)`), and keeps indented bullet lines intact via `.TrimEnd()`.
- **বাংলা:** টাইটেল/কনটেন্টের দৈর্ঘ্য যাচাই, শুধু চিহ্ন (`"---"`) সেভ হওয়া ঠেকানো এবং লিস্ট বুলেটের ইনডেন্টেশন ঠিক রাখতে `.TrimEnd()` ব্যবহার করে।

## 6. [NoteService.cs](../../CampusMate/Services/NoteService.cs) & [StudyPlannerService.cs](../../CampusMate/Services/StudyPlannerService.cs)
- **English:** Open short-lived `IDbContextFactory<CampusMateDbContext>` scopes, execute `.AsNoTracking()` reads, filter via escaped SQL `LIKE` (`BUG-04`), update `SetNotePinnedAsync` / `SetTaskCompletionAsync`, and translate SQL errors via `DatabaseErrorTranslator`.
- **বাংলা:** প্রতিটি কাজে শর্ট-লিভড ডাটাবেস কন্টেক্সট খুলে নিরাপদ সার্চ, পিন/কমপ্লিট টগল এবং সহজবোধ্য এরর বার্তা প্রদর্শন নিশ্চিত করে।

## 7. [NotesViewModel.cs](../../CampusMate/ViewModels/NotesViewModel.cs) & [StudyPlannerViewModel.cs](../../CampusMate/ViewModels/StudyPlannerViewModel.cs)
- **English:** Manage inline editor drawers, full Note Reader (`SelectedNoteReader`), unsaved dirty-edit confirmation (`_pendingDiscardAction`), Daily backlog sections + interactive Mon–Sun board (`PreviousWeek`, `NextWeek`, `CurrentWeek`), and boolean-checked Delete confirmation (`BUG-03`).
- **বাংলা:** নোট এডিটর, রিডার, সেভ না করে বের হওয়ার সতর্কবার্তা, সাপ্তাহিক ক্যালেন্ডার নেভিগেশন ও ডিলিট কনফার্মেশন নিয়ন্ত্রণ করে।

## 8. [DashboardService.cs](../../CampusMate/Services/DashboardService.cs) & [DashboardView.axaml](../../CampusMate/Views/Dashboard/DashboardView.axaml)
- **English:** Expands Dashboard's KPI strip cleanly into **`UniformGrid Columns="4"` (`8` live KPIs)** plus live **Recent Study Notes** & **Study Planner Overview (`ProgressBar`)** refreshed on every navigation.
- **বাংলা:** ড্যাশবোর্ডে ৮টি লাইভ সূচক কার্ড, সাম্প্রতিক নোটস ও স্টাডি প্রগ্রেস বার যোগ করে প্রতিবার ফিরে এলে নতুন ডাটা দেখায়।
