# 07 — Exam Scheduling & Calendar Countdown Guide (English + বাংলা)

> **পরীক্ষার সময়সূচী ও ক্যালেন্ডার কাউন্টডাউন লজিক**  
> Explains how CampusMate classifies **Upcoming Exams** vs **Completed Exams**, builds human-friendly calendar countdown badges, sorts chronologically, and keeps history honest without fabricated exam grades.  
> *(বাংলা সারসংক্ষেপ: কীভাবে ক্যালেন্ডার দিনের বিয়োগফল (`DayNumber`) দিয়ে `Exam today`, `Exam tomorrow`, `Exam in X days`, এবং `Exam date passed` তৈরি হয় এবং কেন অতীতের পরীক্ষা ড্যাশবোর্ডে ভিড় জমায় না তা এখানে ব্যাখ্যা করা হয়েছে।)*

---

## 1. Exact Calendar-Day Countdown Formula (`AcademicDeadlinesCalculator`)

In [AcademicDeadlinesCalculator.cs](../../CampusMate/Services/AcademicDeadlinesCalculator.cs), `ToExamListItem` calculates:
```csharp
var examDate = NormalizeToLocalDate(exam.ExamDate);
var daysUntil = examDate.DayNumber - todayLocal.DayNumber;
var isUpcoming = daysUntil >= 0;
var isCompleted = daysUntil < 0;
```

### Exact Countdown Display Strings & Meanings

| `daysUntil` | State Flag | Displayed `CountdownLabel` | Policy & বাংলা ব্যাখ্যা |
|---|---|---|---|
| `0` | `IsUpcoming = true` | `"Exam today"` | Calendar date equals today *(আজকেই পরীক্ষা! লাল/জরুরি ব্যানারে আসে)* |
| `1` | `IsUpcoming = true` | `"Exam tomorrow"` | Next calendar day *(আগামীকাল পরীক্ষা — প্রস্তুতির রিমাইন্ডার)* |
| `2 .. N` | `IsUpcoming = true` | `"Exam in {daysUntil} days"` | Exact calendar days left *(যেমন: `"Exam in 3 days"`, `"Exam in 7 days"`)* |
| `< 0` | `IsCompleted = true` | `"Exam date passed"` | Past date recorded cleanly in History without guessing grades *(তারিখ পার হয়ে গেছে)* |

---

## 2. Why Past Exams Never Assume Pass or Fail (কেন ভুয়া গ্রেড অনুমান করা হয় না?)

A past calendar date tells the software only **when** the exam was scheduled — it does **not** record marks, room attendance, or pass/fail outcomes:
- Past dates move cleanly under **Completed Exam Dates (History)** with neutral `"Exam date passed"` pills.
- **Dashboard `UpcomingExams`** explicitly filters `.Where(e => e.IsUpcoming)` so past exams never clutter active alerts or schedules! *(বাংলা: অতীতের পরীক্ষার জন্য বানানো পাস/ফেল না দেখিয়ে শুধু ড্যাশবোর্ডের আসন্ন তালিকা থেকে আলাদা রাখা হয়।)*

---

## 3. Sorting Logic in [ExamService.cs](../../CampusMate/Services/ExamService.cs)

- **Nearest First (Default):** Upcoming exams ascending chronologically (`Exam today` -> `Exam tomorrow` -> `Exam in 3 days`), followed by completed exams newest-first (`OrderBy(e => e.IsCompleted).ThenBy(e => e.IsCompleted ? -e.ExamDate.DayNumber : e.ExamDate.DayNumber)`). *(সবচেয়ে কাছের আসন্ন পরীক্ষা সবার ওপরে এবং শেষ হয়ে যাওয়া সাম্প্রতিক পরীক্ষা নিচে থাকে।)*
- **Latest First:** `OrderByDescending(e => e.ExamDate).ThenBy(e => e.Title)`.
- **Recently Added:** `OrderByDescending(e => e.SourceExam.CreatedAt).ThenByDescending(e => e.Id)`.
- **Title (A–Z):** `OrderBy(e => e.Title, StringComparer.OrdinalIgnoreCase).ThenBy(e => e.ExamDate)`.
