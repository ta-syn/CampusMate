# 06 — University Viva Questions & Debugging Scenarios (Routine, Attendance & Dashboard)

বিশ্ববিদ্যালয়ের **Viva / Defense**-এর জন্য **৩০টি Core Viva প্রশ্নোত্তর**, **১০টি Practical Coding Questions**, **১০টি Code Explanation Questions** এবং **৮টি Debugging Scenarios** CampusMate-এর প্রকৃত কোড অনুযায়ী **English + বাংলা**-তে সাজানো হয়েছে।

---

## Part A: 30 Viva Questions & Answers

### 1. What is Class Routine Management in CampusMate?
- **English:** It allows students to create, view, edit, and delete recurring weekly lecture/lab schedules linked to enrolled `Courses`, organized Saturday–Friday with Today tracking and time-conflict detection.
- **বাংলা:** শিক্ষার্থীর সপ্তাহের প্রতিদিনের ক্লাসের সময়, কোর্স ও রুম SQLite-এ সংরক্ষণ ও সংঘর্ষমুক্তভাবে দেখানোর মডিউল।

### 2. How is a weekly class schedule stored in SQLite?
- **English:** As rows in the `ClassSchedules` table referencing `Courses.Id` via `CourseId` (`DeleteBehavior.Restrict`), `DayOfWeek` stored as text (`"Monday"`), `StartTime`/`EndTime` as ISO `TimeOnly` strings, and `Room` (max 80 chars).
- **বাংলা:** `ClassSchedules` টেবিলে `CourseId` FK, টেক্সট `DayOfWeek`, `TimeOnly` (`StartTime`/`EndTime`) এবং `Room` হিসেবে থাকে।

### 3. Why did you choose `TimeOnly` and `DayOfWeek` instead of storing strings or `DateTime` for routines?
- **English:** Weekly routines repeat regardless of calendar dates. `DateTime` introduces misleading dummy dates and timezone offsets, while `TimeOnly` and `DayOfWeek` provide type-safe chronological comparison (`EndTime > StartTime`).
- **বাংলা:** সাপ্তাহিক রুটিনে তারিখের দরকার নেই; `DateTime` নিলে অপ্রয়োজনীয় তারিখ ও timezone সমস্যা হতো, তাই `TimeOnly` ও `DayOfWeek` নেওয়া হয়েছে।

### 4. How do you detect schedule conflicts?
- **English:** `ClassRoutineService.EnsureNoOverlapAsync` queries all persisted schedules in SQLite for the target `DayOfWeek` (excluding the schedule ID currently being edited) and checks `AttendanceCalculator.HasTimeOverlap`.
- **বাংলা:** একই সপ্তাহের দিনে সংরক্ষিত অন্য সব শিডিউল DB থেকে এনে সময়ের ব্যাপ্তি মিলিয়ে দেখা হয়।

### 5. Explain the exact overlap formula `newStart < existingEnd && newEnd > existingStart`.
- **English:** Two half-open intervals overlap if the new slot starts strictly before the existing one finishes AND finishes strictly after the existing one starts. Because `<` and `>` are strict, back-to-back classes (`10:30` end, `10:30` start) are properly permitted.
- **বাংলা:** ১ম ক্লাস শেষ হওয়ার আগেই ২য় ক্লাস শুরু হলে ও ২য় ক্লাস শেষ হওয়ার আগেই ১ম ক্লাস শুরু হয়ে থাকলে সংঘর্ষ হয়; ঠিক `10:30` থেকে `10:30` হলে সংঘর্ষ হয় না।

### 6. Why must conflict detection check persisted database records, not just UI filtered items?
- **English:** UI filters or unrefreshed collections might hide slots; querying `context.ClassSchedules` directly guarantees consistency across the entire saved timetable.
- **বাংলা:** UI-তে কিছু ফিল্টার করা থাকলে ভুল হতে পারে; তাই সবসময় SQLite ডাটাবেসে থাকা আসল রেকর্ডের সাথে মিলিয়ে দেখা হয়।

### 7. What happens when editing an existing schedule? Why pass `excludeScheduleId`?
- **English:** Without excluding the record's own `Id`, shifting a class from `09:00–10:30` to `09:00–10:15` would falsely report a conflict against its own old time slot.
- **বাংলা:** নিজের পুরোনো সময়ের সাথেই যেন সংঘর্ষ দেখিয়ে আটকে না দেয় সেজন্য নিজের `Id` বাদ দিয়ে চেক করা হয়।

