# 07 — University Viva Bank (`Assignments & Exams` — English + বাংলা)

> **Phase 07 অ্যাসাইনমেন্ট ও পরীক্ষা ভাইভা প্রস্তুতি ব্যাংক (`৫৮` আইটেম — English + বাংলা)**  
> **30 Core Viva Q&As + 10 Practical Coding Questions + 10 Code Explanations + 8 Debugging Scenarios** grounded cleanly in CampusMate source code.

---

## Part A: 30 Viva Questions & Answers (বাংলা ব্যাখ্যাসহ ৩০টি প্রশ্ন)

### 1. What is CRUD in Assignment & Exam Management?
**Create, Read, Update, and Delete** implemented asynchronously inside [AssignmentService.cs](../../CampusMate/Services/AssignmentService.cs) and [ExamService.cs](../../CampusMate/Services/ExamService.cs) backed by SQLite. *(বাংলা: SQLite-এ অ্যাসাইনমেন্ট ও পরীক্ষার তথ্য যোগ, পড়া, পরিবর্তন ও মুছে ফেলা।)*

### 2. How does Assignment Management work end-to-end?
Students pick an enrolled `Course`, enter Title/Due Date/Priority/Status inside `AssignmentForm`, pass `AcademicValidators`, persist via `AssignmentService`, and inspect calculated overdue status via `AcademicDeadlinesCalculator`. *(বাংলা: ফর্ম -> ভ্যালিডেশন -> SQLite সেভ -> স্বয়ংক্রিয় ডায়নামিক Overdue হিসাব।)*

### 3. How does Exam Management work end-to-end?
`ExamsViewModel` uses `ExamForm` + `IExamService` to persist exams (`Quiz`, `ClassTest`, `Midterm`, `Final`, `Practical`, `Presentation`, `Other`) cleanly splitting `Upcoming` (`daysUntil >= 0`) from `Completed` (`daysUntil < 0`) dates. *(বাংলা: ৭ ক্যাটাগরিতে পরীক্ষা সেভ করে আসন্ন ও অতীত তারিখ আলাদা করে দেখায়।)*

### 4. Why use C# `enum`s for Priority, Status, and ExamType?
Compile-time named constants eliminate magic string typos (`"Hihg"`) and enforce exhaustive `switch` checks. *(বাংলা: টাইপিং ভুল ঠেকাতে এবং কম্পাইলের সময়ই নিরাপদ বিকল্প নিশ্চিত করতে।)*

### 5. How do enum values persist cleanly in SQLite?
Fluent `.HasConversion<string>()` writes human-readable strings (`"High"`, `"Submitted"`, `"Midterm"`) rather than fragile integer codes. *(বাংলা: SQLite-এ সংখ্যা না লিখে সরাসরি পড়ার যোগ্য টেক্সট সেভ করা হয়।)*

### 6. How is Assignment workflow status persisted?
Stores `Pending`, `InProgress`, or `Submitted` cleanly — Phase 07 **never** persists `"Overdue"` into `Assignments.Status`. *(বাংলা: শুধু কাজের আসল ধাপ সেভ থাকে, কখনো `Overdue` সেভ হয় না।)*

### 7. How is Overdue calculated instead of stored?
`AcademicDeadlinesCalculator` evaluates `!isSubmitted && dueDate.DayNumber < todayLocal.DayNumber` live on every read so overdue flags stay accurate right after midnight. *(বাংলা: প্রতিবার লোড করার সময় আজকের তারিখের সাথে মিলিয়ে হিসাব করা হয়।)*

### 8. What happens when an Overdue assignment gets marked `Submitted`?
Checking `if (isSubmitted)` **first** switches it to green `Submitted`, dropping it from Dashboard `OverdueCount` & alert banners cleanly! *(বাংলা: সাবমিট করা মাত্রই তা `Overdue` তালিকা ও লাল ব্যানার থেকে সরে যায়।)*

### 9. Why allow entering past due dates when creating an assignment?
Students frequently record backlog work or deadlines announced earlier in the semester. *(বাংলা: পুরোনো বাকি থাকা কাজও যেন তালিকাভুক্ত করা যায়।)*

### 10. Explain `Due Today`, `Due Tomorrow`, and `Due Soon`.
`daysDelta = dueDate.DayNumber - todayLocal.DayNumber`: `0` -> `"Due Today"`, `1` -> `"Due Tomorrow"`, `2..7` (`DueSoonThresholdDays = 7`) -> `"Due Soon · X days left"`. *(বাংলা: ৭ দিন পর্যন্ত বাকি থাকলে `Due Soon` সতর্কতা দেখায়।)*

