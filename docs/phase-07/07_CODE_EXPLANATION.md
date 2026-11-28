# 07 — Code Explanation (Every Key New & Updated File)

This file documents every important new or updated code file in Phase 07 — exact file path, responsibility, main classes, properties, methods, dependencies, connections, real code examples, and Viva takeaways.

---

## 1. Domain Enums Updated
- **Exact File Path:** [CampusMate/Models/DatabaseEnums.cs](../CampusMate/Models/DatabaseEnums.cs)
- **Responsibility:** Holds SQLite string-mapped domain enums (`AssignmentStatus`, `ExamType`, `TaskPriority`, `AttendanceStatus`).
- **What Changed:** Added `AssignmentStatus.Submitted = 5` (preserving `Completed = 3` and `Overdue = 4` for Phase 04 compatibility) and `ExamType.ClassTest = 7`, `ExamType.Practical = 8` (preserving `LabTest = 4`).
- **Viva Takeaway:** Why `AssignmentStatus.Overdue` exists only as a legacy Phase 04 value and is never persisted by Phase 07 workflows.

---

## 2. Phase 07 Models, Projections & Filter Enums
- **Exact File Path:** [CampusMate/Models/AssignmentExamModels.cs](../CampusMate/Models/AssignmentExamModels.cs)
- **Responsibility:** Strongly typed transfer inputs (`AssignmentInput`, `ExamInput`), filter/sort enums (`AssignmentFilterOption`, `AssignmentSortOption`, `ExamStatusFilter`, `ExamSortOption`), UI projections (`AssignmentListItem`, `ExamListItem`), summary records (`AssignmentSummaryMetrics`, `ExamSummaryMetrics`), and in-app alerts (`DeadlineAlertItem`).
- **Important Properties:** `AssignmentListItem.IsOverdue`, `IsSubmitted`, `StoredStatus`, `DeadlineLabel`, `TimestampsSummary`; `ExamListItem.IsUpcoming`, `IsCompleted`, `CountdownLabel`, `ExamTypeLabel`.
- **Connections:** Returned by `AssignmentService` & `ExamService`, bound directly inside `AssignmentsView`, `ExamsView`, and `DashboardView`.

---

## 3. Shared Deadlines, Overdue & Exam Countdown Engine
- **Exact File Path:** [CampusMate/Services/AcademicDeadlinesCalculator.cs](../CampusMate/Services/AcademicDeadlinesCalculator.cs)
- **Responsibility:** Single pure calculation source for local calendar-date normalization, assignment deadline states, summary counts, exam countdown strings, and non-mutating alerts.
- **Important Methods:** `NormalizeToLocalDate`, `ToAssignmentListItem`, `SummarizeAssignments`, `ToExamListItem`, `SummarizeExams`, `BuildInAppReminders`, `FormatExamType`, `IsSubmittedStatus`.
- **Code Example:**
  ```csharp
  var dueDate = NormalizeToLocalDate(assignment.DueDate);
  var daysDelta = dueDate.DayNumber - todayLocal.DayNumber;
  ```
- **Viva Takeaway:** Using `DateOnly.DayNumber` arithmetic prevents DST/UTC hour drift when determining `Due Today`, `Due Tomorrow`, `Exam in 3 days`, and `Overdue`.

---

## 4. Validation Rules
- **Exact File Path:** [CampusMate/Services/AcademicValidators.cs](../CampusMate/Services/AcademicValidators.cs)
- **Important Constants & Methods:** `AssignmentTitleMaxLength = 160`, `AssignmentDescriptionMaxLength = 2000`, `ExamTitleMaxLength = 160`, `ExamLocationMaxLength = 120`, `ExamNotesMaxLength = 1500`; `ValidateAssignment`, `NormalizeAssignment`, `ValidateExam`, `NormalizeExam`.
- **Viva Takeaway:** Past due/exam dates are explicitly accepted (`Year >= 2000`), while whitespace titles, invalid courses, or attempting to manually save `AssignmentStatus.Overdue` are blocked cleanly.

---

## 5. Assignment & Exam Service Layer
- **Exact File Paths:**
  - [CampusMate/Services/IAssignmentService.cs](../CampusMate/Services/IAssignmentService.cs) · [CampusMate/Services/AssignmentService.cs](../CampusMate/Services/AssignmentService.cs)
  - [CampusMate/Services/IExamService.cs](../CampusMate/Services/IExamService.cs) · [CampusMate/Services/ExamService.cs](../CampusMate/Services/ExamService.cs)
- **Dependencies:** `IDbContextFactory<CampusMateDbContext>`, `AcademicValidators`, `AcademicDeadlinesCalculator`, `DatabaseErrorTranslator`.
- **Important Methods:**
  - `GetAssignmentsAsync`, `GetAssignmentOverviewAsync`, `CreateAssignmentAsync`, `UpdateAssignmentAsync`, `UpdateAssignmentStatusAsync`, `DeleteAssignmentAsync`.
  - `GetExamsAsync`, `GetExamOverviewAsync`, `CreateExamAsync`, `UpdateExamAsync`, `DeleteExamAsync`.
- **Code Example (Course Foreign-Key Guard):**
  ```csharp
  var courseExists = await context.Courses.AnyAsync(c => c.Id == normalized.CourseId, cancellationToken);
  if (!courseExists) throw new InputValidationException(...);
  ```

---

## 6. ViewModels, Views, DI & Live Dashboard
- **ViewModels:** [AssignmentsViewModel.cs](../CampusMate/ViewModels/AssignmentsViewModel.cs), [ExamsViewModel.cs](../CampusMate/ViewModels/ExamsViewModel.cs), [DashboardViewModel.cs](../CampusMate/ViewModels/DashboardViewModel.cs), [MainViewModel.cs](../CampusMate/ViewModels/MainViewModel.cs).
- **Dashboard Aggregator:** [DashboardService.cs](../CampusMate/Services/DashboardService.cs) (6 KPI cards + reminders + live upcoming assignments & exams).
- **Views & Styles:** [AssignmentsView.axaml](../CampusMate/Views/Assignments/AssignmentsView.axaml), [ExamsView.axaml](../CampusMate/Views/Exams/ExamsView.axaml), [DashboardView.axaml](../CampusMate/Views/Dashboard/DashboardView.axaml), [AppStyles.axaml](../CampusMate/Styles/AppStyles.axaml).
- **DI Wiring:** [ServiceRegistration.cs](../CampusMate/Infrastructure/ServiceRegistration.cs) registers `IAssignmentService` and `IExamService` as Singletons and ViewModels as Transients so switching pages always loads live SQLite data.
