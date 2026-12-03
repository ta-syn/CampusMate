# 09 — University QA & Testing Viva Bank (`97` Q&As — English + বাংলা)

> **Phase 09 QA ও টেস্টিং ভাইভা প্রস্তুতি ব্যাংক (`৯৭`টি সম্পূর্ণ প্রশ্নোত্তর — English + বাংলা)**
> Real architecture & bug-fix scenarios across `CampusMate.Tests`:
> - **Part A:** **42** Core QA & Software Testing Viva Q&As
> - **Part B:** **15** Practical Testing Coding Questions
> - **Part C:** **10** Debugging Scenarios (Including Real `BUG-01`–`BUG-09`)
> - **Part D:** **10** Questions on CampusMate Testing Architecture
> - **Part E:** **10** Questions on SQLite & Database Testing
> - **Part F:** **10** Questions on Test Automation

---

## Part A: 42 Core QA & Software Testing Viva Q&As

### 1. Why is software testing necessary even when compilation yields 0 errors and 0 warnings?
- **English:** Compilers check syntax and type rules, NOT business math (`2 / 8 == 0`), memory leaks (`BUG-08`), timezone shifts, SQL wildcards (`BUG-04`), or UI clipping.
- **বাংলা:** কম্পাইলার কেবল ব্যাকরণ ও টাইপ দেখে—গাণিতিক ভুল, মেমোরি লিক, সার্চ ওয়াইল্ডকার্ড বা স্ক্রিনে লেখা কেটে যাওয়া ধরতে পারে না।

### 2. What is the difference between Quality Assurance (QA) and Quality Control (QC / Testing)?
- **English:** QA prevents defects proactively via clean MVVM architecture, validation rules, and formatting checks; QC detects defects in finished code via test runs and visual checks.
- **বাংলা:** QA হলো বাগ হতে না দেওয়ার ডিজাইন ও নিয়ম, আর QC হলো অ্যাপ চালিয়ে বাগ খুঁজে বের করা।

### 3. What workflow did CampusMate Phase 09 follow?
**INSPECT -> PLAN -> TEST -> IDENTIFY -> FIX -> RETEST -> DOCUMENT -> REPORT**. *(বাংলা: পরিদর্শন -> পরিকল্পনা -> পরীক্ষা -> বাগ শনাক্ত -> সমাধান -> পুনরায় পরীক্ষা -> ডকুমেন্টেশন -> রিপোর্ট।)*

### 4. What is Unit Testing?
Testing isolated pure formulas (`ProductivityCalculator`, `AttendanceCalculator`, `AcademicValidators`) in milliseconds without DB or UI I/O. *(বাংলা: ডাটাবেস ছাড়া কোডের ছোট ফাংশনের গণনা দ্রুত পরীক্ষা করা।)*

### 5. What is Integration Testing?
Testing collaborating layers (`ViewModel -> Service -> EF Core -> Real Temp SQLite`) end-to-end. *(বাংলা: সব স্তর একসাথে আসল ডাটাবেসসহ ঠিক কাজ করছে কি না তা দেখা।)*

### 6. What is End-to-End (E2E) Testing?
Testing a full multi-module user workflow (`Profile -> Courses -> Routine -> Attendance -> Assignments -> Exams -> Notes -> StudyPlanner -> Dashboard -> Cold Restart`). *(বাংলা: অ্যাপ শুরু থেকে ডাটা সেভ, বন্ধ করে আবার চালু করা পর্যন্ত সম্পূর্ণ যাত্রা পরীক্ষা।)*

### 7. What is Regression Testing?
Re-running all `68` Phase-09 automated tests (expanded to **`88` in `v1.0.0`**, `106` in `v1.1.0`, and **`108` with multi-platform Windows/macOS & DI checks**) after every fix so updates never break older features. *(বাংলা: নতুন কিছু ঠিক করার পর আগের সব ফিচার অক্ষত আছে কি না তা পুনরায় যাচাই করা।)*

### 8. What is a Test Scenario vs Test Case?
A **Scenario** states *what* to verify (*"Check schedule overlaps"*); a **Test Case** defines exact inputs and expected assertions (`9:00–10:30` vs `10:00–11:00` -> throws `InputValidationException`). *(বাংলা: সিনারিও হলো কী পরীক্ষা হবে, আর টেস্ট কেস হলো নির্দিষ্ট ইনপুট ও প্রত্যাশিত ফলাফল।)*

### 9. What is an Assertion in xUnit?
Executable check (`Assert.Equal`, `Assert.Single`, `Assert.ThrowsAsync`, `Assert.False`) failing the test immediately if reality differs. *(বাংলা: ফলাফল ঠিক এল কি না তা যাচাই করার স্বয়ংক্রিয় নির্দেশ।)*

