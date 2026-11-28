# 07 — University Viva Questions, Practical Coding & Debugging Scenarios

Complete university Viva preparation bank for **Phase 07 (Assignment & Exam Management)** based directly on CampusMate's real implementation (**30 Viva Q&As + 10 Practical Coding Questions + 10 Code Explanation Questions + 8 Debugging Scenarios**).

---

## Part A: 30 Viva Questions & Answers

### 1. What is CRUD in Assignment and Exam Management?
CRUD stands for **Create, Read, Update, and Delete** — implemented asynchronously in [AssignmentService.cs](../CampusMate/Services/AssignmentService.cs) and [ExamService.cs](../CampusMate/Services/ExamService.cs) backed by SQLite.

### 2. How does Assignment Management work end-to-end?
Users select an enrolled `Course`, enter title/description/due date/priority/status in `AssignmentForm`, validate via `AcademicValidators`, persist through `AssignmentService`, and inspect sorted cards and summaries computed by `AcademicDeadlinesCalculator`.

### 3. How does Exam Management work end-to-end?
`ExamsViewModel` uses `ExamForm` + `IExamService` to save exams (`Quiz`, `ClassTest`, `Midterm`, `Final`, `Practical`, `Presentation`, `Other`) per course, automatically separating `Upcoming` (`daysUntil >= 0`) from `Completed` (`daysUntil < 0`) dates.

### 4. What is an enum and why did you use enums for Priority, Status, and ExamType?
An enum (`enum TaskPriority`, `AssignmentStatus`, `ExamType`) restricts a field to a compile-time set of named constants, eliminating invalid spelling variations and enabling exhaustive `switch` expressions.

### 5. How are enum values stored in SQLite?
In `AssignmentConfiguration` and `ExamConfiguration`, `.HasConversion<string>()` tells EF Core to store enum names as readable strings (`"High"`, `"Submitted"`, `"Midterm"`) instead of opaque numbers.

### 6. How is assignment workflow status stored in the database?
`Assignment.Status` stores the user's real progress (`Pending`, `InProgress`, or `Submitted`). Phase 07 never saves `"Overdue"` into that column during create or edit.

### 7. How is overdue status calculated instead of being stored?
`AcademicDeadlinesCalculator.ToAssignmentListItem` checks `!isSubmitted && dueDate.DayNumber < todayLocal.DayNumber`. This guarantees overdue flags update cleanly every day at midnight without altering the underlying `Pending` or `InProgress` status.

### 8. What happens when an overdue assignment is marked Submitted?
Checking `isSubmitted` **before** checking `daysDelta < 0` turns its calculated state immediately into `Submitted`, removes it from `Summary.OverdueCount`, and clears its overdue reminder alert.

### 9. Why are past due dates allowed when creating an assignment?
Students sometimes log missed homework or enter coursework assigned earlier in the semester; blocking past due dates would prevent recording legitimate overdue or submitted items.

### 10. How do you classify Due Today, Due Tomorrow, and Due Soon?
Using calendar day offset `daysDelta = dueDate.DayNumber - todayLocal.DayNumber`: `0` -> `"Due Today"`, `1` -> `"Due Tomorrow"`, `2..7` (`DueSoonThresholdDays = 7`) -> `"Due Soon · X days left"`.

### 11. How do you filter Pending assignments vs Overdue assignments?
Filtering `Pending` checks `!a.IsSubmitted && a.StoredStatus != AssignmentStatus.InProgress` (keeping overdue pending tasks visible under Pending), whereas filtering `Overdue` checks `a.IsOverdue` (`daysDelta < 0 && !a.IsSubmitted`).

### 12. How do you avoid timezone mismatches between UTC timestamps and local calendar dates?
`AcademicDeadlinesCalculator.NormalizeToLocalDate` converts any `DateTimeKind.Utc` timestamp `.ToLocalTime()` before extracting `DateOnly.FromDateTime`, and persisted due/exam dates store clean midnight `DateTime` values.

