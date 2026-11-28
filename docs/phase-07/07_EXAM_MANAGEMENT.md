# 07 — Exam Management Guide (CampusMate)

This guide explains how **Exam Management** works in CampusMate — scheduling course exams, categorizing assessment types, computing accurate calendar-day countdowns, separating upcoming vs completed exam dates, and integrating with SQLite and Dashboard.

*(সহজ বাংলা সারাংশ: Phase 07-এ Quiz, Class Test, Midterm, Final, Practical, Presentation ও Other পরীক্ষার তারিখ SQLite-এ সংরক্ষণ, ক্যালেন্ডার দিন অনুযায়ী countdown গণনা এবং Upcoming বনাম Completed পরীক্ষা আলাদাভাবে দেখানো হয়েছে।)*

---

## 1. Entity Reused & Exam Types ([Exam.cs](../CampusMate/Models/Exam.cs), [DatabaseEnums.cs](../CampusMate/Models/DatabaseEnums.cs))

CampusMate reuses the existing SQLite `Exams` table without adding unnecessary columns or forcing a risky schema reset:

- **`Id` (`int` PK)** & **`CourseId` (`int` FK -> `Courses.Id`, `DeleteBehavior.Restrict`)**
- **`Title` (`string`):** Required exam title (max `160` characters).
- **`ExamDate` (`DateTime`):** Normalized local calendar date (`dateOnly.ToDateTime(TimeOnly.MinValue)`).
- **`ExamType` (`ExamType` enum stored as `TEXT`, max `24`):**
  - Phase 07 supports all 7 recommended academic categories: `Quiz`, `ClassTest` (*Class Test*), `Midterm`, `Final`, `Practical`, `Presentation`, and `Other` (while keeping `LabTest` readable for Phase 04 backward compatibility).
- **`Location` (`string?`):** Optional room, building, or seat number (max `120` chars).
- **`Notes` (`string?`):** Optional syllabus coverage or rules (max `1500` chars).
- **`CreatedAt` (`DateTime`):** UTC creation timestamp.

> **Design Honesty (Why No Fake Clock Times):** Because `Exams` stores a calendar `ExamDate` without a separate exam start-time column, `AcademicDeadlinesCalculator` calculates countdowns strictly by **calendar days** (`Exam today`, `Exam tomorrow`, `Exam in X days`, `Exam date passed`) rather than inventing a synthetic start time or adding an unnecessary migration.

---

## 2. Core Implementation Files

| Layer | File Path | Purpose |
|---|---|---|
| Models | [AssignmentExamModels.cs](../CampusMate/Models/AssignmentExamModels.cs) | `ExamInput`, `ExamListItem`, `ExamSummaryMetrics`, `ExamStatusFilter`, `ExamSortOption` |
| Countdown Math | [AcademicDeadlinesCalculator.cs](../CampusMate/Services/AcademicDeadlinesCalculator.cs) | `ToExamListItem`, `SummarizeExams`, `FormatExamType`, `BuildInAppReminders` |
| Validation | [AcademicValidators.cs](../CampusMate/Services/AcademicValidators.cs) | Shared `ValidateExam` and `NormalizeExam` rules |
| Service | [IExamService.cs](../CampusMate/Services/IExamService.cs) · [ExamService.cs](../CampusMate/Services/ExamService.cs) | Async CRUD, SQL search (`EF.Functions.Like`), filters (`All`/`Upcoming`/`Completed`) & sorting |
| ViewModel | [ExamsViewModel.cs](../CampusMate/ViewModels/ExamsViewModel.cs) | KPI cards, exam alerts, split Upcoming vs Completed collections, details panel & delete dialog |
| View & Components | [ExamsView.axaml](../CampusMate/Views/Exams/ExamsView.axaml) · [ExamForm.axaml](../CampusMate/Views/Components/ExamForm.axaml) · [ExamCard.axaml](../CampusMate/Views/Components/ExamCard.axaml) | Clean academic UI matching Light & Dark themes |

---

## 3. Search, Filtering, Sorting & Historical Separation

- **Upcoming Exams:** Any exam whose normalized `ExamDate >= todayLocal` (`daysUntil >= 0`), sorted chronologically by default (`NearestFirst`).
- **Completed Exam Dates (History):** Any exam with `ExamDate < todayLocal` (`daysUntil < 0`) displays `"Exam date passed"` in a separate history section. CampusMate **never assumes** a past exam means the student passed or failed and never invents grades or scores.
- **Discovery Tools:** Search across `Title`, `Location`, `Notes`, `CourseCode`, and `CourseName`; filter by `Status` (`All`, `Upcoming`, `Completed`), `ExamType`, or `Course`; sort by `Nearest First`, `Latest First`, `Recently Added`, or `Title`.

---

## 4. Visual Previews

![Exams Workspace Light Theme](./screenshots/exams-light.png)
![Exams Form Light Theme](./screenshots/exam-form-light.png)
![Exams Workspace Dark Theme](./screenshots/exams-dark.png)