### 10. What is Test Isolation and why does it matter?
Using per-test temporary GUID SQLite paths cleaned in `Dispose()` so tests never corrupt each other regardless of run order. *(বাংলা: প্রতিটি টেস্ট আলাদা টেম্প ফাইলে চলে যাতে একটির ডাটা অন্যটিকে নষ্ট না করে।)*

### 11. Why must tests NEVER run against `~/Library/Application Support/CampusMate/campusmate.db`?
Running destructive tests on production AppData would wipe real user data (`campusmate.db` kept `0` test rows cleanly!). *(বাংলা: আসল অ্যাপের ডাটাবেসে টেস্ট চালালে ব্যবহারকারীর আসল নোট বা কোর্স মুছে যেতে পারে।)*

### 12. How does CampusMate inject isolated test databases cleanly?
`ServiceRegistration.ConfigureServices(services, tempDbPath)` accepts an optional path passed into `DatabasePathProvider`, keeping DI identical to production! *(বাংলা: একটি প্যারামিটার দিয়ে টেম্প ডাটাবেস পথ পাঠিয়ে পুরো প্রোডাকশন সেটআপ টেস্ট করা হয়।)*

### 13. Why is EF Core `InMemory` insufficient for CampusMate DB tests?
`EF.InMemory` skips SQLite `ForeignKeys=True` (`Restrict` vs `SetNull`), `UNIQUE` indexes, `CHECK` rules, transactions, and SQLite `LIKE` wildcards (`BUG-04`). *(বাংলা: `InMemory` ফরেন-কি সুরক্ষা ও SQLite `LIKE` আচরণ নকল করতে পারে না।)*

### 14. Why does `dotnet test --no-build` behave unexpectedly after `dotnet build -c Release`?
`--no-build` targets `-c Debug` by default, running stale Debug DLLs if Release was compiled last! *(বাংলা: ডিবাগ বিল্ড আপডেট না করলে পুরোনো DLL-এর বিরুদ্ধে টেস্ট চলতে থাকে।)*

### 15. What does `[Collection("AvaloniaUiState")]` prevent?
Serializes UI/Theme fixtures touching global `Application.Current` so parallel workers never conflict on `RequestedThemeVariant`. *(বাংলা: একই সাথে থিম বদলানো দুটি টেস্টের মধ্যে সংঘর্ষ আটকায়।)*

### 16. How are weighted Attendance percentages tested accurately?
Verifies course-wise AND weighted totals `(SumPresent / SumTotal) * 100` where `Late` counts inside denominator (`Total`), never numerator (`Present`)! *(বাংলা: `Late` মোট ক্লাসে যোগ হয়, উপস্থিতিতে নয়—এটি সরাসরি টেস্টে প্রমাণিত।)*

### 17. What happens in tests when `0` attendance or `0` study tasks exist?
Calculators return `null`, formatted as `"N/A"` rather than zero division or false `"0%"`. *(বাংলা: শূন্য দিয়ে ভাগ হলে এরর না দিয়ে সৎভাবে `N/A` দেখায়।)*

### 18. How is Class Routine interval conflict detection tested?
Verifies overlaps fail (`newStart < existingEnd && newEnd > existingStart`) while back-to-back (`10:30` == `10:30`) and self-edits pass cleanly. *(বাংলা: একই সময়ে সংঘর্ষ আটকানো এবং ঠিক পরের মিনিটে পরের ক্লাস সেভ হওয়া যাচাই করা হয়।)*

### 19. How does Assignment testing guarantee Submitted tasks never show Overdue?
Creates past-due `Submitted` row (`dueDate < todayLocal`) and asserts `IsOverdue == false` and exclusion from Dashboard `OverdueCount`. *(বাংলা: মেয়াদ পার হলেও `Submitted` থাকলে কখনো লাল Overdue হবে না।)*

### 20. Why do Exam tests separate `Upcoming` vs `Completed` dates without grades?
Verifies past exams drop out of `UpcomingExams` without fabricating unrecorded Pass/Fail outcomes. *(বাংলা: পরীক্ষা শেষ হয়ে গেলে অতীত তালিকায় যায় কিন্তু কোনো অনুমানভিত্তিক গ্রেড দেখায় না।)*

### 21. How is `DeleteBehavior.SetNull` vs `DeleteBehavior.Restrict` verified?
Deleting a Course owning Assignments fails (`DatabaseErrorKind.ForeignKeyConstraint`), while deleting an empty Course owning Notes preserves the Note (`CourseId == null`). *(বাংলা: অ্যাসাইনমেন্ট থাকলে কোর্স মোছা আটকায়, কিন্তু নোট আলাদা হয়ে বেঁচে থাকে।)*

