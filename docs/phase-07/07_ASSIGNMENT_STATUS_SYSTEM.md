# 07 — Assignment Status System Explained (CampusMate)

One of the most important software-engineering principles in Phase 07 is separating **what is stored in SQLite (Workflow Status)** from **what is calculated live at runtime (Deadline / Overdue Display Status)**.

*(সহজ বাংলা সারাংশ: ডাটাবেসে আমরা সবসময় কাজের আসল অবস্থা `Pending`, `InProgress`, বা `Submitted` রাখি — আর `DueDate` আজকের তারিখের আগে হলে এবং জমা দেওয়া না হলে পর্দায় স্বয়ংক্রিয়ভাবে `Overdue` ব্যাজ দেখাই।)*

---

## 1. Stored Workflow Status vs. Calculated Display Status

| Concept | Stored Status (`Assignment.Status` in SQLite) | Calculated Display Status (`AssignmentListItem.DeadlineLabel`) |
|---|---|---|
| **Allowed Values in Phase 07 UI** | `Pending`, `InProgress`, `Submitted` | `Due Today`, `Due Tomorrow`, `Due Soon`, `Overdue · X days late`, `Due in X days`, `Submitted` |
| **Persisted in DB?** | **Yes** (`TEXT` column via EF `.HasConversion<string>()`) | **No** (computed dynamically in [AcademicDeadlinesCalculator.cs](../CampusMate/Services/AcademicDeadlinesCalculator.cs)) |
| **When Time Passes (`DueDate < Today`)** | Remains `Pending` or `InProgress` (never overwritten!) | Automatically switches to `IsOverdue = true` (`Overdue · X days late`) |
| **When User Submits Late** | Updated to `Submitted` | Immediately becomes `Submitted` (`IsOverdue = false`) |

---

## 2. Why Overdue Must NOT Be Blindly Stored as a Static Column

1. **Avoids Stale Data:** If an assignment due yesterday is not submitted today, a static stored status stays wrong until some background batch job updates SQLite. Calculating `daysDelta = dueDate.DayNumber - todayLocal.DayNumber` makes overdue status accurate the instant midnight passes.
2. **Preserves Workflow Context:** Knowing that an overdue assignment is still `Pending` (not started yet) versus `InProgress` (half done) helps the student prioritize properly without losing their actual workflow progress.
3. **Protects Submitted Work:** Look at `AcademicDeadlinesCalculator.ToAssignmentListItem`:
   ```csharp
   if (isSubmitted)
   {
       deadlineState = AssignmentDeadlineState.Submitted;
       deadlineLabel = "Submitted";
       deadlineTone = SemanticTone.Success;
   }
   else if (daysDelta < 0)
   {
       isOverdue = true;
       deadlineState = AssignmentDeadlineState.Overdue;
       ...
   }
   ```
   Because `isSubmitted` is checked **first**, a submitted assignment with a past due date is **never** counted as overdue (`Summary.OverdueCount` stays exact).

---

## 3. Backward Compatibility with Phase 04 `AssignmentStatus`

In Phase 04, `AssignmentStatus` in [DatabaseEnums.cs](../CampusMate/Models/DatabaseEnums.cs) already defined `Pending = 1`, `InProgress = 2`, `Completed = 3`, `Overdue = 4`. In Phase 07:
- We added **`Submitted = 5`** (`"Submitted"` fits within SQLite's existing `MaxLength(20)` column without creating an extra migration).
- `AcademicValidators.ValidateAssignment` prevents manually saving `AssignmentStatus.Overdue` from forms or service calls.
- `AcademicDeadlinesCalculator.IsSubmittedStatus` treats both `Submitted` and legacy `Completed` rows as submitted cleanly.
