# 07 — Exam Management Guide (English + বাংলা)

> **Phase 07 পরীক্ষা ব্যবস্থাপনা গাইড (`Exams`)**  
> Explains how CampusMate stores course exam entries cleanly in SQLite, categorizes 7 academic exam formats, derives live calendar-day countdowns, and separates upcoming tests from historical completed dates cleanly.  
> *(বাংলা সারসংক্ষেপ: Quiz, Class Test, Midterm, Final, Practical, Presentation ও Other পরীক্ষার তারিখ সংরক্ষণ, লাইভ কাউন্টডাউন (`Exam today`/`Exam in X days`) এবং অতীতের পরীক্ষার জন্য মিথ্যা পাস/ফেল না দেখানোর নীতি এখানে ব্যাখ্যা করা হয়েছে।)*

---

## 1. Reused Entity & Exam Categories ([Exam.cs](../../CampusMate/Models/Exam.cs), [DatabaseEnums.cs](../../CampusMate/Models/DatabaseEnums.cs))

CampusMate reuses the existing SQLite `Exams` table cleanly without extra schema migrations:
- **`Id` (`int` PK)** & **`CourseId` (`int` FK -> `Courses.Id`, `DeleteBehavior.Restrict`)**
- **`Title` (`string`):** Required exam title (`MaxLength 160`).
- **`ExamDate` (`DateTime`):** Normalized local calendar midnight (`dateOnly.ToDateTime(TimeOnly.MinValue)`).
- **`ExamType` (`ExamType` TEXT enum, `MaxLength 24`):** Supports `Quiz`, `ClassTest` (*Class Test*), `Midterm`, `Final`, `Practical`, `Presentation`, and `Other` (plus keeping `LabTest` readable for Phase 04 test compatibility).
- **`Location` (`string?`):** Optional room/building/seat info (`MaxLength 120`).
- **`Notes` (`string?`):** Optional syllabus topics or exam instructions (`MaxLength 1500`).
- **`CreatedAt` (`DateTime`):** UTC insert timestamp.

> **Honest Calendar-Day Design:** Because `Exams` stores a date without a synthetic start-time column, `AcademicDeadlinesCalculator` derives exact calendar countdowns (`Exam today`, `Exam tomorrow`, `Exam in X days`, `Exam date passed`) rather than fabricating guessed exam hours! *(বাংলা: ভুয়া পরীক্ষার সময় না বানিয়ে আসল ক্যালেন্ডার দিন অনুযায়ী নিখুঁত কাউন্টডাউন দেখানো হয়।)*

---

## 2. Core Implementation Files (ফাইল পরিচিতি)

| Layer | File Path | Responsibility (English + বাংলা) |
|---|---|---|
| Models | [AssignmentExamModels.cs](../../CampusMate/Models/AssignmentExamModels.cs) | `ExamInput`, `ExamListItem`, `ExamSummaryMetrics`, `ExamStatusFilter`, `ExamSortOption` *(পরীক্ষার ইনপুট ও তালিকা মডেল)* |
| Countdown Math | [AcademicDeadlinesCalculator.cs](../../CampusMate/Services/AcademicDeadlinesCalculator.cs) | `ToExamListItem`, `SummarizeExams`, `FormatExamType`, `BuildInAppReminders` *(দিন ও লেবেল হিসাব)* |
| Shared Validators | [AcademicValidators.TasksAndNotes.cs](../../CampusMate/Services/AcademicValidators.TasksAndNotes.cs) | Shared `ValidateExam`, `NormalizeExam` & `LIKE` escaping *(ইনপুট যাচাই)* |
| Service | [IExamService.cs](../../CampusMate/Services/IExamService.cs) · [ExamService.cs](../../CampusMate/Services/ExamService.cs) | Async CRUD, multi-field SQLite search, status/type filters & sorting *(SQLite সেবা)* |
| ViewModel | [ExamsViewModel.cs](../../CampusMate/ViewModels/ExamsViewModel.cs) | KPI cards, exam reminders, Upcoming vs Completed lists, inline details & delete modal *(স্টেট ও কমান্ড)* |
| View & Components | [ExamsView.axaml](../../CampusMate/Views/Exams/ExamsView.axaml) · [ExamForm.axaml](../../CampusMate/Views/Components/ExamForm.axaml) · [ExamCard.axaml](../../CampusMate/Views/Components/ExamCard.axaml) | Accessible Light/Dark cards & 2-row filter bar *(ইউজার ইন্টারফেস)* |

---

## 3. Search, Filters & Historical Honesty (খোঁজা ও ইতিহাস পৃথকীকরণ)

- **Upcoming Exams (`ExamDate >= todayLocal`, `daysUntil >= 0`):** Sorted ascending chronologically (`NearestFirst`) cleanly by default so tomorrow's exam sits first. *(আসন্ন পরীক্ষা সবার উপরে থাকে।)*
- **Completed Exam Dates (`ExamDate < todayLocal`, `daysUntil < 0`):** Displayed separately under *Completed Exam Dates (History)* labeled `"Exam date passed"` — **never** guessing Pass/Fail or scores! *(তারিখ পার হওয়া পরীক্ষাকে মিথ্যা পাস/ফেল বলা হয় না, শুধু ইতিহাস হিসেবে রাখা হয়।)*
- **Discovery:** Parameterized escaped search (`BUG-04`) across `Title`, `Location`, `Notes`, `CourseCode`, and `CourseName`, paired with Status, Type & Course dropdown filters and 4 sort modes.

---

## 4. Visual Previews

![Exams Workspace Light Theme](../screenshots/exams-light.png)
![Exams Form Light Theme](../screenshots/exam-form-light.png)
![Exams Workspace Dark Theme](../screenshots/exams-dark.png)