### 22. How is Study Planner Mon–Sun navigation verified across year transitions?
Tests Dec/Jan boundary (`2027-01-03` Sunday -> Monday `2026-12-28`) ensuring weeks stay aligned Monday–Sunday across year end. *(বাংলা: ডিসেম্বর-জানুয়ারি বছর বদলালেও সপ্তাহ সোমবার থেকেই শুরু থাকে তা টেস্টে দেখা হয়।)*

### 23. How do tests verify dirty-edit discard protection in Notes?
Types unsaved edit -> triggers cancel/switch -> asserts `IsDiscardConfirmVisible == true` -> Keep keeps draft; Discard invokes continuation. *(বাংলা: সেভ ছাড়া বের হওয়ার সতর্কবার্তা ও Discard/Keep দুটো অপশনই পরীক্ষা করা হয়।)*

### 24. What Bengali / Unicode test guards against silent encoding issues?
`QualityAssuranceTests` inserts `"নিশান রহমান Nishan"` & `"অধ্যায় ৩ নরমালাইজেশন"`, queries via SQLite `LIKE`, and asserts exact UTF-8 match. *(বাংলা: বাংলা নাম ও নোট সেভ ও সার্চ করলে অক্ষর ভেঙে যায় না তা প্রমাণ করে।)*

### 25. What was `BUG-01` inside `DatabaseInitializer` & `DatabaseService`?
Wrapping `context.Database.GetDbConnection()` in `await using` risked disposing EF Core's owned connection. Keeping `await using` on `DbCommand` only fixed it. *(বাংলা: EF Core-এর নিজস্ব কানেকশন ভুলবশত ডিস্পোজ হয়ে যাওয়া থামানো হয়।)*

### 26. What caused `BUG-02` & `BUG-08` leaks in Transient ViewModels?
`SettingsViewModel` stayed subscribed to singleton `ThemeChanged`, AND implementing `IDisposable` caused root DI `_disposables` to retain navigated-away pages until exit (`OnNavigatedFrom()` fixed both!). *(বাংলা: ইভেন্ট ও রুট DI মেমোরি ধরে রাখছিল—`OnNavigatedFrom()` দিয়ে তা সম্পূর্ণ সমাধান হয়।)*

### 27. Why does our GC test declare `[MethodImpl(MethodImplOptions.NoInlining)]`?
Prevents JIT stack frames from holding a hidden reference to `settingsVm` inside the calling frame while testing `!weakRef.TryGetTarget(out _)`. *(বাংলা: কম্পাইলার অপ্টিমাইজেশনে যেন টেস্ট ফাংশন পেজটিকে ধরে না রাখে সেজন্য।)*

### 28. What was `BUG-04` in search filtering across 6 modules?
Raw `%` and `_` acted as SQLite wildcards (`"100%"`, `"CSE_3101"`). `AcademicValidators.BuildContainsLikePattern` escapes `\`, `%`, `_` (`ESCAPE '\'`). *(বাংলা: সার্চে `%` বা `_` দিলে সব রেকর্ড আসার বাগ এস্কেপিং দিয়ে ঠিক করা হয়।)*

