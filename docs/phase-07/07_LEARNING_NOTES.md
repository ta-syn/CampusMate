# 07 — Beginner Learning Notes: Assignments, Exams & Core C# (English + বাংলা)

> **Phase 07 শেখার সম্পূর্ণ সহজ গাইড (English + বাংলা)**  
> Explains every **Assignment**, **Exam**, and **C# / MVVM / EF Core** concept from Phase 07 cleanly with real CampusMate source examples.  
> *(বাংলা সারসংক্ষেপ: প্রজেক্টের অ্যাসাইনমেন্ট ধাপ, ডাইনামিক `Overdue`, পরীক্ষার কাউন্টডাউন, `enum`, `LINQ`, `async/await`, এবং `Dependency Injection` কীভাবে একসাথে কাজ করে তা সহজ উদাহরণে শেখার জন্য এই নোট তৈরি।)*

---

## Part 1: Assignment Concepts (অ্যাসাইনমেন্ট সম্পর্কিত ধারণা)

1. **What is Assignment Management?** Structured coursework tracking per `Course` (`CourseId`) logging deliverables, deadlines, priority levels, and completion progress from `Pending` -> `InProgress` -> `Submitted`. *(বাংলা: প্রতিটি কোর্সের কাজের শেষ তারিখ, গুরুত্ব ও অবস্থার হিসাব রাখা।)*
2. **What is CRUD?** **C**reate (`CreateAssignmentAsync`), **R**ead (`GetAssignmentsAsync`, `GetAssignmentByIdAsync`), **U**pdate (`UpdateAssignmentAsync`), and **D**elete (`DeleteAssignmentAsync`) backed by SQLite. *(বাংলা: ডাটাবেসে তথ্য যোগ, পড়া, পরিবর্তন ও মোছা।)*
3. **Why Use Enums?** Named typed constants (`TaskPriority`, `AssignmentStatus`, `ExamType`) eliminate fragile typos like `"Hihg"` or `"Submited"` at compile time! *(বাংলা: বানান ভুল এড়াতে নির্দিষ্ট মানের তালিকা ব্যবহার করা।)*
4. **How Does Priority Help?** Sorting breaks ties cleanly via `OrderBy(a => a.DueDate).ThenByDescending(a => a.Priority)` so high-priority tasks due soon rank above minor tasks. *(বাংলা: জরুরি কাজগুলো যেন তালিকার ওপরে থাকে তা নিশ্চিত করে।)*
5. **What Is Assignment Workflow?** Transitions logically from `Pending` (not started) -> `InProgress` (working) -> `Submitted` (finished). *(বাংলা: কাজটির বর্তমান বাস্তব অবস্থা ট্র্যাক করা।)*
6. **What Is Dynamic `Overdue` Status?** Instead of freezing stale flags in DB, `AcademicDeadlinesCalculator` calculates `daysDelta < 0 && !isSubmitted` cleanly at runtime while keeping underlying `Pending`/`InProgress` info! *(বাংলা: তারিখ মিলিয়ে তাৎক্ষণিক Overdue দেখানো।)*
7. **Deadline Classification Thresholds:** Classifies `daysDelta = dueDate.DayNumber - todayLocal.DayNumber` into `Submitted`, `Overdue`, `Due Today` (`0`), `Due Tomorrow` (`1`), `Due Soon` (`2..7`), or `Due in X days`. *(বাংলা: কত দিন বাকি তা অনুযায়ী রঙ ও টেক্সট নির্ধারণ।)*
8. **Pending vs Overdue Filters:** Choosing `Overdue` shows `!IsSubmitted && daysDelta < 0`; choosing `Pending` displays all unstarted work (including unsubmitted overdue tasks so nothing hides!). *(বাংলা: বকেয়া হয়ে গেলেও পেন্ডিং তালিকায় থেকে যায় যাতে ভুলে বাদ না পড়ে।)*
9. **Course Foreign Key Safety (`Restrict`):** Assignments belong strictly to enrolled Courses (`CourseId FK`); deleting a course owning assignments is blocked safely unless assignments delete first! *(বাংলা: কোর্স মুছে অ্যাসাইনমেন্ট হারানো ঠেকায়।)*

---

## Part 2: Exam Concepts (পরীক্ষা সম্পর্কিত ধারণা)

1. **How Is an Exam Persisted?** Stored inside SQLite `Exams` with `CourseId` (`FK`), `Title`, normalized `ExamDate` (`TEXT`), `ExamType` (`TEXT`), optional `Location`, syllabus `Notes`, and `CreatedAt` (`UTC`). *(বাংলা: কোর্স আইডিসহ পরীক্ষার সব তথ্য টেবিলে সেভ হয়।)*
2. **Exam Categories:** `Quiz`, `ClassTest`, `Midterm`, `Final`, `Practical`, `Presentation`, `Other` (plus legacy `LabTest`), stored cleanly as readable strings! *(বাংলা: ৭ ধরনের পরীক্ষার নাম টেক্সট আকারে সংরক্ষিত থাকে।)*
3. **Calendar-Day Countdown Formula:** `daysUntil = examDate.DayNumber - todayLocal.DayNumber` computes `"Exam today"` (`0`), `"Exam tomorrow"` (`1`), `"Exam in 3 days"` (`3`), or `"Exam date passed"` (`< 0`). *(বাংলা: ক্যালেন্ডারের দিন বিয়োগ করে সঠিক বাকি দিন দেখানো।)*
4. **Upcoming vs Completed Split:** `IsUpcoming` (`daysUntil >= 0`) sits in Upcoming & Dashboard; `IsCompleted` (`daysUntil < 0`) moves cleanly into Completed History. *(বাংলা: ভবিষ্যতের ও অতীতের পরীক্ষা আলাদা রাখা।)*
5. **Honesty About Unrecorded Grades:** Past calendar dates prove only time elapsed — NEVER whether someone attended, passed, or failed. Displaying `"Exam date passed"` stays honest without fabricating marks! *(বাংলা: নম্বর ইনপুট না থাকায় ভুয়া পাস/ফেল তৈরি করা হয় না।)*

---

## Part 3: Technical Concepts in Real Code (প্রযুক্তিগত বাস্তবায়ন)

```csharp
// LINQ Filtering + Projection + Sorting inside AssignmentService.cs
var entities = await query.Where(a => a.CourseId == courseId.Value).ToListAsync(ct);
var items = entities.Select(a => AcademicDeadlinesCalculator.ToAssignmentListItem(a, todayLocal));
```
- **LINQ:** `Where` filters inside SQL, `Select` maps entities cleanly to display projections, and `OrderBy` sorts deterministically. *(SQLite কুয়েরি ও প্রজেকশন সহজ করে।)*
- **`ObservableCollection<T>` & `x:DataType`:** Notifies AXAML `ItemsControl` rows dynamically while validating binding paths at build time. *(পর্দায় তাৎক্ষণিক আপডেট ও কম্পাইল চেক।)*
- **`async` / `await` & `CancellationToken`:** Offloads SQLite queries cleanly without stalling UI interactions or letting old searches overwrite new typing. *(অ্যাপ হ্যাং হওয়া থামায়।)*
- **Singleton Services + Transient Pages (`DI`):** `IAssignmentService` & `IExamService` share SQLite cleanly while Transient ViewModels guarantee fresh reloads whenever opening a tab. *(ড্যাশবোর্ড সবসময় টাটকা তথ্য পায়।)*
- **Validation Preserving Drafts:** `AcademicValidators` populates field errors while leaving typed boxes untouched so mistakes fix cleanly in one edit! *(ভুলে লিখলেও ফর্মের লেখা হারায় না।)*