### 11. How do `Pending` and `Overdue` filters differ?
Filtering `Pending` displays `!a.IsSubmitted && a.StoredStatus != InProgress` (keeping overdue pending items visible!), while filtering `Overdue` shows strictly `!a.IsSubmitted && daysDelta < 0`. *(বাংলা: Pending ফিল্টারে বাকি থাকা Overdue কাজও দেখা যায়।)*

### 12. How do you avoid timezone shifts between UTC timestamps and local dates?
`NormalizeToLocalDate` invokes `.ToLocalTime()` for UTC kinds before calling `DateOnly.FromDateTime`, storing calendar dates cleanly at midnight (`TimeOnly.MinValue`). *(বাংলা: টাইমজোনের কারণে তারিখ যেন ১ দিন এদিক-ওদিক না হয় সেজন্য লোকাল `DateOnly` ব্যবহৃত হয়।)*

### 13. How do Exam countdowns avoid guessing clock hours?
Computes calendar day differences (`examDate.DayNumber - todayLocal.DayNumber`): `"Exam today"`, `"Exam tomorrow"`, `"Exam in X days"`, or `"Exam date passed"`. *(বাংলা: ভুয়া পরীক্ষার সময় না ধরে আসল দিন গণনা করে দেখায়।)*

### 14. Difference between Upcoming and Completed exams?
`IsUpcoming`: `daysUntil >= 0`; `IsCompleted`: `daysUntil < 0`. Past exams move into History and out of Dashboard `UpcomingExams`. *(বাংলা: আসন্ন ও অতীত পরীক্ষা আলাদা সেকশনে থাকে।)*

### 15. Why must past exams never automatically display `"Passed"` or `"Failed"`?
An elapsed date proves only time passed, NOT student hall attendance or marks — labeling Pass/Fail would fabricate data! *(বাংলা: পরীক্ষার দিন পার হওয়া মানেই পাস বা ফেল নয়—তাই মিথ্যা ফল দেখানো হয় না।)*

### 16. What relationship connects `Course` to `Assignment` & `Exam`?
Required **One-to-Many** (`CourseId` FK) using `DeleteBehavior.Restrict`. *(বাংলা: প্রতিটি অ্যাসাইনমেন্ট বা পরীক্ষা অবশ্যই একটি কোর্সের সাথে যুক্ত থাকে।)*

### 17. What happens when trying to delete a Course still owning Assignments or Exams?
`CourseService` reports linked child counts and SQLite `DeleteBehavior.Restrict` blocks deletion safely. Conversely, deleting one Assignment/Exam leaves parent `Course` intact. *(বাংলা: চাইল্ড রেকর্ড থাকলে কোর্স মোছা আটকে দেয়, কিন্তু নোট বা অ্যাসাইনমেন্ট মুছলে কোর্সের ক্ষতি হয় না।)*

### 18. Why retain legacy `AssignmentStatus.Completed` and `ExamType.LabTest` in `DatabaseEnums.cs`?
Maintains 100% compatibility with Phase 04 `DatabaseTests` and populated databases without breaking schemas. *(বাংলা: পুরোনো ডাটা ও টেস্টের সাথে সামঞ্জস্য অটুট রাখতে।)*

### 19. Role of EF Core & `CampusMateDbContext`?
Translates LINQ C# expressions cleanly into parameterized SQLite SQL via `DbSet<Assignment>` and `DbSet<Exam>`. *(বাংলা: C# অবজেক্ট ও LINQ দিয়ে নিরাপদ SQL কুয়েরি পরিচালনা করে।)*

### 20. Why inject `IDbContextFactory` instead of one singleton `DbContext`?
Short-lived scoped contexts prevent concurrent typing queries and UI threads from colliding inside EF Core's change tracker. *(বাংলা: প্রতিবার ছোট কন্টেক্সট খোলায় মাল্টি-থ্রেড কনফ্লিক্ট ও স্টেইল ক্যাশ এড়ানো যায়।)*

### 21. What does `await context.SaveChangesAsync(ct)` perform?
Executes parameterized SQLite writes atomically asynchronously off the UI thread. *(বাংলা: পরিবর্তিত ডাটা নিরাপদ ট্রানজেকশনের মাধ্যমে ডিস্কে সেভ করে।)*

### 22. How do compiled bindings protect `AssignmentsView.axaml` & `ExamsView.axaml`?
`x:DataType` validates property names and command paths cleanly at compile time (`0` silent runtime typos). *(বাংলা: বানান ভুল হলে রানটাইমে না ফাটিয়ে বিল্ডের সময়ই এরর ধরে দেয়।)*

### 23. How does MVVM keep AXAML free of business rules?
AXAML binds purely to ViewModels; validation sits in `AcademicValidators`, DB code in Services, and date logic in `AcademicDeadlinesCalculator`. *(বাংলা: UI, লজিক এবং ডাটা সম্পূর্ণ আলাদা লেয়ারে থাকে।)*