### 29. Why MUST `BuildContainsLikePattern` escape `\` BEFORE `%` and `_`?
Escaping `%` (`\%`) first then doubling `\` turns `\%` into `\\%`, breaking literal matching! *(বাংলা: আগে `\` এস্কেপ না করলে পরের ধাপে সেটি ডাবল হয়ে গিয়ে ভুল ম্যাচিং করবে।)*

### 30. What dead code & copy bugs did Phase 09 catch (`BUG-05`, `BUG-09`)?
Removed unused Phase 03 `DashboardPreviewService` from DI (keeping live `DashboardMetric`) and updated stale captions spotted inside `settings-patterns-dark.png`. *(বাংলা: পুরোনো অব্যবহৃত সার্ভিস মুছে ফেলা হয় এবং স্ক্রিনশটে ধরা পড়া ভুল লেখা ঠিক করা হয়।)*

### 31. What formatting check cleaned repository style (`BUG-06`)?
`dotnet format CampusMate.sln --verify-no-changes` detected 5 alignment drifts, formatted cleanly, and verified `Exit Code 0`. *(বাংলা: পুরো সোর্স কোডের ইনডেন্টেশন ও স্টাইল একরকম করা হয়েছে।)*

### 32. What security checks ran on CampusMate?
Transitive NuGet vulnerability scan (`0` alerts), static verification confirming zero `FromSqlRaw`/secrets/HTTP clients, plus parameterized LINQ & escaped `LIKE`. *(বাংলা: কোনো নিরাপত্তাহীন প্যাকেজ বা SQL ইনজেকশনের সুযোগ নেই।)*

### 33. Can an offline single-user desktop app still suffer security issues?
Yes — SQL `LIKE` wildcard leakage (`BUG-04`), unvalidated paths, raw stack trace leaks in banners, or vulnerable NuGet libraries. *(বাংলা: হ্যাঁ, অফলাইন হলেও ওয়াইল্ডকার্ড লিক বা দুর্বল প্যাকেজ থেকে ঝুঁকি থাকতে পারে।)*

### 34. How is query scalability tested in Phase 09?
Seeding `1,095+` rows across 6 SQLite tables in isolated storage and checking search + 8-table Dashboard aggregation completes `< 2,000 ms`. *(বাংলা: ১,০৯৫+ ডেটা ঢুকিয়ে দেখা হয়েছে অ্যাপ ২ সেকেন্ডের কম সময়ে ফলাফল দেখায় কি না।)*

### 35. How did `AttendanceService` & `ProductivityCalculator` avoid N+1 SQL bottlenecks?
Eager `.Include(...)` joins plus $O(N)$ in-memory `.GroupBy(...)` lookups rather than querying inside `foreach`. *(বাংলা: লুপে বারবার SQL না চালিয়ে একবারেই ডাটা এনে মেমোরিতে ভাগ করা হয়েছে।)*

### 36. How is UI & rendering tested headless on macOS?
`Avalonia.Headless.XUnit` (`UseHeadlessDrawing = false`) opens real `MainWindow` via Skia, switches themes live, tests `920×600`, and captures `25` Phase-09 (`28` final `v1.0.0`) PNGs. *(বাংলা: Skia ইঞ্জিন দিয়ে পর্দায় উইন্ডো না খুলেও ২৮টি আসল PNG স্ক্রিনশট তুলে যাচাই করা হয়।)*

### 37. How did Skia PNG inspection catch issues compilation missed?
Phase 07 PNGs revealed horizontal truncation of `"Sort: Due Date"`; Phase 09 PNGs caught stale caption copy (`BUG-09`) despite `0`-warning builds. *(বাংলা: বিল্ড পাস করলেও স্ক্রিনশট চোখে দেখেই কাটা লেখা ও ভুল কপি ধরা গিয়েছিল।)*

### 38. How was accessibility verified across AXAML files?
Python AXAML scanning confirmed **`223 / 223` interactive `<Button>` elements across `55` `.axaml` files** (`110 / 110` at Phase 09) expose commands/handlers/names, alongside dot+text pills, `Cmd+K` / `>` Command Palette, `TabIndex` & snapshot `TryLeavePage` dirty-form guards. *(বাংলা: ২২৩টি বাটনের প্রতিটিতে অ্যাক্সেসিবল নাম/হ্যান্ডলার থাকার বিষয়টি স্ক্যান করে দেখা হয়েছে।)*

### 39. Why separate Automated GUI verification from `"Not Manually Tested"`?
Automated Skia proves frames & bindings cleanly without testing live mouse drag feel, trackpad scrolling, or VoiceOver audio narration ([09_MANUAL_TEST_CHECKLIST.md](./09_MANUAL_TEST_CHECKLIST.md)). *(বাংলা: অটোমেটেড স্ক্রিনশট ক্লিকের অনুভূতি বা VoiceOver শোনা প্রমাণ করে না—তা সৎভাবে আলাদা রাখা হয়েছে।)*

### 40. What prevents accidental double-submissions during async clicks?
`IsSaving = true` updates command `CanExecute` (`!IsSaving`) alongside early-return guard until `finally`. *(বাংলা: সেভ শেষ হওয়ার আগে দ্বিতীয়বার ক্লিক করা আটকে দেওয়া হয়।)*

### 41. What is Root Cause Analysis (RCA)?
Fixing underlying structural faults (`BUG-08` DI retention) rather than masking symptoms or skipping failing assertions. *(বাংলা: উপসর্গ না ঢেকে সমস্যার মূল কারণ খুঁজে বের করে স্থায়ী সমাধান করা।)*

### 42. When do EF Core `DbContext` lifetime bugs hit desktop apps?
Sharing one long-lived `Singleton` `DbContext` grows stale change graphs & risks cross-thread faults; CampusMate opens short contexts per call via `IDbContextFactory`. *(বাংলা: দীর্ঘস্থায়ী এক `DbContext` রাখলে ক্যাশ জমে বা থ্রেড ক্র্যাশ হয়, তাই ফ্যাক্টরি প্যাটার্ন নিরাপদ।)*

---

## Part B: 15 Practical Testing Coding Questions

### P1. Zero-denominator division safety test (`Attendance` & `Study Progress`)
```csharp
[Fact]
public void Calculators_ReturnNullAndNa_OnZeroDenominator()
{
    Assert.Null(AttendanceCalculator.CalculatePercentage(0, 0, 0));
    Assert.Equal("N/A", AttendanceCalculator.FormatPercentage(null));
    Assert.Null(ProductivityCalculator.CalculateCompletionPercentage(0, 0));
    Assert.Equal("N/A", ProductivityCalculator.FormatPercentage(null));
}
```
*(বাংলা: কোনো ক্লাস বা টাস্ক না থাকলে ভাগ করলে যেন ক্র্যাশ না করে `null` ও `N/A` ফেরত দেয় তা পরীক্ষা।)*

### P2. `[Theory]` checking back-to-back vs overlapping Routine times
```csharp
[Theory]
[InlineData(9, 0, 10, 30, 10, 30, 12, 0, false)]
[InlineData(9, 0, 10, 30, 10, 0, 11, 30, true)]
public void OverlapCheck_MatchesHalfOpenRule(int s1H, int s1M, int e1H, int e1M, int s2H, int s2M, int e2H, int e2M, bool expected)
{
    var actual = AttendanceCalculator.HasTimeOverlap(new TimeOnly(s2H, s2M), new TimeOnly(e2H, e2M), new TimeOnly(s1H, s1M), new TimeOnly(e1H, e1M));
    Assert.Equal(expected, actual);
}
```
*(বাংলা: ঠিক ১০:৩০-এ পরপর ক্লাস (`false`) ও ভেতরে ঢোকা সময় (`true`) এক থিওরি টেস্টেই যাচাই করা হয়।)*

### P3. Proving `BuildContainsLikePattern` escapes `%`, `_`, and `\`
```csharp
[Fact]
public void BuildContainsLikePattern_EscapesWildcardCharacters()
{
    Assert.Equal("%100\\%%", AcademicValidators.BuildContainsLikePattern("100%"));
    Assert.Equal("%CSE\\_3101%", AcademicValidators.BuildContainsLikePattern("CSE_3101"));
    Assert.Equal("%a\\\\b%", AcademicValidators.BuildContainsLikePattern("a\\b"));
}
```
*(বাংলা: `%`, `_` ও `\` অক্ষরগুলো সঠিকভাবে এস্কেপ হয়ে `%...%` প্যাটার্ন তৈরি করে কি না তা যাচাই।)*

### P4. Testing `DeleteBehavior.Restrict` blocks deleting Course with Assignments
Seed Course + Assignment in temp SQLite, call `await Assert.ThrowsAsync<DatabaseOperationException>(() => courseSvc.DeleteCourseAsync(course.Id, ct))`, and assert `ex.ErrorKind == DatabaseErrorKind.ForeignKeyConstraint`. *(বাংলা: কোর্সে অ্যাসাইনমেন্ট থাকলে ডিলিট আটকে `ForeignKeyConstraint` এরর দেয় কি না তা প্রমাণ করে।)*

### P5. Testing `DeleteBehavior.SetNull` preserves Notes on empty Course deletion
Seed Course + linked Note, invoke `DeleteCourseAsync(course.Id, ct)`, re-read note and assert `CourseId == null`. *(বাংলা: কোর্স মুছে গেলেও সংযুক্ত নোট `CourseId = null` হয়ে টিকে আছে কি না তা যাচাই।)*

### P6. Simulating cold restart across two `ServiceProvider` containers
Session 1 builds DB and writes entities then disposes `session1`; fresh Session 2 targets same `tempDbPath` and verifies identical Dashboard metrics reload. *(বাংলা: এক সেশন বন্ধ করে নতুন সেশন খুলে ডাটা অক্ষত ফিরে আসা পরীক্ষা।)*

### P7. Non-inlined GC `WeakReference` memory-leak test
Call `[MethodImpl(NoInlining)]` helper returning `WeakReference<SettingsViewModel>`, run `GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();`, assert `!weakRef.TryGetTarget(out _)`. *(বাংলা: পেজ ছাড়ার পর GC সেটি মেমোরি থেকে মুছে ফেলেছে কি না তা যাচাই।)*

### P8. Negative validation (`161` chars & `"---"` punctuation note)
Call `ValidateNote(new NoteInput(null, new string('A', 161), "---", false))` asserting error keys exist for both `Title` and `Content`. *(বাংলা: ১৬১ অক্ষর ও অক্ষরহীন চিহ্ন দিলে ফর্ম আটকে যায় কি না তা পরীক্ষা।)*

### P9. Concurrent deletion accuracy (`BUG-03`)
Stage `vm.RequestDeleteNote(item)`, remove `item.Id` directly via `noteSvc`, invoke `await vm.ConfirmDeleteAsync()`, assert `!ok && vm.FeedbackTone == SemanticTone.Danger`. *(বাংলা: রেকর্ড আগেই মুছে গেলে যেন লাল সতর্কবার্তা আসে ও `false` রিটার্ন করে।)*

### P10. Calendar boundary for `GetMondayOfWeek` (`2026-12-28`..`2027-01-03`)
Assert Dec 28..Jan 3 map cleanly to `2026-12-28`, and `2026-12-03` maps across month border to `2026-11-30`. *(বাংলা: মাস ও বছর বদলের সীমানায় সোমবার গণনা ঠিক থাকে কি না যাচাই।)*

### P11. Editing missing IDs throws `InputValidationException` cleanly
Call `UpdateAssignmentAsync`, `UpdateExamAsync`, `UpdateNoteAsync`, `UpdateTaskAsync` with ID `999` asserting `InputValidationException`, never `NullReferenceException`. *(বাংলা: অস্তিত্বহীন আইডি এডিট করলে যেন অ্যাপ ক্র্যাশ না করে স্পষ্ট ভ্যালিডেশন দেয়।)*

### P12. Measuring `300+` row bulk query latency with `Stopwatch`
Bulk-insert `300` rows in one `AddRange` + `SaveChangesAsync`, wrap query in `Stopwatch`, verify row count and `< 2000 ms`. *(বাংলা: স্টপওয়াচ দিয়ে ৩০০+ রো-এর সার্চ সময় ২ সেকেন্ডের কম থাকা মাপা।)*

### P13. Ensuring `MainViewModel.NavigateCommand` highlights strictly one item
Iterate `Enum.GetValues<AppSection>()`, run `NavigateCommand.Execute(section)`, assert `Assert.Single(mainVm.NavigationItems, i => i.IsSelected)` matches `section`. *(বাংলা: সাইডবারে একসাথে শুধু একটিই মেনু সিলেক্টেড থাকে কি না তা যাচাই।)*

### P14. Dashboard `StudySummaryBadgeText` updates live
Complete task (`50%` -> `75%`), reopen (`50%`), reload Dashboard and assert updated percentage badge. *(বাংলা: টাস্ক সম্পূর্ণ ও পুনরায় খুললে ড্যাশবোর্ডের শতকরা % সাথে সাথে বদলায় কি না যাচাই।)*

### P15. Fallback error UI for unmapped ViewModels
Pass dummy `BaseViewModel` to `ViewLocator.Build` and verify `Border` displays `"Missing View Mapping"`. *(বাংলা: ভুল ViewModel এলে অ্যাপ ক্র্যাশ না করে এরর কার্ড দেখায় কি না তা পরীক্ষা।)*

---

## Part C: 10 Debugging Scenarios (Including Real Bugs Fixed)

1. **`WeakReference.TryGetTarget` stays `true` even after detaching events (`BUG-08`):** Root Microsoft DI held Transient `IDisposable` objects inside `_disposables` -> **Fix:** Replace `IDisposable` with `BaseViewModel.OnNavigatedFrom()`. *(বাংলা: Root DI মেমোরি ধরে রাখছিল, হুক দিয়ে ঠিক করা হয়।)*
2. **Follow-up DB check risks `ObjectDisposedException` (`BUG-01`):** `await using` disposed EF's owned `DbConnection` -> **Fix:** Dispose `DbCommand` only. *(বাংলা: কানেকশন ডিস্পোজ সরানো হয়।)*
3. **Concurrent delete flashes green *"Deleted"* (`BUG-03`):** Ignored returned `bool` -> **Fix:** Branch on `deleted` boolean for `ShowSuccess` vs `ShowError`. *(বাংলা: সত্যিকার `bool` যাচাই করা হয়।)*
4. **Searching `"CSE_3101"` matches `"CSE-3101"` (`BUG-04`):** Unescaped SQL `LIKE` wildcards -> **Fix:** `BuildContainsLikePattern` (`ESCAPE '\'`). *(বাংলা: `%` ও `_` এস্কেপ করা হয়।)*
5. **`dotnet test --no-build` fails after `-c Release`:** Reads older Debug DLLs -> **Fix:** Rebuild Debug cleanly first. *(বাংলা: ডিবাগ পুনরায় বিল্ড করে তারপর টেস্ট চালানো হয়।)*
6. **Rapid typing shows red cancellation banners:** Uncaught `OperationCanceledException` -> **Fix:** Return silently on expected cancellation. *(বাংলা: বাতিল সার্চকে এরর হিসেবে দেখানো থামানো হয়।)*
7. **`settings-patterns-dark.png` exposes stale copy (`BUG-09`):** Visual audit spotted mismatch -> **Fix:** Inspect rendered PNGs & update XAML copy. *(বাংলা: স্ক্রিনশট চোখে দেখে পুরোনো লেখা ঠিক করা হয়।)*
8. **`dotnet format` fails across switch indentation (`BUG-06`):** Whitespace drift -> **Fix:** Run `dotnet format` cleanly. *(বাংলা: ফরম্যাটার চালিয়ে স্টাইল ঠিক করা হয়।)*
9. **Completed `StudyTask` renders red `Overdue`:** Date compared before `IsCompleted` -> **Fix:** Return `Completed` first inside `ClassifyStudyTaskStatus`. *(বাংলা: আগেই `Completed` শর্ত যাচাই করা হয়।)*
10. **Theme toggles fail on disposed Settings VM (`BUG-02`):** Retained singleton listener -> **Fix:** Unsubscribe in `OnNavigatedFrom()`. *(বাংলা: পেজ ছাড়ার মুহূর্তেই ইভেন্ট বন্ধ করা হয়।)*

