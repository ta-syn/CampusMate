# 07 — Exam Scheduling & Calendar Countdown Guide

This document explains how CampusMate classifies **Upcoming Exams** vs **Completed Exams**, computes calendar-day countdown strings, sorts schedules, and enforces domain rules.

*(সহজ বাংলা সারাংশ: কীভাবে ক্যালেন্ডার দিনের পার্থক্য (`DayNumber`) ব্যবহার করে `Exam today`, `Exam tomorrow`, `Exam in X days`, এবং `Exam date passed` বের করা হয় তা এখানে কোডসহ বোঝানো হয়েছে।)*

---

## 1. Exact Calendar-Day Countdown Formula

In [AcademicDeadlinesCalculator.cs](../CampusMate/Services/AcademicDeadlinesCalculator.cs), `ToExamListItem` computes:

```csharp
var examDate = NormalizeToLocalDate(exam.ExamDate);
var daysUntil = examDate.DayNumber - todayLocal.DayNumber;
var isUpcoming = daysUntil >= 0;
var isCompleted = daysUntil < 0;
```

### Exact Countdown Display Strings & Meanings

| `daysUntil` | `IsUpcoming` / `IsCompleted` | Displayed `CountdownLabel` | Meaning & Policy |
|---|---|---|---|
| `0` | Upcoming (`true`) | `"Exam today"` | Calendar exam date matches today's local date |
| `1` | Upcoming (`true`) | `"Exam tomorrow"` | Next calendar day |
| `2 .. N` (e.g., `3`, `7`) | Upcoming (`true`) | `"Exam in {daysUntil} days"` | Exact calendar days remaining (`"Exam in 3 days"`, `"Exam in 7 days"`) |
| `< 0` | Completed (`true`) | `"Exam date passed"` | Calendar date has passed — stored for history without inferring pass/fail or scores |

---

## 2. Why Completed Exams Do Not Assume Pass / Fail

A date in the past only tells the system one factual thing: **the calendar date of that exam has passed**. It does **not** prove whether the student attended, passed, failed, or scored an `A+`.
Therefore:
- Past exams are grouped cleanly under **Completed Exam Dates (History)** with a neutral `"Exam date passed"` badge.
- No fake scores or pass/fail labels are ever generated.
- On the **Dashboard**, `UpcomingExams` explicitly filters `.Where(e => e.IsUpcoming)` so past exams never clutter the upcoming exam list!

---

## 3. Sorting Logic in [ExamService.cs](../CampusMate/Services/ExamService.cs)

- **Nearest First (Default):** Shows upcoming exams in ascending date order (`Exam today` -> `Exam tomorrow` -> `Exam in 3 days`), followed by completed exams ordered most-recent-first (`OrderBy(e => e.IsCompleted).ThenBy(e => e.IsCompleted ? -e.ExamDate.DayNumber : e.ExamDate.DayNumber)`).
- **Latest First:** `OrderByDescending(e => e.ExamDate).ThenBy(e => e.Title)`.
- **Recently Added:** `OrderByDescending(e => e.SourceExam.CreatedAt).ThenByDescending(e => e.Id)`.
- **Title (A–Z):** `OrderBy(e => e.Title, StringComparer.OrdinalIgnoreCase).ThenBy(e => e.ExamDate)`.
