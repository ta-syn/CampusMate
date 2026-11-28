# 07 — Assignment Deadline Tracking & Non-Mutating Reminders

This document explains CampusMate's calendar-date deadline policy, exact classification thresholds, local/UTC date normalization rules, and in-app reminder generation.

*(সহজ বাংলা সারাংশ: কীভাবে `Due Today`, `Due Tomorrow`, `Due Soon` (৭ দিনের মধ্যে), `Overdue` এবং অ-পরিবর্তনশীল (non-mutating) ইন-অ্যাপ রিমাইন্ডার সঠিকভাবে হিসাব করা হয় তা এখানে ব্যাখ্যা করা হয়েছে।)*

---

## 1. Consistent Local Calendar-Date Normalization

One common bug in desktop apps happens when a date picker selects `2026-12-10 00:00:00` (local midnight) while another helper compares against `DateTime.UtcNow`. Across timezones like UTC+6 (Bangladesh), comparing raw UTC timestamps against midnight dates can misclassify `Due Today` by an entire day!

CampusMate solves this centrally in [AcademicDeadlinesCalculator.cs](../CampusMate/Services/AcademicDeadlinesCalculator.cs):

```csharp
public static DateOnly NormalizeToLocalDate(DateTime value)
{
    var normalized = value.Kind == DateTimeKind.Utc
        ? value.ToLocalTime()
        : value;

    return DateOnly.FromDateTime(normalized);
}
```

- When saving (`AssignmentService` / `ExamService`), dates are normalized to calendar midnight (`dateOnly.ToDateTime(TimeOnly.MinValue)`).
- When evaluating deadlines or countdowns, `todayLocal` is resolved via `NormalizeToLocalDate(currentDateTime ?? DateTime.Now)` and compared using integer calendar days: `var daysDelta = dueDate.DayNumber - todayLocal.DayNumber;`.

---

## 2. Documented Deadline Classification Rules

For any assignment whose status is **not** `Submitted`:

| `daysDelta = dueDate.DayNumber - todayLocal.DayNumber` | `AssignmentDeadlineState` | Badge Label Shown | Semantic Tone |
|---|---|---|---|
| `isSubmitted == true` | `Submitted` | `Submitted` | `Success` (Green + dot) |
| `daysDelta < 0` | `Overdue` | `Overdue · 1 day late` / `X days late` | `Danger` (Red + dot) |
| `daysDelta == 0` | `DueToday` | `Due Today` | `Danger` (Red + dot) |
| `daysDelta == 1` | `DueTomorrow` | `Due Tomorrow` | `Warning` (Amber + dot) |
| `2 <= daysDelta <= 7` (`DueSoonThresholdDays = 7`) | `DueSoon` | `Due Soon · X days left` | `Warning` (Amber + dot) |
| `daysDelta > 7` | `Upcoming` | `Due in X days` | `Primary` (Blue + dot) |

Notice every indicator pairs both color AND clear descriptive text plus dot/icon markers (`StatusBadge`), so status is never communicated by color alone.

---

## 3. In-App Deadline Awareness & Reminders ([DeadlineAlertBanner.axaml](../CampusMate/Views/Components/DeadlineAlertBanner.axaml))

- `AcademicDeadlinesCalculator.BuildInAppReminders` collects urgent items from SQLite in memory:
  - Assignments that are `Overdue`, `DueToday`, or `DueTomorrow`.
  - Exams occurring `Exam today` (`daysUntil == 0`) or `Exam tomorrow` (`daysUntil == 1`).
- **Strict Rules & Limitations:**
  - Read-only / non-mutating: displaying an alert **never** modifies SQLite rows (`Status` is not auto-submitted or altered).
  - Calm & session-bounded: shows inside Dashboard, Assignments, and Exams cards cleanly without modal popups, OS daemon notifications, cloud push, SMS, or email dependencies.
  - Automatically disappears once the user submits the overdue/due-today assignment or deletes it.