### 8. How does CampusMate organize the weekly timetable and Today's classes?
- **English:** `GetWeeklyRoutineAsync` builds 7 `WeekdayScheduleGroup` entries (`Saturday` to `Friday`), marking empty days cleanly and sorting each day's slots by `StartTime`. `GetTodaysSchedulesAsync` inspects `DateTime.Now.DayOfWeek` dynamically.
- **বাংলা:** `Saturday–Friday` সাত দিনের গ্রুপ করে প্রতিটি দিনে `StartTime` অনুযায়ী সাজায় এবং `DateTime.Now` থেকে আজকের ক্লাস বের করে।

### 9. How does CampusMate classify today's classes as Running, Upcoming, or Completed?
- **English:** `AttendanceCalculator.ClassifyTodayStatus` compares `TimeOnly.FromDateTime(now)` strictly against each slot's `StartTime` and `EndTime`: `< StartTime` is `Upcoming`, `>= StartTime && < EndTime` is `InProgress`, and `>= EndTime` is `Completed`.
- **বাংলা:** ঘড়ির আসল সময়ের সাথে তুলনা করে `Upcoming`, `InProgress`, বা `Completed` নির্ধারণ করা হয় — কোনো মিথ্যা "Running" ব্যাজ দেখানো হয় না।

### 10. Does deleting a class schedule delete its Course?
- **English:** No. Deleting a schedule calls `DeleteScheduleAsync` which removes only that `ClassSchedule` row after `ConfirmationDialog`, leaving the parent `Course` and all other modules intact.
- **বাংলা:** না, কেবল রুটিনের ওই নির্দিষ্ট সারিটি মুছে যায়, মূল কোর্স অক্ষত থাকে।

### 11. What is Attendance Management in Phase 06?
- **English:** It enables logging daily `Present`, `Absent`, or `Late` attendance per `Course` and `DateOnly`, editing/deleting entries safely, filtering history, and calculating course-wise and overall attendance percentages.
- **বাংলা:** প্রতি কোর্সের প্রতিদিনের হাজিরা লগ, এডিট, ডিলিট ও শতকরা হিসাব রাখার মডিউল।

### 12. Why use `AttendanceStatus` enum (`Present`, `Absent`, `Late`) instead of free text?
- **English:** Enums enforce compile-time safety, prevent typos like `"Presnt"`, and serialize cleanly as readable `TEXT` in SQLite via Fluent API `.HasConversion<string>()`.
- **বাংলা:** টাইপ-সেফটি ও বানান ভুল রোধ করে এবং ডাটাবেসে `"Present"`/`"Late"` হিসেবে পড়ার উপযোগী থাকে।

### 13. Why did Phase 04 keep `Excused` in `DatabaseEnums.cs` while Phase 06 exposes `Present`, `Absent`, `Late`?
- **English:** Keeping `Excused` avoids an unnecessary breaking migration on `InitialCreate` while Phase 06 forms, validation (`AcademicValidators.ValidateAttendance`), and calculations strictly follow the `Present / Absent / Late` policy.
- **বাংলা:** অকারণ মাইগ্রেশন এড়াতে Phase 04-এর enum অক্ষত রেখে Phase 06-এ `Present`, `Absent`, `Late` চালু করা হয়েছে।

### 14. How do you prevent duplicate attendance entries for the same Course and Date?
- **English:** Three layers protect against duplicates: SQLite unique index `IX_Attendances_CourseId_ClassDate`, `AttendanceService.CreateAttendanceAsync` throwing `DatabaseErrorKind.DuplicateRecord`, and `AttendanceViewModel` auto-detecting existing `(Course, Date)` entries and switching into Update Mode.
- **বাংলা:** ডাটাবেসে Composite Unique Index, সার্ভিসে ডুপ্লিকেট চেক ও ViewModel-এ স্বয়ংক্রিয় Update Mode দিয়ে ডুপ্লিকেট সম্পূর্ণ রোধ করা হয়েছে।

