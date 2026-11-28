# 08 — University Viva Bank (`Notes & Study Planner` — English + বাংলা)

> **Phase 08 সম্পূর্ণ ভাইভা প্রস্তুতি ব্যাংক (English + সহজ বাংলা)**  
> **36 Core Viva Q&As + 12 Practical Coding Questions + 10 Code Explanations + 8 Debugging Scenarios** strictly verified against CampusMate source files!

---

## Part A: 36 Viva Questions & Answers (বাংলা ব্যাখ্যাসহ ৩৬টি মূল প্রশ্ন)

### 1. What two productivity modules launched in Phase 08?
**Notes Management** (`INoteService` / `NotesViewModel`) and **Study Planner** (`IStudyPlannerService` / `StudyPlannerViewModel`), integrated into SQLite & the 8-KPI Dashboard. *(বাংলা: নোটস ম্যানেজমেন্ট ও স্টাডি প্ল্যানার—উভয়ই SQLite ডাটাবেস ও ড্যাশবোর্ডে যুক্ত।)*

### 2. Why did Phase 08 add migration `AddNotePinning` instead of calling `EnsureCreated` or wiping DB?
`EnsureCreated` ignores existing SQLite files. Migration `20261128164359_AddNotePinning` additively inserts `Notes.IsPinned` (`DEFAULT 0`), keeping all Phase 04–07 user records safe! *(বাংলা: পুরোনো ডাটা না মুছে টেবিলে নতুন `IsPinned` কলাম যোগ করতে মাইগ্রেশন ব্যবহৃত হয়।)*

### 3. How does `Note.CourseId` differ from `Assignment.CourseId`?
`Assignment.CourseId` is required (`int`, `Restrict`), whereas `Note.CourseId` is nullable (`int?`, `SetNull`) allowing standalone personal notes cleanly. *(বাংলা: নোট কোর্স ছাড়াও রাখা যায় তাই নালযোগ্য (`int?`)।)*

### 4. What happens to linked Notes when an empty Course is deleted?
SQLite invokes `DeleteBehavior.SetNull` ([NoteConfiguration.cs](../../CampusMate/Data/Configurations/NoteConfiguration.cs)), setting `Notes.CourseId = NULL` so notes persist safely as `Independent Notes`. *(বাংলা: নোট ডিলিট না হয়ে স্বাধীন নোট হিসেবে বেঁচে থাকে।)*

### 5. What happens to a Course when a Note is deleted?
Only that `Note` row is removed; the parent `Course` stays completely intact. *(বাংলা: শুধু নোটটিই মোছে, মূল কোর্সে কোনো প্রভাব পড়ে না।)*

### 6. How does `INoteService.GetNotesAsync` distinguish All vs Independent vs Course Notes?
Via `int? courseFilter`: `null` = All Notes, `0` = Independent (`CourseId == null`), `> 0` = that specific `CourseId`. *(বাংলা: নাল, শূন্য ও ধনাত্মক সংখ্যা দিয়ে তিন মোড আলাদা করা হয়।)*

### 7. Why can `0` safely act as sentinel for Independent Notes?
SQLite keys start at `1` and `AcademicValidators` blocks `CourseId <= 0`, so zero real Courses can hold `Id == 0`. *(বাংলা: আসল কোর্সের আইডি কখনো `0` হতে পারে না।)*

### 8. Does Note pinning survive restarting CampusMate?
Yes — persisted in SQLite `Notes.IsPinned` (indexed via `IX_Notes_IsPinned_UpdatedAt`) through `SetNotePinnedAsync`. *(বাংলা: হ্যাঁ, ডাটাবেসে সেভ থাকে বলে রিস্টার্টেও পিন টিকে থাকে।)*

### 9. How does CampusMate handle formatting inside Note content honestly?
Clean UTF-8 plain text supporting Markdown headings/bullets (`# Heading`, `- Bullet`) inside `TextBox` without pretending to ship a fake HTML toolbar. *(বাংলা: সৎ প্লেইন-টেক্সট এডিটর যেখানে সাধারণ `#` বা `-` দিয়ে সুন্দর নোট লেখা যায়।)*

### 10. Why invoke `TrimEnd()` instead of `Trim()` on Note text?
Students write indented sub-bullets (`  - Subpoint`). `Trim()` wipes leading indentation on line 1, while `TrimEnd()` keeps leading spaces cleanly! *(বাংলা: বুলেট লিস্টের শুরুতে থাকা ইনডেন্টেশন অক্ষত রাখতে `.TrimEnd()` ব্যবহৃত হয়।)*

