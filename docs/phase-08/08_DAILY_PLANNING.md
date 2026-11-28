# 08 — Daily Planning Explained (English + বাংলা)

> **দৈনিক পড়াশোনা পরিকল্পনা ও ক্যালেন্ডার তারিখ স্বাভাবিকীকরণ**  
> Organizes study tasks cleanly around the student's **local calendar day** (`todayLocal`), guaranteeing today's targets, overdue backlog items, undated goals, and clicked weekly day columns behave consistently without timezone shifts.  
> *(বাংলা সারসংক্ষেপ: রাত ১১টা বা ভোর ৫টার সময় টাইমজোনের পার্থক্যে যেন আজকের কাজ গতকাল বা আগামীকাল হয়ে না যায়, সেজন্য কীভাবে তারিখ সমন্বয় ও ৩টি দৈনিক তালিকা আলাদা করা হয় তা এখানে ব্যাখ্যা করা হয়েছে।)*

---

## 1. Local Calendar Normalization (ক্যালেন্ডার তারিখ একীভূতকরণ)

Every date check passes through `AcademicDeadlinesCalculator.NormalizeToLocalDate`:
- **Saving to SQLite:** Converts `DateOnly` cleanly to calendar midnight `dueDate.ToDateTime(TimeOnly.MinValue)`.
- **Reading from SQLite:** Adjusts any `Utc` timestamp via `.ToLocalTime()` first before extracting pure `DateOnly`.
- **Exact Comparison:** Matching `DueDate == todayLocal` (`Nov 28 == Nov 28`) eliminates clock-hour bugs completely.
- **বাংলা ব্যাখ্যা:** ঘণ্টা-মিনিটের হিসাব বাদ দিয়ে কেবল ক্যালেন্ডারের দিন (`DateOnly`) ধরে তুলনা করায় কোনো টাস্ক মাঝরাতে অকারণে ভুল তারিখে সরে যায় না।

---

## 2. Three Daily Sections inside `StudyPlannerView` (দৈনিক ৩টি অংশ)

| Section (সেকশন) | Backing Property | Inclusion Rule | Ordering (সাজানোর ক্রম) |
|---|---|---|---|
| **Tasks Scheduled For `<SelectedDay>`** | `SelectedDayTasks` | `t.DueDate == _selectedDayDate` (clicked Mon–Sun card) | `IsCompleted`, `Priority DESC`, `Title ASC` *(সিলেক্টেড দিনের কাজ)* |
| **Today's Study Tasks** | `TodayTasks` | `t.DueDate == todayLocal` | Pending first -> `Priority DESC` -> `Title ASC` *(আজকের মূল তালিকা)* |
| **Overdue & Upcoming Tasks** | `OverdueAndUpcomingTasks` | `!t.IsCompleted` where `DueDate == null` or `DueDate != todayLocal` | `DueDate ?? DateOnly.MaxValue` -> `Priority DESC` -> `Title ASC` *(বাকি ও বকেয়া কাজ)* |

> **Why keep completed tasks visible under Today's list?**  
> Seeing finished work beneath pending items gives students immediate positive visual feedback on daily momentum without resetting their completion bar! *(বাংলা: আজকের কাজ শেষ হয়ে গেলেও সবুজ `Completed` ব্যাজসহ নিচে দেখা যায় যাতে ছাত্র নিজের অগ্রগতি চোখে দেখতে পান।)*

---

## 3. Undated Tasks Are First-Class Study Items (তারিখহীন টাস্ক ব্যবস্থাপনা)

A `StudyTask` with `DueDate == null`:
- Displays `DueDateDisplay = "No due date"` cleanly without placeholder dates.
- Is **never** falsely flagged `Overdue` (`IsOverdue` requires `dueDate.HasValue && dueDate < todayLocal && !isCompleted`).
- Sorts neatly below dated tasks (`DateOnly.MaxValue`) while counting accurately toward `TotalCount` and `Completion %`. Clicking **Clear Date** inside `StudyTaskForm` clears `DueDateInput = null` seamlessly. *(বাংলা: তারিখ না দেওয়া কাজ কখনো Overdue লাল হয় না, তবে সমাপ্তির % হিসাবে সঠিকভাবে যুক্ত থাকে।)*