### 15. What happens if the student double-clicks Save when marking new attendance?
- **English:** `IsSaving` immediately blocks re-entry (`CanExecute = false`), and once the first save succeeds, `_editingAttendanceId` switches to the new record's ID so subsequent saves update rather than duplicate.
- **বাংলা:** `IsSaving` ডাবল-ক্লিক আটকায়, আর প্রথম সেভের পরই ফর্মটি Update মোডে চলে যায়।

### 16. How is per-course attendance percentage calculated?
- **English:** `(PresentCount / (PresentCount + AbsentCount + LateCount)) * 100` rounded to 2 decimal places (`"0.##%"`), computed dynamically from `Attendances` via `AttendanceCalculator.CalculateCourseSummary`.
- **বাংলা:** মোট রেকর্ড `(Present + Absent + Late)` দিয়ে `Present`-কে ভাগ করে ১০০ দিয়ে গুণ করা হয়।

### 17. Why are `Absent` and `Late` both included in the denominator?
- **English:** Every recorded session happened in the semester; `Absent` and `Late` count toward total conducted sessions so they accurately lower the strict `Present` attendance rate unless an explicit policy changes it.
- **বাংলা:** অনুষ্ঠিত হওয়া সব ক্লাসই মোট ক্লাস (হর) হিসেবে গণনা করতে `Absent` ও `Late` নিচে যোগ হয়।

### 18. Why shouldn't overall attendance just average the individual course percentages?
- **English:** Simple averaging treats a 2-class course equally with a 20-class course. Weighted calculation `(TotalPresent / TotalRecorded) * 100` reflects every recorded class fairly (e.g., `9/10` + `1/2` = `10/12` = `83.33%`, not `70%`).
- **বাংলা:** ক্লাস সংখ্যা আলাদা হলে সরল গড় ভুল উত্তর দেয়; Weighted সূত্র প্রতিটি সেশনকে সমান গুরুত্ব দিয়ে সঠিক হার `83.33%` দেয়।

### 19. How does CampusMate prevent division by zero when zero attendance records exist?
- **English:** `AttendanceCalculator.CalculatePercentage` returns `null` if `total <= 0`, and `FormatPercentage` renders `"N/A"` gracefully.
- **বাংলা:** `total <= 0` হলে আগেই `null` রিটার্ন করে `"N/A"` দেখানো হয়।

### 20. Why don't we store Attendance Percentage as a column in `Courses`?
- **English:** Percentage is derived data; storing it separately risks stale/corrupted percentages whenever an entry is edited or deleted. Computing it from `Attendances` maintains a single source of truth.
- **বাংলা:** রেকর্ড এডিট বা ডিলিট হলে কলামের মান পুরোনো হয়ে যাওয়ার ঝুঁকি থাকে; প্রতিবার রেকর্ড থেকে হিসাব করাই সঠিক নিয়ম।

### 21. How does `DashboardViewModel` load live data without breaking MVVM?
- **English:** `DashboardViewModel` injects `IDashboardService`, whose `GetDashboardSnapshotAsync()` aggregates real SQLite summaries from `IStudentService`, `ICourseService`, `IClassRoutineService`, and `IAttendanceService`. Views only bind to observable properties.
- **বাংলা:** `DashboardViewModel` সরাসরি `IDashboardService`-কে ডাকে, View-তে কোনো SQL বা লজিক নেই।

### 22. How does the Dashboard reflect newly added classes or attendance immediately?
- **English:** Because `DashboardViewModel` is registered as `Transient` in DI, navigating back to Dashboard creates a fresh ViewModel calling `LoadDashboardAsync()`, and users can also click `Refresh Dashboard`.
- **বাংলা:** ড্যাশবোর্ডে ঢুকলেই Transient ViewModel নতুন করে SQLite থেকে সব তথ্য লোড করে ও `Refresh` বাটনও আছে।

### 23. Explain how `Course`, `ClassSchedule`, and `Attendance` relate in EF Core.
- **English:** `Course` is the parent (`1:N`) with navigation collections `ClassSchedules` and `Attendances`, each configuring required foreign key `CourseId` and `DeleteBehavior.Restrict`.
- **বাংলা:** একটি `Course`-এর অধীনে বহু `ClassSchedule` ও `Attendance` থাকে এবং কোর্স ডিলিটের ক্ষেত্রে `Restrict` নিয়ম কার্যকর থাকে।

