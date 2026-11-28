# 05 — Course Search, Filter & Sort Guide (CampusMate)

এই ডকুমেন্টে **Courses** পেজের লাইভ **Search**, **Credit Hours Filter**, **Sort** এবং চারটি ভিন্ন রেজাল্ট স্টেট কীভাবে কাজ করে তা **English + বাংলা**-তে বর্ণনা করা হয়েছে।

---

## 1. Supported Discovery Options ([AcademicInputs.cs](../../CampusMate/Models/AcademicInputs.cs))

### A. Case-Insensitive Partial Search (`SearchText`)
[CourseService.GetCoursesAsync](../../CampusMate/Services/CourseService.cs)-এ ব্যবহারকারীর ইনপুট Trim করে `AcademicValidators.BuildContainsLikePattern` (`\` প্রথমে, তারপর `%` ও `_` এস্কেপ) দিয়ে `EF.Functions.Like(column, pattern, AcademicValidators.LikeEscapeCharacter)` চালানো হয় — যা তিনটি কলামে একসাথে আক্ষরিকভাবে খোঁজে:
- `CourseCode` (যেমন `"cse"` লিখলে `CSE 3101`, `CSE 3205` মেলে)
- `CourseName` (যেমন `"data"` লিখলে `Database Management Systems` মেলে)
- `InstructorName` (নাল-সেফ চেক `c.InstructorName != null && EF.Functions.Like(...)`)

### B. Credit-Hour Filter (`CourseCreditFilter`)
শুধু `Course` এনটিটির বাস্তব `CreditHours` কলাম ব্যবহার করে ৪টি ফিল্টার অপশন রাখা হয়েছে (কোনো অপ্রয়োজনীয় কাল্পনিক ক্যাটাগরি বানানো হয়নি):
- `All` (`"All Credit Hours"`)
- `UpToTwo` (`"1 – 2 Credits"` -> `<= 2.0`)
- `Three` (`"3 Credits"` -> `> 2.0 && <= 3.5`)
- `FourOrMore` (`"4+ Credits"` -> `> 3.5`)

### C. Sorting (`CourseSortOption`)
- `CourseCode`: কোড অনুসারে `A → Z` (`OrderBy(c => c.CourseCode)`)
- `CourseName`: কোর্সের নাম অনুসারে `A → Z`
- `CreditHours`: বেশি ক্রেডিট আগে (`OrderByDescending(c => c.CreditHours).ThenBy(c => c.CourseCode)`)
- `RecentlyAdded`: সাম্প্রতিক যোগ করা কোর্স আগে (`OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id)`)

---

## 2. Canceling Overlapping Queries (`_queryCts`)

যখন ব্যবহারকারী দ্রুত টাইপ করেন, প্রতিটি অক্ষরে `SearchText` setter কল হয়। [CoursesViewModel.TriggerFilterReload](../../CampusMate/ViewModels/CoursesViewModel.cs)-এ পুরোনো `CancellationTokenSource` বাতিল করে নতুন কুয়েরি চালানো হয়:
```csharp
_queryCts?.Cancel();
_queryCts?.Dispose();
_queryCts = new CancellationTokenSource();
PendingQueryTask = RunFilterReloadSafeAsync(_queryCts.Token);
```
এতে পুরোনো ধীর কুয়েরি কখনো নতুন ফলাফলকে ওভাররাইট করতে পারে না।

---

## 3. UI Result States

| State Property | Condition | What User Sees |
|---|---|---|
| `ShowEmptyCoursesState` | `!IsLoading && TotalCourseCount == 0 && !IsFormOpen` | `"No Courses Added Yet"` + `"Add Your First Course"` বাটন |
| `ShowNoMatchingResultsState` | `!IsLoading && TotalCourseCount > 0 && FilteredCourses.Count == 0` | `"No Matching Courses Found"` + `"Clear Search & Filters"` বাটন |
| `ShowCourseList` | `!IsLoading && FilteredCourses.Count > 0` | `FilteredCourses` কার্ড তালিকা + `CourseCountBadgeText` (`Showing X of Y Courses`) |