### 24. Why keep every service call `async / await`?
Keeps UI rendering and scroll animation smooth cleanly while waiting on SQLite I/O. *(বাংলা: ডিস্ক কাজের সময় উইন্ডো ফ্রিজ হওয়া আটকায়।)*

### 25. How does Dashboard pull live Assignments, Exams & Alerts efficiently?
`DashboardService` runs one `GetAssignmentOverviewAsync` & `GetExamOverviewAsync` call each, returning both summary metrics AND lists from single passes! *(বাংলা: একবার ডাটা পড়েই সূচক কার্ড, তালিকা ও অ্যালার্ট সব তৈরি করে।)*

### 26. How does navigating back to Dashboard reload fresh updates immediately?
`DashboardViewModel` is **`Transient`**, allocating a fresh instance querying live SQLite totals on every visit alongside `RefreshCommand`. *(বাংলা: ড্যাশবোর্ডে ফিরলেই নতুন ভিউমডেল টাটকা SQLite ডাটা দেখায়।)*

### 27. What stops double submissions or out-of-order search results?
`IsSaving` disables Save commands (`CanExecute`), while per-page `_queryCts` cancels outdated typing searches cleanly (`OperationCanceledException`). *(বাংলা: ডাবল-ক্লিক ব্লক ও পুরোনো সার্চ বাতিল হয়।)*

### 28. Why are in-app reminders called "non-mutating"?
`BuildInAppReminders` computes banner alerts read-only in memory without altering SQLite statuses or writing background flags. *(বাংলা: সতর্কবার্তা দেখানোর জন্য ডাটাবেসের কোনো তথ্য পরিবর্তন করা হয় না।)*

### 29. How do Services prevent raw SQLite crashes?
`DatabaseErrorTranslator` translates SQLite codes cleanly into readable `FeedbackBanner` user errors while tracing details safely. *(বাংলা: জটিল টেকনিক্যাল ত্রুটি লুকিয়ে সহজ বাংলা-বান্ধব বার্তা দেখায়।)*

### 30. How does automated testing prove restart persistence?
Writes rows through one `DbContext`, disposes it, opens a brand-new `DbContext` on the same temp SQLite file, and asserts retrieved counts cleanly! *(বাংলা: সেশন বন্ধ করে নতুন কন্টেক্সটে পড়া যাচাই করে।)*

---

## Part B: 10 Practical Coding Questions (ব্যবহারিক কোডিং — English + বাংলা)

1. **Change "Due Soon" days threshold:** Edit `AcademicDeadlinesCalculator.DueSoonThresholdDays` (`7`). *(বাংলা: `DueSoonThresholdDays` কনস্ট্যান্ট বদলেই দিনসীমা পরিবর্তন হয়।)*
2. **Quick-submit helper:** `AssignmentService.UpdateAssignmentStatusAsync(id, AssignmentStatus.Submitted)`. *(বাংলা: এক কমান্ডেই অ্যাসাইনমেন্ট জমা দেখায়।)*
3. **Fluent API composite exam index:** `builder.HasIndex(e => new { e.CourseId, e.ExamDate })` in `ExamConfiguration.cs`. *(বাংলা: কোর্স ও তারিখ ধরে পরীক্ষা খোঁজা দ্রুত করে।)*
4. **Block manually saving Overdue:** `AssignmentForm` exposes strictly `Pending`, `In Progress`, `Submitted` + `ValidateAssignment` rejects `Overdue`. *(বাংলা: ফর্ম ও সার্ভিস উভয়েই অবৈধ ইনপুট আটকায়।)*
5. **Search related Course code case-insensitively:** `.Include(a => a.Course)` + escaped `EF.Functions.Like(a.Course.CourseCode, pattern, esc)`. *(বাংলা: JOIN-সহ নিরাপদ `LIKE` সার্চ।)*
6. **Toggle inline details card without popup navigation:** Bind `SelectedAssignmentDetail` & `IsDetailOpen`. *(বাংলা: একই স্ক্রিনে প্যানেল খুলে বিস্তারিত দেখায়।)*
7. **Split upcoming vs past exams cleanly:** `ToExamListItem` sets `IsUpcoming = daysUntil >= 0`, `IsCompleted = daysUntil < 0`. *(বাংলা: দিন বিয়োগ করে দুই ভাগ করে।)*
8. **Auto-hide `DeadlineAlertBanner` when empty:** `OnPropertyChanged` updates `IsVisible = Alerts is { Count: > 0 };`. *(বাংলা: রিমাইন্ডার না থাকলে ব্যানার নিজেই গায়েব হয়।)*
9. **Cancel superseded rapid-typing searches:** `_queryCts?.Cancel()` inside `TriggerQueryReload()`. *(বাংলা: আগের অসমাপ্ত সার্চ তাৎক্ষণিক বাতিল করে।)*
10. **Format multi-word enum display strings:** `AcademicDeadlinesCalculator.FormatExamType` (`ExamType.ClassTest => "Class Test"`). *(বাংলা: ইনাম নাম সুন্দর পাঠযোগ্য টেক্সটে সাজায়।)*