### 11. Why check `content.Any(char.IsLetterOrDigit)` in `AcademicValidators`?
Rejects blank whitespace and punctuation-only dividers like `"---..."` before saving to SQLite. *(বাংলা: শুধু দাগ বা চিহ্ন দিয়ে অর্থহীন নোট সেভ হওয়া আটকায়।)*

### 12. How does `NotesViewModel` protect unsaved edits?
Snapshots `_originalTitle`, `_originalContent`, `_originalCourseId`, and `_originalIsPinned`, exposes `HasUnsavedChanges`, and asks confirmation cleanly holding `_pendingDiscardAction`. *(বাংলা: সেভ না করে পেজ বদলাতে গেলে সতর্কবার্তা দেখিয়ে নোট হারানো রোধ করে।)*

### 13. Which 4 fields are searched by Notes search?
`Title`, `Content`, `Course.CourseCode`, and `Course.CourseName` via `EF.Functions.Like`. *(বাংলা: টাইটেল, লেখা, কোর্স কোড এবং কোর্সের নাম—চারটিতেই সার্চ হয়।)*

### 14. Why sort `TitleAsc` / `TitleDesc` using `StringComparer.OrdinalIgnoreCase`?
SQLite's binary collation puts `'Z'` before `'a'`; `.NET` `OrdinalIgnoreCase` ensures natural dictionary order! *(বাংলা: বড় ও ছোট হাতের অক্ষর নির্বিশেষে স্বাভাবিক A–Z ক্রম বজায় রাখতে।)*

### 15. Why render an inline Note Reader drawer rather than a popup window?
Displays full note text cleanly while retaining active search/filter selections inside the same window. *(বাংলা: বাড়তি পপ-আপ উইন্ডো না খুলে একই জায়গায় পরিষ্কার রিডিং অভিজ্ঞতা দেয়।)*

### 16. What happens if a Note changes while open inside the Reader?
`SaveNoteAsync` & `TogglePinAsync` reload `SelectedNoteReader` by ID so text and `Pinned` state remain synchronized immediately. *(বাংলা: পিন বা এডিট করলে রিডারের লেখাও সাথে সাথে আপডেট হয়।)*

### 17. What properties make up `StudyTask`?
`Id`, `Title` (160), `Description?` (1000), nullable `DueDate?`, `Priority` (`TaskPriority`), `IsCompleted`, `CreatedAt`, `UpdatedAt`. *(বাংলা: শিরোনাম, বিবরণ, ঐচ্ছিক তারিখ, অগ্রাধিকার, অবস্থা এবং সময়স্ট্যাম্প।)*

### 18. Why make `StudyTask.DueDate` nullable?
Ongoing habits/goals (*"Organize Lab Git Repo"*) don't require forced deadlines. *(বাংলা: নির্ধারিত তারিখ ছাড়াই যেকোনো পড়ার লক্ষ্য তালিকাভুক্ত করতে।)*

### 19. Can a task with `DueDate == null` ever become Overdue?
No — `ClassifyStudyTaskStatus` requires `dueDate.HasValue && dueDate < todayLocal && !isCompleted`. *(বাংলা: তারিখহীন কাজ কখনোই Overdue লাল ব্যাজ দেখায় না।)*

### 20. Why avoid storing `"Overdue"` strings inside SQLite `StudyTasks`?
Midnight changes expiration status automatically without user interaction; live evaluation prevents stale DB status values. *(বাংলা: প্রতিদিন তারিখ বদলালেও ডাটাবেস আপডেট না করেই পর্দায় সঠিক অবস্থা দেখায়।)*

### 21. What happens when an Overdue task is clicked Complete?
`ClassifyStudyTaskStatus` checks `if (isCompleted)` first, converting it immediately to green `Completed` and recalculating `CompletionPercentage`. *(বাংলা: সাথে সাথে সবুজ Completed হয়ে প্রগ্রেস বার বেড়ে যায়।)*

### 22. What if a finished past-due task is Reopened?
Flipping `IsCompleted = false` automatically reclassifies it back to `Overdue` on read without corrupting `DueDate`. *(বাংলা: তারিখ মেয়াদোত্তীর্ণ থাকলে আবার খোলার পর স্বয়ংক্রিয়ভাবে লাল Overdue হয়ে যায়।)*

### 23. Explain Daily vs Weekly planning inside Study Planner.
Daily organizes `TodayTasks`, backlog `OverdueAndUpcomingTasks`, and `SelectedDayTasks`; Weekly renders a clickable Mon–Sun 7-day board showing completed/total badges! *(বাংলা: আজকের কাজের পাশাপাশি ৭ দিনের সাপ্তাহিক বোর্ড একসাথে দেখায়।)*

