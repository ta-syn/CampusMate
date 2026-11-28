# 06 — Beginner Learning Notes: Class Routine, Attendance & Formulas (CampusMate)

এই নোটে **Master Prompt 06 (Section 10)**-এ উল্লেখিত সব **Class Routine**, **Attendance** ও **Technical Concepts** CampusMate-এর বাস্তব কোডের উদাহরণসহ **English + বাংলা**-তে বোঝানো হয়েছে।

---

## Part 1: Class Routine Concepts

1. **What is a class schedule?** — কোনো একটি কোর্স সপ্তাহের কোন দিনে, কয়টা থেকে কয়টায় ও কোন রুমে হবে তার কাঠামোবদ্ধ রেকর্ড (`ClassSchedule`)।
2. **What is `DayOfWeek`?** — C#-এর বিল্ট-ইন enum (`Sunday=0 .. Saturday=6`)। আমরা `AttendanceCalculator.UniversityWeekOrder`-এ এটিকে বিশ্ববিদ্যালয়ের সপ্তাহ অনুযায়ী **Saturday থেকে Friday** সাজিয়েছি এবং SQLite-এ টেক্সট (`"Monday"`) হিসেবে রাখি।
3. **How do we store class start and end times?** — তারিখ বাদ দিয়ে কেবল ঘড়ির সময় রাখতে .NET-এর **`TimeOnly`** (`09:00`, `10:30`) ব্যবহৃত হয়েছে, যা EF Core SQLite-এ ISO `HH:mm:ss` ফরম্যাটে সংরক্ষণ করে।
4. **How does time comparison work?** — `TimeOnly` সরাসরি `<`, `>`, `<=` সাপোর্ট করে: `if (input.EndTime <= input.StartTime)` দিয়ে শেষ হওয়ার সময় শুরুর আগে হওয়া আটকে দেওয়া হয়।
5. **What is schedule conflict detection?** — একই দিনে নতুন কোনো ক্লাসের সময় আগে থেকেই থাকা ক্লাসের সাথে সাংঘর্ষিক কিনা পরীক্ষা করা (`ClassRoutineService.EnsureNoOverlapAsync`)।
6. **How does the overlap formula work?** — সূত্র: `newStart < existingEnd && newEnd > existingStart`। দুটি ক্লাস তখনই ওভারল্যাপ করে যদি ১ম ক্লাস শেষ হওয়ার আগেই ২য় ক্লাস শুরু হয় এবং ২য় ক্লাস শেষ হওয়ার আগেই ১ম ক্লাস শুরু হয়ে থাকে (তাই `10:30`–এ শেষ হয়ে `10:30`–এ শুরু হলে সংঘর্ষ হয় না!)।
7. **How does weekly grouping work?** — C# LINQ `.GroupBy(cs => cs.DayOfWeek)` দিয়ে ৭ দিনের গ্রুপ বানানো হয় (`WeekdayScheduleGroup`), যেখানে খালি দিনগুলো `"No Classes"` দেখায়।
8. **How do we find today's classes?** — সিস্টেমের আসল তারিখ `DateTime.Now.DayOfWeek` দিয়ে `ClassSchedules` ফিল্টার করা হয়, `StartTime` দিয়ে সাজানো হয় এবং বর্তমান সময় `TimeOnly.FromDateTime(now)` অনুযায়ী `InProgress`, `Upcoming`, বা `Completed` চিহ্নিত করা হয়।

---

## Part 2: Attendance Concepts