### 24. How do `ScheduleCard` and `DashboardView` retrieve `CourseCode` and `CourseName` without duplicating them?
- **English:** Both `ClassRoutineService` and `AttendanceService` use `.Include(x => x.Course)` in EF Core, joining `Courses` cleanly when projecting `ClassScheduleItem` and `AttendanceHistoryItem`.
- **বাংলা:** `.Include(x => x.Course)` ব্যবহার করে SQL `JOIN`-এর মাধ্যমে কোর্সের নাম ও কোড আনা হয়।

### 25. Why use `async` and `await` in all Routine, Attendance, and Dashboard queries?
- **English:** Keeps Avalonia's UI thread responsive while SQLite disk I/O runs asynchronously.
- **বাংলা:** SQLite I/O-র সময় UI যেন আটকে না যায় সেজন্য async/await ব্যবহৃত হয়েছে।

### 26. Explain `AttendanceViewModel`'s `_suppressAutoLookup` flag.
- **English:** Normally changing `SelectedFormCourse` or `ClassDateInput` queries DB to detect existing records. When clicking `Edit` on a history row, `_suppressAutoLookup = true` lets `BeginEditHistory` set Course, Date, Status, and Remarks atomically without triggering overlapping lookups.
- **বাংলা:** History থেকে Edit চাপার সময় যেন একই সাথে auto-lookup চলে ডাটা উল্টোপাল্টা না করে সেজন্য এই গার্ড ফ্ল্যাগ রাখা হয়েছে।

### 27. How does Attendance history search & filtering work?
- **English:** `AttendanceService.GetAttendanceHistoryAsync` dynamically composes `.Where(...)` clauses for Course, `AttendanceStatusFilter`, `DateOnly?`, and `EF.Functions.Like` search across CourseCode, CourseName, and Remarks, sorted newest-first or oldest-first.
- **বাংলা:** একাধিক optional ফিল্টার একসাথে LINQ-এ জুড়ে সরাসরি SQLite-এ চালানো হয়।

### 28. Why did you place `AvaloniaUiStateCollection` in `CampusMate.Tests`?
- **English:** XUnit runs test classes in parallel by default; serializing only tests that construct `ThemeService` sharing the process-global `Application.Current.RequestedThemeVariant` eliminates flaky cross-thread theme race conditions while keeping DB tests parallel.
- **বাংলা:** গ্লোবাল `Application.Current` থিম শেয়ার করা টেস্টগুলো সমান্তরালে চলে যেন পরস্পরের থিম বদলে না দেয় সেজন্য collection serialization দেওয়া হয়েছে।

### 29. How does `ThemeService.SetTheme` stay safe if constructed off the UI thread?
- **English:** It checks `Dispatcher.UIThread.CheckAccess()` and dispatches via `Dispatcher.UIThread.Post` when needed instead of throwing `VerifyAccess()`.
- **বাংলা:** UI থ্রেডে না থাকলে `Dispatcher.UIThread.Post` দিয়ে নিরাপদে থিম আপডেট পাঠায়।

### 30. Is Phase 06 ready for Phase 07 (Assignments & Exams)? Why?
- **English:** Yes. All Courses, Weekly Schedules, and Attendance integrations are verified in SQLite with `51/51` passing tests, and `Assignments`/`Exams` tables from Phase 04 already connect to `Courses` via `DeleteBehavior.Restrict`.
- **বাংলা:** হ্যাঁ — প্রোফাইল, কোর্স, রুটিন, হাজিরা ও লাইভ ড্যাশবোর্ড সম্পূর্ণ ও পরীক্ষিত; Phase 07-এ সরাসরি `Assignments` ও `Exams` যুক্ত করা যাবে।

---

## Part B: 10 Practical Coding Questions (ব্যবহারিক কোডিং — English + বাংলা)

