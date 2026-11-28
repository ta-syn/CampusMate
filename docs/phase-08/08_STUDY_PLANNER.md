# 08 — Study Planner Architecture (English + বাংলা)

> **স্টাডি প্ল্যানার আর্কিটেকচার**  
> Replaces static checklists with a real SQLite-backed daily & Monday–Sunday weekly task board (`StudyTask`), supporting priorities, nullable due dates, single-click Complete/Reopen toggling, dynamic `Overdue` calculation, search, filtering, and sorting.

**বাংলা মূল ধারণা:**  
স্টাডি প্ল্যানার শিক্ষার্থীদের দৈনিক ও সাপ্তাহিক পড়াশোনার টাস্ক ম্যানেজ করে। নির্দিষ্ট তারিখ ছাড়াও সাধারণ পড়ার টাস্ক (`DueDate = null`) রাখা যায়, এক ক্লিকে কমপ্লিট বা রি-ওপেন করা যায়, আর তারিখ পার হয়ে গেলে অসম্পূর্ণ টাস্ক স্বয়ংক্রিয়ভাবে `Overdue` হিসেবে দেখায়।

> **Rendered UI:** [study-planner-light.png](../screenshots/study-planner-light.png) · [study-task-form-light.png](../screenshots/study-task-form-light.png) · [study-planner-dark.png](../screenshots/study-planner-dark.png)

---

## 1. Domain Model & SQLite Schema ([StudyTask.cs](../../CampusMate/Models/StudyTask.cs))

- **Table:** `StudyTasks` (independent table without requiring `CourseId` so broad goals like `"Revise DI"` or `"Organize Git Tags"` work seamlessly).
- **Columns:** `Id`, `Title` (max `160`), `Description` (nullable, max `1000`), `DueDate` (`DateTime?`), `Priority` (`Low`/`Medium`/`High` string conversion), `IsCompleted` (`bool`), UTC `CreatedAt` & `UpdatedAt`.

---

## 2. Dynamic Status Evaluation (`Pending` / `Overdue` / `Completed`)

`"Overdue"` is **never saved to SQLite**! Instead, [ProductivityCalculator.cs](../../CampusMate/Services/ProductivityCalculator.cs) computes status dynamically using local calendar `DateOnly`:
1. If `IsCompleted == true` -> **`Completed`** (Green `Success`). **Completed tasks are NEVER flagged Overdue!** *(কমপ্লিট করা টাস্কের তারিখ পেছনের হলেও তা আর Overdue হয় না।)*
2. Else if `DueDate < todayLocal` -> **`Overdue · X days`** (Red `Danger`).
3. Else if `DueDate == todayLocal` -> **`Due Today`** (Amber `Warning`).
4. Else -> **`Pending`** (Obsidian `Primary`).

---

## 3. Complete/Reopen Toggling & Filtering (সম্পন্ন, সার্চ ও ফিল্টার)

- Clicking **Complete** / **Reopen** invokes `StudyPlannerService.SetTaskCompletionAsync(item.Id, !item.IsCompleted)`, flipping `IsCompleted` & `UpdatedAt` in SQLite and instantly reloading `Completion %`, `ProgressBar`, Weekly counts (`done/total`), and Daily sections. *(বাংলা: এক ক্লিকেই কাজ সম্পন্ন বা পুনরায় খোলা যায় ও প্রগ্রেস বার সাথে সাথে আপডেট হয়।)*
- Supports combined **Search** (`Title` + `Description` via escaped `LIKE`), **Status** (`All`, `Pending`, `Completed`, `Overdue`), **Priority** (`Low`, `Medium`, `High`), and **5 Sorts** (`DueDate`, `Priority`, `RecentlyUpdated`, `RecentlyCreated`, `Title`). *(বাংলা: নিরাপদ সার্চ, স্ট্যাটাস ও প্রাইওরিটি ফিল্টার একসাথে চলে।)*