### 13. How do you calculate an exam countdown without storing an exam start time?
`daysUntil = examDate.DayNumber - todayLocal.DayNumber` produces `"Exam today"` (`0`), `"Exam tomorrow"` (`1`), `"Exam in X days"` (`> 1`), and `"Exam date passed"` (`< 0`) based honestly on calendar days alone.

### 14. What is the difference between Upcoming and Completed exams?
`IsUpcoming` means `examDate >= todayLocal` (`daysUntil >= 0`); `IsCompleted` means `examDate < todayLocal` (`daysUntil < 0`). Completed exams appear under historical exam dates and are excluded from Dashboard's `UpcomingExams`.

### 15. Why must CampusMate never label a completed past exam as Passed or Failed?
Having a past date proves only that the scheduled exam date elapsed—not the student's attendance, grade, or score. Assuming pass/fail would display false data.

### 16. How is `Course` related to `Assignment` and `Exam`?
Each relationship is **One-to-Many**: one `Course` has collections `Assignments` and `Exams`, linked via required foreign key `CourseId` with `DeleteBehavior.Restrict`.

### 17. What happens if someone tries to delete a Course that has Assignments or Exams?
`CourseService` checks related record counts (`GetRestrictedRelatedRecordCountAsync`), warns the user, and SQLite `DeleteBehavior.Restrict` blocks deletion so coursework is never orphaned. Conversely, deleting an Assignment or Exam deletes **only** that row.

### 18. Why did Phase 07 preserve `AssignmentStatus.Completed` and `ExamType.LabTest` in `DatabaseEnums.cs`?
Phase 04's `DatabaseTests` and existing databases may reference those enum members; keeping them alongside `Submitted`, `ClassTest`, and `Practical` maintains 100% backward compatibility without migrations.

### 19. What is `EF Core` and what is `CampusMateDbContext`?
EF Core is Microsoft's ORM translating LINQ C# queries into SQLite SQL. `CampusMateDbContext` holds the `DbSet<Assignment>` and `DbSet<Exam>` sets and applies `IEntityTypeConfiguration` rules.

### 20. Why use `IDbContextFactory<CampusMateDbContext>` instead of one shared DbContext?
Creating a short-lived context per async call prevents concurrent UI filter queries and ViewModels from colliding inside a single EF Core `ChangeTracker`.

### 21. What does `await context.SaveChangesAsync(ct)` do?
It inspects tracked entities (`Added`, `Modified`, `Deleted`), generates parameterized `INSERT`/`UPDATE`/`DELETE` SQL, runs it inside an atomic transaction, and returns after SQLite commits.

### 22. How does data binding work in `AssignmentsView.axaml` and `ExamsView.axaml`?
With `x:DataType="vm:AssignmentsViewModel"`, Avalonia binds UI properties (`TitleInput`, `FilteredAssignments`) and commands (`SaveAssignmentCommand`) directly to ViewModel members with compile-time checking.

### 23. How does MVVM keep business logic separated from XAML?
Views bind purely to ViewModels; validation lives in `AcademicValidators`, SQLite access lives in `AssignmentService`/`ExamService`, and date/countdown math lives in `AcademicDeadlinesCalculator`.

### 24. Why use `async` and `await` for all database operations?
Awaitable EF Core methods (`ToListAsync`, `AnyAsync`, `SaveChangesAsync`) keep SQLite disk I/O off Avalonia's UI thread so window interactions stay smooth.

### 25. How does Dashboard retrieve live Assignments, Exams, and Reminders?
`DashboardService.GetDashboardSnapshotAsync` executes single-pass `GetAssignmentOverviewAsync` and `GetExamOverviewAsync` calls, filters out submitted overdue exclusions and past exams, and builds `DeadlineReminders`.

### 26. How do you ensure Dashboard refreshes after editing an Assignment or Exam?
`DashboardViewModel` is registered as **Transient** in `ServiceRegistration.cs`, so returning to Dashboard creates a fresh instance whose constructor loads live SQLite data, plus there is an explicit Refresh button.