### 24. How does `GetMondayOfWeek` anchor Monday reliably across Sunday = 0?
`((int)dayOfWeek + 6) % 7` moves Sunday (`0`) back `6` days cleanly onto Monday (`2026-12-28`). *(বাংলা: `DayOfWeek.Sunday = 0` হলেও ঠিক ৬ দিন পেছনের সোমবার বের করে আনে।)*

### 25. Why use `DateOnly` for weekly boundaries?
Pure date math avoids timezone hour shifts & DST issues across month/year turns. *(বাংলা: টাইমজোন বা ঘণ্টার পার্থক্যে দিন পাল্টে যাওয়ার ভয় থাকে না।)*

### 26. How does `WeekRangeDisplay` format week spans cleanly?
Formats `"Nov 23 – 29, 2026"`, `"Nov 30 – Dec 6, 2026"`, and `"Dec 28, 2026 – Jan 3, 2027"`. *(বাংলা: একই মাস, দুই মাস বা দুই বছরের সপ্তাহগুলো স্পষ্টভাবে দেখায়।)*

### 27. State the exact Study Completion Rate formula.
`Math.Round((double)completedCount / totalCount * 100.0, 2)` if `totalCount > 0`, returning `null` -> `"N/A"` when `0`. *(বাংলা: মোট টাস্কের মধ্যে সম্পন্ন টাস্কের শতকরা হার; `0` হলে `"N/A"`।)*

### 28. Why cast `completedCount` to `double` before dividing?
Prevents integer division truncation (`2 / 8 == 0` -> `2 / 8.0 * 100 = 25%`). *(বাংলা: `int` ভাগ করলে `2/8` শূন্য হয়ে যেত, তাই `double` কাস্ট করা হয়।)*

### 29. Why show `"N/A"` instead of `"0%"` when 0 tasks exist?
Empty planner means undefined `0 / 0`, NOT `0 / 5` failed progress. *(বাংলা: কোনো টাস্কই না থাকলে শূন্য সাফল্য বোঝানো ঠিক নয়, তাই `"N/A"` দেখায়।)*

### 30. Why doesn't CampusMate report *"Hours Studied Today"*?
`StudyTasks` has no active stopwatch duration; inventing hours would be dishonest mock metrics. *(বাংলা: আসল স্টপওয়াচ না থাকায় মিথ্যা ঘণ্টার হিসাব বানানো হয় না।)*

### 31. How many KPI cards show on Dashboard?
**8** live KPI cards (`UniformGrid Columns="4"`): Courses, Today's Classes, Attendance, Pending Assignments, Overdue Assignments, Upcoming Exams, **Study Notes**, and **Study Progress**. *(বাংলা: ৪×২ গ্রিডে মোট ৮টি লাইভ সূচক কার্ড দেখায়।)*

### 32. Why keep Today's completed tasks beneath Today's pending tasks?
Gives immediate visible encouragement of completed daily targets. *(বাংলা: আজ কতটুকু কাজ হলো তা চোখের সামনে দৃশ্যমান রাখে।)*

### 33. How does returning to Dashboard show changes immediately?
`DashboardViewModel` is registered **`Transient`**, building fresh state querying live SQLite every navigation visit. *(বাংলা: ড্যাশবোর্ডে ফিরলেই নতুন ViewModel তৈরি হয়ে টাটকা SQLite ডাটা আনে।)*

### 34. Why fetch all 8 modules inside `GetDashboardSnapshotAsync`?
Guarantees uniform `todayLocal` snapshots and smooth single loading state transitions. *(বাংলা: সব কার্ড যেন একই মুহূর্তের সঠিক হিসাব দেখায়।)*

### 35. How do filter ViewModels prevent slow search race bugs?
`_queryCts?.Cancel()` aborts older queries while exposing `PendingQueryTask` for deterministic async tests! *(বাংলা: পুরোনো সার্চ বাতিল করে সর্বশেষ ইনপুটই কেবল পর্দায় দেখায়।)*

### 36. Why do tests never touch `campusmate.db` in AppData?
Fixtures inject unique GUID temp SQLite files inside OS Temp and delete them cleanly in `Dispose()`. *(বাংলা: মূল অ্যাপের ডাটাবেস শতভাগ নিরাপদ রেখে টেম্প ফাইলে টেস্ট চলে।)*

---

## Part B: 12 Practical Coding Questions (With Clean Solutions)

