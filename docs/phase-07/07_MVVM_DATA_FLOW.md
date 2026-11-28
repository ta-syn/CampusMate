# 07 — MVVM & SQLite Data Flow (Assignments, Exams & Dashboard)

This guide traces the exact lifecycle of a user action in Phase 07 — from XAML button click through the ViewModel, Validators, Service, Calculator, and EF Core `DbContext` down to SQLite and back to the UI.

*(সহজ বাংলা সারাংশ: ব্যবহারকারী যখন `Save Assignment` বা `Schedule Exam` চাপেন, তখন View -> ViewModel -> Validator -> Service -> EF Core -> SQLite হয়ে কীভাবে ডেটা সংরক্ষিত হয় এবং UI সাথে সাথে আপডেট হয় তার সম্পূর্ণ ধাপ।)*

---

## 1. End-to-End Architecture Flow (Mermaid)

```mermaid
flowchart LR
    U["User Clicks Save / Filter / Delete"] --> V["AssignmentsView / ExamsView (.axaml)"]
    V -->|"Bound ICommand / Property"| VM["AssignmentsViewModel / ExamsViewModel"]
    VM -->|"Validates inputs locally"| VAL["AcademicValidators"]
    VM -->|"Async service call"| SVC["AssignmentService / ExamService"]
    SVC -->|"Short-lived context"| CTX["IDbContextFactory -> CampusMateDbContext -> SQLite"]
    CTX -->|"Persisted entities + Course JOIN"| SVC
    SVC -->|"Live deadline / countdown math"| CALC["AcademicDeadlinesCalculator"]
    CALC -->|"Projections & Summaries"| VM
    VM -->|"INotifyPropertyChanged & ObservableCollection"| V
```

---

## 2. Step-by-Step Walkthrough: Saving an Assignment

1. **User Action & View Binding:** Inside [AssignmentForm.axaml](../CampusMate/Views/Components/AssignmentForm.axaml), inputs are two-way bound to `SelectedFormCourse`, `TitleInput`, `DescriptionInput`, `DueDateInput`, `SelectedPriorityInput`, and `SelectedStatusInput`. Clicking Save triggers `SaveAssignmentCommand` -> `AssignmentsViewModel.SaveAssignmentAsync()`.
2. **Duplicate Submit Guard & UI Validation:** `AssignmentsViewModel` checks `if (IsSaving) return false;`, clears prior errors, builds an `AssignmentInput`, and runs `AcademicValidators.ValidateAssignment(input)`. If anything is invalid (e.g., blank title), `ApplyFieldErrors(errors)` highlights the specific `FormField` while keeping all user-typed fields intact.
3. **Persistence (`IsSaving = true`):** Calls `_assignmentService.CreateAssignmentAsync(input)` (or `UpdateAssignmentAsync(editId, input)` when editing).
4. **Database Execution ([AssignmentService.cs](../CampusMate/Services/AssignmentService.cs)):** Re-validates & normalizes inputs, checks `context.Courses.AnyAsync(c => c.Id == normalized.CourseId)` to prevent orphan foreign keys, normalizes `DueDate` to calendar midnight, saves UTC `CreatedAt`/`UpdatedAt`, and executes `await context.SaveChangesAsync(ct)`.
5. **Live Summary & UI Refresh:** `AssignmentsViewModel` calls `RefreshSummariesAndListAsync()`, which updates `Summary` (`Total`, `Pending`, `In Progress`, `Submitted`, `Overdue`), refreshes `DeadlineAlerts`, re-runs `FilteredAssignments` with active filters/sort, closes the form, and displays a green `FeedbackBanner`.

---

## 3. Why Views Contain Zero SQL or Business Logic

- Neither `AssignmentsView.axaml(.cs)` nor `ExamsView.axaml(.cs)` references `CampusMateDbContext`, SQLite, or date math.
- All classification formulas (`IsOverdue`, `DeadlineLabel`, `CountdownLabel`, `IsCompleted`) live in one pure static class ([AcademicDeadlinesCalculator.cs](../CampusMate/Services/AcademicDeadlinesCalculator.cs)), guaranteeing Dashboard and module pages never drift out of sync.