### 27. How do you prevent duplicate submissions or race conditions when typing filters?
`IsSaving` disables Submit commands during `await`, `_queryCts` cancels superseded search requests cleanly, and `OperationCanceledException` is caught safely without showing false error banners.

### 28. How do in-app deadline reminders work without mutating database state?
`BuildInAppReminders` projects urgent read-only `DeadlineAlertItem` objects purely in memory from loaded records; displaying a reminder never calls `SaveChangesAsync` or updates statuses.

### 29. How do you handle database errors safely without crashing the app?
Every service catches exceptions via `DatabaseErrorTranslator.Translate(...)`, logs technical diagnostics via `Trace.TraceError`, and surfaces friendly `DatabaseOperationException.UserMessage` text inside `FeedbackBanner`.

### 30. How do you verify data persists across application restarts?
In tests, writing through one `DbContext`, disposing it, opening a brand-new `DbContext` via `IDbContextFactory`, and querying `CountAsync` proves persistence inside the real SQLite `.db` file.

---

## Part B: 10 Practical Coding Questions

1. **Where do you change the "Due Soon" threshold from `7` days?** -> `AcademicDeadlinesCalculator.DueSoonThresholdDays`.
2. **Which helper updates only `Status` and `UpdatedAt` when clicking "Mark Submitted"?** -> `AssignmentService.UpdateAssignmentStatusAsync(id, AssignmentStatus.Submitted)`.
3. **Which Fluent API index speeds up course-wise exam date queries?** -> `builder.HasIndex(e => new { e.CourseId, e.ExamDate })` in `ExamConfiguration.cs`.
4. **How does `AssignmentForm` prevent selecting `Overdue` manually?** -> It exposes only 3 choice buttons (`Pending`, `In Progress`, `Submitted`) and `ValidateAssignment` rejects `AssignmentStatus.Overdue`.
5. **How do search queries run case-insensitively across related Course fields?** -> `.Include(a => a.Course)` + `EF.Functions.Like(a.Course.CourseCode, pattern)`.
6. **Which property toggles the inline Assignment Details card without extra navigation?** -> `AssignmentsViewModel.SelectedAssignmentDetail` & `IsDetailOpen`.
7. **Which method separates upcoming vs past exams without mutating records?** -> `AcademicDeadlinesCalculator.ToExamListItem` (`IsUpcoming = daysUntil >= 0`, `IsCompleted = daysUntil < 0`).
8. **How does `DeadlineAlertBanner` stay invisible when there are no urgent items?** -> `OnPropertyChanged` on `AlertsProperty` sets `IsVisible = Alerts is { Count: > 0 };`.
9. **Which command cancels typing filter queries when the user types another letter fast?** -> `_queryCts?.Cancel()` inside `TriggerQueryReload()`.
10. **How does `ExamsView` avoid hardcoding `"ClassTest"` without spaces?** -> `AcademicDeadlinesCalculator.FormatExamType(ExamType)` maps `ExamType.ClassTest => "Class Test"`.

---

## Part C: 10 Code Explanation Questions