---

## Part D: 10 Questions on CampusMate Testing Architecture

1. **Where do tests live?** Cleanly separated inside `/Users/nishan/CampusMate/CampusMate.Tests/`. *(বাংলা: মূল অ্যাপ থেকে আলাদা টেস্ট প্রজেক্ট ফোল্ডারে।)*
2. **Which frameworks power tests?** `xunit.v3` (`3.2.2`), `xunit.runner.visualstudio` (`3.1.4`), `Avalonia.Headless.XUnit` (`12.2.0`). *(বাংলা: আধুনিক xunit.v3 ও Avalonia Headless।)*
3. **Why `UseHeadlessDrawing = false` in `TestAppBuilder.cs`?** Enables real Skia pixel rendering for `CaptureRenderedFrame()` PNG screenshots. *(বাংলা: আসল Skia পিক্সেল ছবি তোলার জন্য এটি সেট করা।)*
4. **How does test DI mirror startup?** Calls production `ServiceRegistration.ConfigureServices(services, tempDbPath)`. *(বাংলা: প্রোডাকশনের একই DI কনফিগারেশন ব্যবহার করে।)*
5. **Why pin `Microsoft.Extensions.Logging.Abstractions` (`10.0.15`) in Tests?** Resolves `MSB3277` version mismatch warnings against EF Core `10.0.15`. *(বাংলা: প্যাকেজ ভার্সনের দ্বন্দ্ব ওয়ার্নিং দূর করতে।)*
6. **How do search tests avoid `Thread.Sleep`?** ViewModels expose `PendingQueryTask` so tests `await vm.PendingQueryTask` deterministically! *(বাংলা: অনুমানের অপেক্ষা ছাড়াই অ্যাসিঙ্ক টাস্ক শেষ হওয়া পর্যন্ত অপেক্ষা করে।)*
7. **How are date boundary tests kept clock-independent?** Optional `DateTime? nowOverride` parameters isolate dates cleanly. *(বাংলা: টেস্টে নির্দিষ্ট তারিখ পাস করে ঘড়ির ওপর নির্ভরতা কমানো হয়।)*
8. **How is code formatting enforced?** `dotnet format CampusMate.sln --verify-no-changes`. *(বাংলা: বিল্ড ও রিভিউর আগে ফরম্যাটিং গেট দিয়ে।)*
9. **Where do captured Skia screenshots live?** `docs/screenshots/` for regression & report inspection. *(বাংলা: সব লাইট ও ডার্ক ছবি `docs/screenshots/` ফোল্ডারে থাকে।)*
10. **Does cleanup ever touch user `campusmate.db`?** No — `Dispose()` deletes only GUID files under `Path.GetTempPath()/CampusMateTests/`. *(বাংলা: কখনোই ইউজারের মূল ডাটাবেসে হাত দেয় না।)*