1. **Where do you change the `80%` attendance warning threshold?** -> `AttendanceCalculator.MinimumSafeAttendanceThreshold`. *(বাংলা: কনস্ট্যান্ট বদলেই সতর্কতা সীমা বদলানো যায়।)*
2. **Which method checks time conflicts in `ClassRoutineService`?** -> `FindConflictsAsync` & `EnsureNoOverlapAsync`. *(বাংলা: রুটিন সেভের আগে সময় সংঘর্ষ যাচাই করে।)*
3. **Which Fluent API constraint enforces `"EndTime" > "StartTime"` in SQLite?** -> `CK_ClassSchedules_TimeOrder` in `ClassScheduleConfiguration.cs`. *(বাংলা: শুরুর আগে শেষ সময় সেভ হওয়া ডাটাবেস পর্যায়েই আটকায়।)*
4. **How do you make Monday appear third after Saturday & Sunday in CampusMate?** -> Order using index in `AttendanceCalculator.UniversityWeekOrder`. *(বাংলা: শনিবার থেকে শুক্রবারের ক্রমে সাজায়।)*
5. **How does `AttendanceForm` mark which status (`Present`/`Absent`/`Late`) is selected?** -> `IsPresentSelected`, `IsAbsentSelected`, `IsLateSelected` binding `Classes.active-*`. *(বাংলা: সিলেক্টেড অবস্থা অনুযায়ী রঙ ও বর্ডার বদলায়।)*
6. **How do you query only today's schedules for a deterministic test time?** -> `await routineService.GetTodaysSchedulesAsync(simulatedDateTime, ct)`. *(বাংলা: টেস্টে নির্দিষ্ট সময় পাঠিয়ে আজকের ক্লাস পাওয়া যায়।)*
7. **Which index stops duplicate `(CourseId, ClassDate)` at SQLite level?** -> `IX_Attendances_CourseId_ClassDate`. *(বাংলা: এক কোর্সের এক দিনে দুইবার হাজিরা ঠেকায়।)*
8. **How do you clear active filters in `AttendanceViewModel`?** -> `ClearHistoryFiltersCommand` (`ClearHistoryFilters()`). *(বাংলা: সব ইতিহাস ফিল্টার এক ক্লিকে রিসেট করে।)*
9. **Which property in `WeekdayScheduleGroup` hides the schedule list when a day has no classes?** -> `HasClasses` / `IsEmptyDay`. *(বাংলা: ফাঁকা দিনের ক্লাস তালিকা লুকিয়ে "No class" দেখায়।)*
10. **Which service populates `DashboardViewModel.SummaryMetrics`?** -> `IDashboardService` (`DashboardService.GetDashboardSnapshotAsync`). *(বাংলা: সব SQLite সারাংশ সংগ্রহ করে ড্যাশবোর্ডে দেয়।)*

---

## Part C: 10 Code Explanation Questions (কোড ব্যাখ্যা — English + বাংলা)

