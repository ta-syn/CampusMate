# 07 — Assignment Status System Explained (English + বাংলা)

> **সংরক্ষিত অবস্থা (Workflow Status) বনাম ডায়নামিক প্রদর্শিত অবস্থা (Deadline Status)**  
> Separates **what persists inside SQLite** (`Pending`, `InProgress`, `Submitted`) from **what calculates dynamically at read time** (`Overdue`, `Due Today`, `Due Tomorrow`, `Due Soon`) so midnight transitions stay 100% accurate without background cron jobs.  
> *(বাংলা সারসংক্ষেপ: ডাটাবেসে কখনোই স্থায়ী `"Overdue"` স্ট্যাটাস সেভ করে রাখা হয় না; তার বদলে কাজের আসল অগ্রগতি `Pending`/`InProgress`/`Submitted` সেভ থাকে এবং পর্দায় দেখানোর ঠিক আগে আজকের তারিখের সাথে মিলিয়ে হিসাব করা হয়।)*

---

## 1. Stored Workflow Status vs Calculated Display Status (তুলনামূলক সারণি)

| Concept (বিষয়) | Stored in SQLite (`Assignment.Status`) | Calculated Live (`AssignmentListItem.DeadlineLabel`) |
|---|---|---|
| **Allowed Phase 07 Values** | `Pending`, `InProgress`, `Submitted` *(কাজের আসল ধাপ)* | `Due Today`, `Due Tomorrow`, `Due Soon`, `Overdue · X days late`, `Due in X days`, `Submitted` |
| **Persisted in Database?** | **Yes** (`TEXT` column via EF `.HasConversion<string>()`) | **No** (computed purely inside [AcademicDeadlinesCalculator.cs](../../CampusMate/Services/AcademicDeadlinesCalculator.cs)) |
| **When Midnight Passes (`DueDate < Today`)** | Remains `Pending` or `InProgress` (never overwritten!) | Automatically flips to `IsOverdue = true` (`Overdue · X days late`) *(রাত ১২টার পর অটোমেটিক Overdue হয়)* |
| **When Submitted After Due Date** | Updates cleanly to `Submitted` | Instantly shows green `Submitted` (`IsOverdue = false`) *(সাবমিট করলে লাল চিহ্ন সরে যায়)* |

---

## 2. Why Overdue Must Never Be Hard-Stored as a Static Column (কেন ডাটাবেসে `Overdue` লেখা হয় না?)

1. **Zero Stale Data Risk (পুরোনো ভুল তথ্যের ঝুঁকি শূন্য):** If an app closes overnight, a hard-stored column stays `"Pending"` until some background job rewrites SQLite. Evaluating `daysDelta = dueDate.DayNumber - todayLocal.DayNumber` at load guarantees live truth immediately after launch or date change. *(ব্যাকগ্রাউন্ড জব ছাড়াই সবসময় নির্ভুল তারিখ দেখায়।)*
2. **Retains Workflow Context:** Knowing whether an overdue deliverable is still untouched (`Pending`) vs halfway built (`InProgress`) helps the student prioritize cleanly without erasing progress! *(কাজটি কি একেবারেই শুরু হয়নি নাকি অর্ধেক হয়েছে তা বোঝা যায়।)*
3. **Guarantees Submitted Tasks Never Count as Overdue:**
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
   Checking `isSubmitted` **first** ensures a late submission never inflates Dashboard `OverdueCount`! *(প্রথমেই `Submitted` পরীক্ষা করায় পুরোনো জমা দেওয়া কাজ কখনো বকেয়া হিসেবে গণ্য হয় না।)*

---

## 3. Backward Compatibility with Phase 04 `AssignmentStatus`

Phase 04 `DatabaseEnums.cs` initially defined `Pending = 1`, `InProgress = 2`, `Completed = 3`, `Overdue = 4`. Phase 07 added **`Submitted = 5`** (stored cleanly inside existing `MaxLength(20)` `TEXT` without migrations), blocked saving `Overdue` inside `ValidateAssignment`, and treated both `Submitted` and legacy `Completed` rows cleanly inside `IsSubmittedStatus`. *(বাংলা: পুরোনো ফেইজের টেস্ট নষ্ট না করেই নতুন `Submitted` অবস্থাটি নিরাপদে যোগ করা হয়েছে।)*