### P1. Zero-safe completion % formula
```csharp
public static double? CalculateCompletionPercentage(int completedCount, int totalCount) =>
    totalCount <= 0 ? null : Math.Round((double)completedCount / totalCount * 100.0, 2);
```
*(বাংলা: শূন্য টাস্কে `null` দিয়ে ক্র্যাশ ঠেকায়, আর `double` দিয়ে নিখুঁত দশমিক ভাগ দেয়।)*

### P2. Compute Monday of any `DateOnly` week
```csharp
public static DateOnly GetMondayOfWeek(DateOnly referenceDate) =>
    referenceDate.AddDays(-(((int)referenceDate.DayOfWeek + 6) % 7));
```
*(বাংলা: যেকোনো দিনের সপ্তাহের শুরুর সোমবার বের করার মডুলো ফর্মুলা।)*

### P3. Classify StudyTask dynamically without DB flags
```csharp
if (isCompleted) return (StudyTaskStatusState.Completed, "Completed", SemanticTone.Success);
if (dueDate < todayLocal) return (StudyTaskStatusState.Overdue, ..., SemanticTone.Danger);
```
*(বাংলা: আগে সম্পন্ন অবস্থা যাচাই করে তবেই Overdue সিদ্ধান্ত নেয়।)*

### P4. Configure optional `Note.CourseId` (`SetNull`)
`builder.HasOne(n => n.Course).WithMany(c => c.Notes).HasForeignKey(n => n.CourseId).OnDelete(DeleteBehavior.SetNull);` *(বাংলা: কোর্স মুছলেও নোটের সংযোগ নাল করে ডাটা বাঁচায়।)*

### P5. Multi-field `EF.Functions.Like` search (`Title`, `Content`, `Course`)
`EF.Functions.Like(n.Title, pattern, esc) || EF.Functions.Like(n.Content, pattern, esc) || (n.Course != null && ...)` *(বাংলা: ৪টি কলামে একসাথে নিরাপদ প্যারামিটারাইজড সার্চ।)*

### P6. Filter All (`null`), Independent (`0`), or Course (`>0`)
`if (courseFilter == 0) query = query.Where(n => n.CourseId == null); else if (courseFilter is > 0) query = query.Where(n => n.CourseId == courseFilter.Value);` *(বাংলা: সেন্টিনেল `0` দিয়ে কোর্সছাড়া নোট ফিল্টার।)*

### P7. Dirty-edit check expression in `NotesViewModel`
Compare `TitleInput`, `ContentInput`, `SelectedEditorCourse.Value`, & `IsPinnedInput` against `_original*` snapshots. *(বাংলা: কোনো কিছু বদলালেই `HasUnsavedChanges` সত্য হয়।)*

### P8. Toggle `IsCompleted` & bump `UpdatedAt` safely
Load entity -> throw `InputValidationException` if missing -> update `IsCompleted` + `UpdatedAt = DateTime.UtcNow` -> `SaveChangesAsync`. *(বাংলা: অবস্থার সাথে পরিবর্তনের সময়ও সেভ করে।)*

### P9. Sort StudyTasks cleanly (incomplete first, undated last)
`OrderBy(t => t.IsCompleted).ThenBy(t => t.DueDate ?? DateOnly.MaxValue).ThenByDescending(t => t.Priority)` *(বাংলা: বাকি কাজ উপরে ও তারিখছাড়া কাজ নিচে সাজায়।)*

### P10. $O(N)$ Weekly column lookup
`.GroupBy(t => t.DueDate!.Value).ToDictionary(...)` instead of running 7 separate queries. *(বাংলা: একবারেই সব দিনের কাজের তালিকা তৈরি করে।)*

### P11. Validate non-punctuation Note text
Check `content.Any(char.IsLetterOrDigit)` rejecting `"---..."` and enforce max `10,000` characters cleanly. *(বাংলা: শুধু চিহ্ন বা সীমাতিরিক্ত টেক্সট আটকায়।)*

### P12. Register Phase 08 services & Transient ViewModels
`AddSingleton<INoteService, NoteService>()`, `AddSingleton<IStudyPlannerService, StudyPlannerService>()`, `AddTransient<NotesViewModel>()`, `AddTransient<StudyPlannerViewModel>()`. *(বাংলা: সার্ভিস একক ও ভিউমডেল প্রতিবার নতুন হিসেবে রেজিস্টার করা হয়।)*

---

## Part C: 10 Code Explanation Questions (কোড ব্যাখ্যা — English + বাংলা)

