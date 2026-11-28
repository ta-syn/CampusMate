# 08 — Learning Notes: Notes, Study Planner & Core C# Concepts (English + বাংলা)

> **Phase 08 শেখার পূর্ণাঙ্গ গাইড (English + সহজ বাংলা)**  
> Breaks down every architectural, database, C#, and Avalonia concept used across **Notes** and **Study Planner** so any student can understand and explain the code clearly.  
> *(বাংলা নোট: এখানে Notes, Study Planner, ডাইনামিক `Overdue`, বাংলা-বান্ধব `OrdinalIgnoreCase`, `LINQ GroupBy` ও ক্যান্সেলেশন-সেফ অ্যাসিঙ্ক প্রোগ্রামিং খুব সহজ উদাহরণসহ ব্যাখ্যা করা হয়েছে।)*

---

## Part 1: Notes Management Concepts (নোটস ম্যানেজমেন্টের মূল ধারণা)

1. **`Note` Entity & CRUD:** [Note.cs](../../CampusMate/Models/Note.cs) maps SQLite's `Notes` table; [NoteService.cs](../../CampusMate/Services/NoteService.cs) handles creation, `.AsNoTracking().Include(n => n.Course)` reads, timestamp updates, and deletes safely. *(বাংলা: শর্ট-লিভড কন্টেক্সট দিয়ে চারটি অপারেশনই নিরাপদে করা হয়।)*
2. **UTF-8 Plain Text + `.TrimEnd()`:** Supports Markdown headings (`# Title`) & indented bullets (`  - Subpoint`, `10,000` max chars) while keeping leading nested bullet indentation intact! *(বাংলা: সাধারণ `.Trim()` করলে প্রথম লাইনের স্পেস নষ্ট হয়, তাই `.TrimEnd()` রাখা হয়েছে।)*
3. **Course-Wise (`> 0`) vs Independent (`0` -> `CourseId == null`):** `DeleteBehavior.SetNull` keeps notes alive even if an empty parent Course deletes. *(বাংলা: কোর্স মুছলেও নোট `Independent Note` হিসেবে টিকে থাকে।)*
4. **SQLite-Persisted Pinning:** `Notes.IsPinned` (`AddNotePinning` migration) keeps pinned exam sheets pinned at top across restarts. *(বাংলা: পিন করা নোট ডাটাবেসে সেভ থাকায় অ্যাপ বন্ধ করে খুললেও ওপরে থাকে।)*
5. **5 Predictable Sorts & `OrdinalIgnoreCase`:** Prevents SQLite binary ASCII order (`'Z' < 'a'`) from putting uppercase titles before lowercase during A–Z sorts! *(বাংলা: `.NET`-এর `OrdinalIgnoreCase` বড়-ছোট অক্ষরের স্বাভাবিক বর্ণানুক্রম বজায় রাখে।)*
6. **Audit Timestamps:** `CreatedAt` locks at insert; `UpdatedAt` stamps every content edit and pin toggle cleanly. *(বাংলা: আপডেট ও পিন বদলানোর সঠিক সময় সংরক্ষিত হয়।)*

---

## Part 2: Study Planner Concepts (স্টাডি প্ল্যানারের মূল ধারণা)

1. **`StudyTask` Model & Priorities:** Personal checklist items with optional `DueDate`, `TaskPriority` (`Low`/`Medium`/`High` string conversion), and `IsCompleted`. *(বাংলা: ব্যক্তিগত পড়ার লক্ষ্য যা চাইলে তারিখসহ বা তারিখ ছাড়াও রাখা যায়।)*
2. **Dynamic `Overdue` Status:** `ClassifyStudyTaskStatus` evaluates `if (isCompleted) return Completed;` **first**, then `dueDate < todayLocal`. Never writes stale `"Overdue"` rows! *(বাংলা: সম্পন্ন হওয়া টাস্ক কখনো Overdue লাল দেখায় না।)*
3. **Daily & Monday-Start Weekly Planner:** Organizes `TodayTasks`, `OverdueAndUpcomingTasks`, and clickable `Mon–Sun` boards via `((int)day + 6) % 7` across Nov/Dec & Dec/Jan borders! *(বাংলা: যেকোনো দিন থেকে সেই সপ্তাহের সোমবার নির্ভুলভাবে বের করা যায়।)*
4. **Zero-Safe Completion Rate:** `(Completed / Total) × 100` returning `null -> "N/A"` on `Total == 0`, eliminating `DivideByZeroException` and misleading `"0%"`. *(বাংলা: খালি অবস্থায় বিভ্রান্তিকর `0%` না দেখিয়ে `N/A` দেখায়।)*
5. **Honest Metrics Only:** Never fabricates *"Hours Studied Today"* because no stopwatch fields exist in `StudyTasks`. *(বাংলা: প্রকৃত টাইমার না থাকায় বানানো সময়ের হিসাব দেখানো হয় না।)*

---

## Part 3: Core .NET & MVVM Technical Concepts (প্রযুক্তিগত ধারণা)

1. **LINQ (`.Where`, `.OrderBy`, `.GroupBy`):** Compiles SQL filters inside SQLite, ties break deterministically, and `BuildWeeklyPlannerDays` buckets weekly columns cleanly in $O(N)$ time. *(বাংলা: লুপে ৭ বার কুয়েরি না করে এক পাসেই সব দিনের তালিকা সাজিয়ে ফেলে।)*
2. **`ObservableCollection<T>` & `x:DataType`:** Auto-updates UI cards smoothly with compile-time XAML binding validation. *(বাংলা: কার্ড যোগ বা বাদ দিলে সাথে সাথে পর্দা রিফ্রেশ হয়।)*
3. **`AsyncRelayCommand` & `CanExecute`:** Disables Save buttons during `IsSaving`, preventing double-writes cleanly. *(বাংলা: সেভ চলাকালীন দ্বিতীয়বার ক্লিক আটকে রাখে।)*
4. **`async / await` + `CancellationToken`:** Keeps UI responsive while canceling superseded search typing (`PendingQueryTask`). *(বাংলা: টাইপিংয়ের সময় পুরোনো সার্চ বাতিল করে অ্যাপ দ্রুত রাখে।)*
5. **Singleton Services + Transient Pages:** Guarantees visiting `Dashboard` builds a new `DashboardViewModel` pulling real updated SQLite counts. *(বাংলা: পেজে ফেরত এলেই স্বয়ংক্রিয়ভাবে নতুন তথ্য লোড হয়।)*
6. **Draft-Preserving Validation (`AcademicValidators`):** Rejects blanks, punctuation dividers (`"---"`), and invalid bounds while preserving every typed word so users fix only mistaken fields. *(বাংলা: ভুল ইনপুটে ফর্মের লেখা না মুছেই লাল সতর্কতা দেখায়।)*