---

## Part C: 10 Code Explanation Questions (কোড ব্যাখ্যা — English + বাংলা)

1. `dueDate.DayNumber - todayLocal.DayNumber` — clean calendar-day subtraction without clock drift. *(ঘণ্টা-মিনিটের ঝামেলা ছাড়া নিখুঁত দিন গণনা।)*
2. `if (isSubmitted) ... else if (daysDelta < 0)` — submission overrides past deadlines forever. *(জমা দেওয়া থাকলে আর Overdue হয় না।)*
3. `normalized.DueDate.ToDateTime(TimeOnly.MinValue)` — consistent local midnight persistence. *(মধ্যরাতে স্থির তারিখ সংরক্ষণ।)*
4. `!a.IsSubmitted && a.StoredStatus != AssignmentStatus.InProgress` — Pending view keeps unsubmitted overdue items included. *(বকেয়া কাজও পেন্ডিং ফিল্টারে নজরে রাখে।)*
5. `OrderBy(e => e.IsCompleted).ThenBy(e => e.IsCompleted ? -e.ExamDate.DayNumber : e.ExamDate.DayNumber)` — nearest upcoming ascending, completed newest-first! *(আসন্ন কাছ থেকে দূরে, আর পুরোনো সাম্প্রতিক থেকে আগে।)*
6. `CourseOptions.FirstOrDefault(o => o.Value == item.CourseId)` — pre-selects edited ComboBox option properly. *(এডিট ফর্মে আগের কোর্স সিলেক্টেড রাখে।)*
7. `_queryCts?.Cancel(); _queryCts?.Dispose();` — blocks old search queries from overwriting fresh typed lists. *(রেস কন্ডিশন আটকায়।)*
8. Moving `DataContext="{Binding SelectedAssignmentDetail}"` onto inner `<StackPanel>` instead of outer `<Border>` preserves `IsDetailOpen` binding! *(কম্পাইল্ড বাইন্ডিং `AVLN2000` এড়ায়।)*
9. Returning tuple `(Summary, AllItems)` from `GetAssignmentOverviewAsync` avoids duplicate DB queries. *(এক কোয়েরিতেই সামারি ও লিস্ট দেয়।)*
10. `ApplyFieldErrors(errors)` paints red `FormField.ErrorMessage` without wiping student drafts. *(টাইপ করা তথ্য সুরক্ষিত রাখে।)*

---

## Part D: 8 Debugging Scenarios (ডিবাগিং কেস — English + বাংলা)

| # | Symptom / Bug | Root Cause & Verified Fix (English + বাংলা) |
|---|---|---|
| 1 | `AVLN2000: Unable to resolve 'IsDetailOpen' on 'AssignmentListItem'` | Outer `<Border>` inherited detail DTO `DataContext` -> moved `DataContext` cleanly onto child `<StackPanel>`. *(বাউন্ড টাইপ আলাদা করা হয়েছে।)* |
| 2 | `"Sort: Due Da..."` clipped horizontally | 6 controls crammed on 1 row -> split cleanly across 2 responsive rows. *(২ সারিতে ভাগ করে কাটা লেখা ঠিক হয়।)* |
| 3 | Submitted past task flagged `Overdue` | Checked `DueDate < today` before `Status == Submitted` -> reversed check order. *(আগে `Submitted` চেক করা হয়।)* |
| 4 | UTC 22:00 shifts date forward 1 day in UTC+6 | `NormalizeToLocalDate` converts UTC cleanly to local `DateOnly`. *(টাইমজোন ঠিক করা হয়েছে।)* |
| 5 | `ThemeAndDashboardTests` failed expecting `4` metrics | Updated assertions deliberately after expanding Dashboard to `6` (and later `8`) live KPIs. *(নতুন কার্ড সংখ্যার সাথে মিলানো হয়েছে।)* |
| 6 | Rapid search flashes stale list | Added per-VM `_queryCts` cancellation + silent `OperationCanceledException` catch. *(পুরোনো সার্চ বাতিল হয়।)* |
| 7 | Priority/Workflow buttons lacked active border | Added `Button.cm-choice-btn.active-primary` style inside `AppStyles.axaml`. *(মিসিং স্টাইল ক্লাস যুক্ত করা হয়েছে।)* |
| 8 | Deleting Assignment/Exam shouldn't break Course | Enforced `DeleteBehavior.Restrict` on parent FK so only child item removes safely. *(মূল কোর্স অক্ষত থাকে।)* |