1. **What is attendance tracking?** — শিক্ষার্থীর প্রতিটি ক্লাসে উপস্থিতি (`Present`), অনুপস্থিতি (`Absent`) বা বিলম্বে উপস্থিতি (`Late`) তারিখ ও কোর্স অনুযায়ী সংরক্ষণ করা।
2. **What is an enum?** — নির্দিষ্ট সংখ্যক ধ্রুবক মানের নিরাপদ টাইপ (`AttendanceStatus { Present = 1, Absent = 2, Late = 3, Excused = 4 }`), যা ভুল স্ট্রিং টাইপ করা ঠেকায়।
3. **How do we mark attendance?** — `AttendanceForm`-এ কোর্স, `CalendarDatePicker` তারিখ ও `Present`/`Absent`/`Late` বাটন বেছে `SaveAttendanceCommand` চালালে `AttendanceService` SQLite-এ সেভ করে।
4. **How do we prevent duplicate records?** — (১) SQLite composite unique index `IX_Attendances_CourseId_ClassDate`, (২) `AttendanceService.CreateAttendanceAsync`-এ `AnyAsync` চেক, এবং (৩) UI-তে `(Course, ClassDate)` মিললে স্বয়ংক্রিয়ভাবে Update Mode চালু করা।
5. **How do we update existing attendance?** — হিস্টোরির `Edit` চাপলে অথবা একই `(Course, ClassDate)` সিলেক্ট করলে `AttendanceService.UpdateAttendanceAsync` tracked row-টির `Status` এবং `Remarks` বদলে সেভ করে।
6. **How do we calculate attendance percentage?** — সূত্র: `(Present / (Present + Absent + Late)) × 100` (`AttendanceCalculator.CalculatePercentage`)।
7. **Why does `Absent` count in the denominator?** — যেহেতু ক্লাসটি অনুষ্ঠিত হয়েছিল এবং শিক্ষার্থী অনুপস্থিত ছিল, তাই মোট রেকর্ডকৃত ক্লাসের সংখ্যায় (`TotalRecordedClasses`) তা যোগ হয়ে উপস্থিতির হার কমায়।
8. **Why does `Late` count in the denominator?** — বিশ্ববিদ্যালয়ের নিয়ম অনুযায়ী `Late` মোট ক্লাসের অংশ হিসেবে হরে (denominator) থাকে কিন্তু অনুমোদিত নীতি ছাড়া সম্পূর্ণ `Present`-এর লবে যোগ হয় না।
9. **Why should overall attendance use weighted calculation?** — প্রতিটি কোর্সে সমান সংখ্যক ক্লাস থাকে না। ১০টি ক্লাসে ৯টি Present (`90%`) ও ২টি ক্লাসে ১টি Present (`50%`) মিলে আসল উপস্থিতি `(9+1)/(10+2) = 83.33%` — সরল গড় `(90+50)/2 = 70%` ভুল হতো!
10. **How do we avoid division by zero?** — `if (total <= 0) return null;` — তাই কোনো কোর্সে ০ রেকর্ড থাকলে UI-তে **`"N/A"`** দেখায়, কখনো ক্র্যাশ করে না।

---

## Part 3: Technical Concepts (CampusMate Code Examples)

- **LINQ:** `query.Where(a => a.Status == AttendanceStatus.Present).OrderByDescending(a => a.ClassDate)` — strongly-typed SQL query।
- **`GroupBy`:** `allRecords.GroupBy(a => a.CourseId)` — সব হাজিরা রেকর্ডকে একসাথে প্রতিটি কোর্স অনুযায়ী ভাগ করে নেয়।
- **`OrderBy`:** `todays.OrderBy(cs => cs.StartTime)` — সময়ের ক্রম অনুসারে সকাল থেকে বিকেল সাজায়।
- **Filtering:** `CourseFilter`, `AttendanceStatusFilter`, `DateOnly?`, ও `EF.Functions.Like` দিয়ে হিস্টোরি খোঁজা।
- **Asynchronous DB Access:** প্রতিটি সার্ভিস কলে `async Task<...>` ও `await ...ToListAsync(ct)` ব্যবহার করায় UI থ্রেড আটকে যায় না।
- **EF Core Entity Tracking:** `UpdateScheduleAsync`-এ `AsNoTracking()` ছাড়া `FirstOrDefaultAsync` করলে `ChangeTracker` কেবল পরিবর্তিত কলামগুলোতে `UPDATE` চালায়।
- **Service Layer:** `IClassRoutineService`, `IAttendanceService`, `IDashboardService` UI-কে ডাটাবেসের বিবরণ থেকে আলাদা রাখে।
- **Data Binding & Observable UI State:** `RoutineViewModel` ও `AttendanceViewModel`-এর `SetProperty` এবং `ObservableCollection` বদলালেই XAML UI স্বয়ংক্রিয়ভাবে রিফ্রেশ হয়।