1. **Explain `var daysDelta = dueDate.DayNumber - todayLocal.DayNumber;`:** Computes signed calendar-day difference cleanly (`< 0` past due, `0` today, `1` tomorrow) unaffected by clock hours.
2. **Explain `if (isSubmitted) { ... } else if (daysDelta < 0) { ... }`:** Ensures submission status overrides elapsed due dates so submitted work is never reported overdue.
3. **Explain `normalized.DueDate.ToDateTime(TimeOnly.MinValue)`:** Standardizes saved due/exam dates to midnight calendar values rather than storing random clock timestamps.
4. **Explain `Where(a => !a.IsSubmitted && a.StoredStatus != AssignmentStatus.InProgress)`:** Groups both `Pending` and legacy unsubmitted non-in-progress items cleanly for Pending summary & filter.
5. **Explain `SortExams` `NearestFirst` lambda `OrderBy(e => e.IsCompleted).ThenBy(e => e.IsCompleted ? -e.ExamDate.DayNumber : e.ExamDate.DayNumber)`:** Lists nearest upcoming exams ascending (`+0`, `+1`, `+3`...) before listing completed past exams most-recent-first!
6. **Explain `CourseOptions.FirstOrDefault(o => o.Value == item.CourseId)` in `BeginEditAssignment`:** Rebinds the ComboBox `SelectedItem` to the matching `SelectionOption<int>` instance so edit forms prefill accurately.
7. **Explain `_queryCts?.Cancel(); _queryCts?.Dispose();`:** Prevents older slower SQLite queries from overwriting newer keystroke search results.
8. **Explain `DataContext="{Binding SelectedAssignmentDetail}"` placed on the inner `<StackPanel>` instead of `<Border>`:** Keeps `IsVisible="{Binding IsDetailOpen}"` evaluated against parent `AssignmentsViewModel` under Avalonia compiled bindings.
9. **Explain `GetAssignmentOverviewAsync` returning `(Summary, AllItems)`:** Gives Dashboard and ViewModel both aggregated summary KPIs and item lists from a single SQLite query.
10. **Explain `ApplyFieldErrors(errors)` when validation fails:** Sets inline red messages on invalid `FormField`s while leaving user-typed `TitleInput`, `DescriptionInput`, and pickers untouched.

---

## Part D: 8 Debugging Scenarios

| # | Symptom / Bug | Root Cause | Solution Applied |
|---|---|---|---|
| 1 | `AVLN2000: Unable to resolve 'IsDetailOpen' on 'AssignmentListItem'` | `DataContext="{Binding SelectedAssignmentDetail}"` placed on outer `<Border>` before inner `x:DataType` | Kept `<Border IsVisible="{Binding IsDetailOpen}">` bound to ViewModel and moved `DataContext` onto child `<StackPanel>` |
| 2 | `"Sort: Due Da..."` and `"All Exam Typ..."` clipped on `AssignmentsView` / `ExamsView` | 6 controls packed into 1 single horizontal `Grid` row | Split discovery bar cleanly into Row 1 (Search + Sort + Clear) and Row 2 (3 equal filter `ComboBox`es) |
| 3 | Submitted assignment from 3 days ago counted as `Overdue` | Checking `DueDate < today` before checking `Status == Submitted` | Always check `if (isSubmitted)` first in `AcademicDeadlinesCalculator` |
| 4 | UTC timestamp at 22:00 shifts local calendar date forward by 1 day in UTC+6 | Comparing `DateTime.UtcNow.Date` directly to local `CalendarDatePicker` dates | Added `NormalizeToLocalDate(DateTime)` helper across all deadline and countdown math |
| 5 | Existing test `ThemeAndDashboardTests` failed asserting `SummaryMetrics.Count == 4` | Phase 07 expanded Dashboard from 4 to 6 live KPI cards (adding Assignments & Exams) | Updated `ThemeAndDashboardTests` intentionally to verify all 6 KPIs and live Assignment/Exam aggregations |
| 6 | Fast typing in search box causes old result list to flash over new search | Uncancelled parallel filter tasks resolving out of order | Added per-page `_queryCts` cancellation tokens and caught `OperationCanceledException` silently |
| 7 | Priority/Status buttons showed no active color on Low or InProgress | `AppStyles.axaml` had `.active-success/warning/danger` but lacked `.active-primary` | Added `Button.cm-choice-btn.active-primary` using `PrimarySoftBrush` & `PrimaryBrush` |
| 8 | Deleting an Assignment or Exam throws SQLite error or removes Course | Missing confirmation or inverse cascade configuration | Verified `DeleteBehavior.Restrict` on parent FK so deleting child rows only removes the Assignment/Exam cleanly |
