# 09 — Integration Testing Guide (English + বাংলা)

> **ইন্টিগ্রেশন টেস্টিং গাইড (`ViewModel -> Service -> EF Core -> Real Temp SQLite`)**  
> Explains how CampusMate verifies every application layer working together end-to-end against real isolated SQLite files wired identically to production DI (`ServiceRegistration.ConfigureServices(services, tempDbPath)`).  
> *(বাংলা সারসংক্ষেপ: প্রতিটি ছোট ফাংশন একা ঠিক চললেও, ViewModel -> Service -> EF Core -> SQLite একসাথে জোড়া দিলে ফরেন-কি বা ইনডেক্সের কারণে সমস্যা হতে পারে। তাই পুরো চেইনটি আসল টেম্প SQLite ফাইলে একসাথে পরীক্ষা করা হয়েছে।)*

---

## 1. Test Isolation Pattern via Temporary GUID SQLite Databases (`IDisposable`)

Every test class inherits/implements `IDisposable` and creates an isolated temporary database path inside the OS temp folder rather than touching AppData:
```csharp
_tempDbPath = Path.Combine(
    Path.GetTempPath(),
    "CampusMateTests",
    $"qa_{Guid.NewGuid():N}.db");

var services = new ServiceCollection();
ServiceRegistration.ConfigureServices(services, _tempDbPath);
```
When the test finishes, `Dispose()` deletes `${_tempDbPath}*` (`.db`, `.db-wal`, `.db-shm`).
- **বাংলা সুবিধা:** প্রতিটি টেস্ট আলাদা ফাইল ব্যবহার করে, তাই এক টেস্ট আরেকটিকে নষ্ট করে না (Order-Independent), আর ব্যবহারকারীর আসল `~/Library/Application Support/CampusMate/campusmate.db` সবসময় `0` টেস্ট ডেটাসহ নিরাপদ থাকে!

---

## 2. Verified Cross-Layer Workflows Across All 10 Modules (সব মডিউলের ইন্টিগ্রেশন কভারেজ)

| Integration Test Fixture | End-to-End Scope Verified (English + বাংলা) |
|---|---|
| [StudentProfileManagementTests.cs](../../CampusMate.Tests/StudentProfileManagementTests.cs) | `ProfileViewModel -> StudentService -> SQLite Students`: single active profile rule, unique `StudentId`/`Email`, modal confirm delete. *(একক প্রোফাইল ও ডুপ্লিকেট আইডি প্রতিরোধ।)* |
| [CourseManagementTests.cs](../../CampusMate.Tests/CourseManagementTests.cs) | `CoursesViewModel -> CourseService -> SQLite Courses`: case-insensitive unique `CourseCode`, search/sort, FK block. *(কোর্স সার্চ, সর্ট ও ডিলিট সুরক্ষা।)* |
| [ClassRoutineTests.cs](../../CampusMate.Tests/ClassRoutineTests.cs) | `RoutineViewModel -> ClassRoutineService -> SQLite`: `Restrict` FK, live half-open DB time collision checks, edit self-exclusion. *(একই সময়ের ক্লাস আটকানো।)* |
| [AttendanceManagementTests.cs](../../CampusMate.Tests/AttendanceManagementTests.cs) | `AttendanceViewModel -> AttendanceService -> SQLite`: composite `(CourseId, ClassDate)` uniqueness & auto-switch to Update mode. *(উপস্থিতির % ও ডুপ্লিকেট তারিখ মোড পরিবর্তন।)* |
| [AssignmentManagementTests.cs](../../CampusMate.Tests/AssignmentManagementTests.cs) | `AssignmentsViewModel -> AssignmentService -> SQLite`: `Restrict` FK, quick Submit action, inline details card, confirm delete. *(ডায়নামিক Overdue ও দ্রুত Submit।)* |
| [ExamManagementTests.cs](../../CampusMate.Tests/ExamManagementTests.cs) | `ExamsViewModel -> ExamService -> SQLite`: 7 `ExamType` filters, upcoming vs completed history split, calendar sorting. *(আসন্ন ও অতীত পরীক্ষার পৃথক হিসাব।)* |
| [NotesManagementTests.cs](../../CampusMate.Tests/NotesManagementTests.cs) | `NotesViewModel -> NoteService -> SQLite`: nullable `CourseId?` (`SetNull` note survival), pin sorting, 5 sort modes, dirty-edit warning. *(পিন ও সেভ ছাড়া বের হওয়ার সুরক্ষা।)* |
| [StudyPlannerTests.cs](../../CampusMate.Tests/StudyPlannerTests.cs) | `StudyPlannerViewModel -> StudyPlannerService -> SQLite`: Mon–Sun weekly grouping, `TodayTasks`, Complete/Reopen progress %. *(সাপ্তাহিক বোর্ড ও প্রগ্রেস বার আপডেট।)* |
| [ThemeAndDashboardTests.cs](../../CampusMate.Tests/ThemeAndDashboardTests.cs) | `DashboardViewModel -> DashboardService -> All 8 Tables`: live KPI refresh after CRUD updates & Live Light/Dark switch. *(সব মডিউলের লাইভ ড্যাশবোর্ড আপডেট।)* |
| [QualityAssuranceTests.cs](../../CampusMate.Tests/QualityAssuranceTests.cs) | Multi-container cold restart (Session 1 -> dispose -> fresh Session 2 `ServiceProvider`) + `BUG-01`–`BUG-08` proof. *(অ্যাপ বন্ধ-চালুতে পূর্ণ ডেটা পুনরুদ্ধার।)* |
