# 06 — Schedule Conflict Detection Guide (CampusMate)

এই ডকুমেন্টে **Class Routine**-এর সময় সংঘর্ষ (overlap / conflict) কীভাবে সনাক্ত করা হয়, back-to-back ক্লাস কেন অনুমোদিত, আর edit করার সময় নিজস্ব রেকর্ড কীভাবে বাদ রাখা হয় তা **English + বাংলা**-তে ব্যাখ্যা করা হয়েছে।

---

## 1. The Standard Interval Overlap Formula

দুটি সময়ের ব্যাপ্তি `[newStart, newEnd]` এবং `[existingStart, existingEnd]` একই সপ্তাহের দিনে কখন একে অপরকে ওভারল্যাপ করবে?

```csharp
// CampusMate/Services/AttendanceCalculator.cs
public static bool HasTimeOverlap(
    TimeOnly newStart,
    TimeOnly newEnd,
    TimeOnly existingStart,
    TimeOnly existingEnd) =>
    newStart < existingEnd && newEnd > existingStart;
```

### কেন `<` এবং `>` ব্যবহার করা হলো (`<=` / `>=` নয় কেন?)
- একটি ক্লাস ঠিক `10:30`-এ শেষ হয়ে পরের ক্লাস `10:30`-এ শুরু হলে বাস্তবে ছাত্রছাত্রীর জন্য সেটি **back-to-back** ক্লাস, ওভারল্যাপ নয়!
- যেহেতু আমরা strict inequality (`<` এবং `>`) ব্যবহার করেছি, তাই `10:30 < 10:30` মিথ্যা (`false`) হয়ে যায় — ফলে `09:00–10:30` ও `10:30–12:00` নির্বিঘ্নে সংরক্ষণ করা যায়।

---

## 2. Worked Scenarios (বাস্তব উদাহরণ)

| Scenario | Existing Slot | New Slot | `newStart < existingEnd` | `newEnd > existingStart` | Result |
|---|---|---|---|---|---|
| **Example A (Overlap)** | Mon `09:00–10:30` | Mon `10:00–11:30` | `10:00 < 10:30` (`true`) | `11:30 > 09:00` (`true`) | ⛔ **Conflict!** (Blocked) |
| **Example B (Back-to-Back)** | Mon `09:00–10:30` | Mon `10:30–12:00` | `10:30 < 10:30` (`false`) | `12:00 > 09:00` (`true`) | ✅ **Allowed** |
| **Example C (Different Day)** | Mon `09:00–10:30` | Tue `09:00–10:30` | Same weekday filter না মেলায় তুলনাই হবে না | — | ✅ **Allowed** |
| **Editing Self (`Id = 5`)** | Mon `09:00–10:30` (`Id=5`) | Mon `09:00–10:15` (`Id=5`) | `cs.Id != excludeScheduleId` দিয়ে নিজস্ব রেকর্ড বাদ দেওয়া হয় | — | ✅ **Allowed** |

---

## 3. Where Conflict Detection Runs (`UI Preview + Persisted DB Check`)

1. **Always Queries SQLite (`ClassRoutineService.EnsureNoOverlapAsync`):**
   UI-তে যাই দেখাক না কেন, `CreateScheduleAsync` ও `UpdateScheduleAsync` সবসময় সরাসরি ডাটাবেসে ঐ `DayOfWeek`-এর সংরক্ষিত সব রেকর্ড (`Id != excludeScheduleId`) খুঁজে চেক করে এবং সংঘর্ষ পেলে স্পষ্ট `InputValidationException` দেয় (যেমন: `"Schedule conflict on Monday: overlaps with CSE 201 (09:00 AM – 10:30 AM)."` )।
2. **Live Form Warning (`RoutineViewModel.CheckOverlapPreviewSafeAsync`):**
   ফর্মে ব্যবহারকারী যখন `DayOfWeek`, `StartTime` বা `EndTime` বাছাই করেন, তখনই `FindConflictsAsync(...)` কল করে ফর্মের ওপরে হলুদ সতর্কবার্তা দেখিয়ে দেয় যাতে সেভ করার আগেই ভুল ধরা পড়ে।