---

## Part E: 10 Questions on Database Testing

1. **How is SQLite initialized per test?** `IDatabaseInitializer.InitializeAsync()` runs migrations + `WAL` against fresh temp files. *(বাংলা: প্রতিটি টেস্টে নতুন টেম্প ডাটাবেসে আসল মাইগ্রেশন চালানো হয়।)*
2. **How are `ForeignKeys = True` rules tested?** Checks `DatabaseErrorKind.ForeignKeyConstraint` (`Restrict`) vs `CourseId = null` note survival (`SetNull`). *(বাংলা: উভয় বিদেশি-চাবি নিয়ম আলাদা করে পরীক্ষা করা হয়।)*
3. **How are SQLite `UNIQUE` indexes verified?** Duplicate `StudentId`, `Email`, `CourseCode`, `(CourseId, ClassDate)` assert `DuplicateRecord`. *(বাংলা: ডুপ্লিকেট ঢোকালে সঠিক ত্রুটি আসে কি না তা দেখা হয়।)*
4. **How are DB-level `CHECK` bounds tested?** Raw invalid `DbContext` inserts assert `DatabaseErrorKind.ConstraintViolation`. *(বাংলা: UI ছাড়া সরাসরি ডাটাবেসে অবৈধ ডেটা দিয়েও `CHECK` বাধা পরীক্ষা।)*
5. **How is transaction rollback tested?** `ExecuteInTransactionAsync` throws mid-transaction and verifies count returns cleanly to `0`. *(বাংলা: মাঝপথে ব্যর্থ হলে পুরো কাজ বাতিল হয় কি না তা দেখা হয়।)*
6. **How is cold restart proved?** Disposes Session 1 `ServiceProvider`, creates fresh Session 2 querying same temp file. *(বাংলা: সম্পূর্ণ কন্টেইনার বন্ধ করে নতুন কন্টেইনার থেকে ডেটা পড়া হয়।)*
7. **What checks unwriteable DB startup?** `DatabaseTests.InvalidDatabasePath_ThrowsUserFriendlyDatabaseOperationException`. *(বাংলা: পাথ না পেলে সুন্দর বার্তাসহ নিরাপদে হ্যান্ডেল করা পরীক্ষা।)*
8. **Why invoke `InitializeAsync()` twice (`idempotency`)?** Proves already-populated databases preserve existing data (`0` errors). *(বাংলা: দ্বিতীয়বার অ্যাপ খুললেও আগের ডাটা অক্ষত থাকে তা নিশ্চিত করা।)*
9. **How is AppData cleanliness verified?** `sqlite3 "$HOME/Library/Application Support/CampusMate/campusmate.db"` verifies `0` user test rows. *(বাংলা: বাইরের প্রোডাকশন ডাটাবেস খালি আছে কি না SQLite দিয়ে যাচাই।)*
10. **What SQLite behavior revealed `BUG-04` that `EF.InMemory` missed?** Native SQLite `LIKE` wildcard interpretation unless `ESCAPE '\'` is passed. *(বাংলা: আসল SQLite ব্যবহার করাতেই `%` ও `_` ওয়াইল্ডকার্ড বাগটি ধরা পড়েছিল।)*

