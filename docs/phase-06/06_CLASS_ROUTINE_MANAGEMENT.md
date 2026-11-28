# 06 — Class Routine Management (CampusMate)

এই ডকুমেন্টে **Phase 06 Class Routine Management** মডিউলের সম্পূর্ণ ডিজাইন, `TimeOnly` ও `DayOfWeek` স্টোরেজ, সাপ্তাহিক রুটিন গ্রুপিং (Saturday → Friday), **Today's Classes** রিয়েল-টাইম স্ট্যাটাস ও CRUD প্রবাহ **English + বাংলা**-তে বোঝানো হয়েছে।

---

## 1. Entity Reused & How Dates/Times Are Stored in SQLite

Phase 04-এর [ClassSchedule.cs](../../CampusMate/Models/ClassSchedule.cs) কোনো schema বদল ছাড়াই সরাসরি ব্যবহৃত হয়েছে:
- **`CourseId` (`int` FK):** `Courses.Id`-এর সাথে `DeleteBehavior.Restrict`-এ যুক্ত — ফলে কোর্সের কোড/নাম রিলেশনশিপ (`.Include(cs => cs.Course)`) দিয়ে পাওয়া যায়, ডুপ্লিকেট করে রাখতে হয় না।
- **`DayOfWeek` (`System.DayOfWeek`):** [ClassScheduleConfiguration.cs](../../CampusMate/Data/Configurations/ClassScheduleConfiguration.cs)-এ `.HasConversion<string>()` থাকায় SQLite-এ `"Saturday"`, `"Monday"` ইত্যাদি মানুষের পড়ার উপযোগী `TEXT` হিসেবে থাকে।
- **`StartTime` & `EndTime` (`TimeOnly`):** তারিখবিহীন ঘড়ি সময় বোঝাতে `DateTime` না নিয়ে .NET-এর `TimeOnly` ব্যবহৃত হয়েছে। EF Core SQLite এটিকে ISO `HH:mm:ss` টেক্সটে সংরক্ষণ করে এবং `CK_ClassSchedules_TimeOrder` নিশ্চিত করে `"EndTime" > "StartTime"`।
- **`Room` (`string`, required, max 80 chars)** ও **`CreatedAt` (`DateTime` UTC)**।

---

## 2. Core Implementation Files

| Role | Exact File Path | Purpose |
|---|---|---|
| Models & Projections | [AcademicScheduleModels.cs](../../CampusMate/Models/AcademicScheduleModels.cs) | `ClassScheduleInput`, `ScheduleTimeStatus`, `ClassScheduleItem`, `WeekdayScheduleGroup` |
| Shared Math / Ordering | [AttendanceCalculator.cs](../../CampusMate/Services/AttendanceCalculator.cs) | `UniversityWeekOrder` (`Sat–Fri`), `HasTimeOverlap`, `ClassifyTodayStatus` |
| Service Contract & Impl | [IClassRoutineService.cs](../../CampusMate/Services/IClassRoutineService.cs) · [ClassRoutineService.cs](../../CampusMate/Services/ClassRoutineService.cs) | CRUD, 7-day grouping, Today filter, `FindConflictsAsync` |
| ViewModel | [RoutineViewModel.cs](../../CampusMate/ViewModels/RoutineViewModel.cs) | ফর্ম স্টেট, `WeeklyGroups`, `TodaysClasses`, live conflict warning & delete modal |
| Views & Components | [RoutineView.axaml](../../CampusMate/Views/Routine/RoutineView.axaml) · [ScheduleForm.axaml](../../CampusMate/Views/Components/ScheduleForm.axaml) · [ScheduleCard.axaml](../../CampusMate/Views/Components/ScheduleCard.axaml) | রেসপন্সিভ ৭-দিনের কার্ড রুটিন, `TimePicker` ফর্ম ও Edit/Delete বাটন |

---

## 3. Weekly Layout & Today's Classes Logic

1. **University Week Order (`Saturday` → `Friday`):** প্রতিটি সপ্তাহের ৭ দিনই `WeeklyGroups`-এ থাকে; যেদিন ক্লাস নেই সেই দিন পরিষ্কার `"No Classes"` ব্যাজ ও ছোট empty কার্ড দেখায় (`WeekdayScheduleGroup.IsEmptyDay`)। প্রতিটি দিনের ভেতরে ক্লাসগুলো `.OrderBy(cs => cs.StartTime)` দিয়ে সাজানো থাকে।
2. **Real-Time Today Detection:** `ClassRoutineService.GetTodaysSchedulesAsync` হার্ডকোড না করে `DateTime.Now.DayOfWeek` ও `TimeOnly.FromDateTime(now)` দেখে প্রতিটি ক্লাসকে ৩ ভাগে ভাগ করে:
   - **`In Progress`:** কেবল তখনই দেখায় যখন `currentTime >= StartTime && currentTime < EndTime`।
   - **`Upcoming`:** যখন `currentTime < StartTime` — এবং হেডার ব্যানারে পরের ক্লাস ও সময় দেখায়।
   - **`Completed`:** সব ক্লাসের `EndTime` পার হয়ে গেলে *"All today's classes have finished"* দেখায়।
3. **Safe Deletion:** কোনো schedule ডিলিট করলে `<components:ConfirmationDialog>` নিশ্চিতকরণ নেয় এবং কেবল `ClassSchedule` row-টি মুছে দেয় — মূল `Course` অক্ষত থাকে।

---

## 4. Visual Previews

![Class Routine Light Theme](../screenshots/routine-light.png)
![Class Routine Schedule Form with Conflict Warning](../screenshots/routine-form-light.png)
![Class Routine Dark Theme](../screenshots/routine-dark.png)
