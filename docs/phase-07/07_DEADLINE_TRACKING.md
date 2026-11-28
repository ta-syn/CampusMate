# 07 — Assignment Deadline Tracking & Non-Mutating Reminders (English + বাংলা)

> **ডেডলাইন শ্রেণিবিন্যাস, টাইমজোন সমন্বয় ও নন-মিউটেটিং রিমাইন্ডার গাইড**  
> Details how CampusMate converts UTC/Local timestamps cleanly to calendar days, computes `Due Today` / `Due Tomorrow` / `Due Soon` / `Overdue` thresholds, and raises calm in-app alerts without modifying DB rows.  
> *(বাংলা সারসংক্ষেপ: বাংলাদেশে UTC+6 সময়ের কারণে অনেক সময় সাধারণ ডেডলাইন ১ দিন আগে বা পরে দেখায়; এখানে কীভাবে কেন্দ্রীয়ভাবে তারিখ একরকম রেখে নিখুঁত `Overdue` ও সতর্কবার্তা তৈরি হয় তা বোঝানো হয়েছে।)*

---

## 1. Local Calendar Normalization (`NormalizeToLocalDate`)

Desktop apps frequently fail when a date picker captures local midnight (`2026-12-10 00:00:00`) while another service checks `DateTime.UtcNow`: in UTC+6, evening comparisons mismatch by 1 full day! CampusMate prevents this inside [AcademicDeadlinesCalculator.cs](../../CampusMate/Services/AcademicDeadlinesCalculator.cs):

```csharp
public static DateOnly NormalizeToLocalDate(DateTime value)
{
    var normalized = value.Kind == DateTimeKind.Utc
        ? value.ToLocalTime()
        : value;

    return DateOnly.FromDateTime(normalized);
}
```
- When persisting (`AssignmentService` / `ExamService`), chosen `DateOnly` normalizes to calendar midnight (`dateOnly.ToDateTime(TimeOnly.MinValue)`).
- When classifying statuses, `todayLocal` derives via `NormalizeToLocalDate(currentDateTime ?? DateTime.Now)` and compares integer day numbers (`dueDate.DayNumber - todayLocal.DayNumber`). *(বাংলা: শুধু `DateOnly.DayNumber` বিয়োগ করায় ঘণ্টা-মিনিট বা টাইমজোনের ঝামেলা থাকে না।)*

---

## 2. Exact Deadline Classification Matrix (অ্যাসাইনমেন্ট অবস্থার সম্পূর্ণ নিয়ম)

| Condition / `daysDelta` | `AssignmentDeadlineState` | Badge Text Displayed | Tone & Accessibility (`EN + বাংলা`) |
|---|---|---|---|
| `isSubmitted == true` | `Submitted` | `Submitted` | `Success` (Green + dot) *(জমা সম্পন্ন)* |
| `daysDelta < 0` | `Overdue` | `Overdue · 1 day late` / `X days late` | `Danger` (Red + dot) *(নির্ধারিত সময় পার)* |
| `daysDelta == 0` | `DueToday` | `Due Today` | `Danger` (Red + dot) *(আজই শেষ দিন)* |
| `daysDelta == 1` | `DueTomorrow` | `Due Tomorrow` | `Warning` (Amber + dot) *(আগামীকাল শেষ দিন)* |
| `2 <= daysDelta <= 7` (`DueSoonThresholdDays`) | `DueSoon` | `Due Soon · X days left` | `Warning` (Amber + dot) *(৭ দিনের মধ্যে বাকি)* |
| `daysDelta > 7` | `Upcoming` | `Due in X days` | `Primary` (Blue + dot) *(হাতে যথেষ্ট সময় আছে)* |

*(Note: Every `StatusBadge` combines color + indicator dot + full readable label so color-blind users always understand urgency without relying solely on hue!)*

---

## 3. Non-Mutating In-App Reminders ([DeadlineAlertBanner.axaml](../../CampusMate/Views/Components/DeadlineAlertBanner.axaml))

- `AcademicDeadlinesCalculator.BuildInAppReminders` gathers urgent items cleanly in memory:
  - Assignments marked `Overdue`, `DueToday`, or `DueTomorrow`.
  - Exams landing `Exam today` (`daysUntil == 0`) or `Exam tomorrow` (`daysUntil == 1`).
- **Design Guarantees (গুরুত্বপূর্ণ নিয়ম):**
  - **Read-Only / Non-Mutating:** Showing an alert banner **never modifies** SQLite rows or fabricates notification flags.
  - **Calm & Offline:** Renders cleanly inline across Dashboard, Assignments, and Exams with zero noisy popups, background OS daemons, cloud push, SMS, or emails. Disappears immediately once submitted or deleted! *(বাংলা: শুধুমাত্র ডাটা পড়েই ওপরের ব্যানার তৈরি হয়, সাবমিট করার সাথে সাথে ব্যানার নিজেই গায়েব হয়ে যায়।)*