1. **`Note.CourseId` (`SetNull`) vs `Assignment.CourseId` (`Restrict`):** Assignments belong strictly to enrolled courses; personal notes stay useful even if a course is dropped. *(বাংলা: নোট একাও দরকারি বলে কোর্স মুছলে হারায় না।)*
2. **Client-side `OrdinalIgnoreCase` sorting for Notes:** Avoids SQLite `'Z' < 'a'` ASCII sort surprise cleanly. *(বাংলা: বড়-ছোট অক্ষর মিলিয়ে স্বাভাবিক A–Z সর্টিং দেয়।)*
3. **Role of `_pendingDiscardAction`:** Holds pending close/switch action while awaiting Discard confirmation. *(বাংলা: ইউজার কনফার্ম করলে স্থগিত থাকা পরবর্তী কাজ সম্পন্ন করে।)*
4. **Why persist `TaskPriority` as strings (`"High"`):** Clear human DB readability & safe enum refactoring. *(বাংলা: সংখ্যা নয় বরং পাঠযোগ্য টেক্সট সেভ হয়।)*
5. **`NoteListItem.CourseCode` fallback:** Distinguishes assigned courses cleanly from `"Independent"` notes. *(বাংলা: কোর্স না থাকলে স্পষ্ট ব্যাজ দেখায়।)*
6. **Why `DashboardService` applies `.AsNoTracking()`:** Skips change-tracking snapshot memory on read-only 8-table loads. *(বাংলা: দ্রুত পঠনের জন্য ট্র্যাকিং খরচ বাঁচায়।)*
7. **`BuildContentPreview` line stripping:** Flattens newlines and trims cleanly to `147 + "..."` keeping card grid heights uniform. *(বাংলা: কার্ডের আকার সমান রাখতে লম্বা লেখা ছোট প্রিভিউ বানায়।)*
8. **`TriggerQueryReload()` CTS pattern:** Cancels stale keystroke searches cleanly while exposing `PendingQueryTask` for xUnit! *(বাংলা: দ্রুত টাইপে রেস কন্ডিশন আটকায়।)*
9. **`null` vs `0` in Editor vs Filter dropdowns:** Editor `null` = Independent; Filter `null` = All Notes, `0` = Independent Only. *(বাংলা: এডিটরের খালি ও ফিল্টারের শূন্যের অর্থ পরিষ্কার আলাদা।)*
10. **`StyledProperty` usage in `StudyTaskCard`:** Binds DTO values safely inside `ItemsControl.ItemTemplate` cards. *(বাংলা: তালিকা কার্ডে টাইপ-সেফ ডাটা প্রদর্শন করে।)*

---

## Part D: 8 Debugging Scenarios (বাস্তব ডিবাগিং কেস)

| # | Bug / Symptom | Root Cause & Verified Fix (English + বাংলা) |
|---|---|---|
| **D1** | Edited note stays below older notes in `RecentlyUpdated` | Must stamp `UpdatedAt = DateTime.UtcNow` on Update/Pin + tie-breaker `ThenByDescending(n => n.Id)`. *(পিন বা এডিটে সময় আপডেট করা জরুরি।)* |
| **D2** | `CalculateCompletionPercentage(2, 8)` returns `0` | Integer division `2 / 8 == 0` -> cast `(double)completedCount / totalCount`. *(দশমিক ভাগে রূপান্তর করে ঠিক হয়।)* |
| **D3** | Empty planner crashes with `DivideByZeroException` | Guard `if (totalCount <= 0) return null;` -> `"N/A"`. *(শূন্য হলে `"N/A"` দেখিয়ে ক্র্যাশ থামানো।)* |
| **D4** | `GetMondayOfWeek` on Dec 30 jumps ahead on Sunday | Anchored to Sunday `(0)` -> fixed with `((int)dayOfWeek + 6) % 7`. *(রবিবার থেকেও সঠিকভাবে সোমবার ধরা হয়।)* |
| **D5** | `SemanticTone.Medium` compile error in `StudyTaskCard` | Replaced nonexistent enum value with `SemanticTone.Neutral`. *(বৈধ ইনাম মান দিয়ে ফিক্স করা হয়।)* |
| **D6** | Yesterday's completed StudyTask marks Overdue | Checked `DueDate < Today` before `IsCompleted` -> always test `isCompleted` **first**! *(আগে Completed যাচাই করতে হয়।)* |
| **D7** | Returning to Dashboard shows stale KPIs | Registered all page ViewModels `Transient` in DI rather than Singleton. *(প্রতিবার নতুন ViewModel তৈরি নিশ্চিত করা।)* |
| **D8** | Deleting empty Course fails due to Notes FK | Made `CourseId` nullable (`int?`) + `DeleteBehavior.SetNull` cleanly. *(নালযোগ্য FK ও `SetNull` সেট করা হয়।)* |