---

## Part F: 10 Questions on Test Automation

1. **Which build command skips incremental caches?** `dotnet build CampusMate.sln --no-restore --no-incremental`. *(বাংলা: শূন্য থেকে প্রতিটি ফাইল নতুন করে কম্পাইল করে পরীক্ষা।)*
2. **Which command prints detailed per-test output?** `dotnet test CampusMate.sln --no-build --verbosity normal`. *(বাংলা: প্রতিটি টেস্টের নামসহ ফলাফল দেখায় — Phase 09-এর `৬৮` থেকে বেড়ে `১৭৬`টি চূড়ান্ত টেস্ট।)*
3. **How do developers re-run one test class quickly?** `dotnet test --filter "FullyQualifiedName~QualityAssuranceTests"`. *(বাংলা: শুধু একটি টেস্ট স্যুট দ্রুত ২ সেকেন্ডে চালিয়ে দেখা যায়।)*
4. **What does analyzer `xUnit1051` check?** Threading `TestContext.Current.CancellationToken` into async calls cleanly. *(বাংলা: অ্যাসিঙ্ক টেস্টগুলোতে ক্যান্সেলেশন টোকেন ঠিকমতো পাঠানো হচ্ছে কি না দেখে।)*
5. **How do parameterized tests cut boilerplate?** `[Theory]` + `[InlineData(...)]` (`NavigationServiceTests`, `ViewLocatorAndDiTests`). *(বাংলা: একই লজিক অনেকগুলো ইনপুটে একটি মেথড দিয়েই টেস্ট করা।)*
6. **Which command audits NuGet advisories?** `dotnet list CampusMate.sln package --vulnerable --include-transitive`. *(বাংলা: কোনো লাইব্রেরিতে নিরাপত্তা ত্রুটি আছে কি না স্ক্যান করে।)*
7. **How are all Markdown files verified automatically?** Python audit checking balanced fences, clean tables, line anchors, and zero broken links across all `129` guides in `docs/` (`135` repo `.md` files total). *(বাংলা: সব ডকুমেন্টেশন ফাইলের লিংক, টেবিল ও কোড-ব্লক স্ক্রিপ্ট দিয়ে যাচাই।)*
8. **How is button naming audited statically?** Scanning all **`55`** `.axaml` views verifying **`223 / 223`** (`110 / 110` at Phase 09) `<Button>` elements provide commands/handlers/names (`AutomationProperties.Name` or text). *(বাংলা: কোনো বাটনের অ্যাক্সেসিবল নাম/হ্যান্ডলার বাদ পড়েছে কি না দেখা।)*
9. **How can standalone `.app` release regressions be caught automatically?** Launching `CampusMate.app` in sandboxed `HOME`, checking `LOG_BYTES=0`, SQLite init, & Launch 2 relaunch. *(বাংলা: কোডের বাইরে `.app` চালু করে লগ এরর ও ডাটাবেস সেভ পরীক্ষা।)*
10. **What belongs in Automation vs Manual Checklist?** Math, FKs, DI lifetimes, search escaping, Skia PNGs -> Automation; live mouse drag, VoiceOver & physical OS restarts -> [09_MANUAL_TEST_CHECKLIST.md](./09_MANUAL_TEST_CHECKLIST.md). *(বাংলা: লজিক ও ছবি অটোমেশনে, আর মানুষের স্পর্শ ও VoiceOver ম্যানুয়াল চেকলিস্টে।)*
