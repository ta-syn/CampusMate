# 07 — Assignment Management Guide (English + বাংলা)

> **Phase 07 অ্যাসাইনমেন্ট ব্যবস্থাপনা গাইড**  
> Explains end-to-end **Assignment Management** across UI Views, `AssignmentsViewModel`, `AcademicValidators`, `AcademicDeadlinesCalculator`, and `AssignmentService` linked via `CourseId` to SQLite's `Assignments` table.  
> *(বাংলা সারসংক্ষেপ: Phase 07-এ কোর্সভিত্তিক অ্যাসাইনমেন্ট তৈরি, পড়া, পরিবর্তন, মুছে ফেলা, নিরাপদ সার্চ, মাল্টি-ফিল্টার, সর্টিং এবং স্বয়ংক্রিয় `Overdue` শনাক্তকরণ সরাসরি SQLite-এর সাথে যুক্ত করা হয়েছে।)*

---

## 1. Entity Reused & Key Fields ([Assignment.cs](../../CampusMate/Models/Assignment.cs))

CampusMate reuses the Phase 04 `Assignment` schema cleanly without duplicating `CourseCode` or `CourseName`:

- **`Id` (`int` PK):** Auto-incremented primary key.
- **`CourseId` (`int` FK):** Required foreign key referencing `Courses.Id` (`DeleteBehavior.Restrict` inside [AssignmentConfiguration.cs](../../CampusMate/Data/Configurations/AssignmentConfiguration.cs)). *(কোর্স ভুল করে ডিলিট হলে অ্যাসাইনমেন্ট হারাবে না।)*
- **`Title` (`string`):** Required non-whitespace title (`MaxLength 160`).
- **`Description` (`string?`):** Optional instructions or deliverables (`MaxLength 2000`).
- **`DueDate` (`DateTime`):** Normalized local calendar midnight (`DateOnly.ToDateTime(TimeOnly.MinValue)`). Past dates remain allowed so overdue/missed tasks can still be recorded cleanly. *(আগের তারিখ দিয়েও বকেয়া কাজ যোগ করা যায়।)*
- **`Status` (`AssignmentStatus`):** Persisted workflow status (`Pending`, `InProgress`, `Submitted`). Never manually stored as `Overdue`. *(ডাটাবেসে কখনোই স্থির `Overdue` সেভ থাকে না।)*
- **`Priority` (`TaskPriority`):** `Low`, `Medium`, `High`.
- **`CreatedAt` & `UpdatedAt` (`DateTime`):** UTC audit timestamps converted cleanly to local display format inside details cards.

---

## 2. Core Implementation Stack (স্তর অনুযায়ী ফাইল পরিচিতি)

| Layer | File Path | Purpose (English + বাংলা) |
|---|---|---|
| DTOs & Projections | [AssignmentExamModels.cs](../../CampusMate/Models/AssignmentExamModels.cs) | `AssignmentInput`, `AssignmentListItem`, `AssignmentSummaryMetrics`, filters & sorts *(ইনপুট ও ডিসপ্লে মডেল)* |
| Deadline Math | [AcademicDeadlinesCalculator.cs](../../CampusMate/Services/AcademicDeadlinesCalculator.cs) | Overdue detection, `Due Today`/`Due Soon` labels & non-mutating reminders *(তারিখ ও লেবেল হিসাব)* |
| Shared Validators | [AcademicValidators.TasksAndNotes.cs](../../CampusMate/Services/AcademicValidators.TasksAndNotes.cs) | `ValidateAssignment`, `NormalizeAssignment` & `BUG-04` wildcard escaping *(ফর্ম ও সার্ভিস ভ্যালিডেশন)* |
| Service Layer | [IAssignmentService.cs](../../CampusMate/Services/IAssignmentService.cs) · [AssignmentService.cs](../../CampusMate/Services/AssignmentService.cs) | Async CRUD, `.Include(a => a.Course)`, SQLite `LIKE`, filters & deterministic sorts *(ডাটাবেস অপারেশন)* |
| ViewModel | [AssignmentsViewModel.cs](../../CampusMate/ViewModels/AssignmentsViewModel.cs) | KPI cards, 2-row filters, inline details, quick Submit, inline editor & confirm dialog *(UI স্টেট ও কমান্ড)* |
| Views & Cards | [AssignmentsView.axaml](../../CampusMate/Views/Assignments/AssignmentsView.axaml) · [AssignmentForm.axaml](../../CampusMate/Views/Components/AssignmentForm.axaml) · [AssignmentCard.axaml](../../CampusMate/Views/Components/AssignmentCard.axaml) | Clean XAML screens styled dynamically for Light & Dark *(ভিজ্যুয়াল UI)* |

---

## 3. CRUD, Discovery & Details Workflow (কাজের ধাপসমূহ)

1. **Create (যোগ করা):** Pick a course, calendar date, title, priority (`Low`/`Medium`/`High`), and workflow state (`Pending`/`InProgress`/`Submitted`) -> validates cleanly without wiping drafts on mistake -> saves via `CreateAssignmentAsync`. *(ভুল ইনপুটে ফর্ম খালি না করেই লাল এরর দেখায়।)*
2. **Read & Details (পড়া ও বিস্তারিত দেখা):** Queries `.Include(a => a.Course)` eagerly so renamed courses update everywhere immediately. Clicking **Details** opens an inline panel showing full description, priority, calculated deadline badge, timestamps, and a one-click **Mark Submitted** button. *(এক ক্লিকে বিস্তারিত পড়া ও দ্রুত `Submitted` করা যায়।)*
3. **Search, Filter & Sort:** Case-insensitive SQLite `LIKE` across `Title`, `Description`, `CourseCode`, & `CourseName` (escaped via `ESCAPE '\'`), filtered by Status/Priority/Course, and sorted by `Due Date`, `Recently Added`, `Title`, `Priority`, or `Status`. *(৪টি ফিল্ডে নিরাপদ সার্চ ও একাধিক ফিল্টার একসাথে চলে।)*
4. **Update & Safe Delete:** Edit pre-fills existing values cleanly and updates `UpdatedAt`; Delete requires `ConfirmationDialog` consent and deletes strictly that `Assignment` while leaving parent `Course` intact. *(সতর্ক কনফার্মেশন ছাড়া কোনো অ্যাসাইনমেন্ট মোছা হয় না।)*

---

## 4. Visual Previews

![Assignments Workspace Light Theme](../screenshots/assignments-light.png)
![Assignments Form Light Theme](../screenshots/assignment-form-light.png)
![Assignments Workspace Dark Theme](../screenshots/assignments-dark.png)
