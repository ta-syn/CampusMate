# 07 — Beginner Learning Notes: Assignments, Exams & Technical Concepts

This learning guide explains every core **Assignment**, **Exam**, and **C#/MVVM/EF Core** concept required in **Master Prompt 07 (Section 15)** using actual CampusMate code examples (with **বাংলা সহজ ব্যাখ্যা** notes).

---

## Part 1: Assignment Concepts

1. **What is assignment management?**
   A structured system for organizing coursework deliverables (`Assignment`) per course (`CourseId`) — tracking due dates, priorities, instructions, and progress from `Pending` -> `InProgress` -> `Submitted` *(সহজ বাংলা: কোর্স অনুযায়ী অ্যাসাইনমেন্টের শিরোনাম, শেষ তারিখ, গুরুত্ব ও কাজের ধাপ নিয়ন্ত্রণ করা)*।
2. **What is CRUD?**
   **C**reate (`CreateAssignmentAsync`), **R**ead (`GetAssignmentsAsync`, `GetAssignmentByIdAsync`), **U**pdate (`UpdateAssignmentAsync`), and **D**elete (`DeleteAssignmentAsync`) directly in SQLite.
3. **What is an enum?**
   A strongly typed set of named constants in C# (`TaskPriority { Low = 1, Medium = 2, High = 3 }`, `AssignmentStatus`, `ExamType`). Enums prevent typos like `"Hihg"` or `"Submited"`.
4. **What is assignment priority?**
   `TaskPriority` (`Low`, `Medium`, `High`) helps students rank urgent tasks when two assignments have similar due dates (`OrderBy(a => a.DueDate).ThenByDescending(a => a.Priority)`).
5. **What is an assignment workflow?**
   Moving work from **`Pending`** (not started) -> **`InProgress`** (working on it) -> **`Submitted`** (turned in).
6. **What is a calculated overdue status?**
   Rather than storing `Overdue` inside SQLite, `AcademicDeadlinesCalculator` calculates `daysDelta < 0 && !isSubmitted` live against today's local date — preserving whether the unfinished task is `Pending` or `InProgress`.
7. **What is deadline classification?**
   Mapping `daysDelta = dueDate.DayNumber - todayLocal.DayNumber` into readable categories: `Submitted`, `Overdue`, `Due Today`, `Due Tomorrow`, `Due Soon` (2–7 days left), and `Due in X days`.
8. **What is filtering by status?**
   In `AssignmentService.GetAssignmentsAsync`, `AssignmentFilterOption` narrows rows cleanly: choosing `Overdue` returns only unsubmitted past-due items (`Where(a => a.IsOverdue)`), while choosing `Pending` shows all active pending tasks (including overdue ones!).
9. **How does course-wise assignment management work?**
   Every `Assignment` references `CourseId` via a foreign key with `DeleteBehavior.Restrict`. Filtering by `SelectedCourseFilter` passes `courseId` straight into `query.Where(a => a.CourseId == courseId.Value)`.

---

## Part 2: Exam Concepts

1. **How is an exam stored?**
   As an `Exam` row in the SQLite `Exams` table with `CourseId` (`FK`), `Title`, `ExamDate` (`TEXT`), `ExamType` (`TEXT`), optional `Location`, optional `Notes`, and `CreatedAt` (UTC).
2. **What is an exam type?**
   The `ExamType` enum (`Quiz`, `ClassTest`, `Midterm`, `Final`, `Practical`, `Presentation`, `Other`, plus legacy `LabTest`), stored as human-readable strings in SQLite.
3. **How does an exam countdown work?**
   Using pure calendar days: `daysUntil = examDate.DayNumber - todayLocal.DayNumber` -> `0` renders `"Exam today"`, `1` renders `"Exam tomorrow"`, `3` renders `"Exam in 3 days"`, and `< 0` renders `"Exam date passed"`.
4. **How do we distinguish upcoming and completed exams?**
   `IsUpcoming` is `daysUntil >= 0` (today or future calendar dates); `IsCompleted` is `daysUntil < 0` (dates in the past), placed separately under *Upcoming Exams* vs *Completed Exam Dates (History)*.
5. **Why should we not assume a past exam means passed or failed?**
   A calendar date only tells us **when** the exam occurred, never the student's marks, attendance at the hall, or grade. Showing `"Exam date passed"` stays honest and avoids fabricating grades.

---

## Part 3: Technical Concepts (Real CampusMate Examples)

- **LINQ (`Where`, `OrderBy`, `Select`):**
  ```csharp
  // Filtering + Projecting + Sorting in AssignmentService.cs
  var entities = await query.Where(a => a.CourseId == courseId.Value).ToListAsync(ct);
  var items = entities.Select(a => AcademicDeadlinesCalculator.ToAssignmentListItem(a, todayLocal));
  ```
  `Where` filters rows, `Select` transforms entities into `AssignmentListItem` projections, and `OrderBy` / `ThenByDescending` sorts results predictably.
- **`ObservableCollection<T>` & Data Binding:** `FilteredAssignments`, `UpcomingExams`, and `CompletedExams` notify Avalonia's UI automatically whenever `.Clear()` / `.Add(...)` updates items after CRUD or filtering.
- **`async` / `await`:** Every database query uses `ToListAsync`, `FirstOrDefaultAsync`, `AnyAsync`, and `SaveChangesAsync` so file I/O never freezes the desktop UI thread.
- **Dependency Injection & Service Layer:** `ServiceRegistration` registers `IAssignmentService` and `IExamService` as Singletons and injects them into Transient `AssignmentsViewModel` and `ExamsViewModel`.
- **Database Persistence & Entity Tracking:** `CreateAssignmentAsync` adds a tracked object via `context.Assignments.Add(entity)`; `UpdateAssignmentAsync` fetches the existing tracked row (`FirstOrDefaultAsync`) and updates `UpdatedAt` before `SaveChangesAsync()`.
- **ViewModel Command & Form Validation:** `SaveAssignmentCommand` (`AsyncRelayCommand`) runs `AcademicValidators.ValidateAssignment(input)` first, populates `TitleError` / `DueDateError` on failure while preserving user inputs, and prevents double-clicks with `IsSaving`.