1. **Explain `newStart < existingEnd && newEnd > existingStart`:** Checks whether two intervals overlap strictly without treating adjacent edge `10:30 == 10:30` as a conflict. *(বাংলা: ঠিক পরের মিনিটে পরের ক্লাস শুরু হতে বাধা না দিয়ে প্রকৃত ওভারল্যাপ ধরে।)*
2. **Explain `TimeOnly.FromDateTime(now)`:** Extracts pure wall-clock time (`HH:mm:ss`) from local `DateTime.Now` to classify today's running vs finished classes. *(বাংলা: তারিখ ছাড়া শুধু ঘড়ির সময় দিয়ে চলমান ক্লাস যাচাই করে।)*
3. **Explain `recordsByCourse = allRecords.GroupBy(a => a.CourseId).ToDictionary(...)`:** Groups all attendance logs into course buckets in memory with one DB query instead of N+1 queries per course. *(বাংলা: লুপে বারবার SQL না চালিয়ে একবারে এনে কোর্স অনুযায়ী ভাগ করে।)*
4. **Explain `Math.Round((double)presentCount / total * 100.0, 2)`:** Casts integer numerator to `double` before division (avoiding truncation like `7 / 10 == 0`!) and rounds cleanly to 2 decimals. *(বাংলা: পূর্ণসংখ্যা ভাগের শূন্য হয়ে যাওয়া আটকে দশমিক শতাংশ দেয়।)*
5. **Explain `ToString("0.##", CultureInfo.InvariantCulture)`:** Formats `70.0` as `"70"` and `83.33` as `"83.33"` consistently regardless of OS locale. *(বাংলা: যেকোনো দেশে দশমিক বিন্দু একরকম রাখে।)*
6. **Explain `.Include(cs => cs.Course)`:** Generates SQL `JOIN` with `Courses` so `Course.CourseCode` and `CourseName` load eagerly cleanly. *(বাংলা: আলাদা কুয়েরি ছাড়াই কোর্সের কোড ও নাম নিয়ে আসে।)*
7. **Explain `MultiBinding StringFormat="{}{0} Present · {1} Absent..."`:** Combines 4 separate integer bindings natively in XAML without extra model bloat. *(বাংলা: C#-এ বাড়তি প্রোপার্টি না বানিয়ে XAML-এই সংখ্যাগুলো সুন্দরভাবে জুড়ে দেয়।)*
8. **Explain `NormalizeMinutePrecision` in `AcademicValidators.Common.cs`:** Strips stray seconds/milliseconds from `TimePicker` values so `StartTime`/`EndTime` stay clean minute-aligned `TimeOnly`. *(বাংলা: সেকেন্ড/মিলিসেকেন্ড বাদ দিয়ে নিখুঁত মিনিটে সময় রাখে।)*
9. **Explain `var existing = await context.ClassSchedules.FirstOrDefaultAsync(...)` (no `AsNoTracking`):** Attaches entity to ChangeTracker so EF Core updates modified columns on `SaveChangesAsync()`. *(বাংলা: পরিবর্তনের হিসাব রাখতে এখানে ট্র্যাকিং চালু রাখা হয়।)*
10. **Explain `[Collection("AvaloniaUiState")]`:** Prevents two UI tests from toggling `Application.Current.RequestedThemeVariant` simultaneously on parallel worker threads. *(বাংলা: থিম-নির্ভর টেস্টের সমান্তরাল সংঘর্ষ থামায়।)*

---

## Part D: 8 Debugging Scenarios (ডিবাগিং কেস — English + বাংলা)

| # | Bug / Symptom (সমস্যা) | Root Cause | Solution Applied (সমাধান — EN + বাংলা) |
|---|---|---|---|
| 1 | `"Database Management Systems"` overlaps `"11:00 AM – 12:30 PM"` or `"50%"` on Dashboard | Horizontal `<StackPanel>` gave inner `TextBlock` infinite width | `<Grid ColumnDefinitions="Auto,*">` + `TextWrapping="Wrap"` *(লম্বা কোর্স নাম র‍্যাপ হয়)* |
| 2 | `HeadlessUiRenderTests` fails expecting `Light` while `ThemeAndDashboardTests` sets `Dark` | Parallel test threads mutated shared `Application.Current.RequestedThemeVariant` | `[Collection("AvaloniaUiState")]` (`DisableParallelization = true`) *(থিম টেস্ট এক এক করে চলে)* |
| 3 | `ScheduleUpdate` conflicts with itself when changing room | Conflict query checked edited row's own `Id` | Pass `excludeScheduleId: id` (`cs.Id != id`) *(নিজের পুরোনো সময় বাদ দেয়)* |
| 4 | Attendance prints `0%` for `7 Present / 10 Total` | Integer division `7 / 10 == 0` | Cast numerator `(double)presentCount / total` *(দশমিক ভাগ নিশ্চিত)* |
| 5 | Double-clicking Save tries to insert duplicate `(Course, ClassDate)` | Missing guard / switch after first save | `IsSaving` locks button + save enters `Update Mode` *(ডুপ্লিকেট এন্ট্রি রোধ)* |
| 6 | Dividing by zero crashes on new course with `0` attendance | Computing `present / 0` directly | Guard `if (total <= 0) return null;` -> `"N/A"` *(শূন্যে ক্র্যাশ না করে `N/A`)* |
| 7 | Avalonia warning `AVLN5001: 'CalendarDatePicker.Watermark' is obsolete` | Avalonia 12 renamed property to `PlaceholderText` | Replaced with `PlaceholderText="Filter date"` -> `0` warnings *(ওয়ার্নিং দূর হয়)* |
| 8 | Calling `ThemeService` off UI thread throws `Dispatcher.VerifyAccess()` | `Application.Current` belongs to UI thread only | `Dispatcher.UIThread.CheckAccess()` + `Dispatcher.UIThread.Post` *(নিরাপদ থ্রেড সুইচিং)* |
