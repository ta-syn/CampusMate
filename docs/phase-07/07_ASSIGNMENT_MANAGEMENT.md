# 07 — Assignment Management Guide (CampusMate)

This guide explains how **Assignment Management** works end-to-end in CampusMate — connecting the **Assignments** navigation workspace (`AssignmentsView` + `AssignmentsViewModel` + `AssignmentService`) to the real local SQLite `Assignments` table via `CourseId`.

*(সহজ বাংলা সারাংশ: Phase 07-এ কোর্স-ভিত্তিক অ্যাসাইনমেন্ট তৈরি, পড়া, সম্পাদনা, মুছে ফেলা, সার্চ/ফিল্টার/সর্টিং এবং অটোমেটিক Overdue ট্র্যাকিং সরাসরি SQLite ডাটাবেসের সাথে যুক্ত করা হয়েছে।)*

---

## 1. Entity Reused & Key Fields ([Assignment.cs](../CampusMate/Models/Assignment.cs))

CampusMate reuses the Phase 04 `Assignment` entity without creating duplicate tables or copying `CourseCode` / `CourseName` into `Assignments`:

- **`Id` (`int` PK):** Auto-incremented primary key.
- **`CourseId` (`int` FK):** Required foreign key referencing `Courses.Id` (`DeleteBehavior.Restrict` in [AssignmentConfiguration.cs](../CampusMate/Data/Configurations/AssignmentConfiguration.cs)).
- **`Title` (`string`):** Required, non-whitespace, max `160` characters.
- **`Description` (`string?`):** Optional deliverables, instructions, or grading notes, max `2000` characters.
- **`DueDate` (`DateTime`):** Calendar due date normalized to local midnight (`DateOnly.ToDateTime(TimeOnly.MinValue)`). Past due dates are intentionally allowed so students can record overdue or earlier semester work.
- **`Status` (`AssignmentStatus`):** Stored workflow status (`Pending`, `InProgress`, `Submitted`). Never manually saved as `Overdue`.
- **`Priority` (`TaskPriority`):** Urgency enum (`Low`, `Medium`, `High`).
- **`CreatedAt` & `UpdatedAt` (`DateTime`):** Automatic UTC audit timestamps displayed in local format in details cards.

---

## 2. Core Implementation Files

| Layer | File Path | Purpose |
|---|---|---|
| Models & Projections | [AssignmentExamModels.cs](../CampusMate/Models/AssignmentExamModels.cs) | `AssignmentInput`, `AssignmentListItem`, `AssignmentSummaryMetrics`, filters & sort enums |
| Calculations | [AcademicDeadlinesCalculator.cs](../CampusMate/Services/AcademicDeadlinesCalculator.cs) | Overdue detection, deadline badges, priority/status formatting & reminders |
| Validation | [AcademicValidators.cs](../CampusMate/Services/AcademicValidators.cs) | Shared field & service validation (`ValidateAssignment`, `NormalizeAssignment`) |
| Service Contract & Impl | [IAssignmentService.cs](../CampusMate/Services/IAssignmentService.cs) · [AssignmentService.cs](../CampusMate/Services/AssignmentService.cs) | Async CRUD, SQL search (`EF.Functions.Like`), multi-filter & predictable sorting |
| ViewModel | [AssignmentsViewModel.cs](../CampusMate/ViewModels/AssignmentsViewModel.cs) | Summary KPIs, discovery filters, inline details, quick-submit, form & delete dialog |
| View & Components | [AssignmentsView.axaml](../CampusMate/Views/Assignments/AssignmentsView.axaml) · [AssignmentForm.axaml](../CampusMate/Views/Components/AssignmentForm.axaml) · [AssignmentCard.axaml](../CampusMate/Views/Components/AssignmentCard.axaml) | Live UI workspace, form, cards & confirmation overlay |

---

## 3. CRUD, Discovery & Details Workflow

1. **Create:** Selecting a course, due date, title, priority (`Low`/`Medium`/`High`), and initial workflow status (`Pending`/`InProgress`/`Submitted`) saves cleanly via `AssignmentService.CreateAssignmentAsync`.
2. **Read & Inspect Details:** All rows load via `.Include(a => a.Course)` so `CourseCode` and `CourseName` are always current. Clicking **Details** opens an inline inspection panel displaying full description, due date, priority, stored status, calculated deadline badge, `CreatedAt`, `UpdatedAt`, and a **Mark Submitted** button.
3. **Search, Filter & Sort:**
   - **Search:** Case-insensitive SQL `LIKE` matching across `Title`, `Description`, `CourseCode`, and `CourseName`.
   - **Filters:** Status (`All`, `Pending`, `In Progress`, `Submitted`, `Overdue`), Priority (`All`, `Low`, `Medium`, `High`), and Course (`All Courses` or individual subject).
   - **Sorting:** Predictable ordering by `Due Date`, `Recently Added`, `Title`, `Priority`, or `Status`.
4. **Update & Safe Delete:** Editing prefills existing fields into `AssignmentForm` and updates `UpdatedAt`. Deleting requires `ConfirmationDialog` approval and removes **only** the `Assignment` row while leaving the parent `Course` intact.

---

## 4. Visual Previews

![Assignments Workspace Light Theme](./screenshots/assignments-light.png)
![Assignments Form Light Theme](./screenshots/assignment-form-light.png)
![Assignments Workspace Dark Theme](./screenshots/assignments-dark.png)
