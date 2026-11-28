# 07 — MVVM & SQLite Data Flow (Assignments, Exams & Dashboard — English + বাংলা)

> **Phase 07 MVVM ডেটা প্রবাহ এবং জীবনচক্র (Lifecycle)**  
> Traces every step when clicking Save inside `AssignmentForm` or `ExamForm` — moving cleanly from `.axaml` View -> ViewModel -> Validator -> Service -> EF Core `DbContext` -> SQLite and refreshing UI + Dashboard automatically.  
> *(বাংলা সারসংক্ষেপ: বাটনে ক্লিক করার মুহূর্ত থেকে ভ্যালিডেশন, `IsSaving` ডাবল-ক্লিক প্রোটেকশন, SQLite সেভ, ক্যালকুলেশন ও লাইভ ড্যাশবোর্ড আপডেট পর্যন্ত প্রতিটি ধাপ নিচের ফ্লোচার্টে দেখানো হয়েছে।)*

---

## 1. End-to-End Architecture Flow (সম্পূর্ণ ডেটা প্রবাহ)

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

## 2. Step-by-Step Walkthrough: Saving an Assignment (অ্যাসাইনমেন্ট সেভের ৫ ধাপ)

1. **User Action & Compiled Two-Way Binding:** Inside [AssignmentForm.axaml](../../CampusMate/Views/Components/AssignmentForm.axaml), fields bind cleanly to `SelectedFormCourse`, `TitleInput`, `DescriptionInput`, `DueDateInput`, `SelectedPriorityInput`, and `SelectedStatusInput`. Clicking Save runs `SaveAssignmentCommand` -> `AssignmentsViewModel.SaveAssignmentAsync()`. *(XAML থেকে ViewModel-এ ইনপুট পৌঁছায়।)*
2. **Duplicate-Submit Lock & Local Validation:** ViewModel checks `if (IsSaving) return false;`, clears prior banners, builds an `AssignmentInput`, and runs `AcademicValidators.ValidateAssignment(input)`. On errors (e.g. blank Title), `ApplyFieldErrors(errors)` paints red `FormField` messages without wiping any typed inputs! *(ভুল ইনপুটে লেখা না হারিয়েই লাল এরর দেখায়।)*
3. **Async Persistence Guard (`IsSaving = true`):** Disables Save button while calling `CreateAssignmentAsync` or `UpdateAssignmentAsync(editId, input)` safely off the UI thread. *(সেভ চলাকালীন দ্বিতীয় ক্লিক আটকায়।)*
4. **Database Execution ([AssignmentService.cs](../../CampusMate/Services/AssignmentService.cs)):** Re-validates & normalizes inputs, checks `context.Courses.AnyAsync(c => c.Id == normalized.CourseId)` to guarantee valid FKs, normalizes `DueDate` to local calendar midnight, stamps UTC `CreatedAt`/`UpdatedAt`, and runs `await context.SaveChangesAsync(ct)`. *(সার্ভিস আবার যাচাই করে SQLite-এ সেভ করে।)*
5. **Summary, Alert & List Sync:** ViewModel calls `RefreshSummariesAndListAsync()`, recalculating `Summary` (`Total`, `Pending`, `In Progress`, `Submitted`, `Overdue`), refreshing `DeadlineAlerts`, updating `FilteredAssignments`, closing the editor, and showing a green `FeedbackBanner`. *(সাথে সাথে ড্যাশবোর্ড ও ব্যানার আপডেট হয়।)*

---

## 3. Why Views Contain Zero SQL or Deadline Math (কেন ভিউ ফাইল পরিষ্কার?)

- Neither `AssignmentsView.axaml(.cs)` nor `ExamsView.axaml(.cs)` references `CampusMateDbContext`, SQLite, or calendar subtraction formulas.
- Every classification rule (`IsOverdue`, `DeadlineLabel`, `CountdownLabel`, `IsCompleted`) resides once inside static [AcademicDeadlinesCalculator.cs](../../CampusMate/Services/AcademicDeadlinesCalculator.cs) — guaranteeing Dashboard cards, module views, and automated tests always agree 100%! *(বাংলা: UI ফাইল থেকে সব গণনা আলাদা রাখায় সব পেজে একরকম নির্ভুল ফলাফল আসে।)*
