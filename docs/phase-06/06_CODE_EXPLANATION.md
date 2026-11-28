# 06 — Code Explanation (Every Key Implementation File — English + বাংলা)

> **Phase 06-এর প্রতিটি নতুন ও আপডেটেড ফাইলের বিস্তারিত বাংলা ও ইংরেজি ব্যাখ্যা**  
> Explains exact file paths, classes, properties, conflict detection formulas, weighted attendance math, live Dashboard aggregation, and ViewModel coordination for **Class Routine & Attendance**.

---

## 1. Phase 06 Domain Models ([AcademicScheduleModels.cs](../../CampusMate/Models/AcademicScheduleModels.cs))
- **Purpose:** Schedule ও Attendance ইনপুট রেকর্ড, UI-বান্ধব projection (`ClassScheduleItem`, `WeekdayScheduleGroup`, `AttendanceHistoryItem`), summary রেকর্ড এবং Dashboard snapshot ধারণ করা।
- **Main Types:** `ClassScheduleInput`, `AttendanceInput`, `ScheduleTimeStatus`, `ClassScheduleItem`, `WeekdayScheduleGroup`, `CourseAttendanceSummary`, `OverallAttendanceSummary`, `AttendanceHistoryItem`, `AttendanceStatusFilter`, `DashboardSummarySnapshot`।
- **Viva Takeaway:** `ClassScheduleItem` reads `CourseCode` via `schedule.Course?.CourseCode` rather than duplicating text columns in SQLite, preventing rename drift! *(বাংলা: কোর্সের নাম বদলালে রুটিন ও অ্যাটেনডেন্স কার্ডে নিজে থেকেই আপডেট হয়ে যায়।)*

---

## 2. Shared Calculator & Conflict Engine ([AttendanceCalculator.cs](../../CampusMate/Services/AttendanceCalculator.cs))
- **Purpose:** সময়ের সংঘর্ষের সূত্র, আজকের ক্লাস স্ট্যাটাস (`Upcoming` / `InProgress` / `Completed`) এবং Weighted Attendance % গণনা এক জায়গায় রাখা (Zero calculation duplication)।
- **Key Constants:** `MinimumSafeAttendanceThreshold = 80.0`, `UniversityWeekOrder` (`Saturday..Friday`).
- **Code Example:**
  ```csharp
  public static bool HasTimeOverlap(TimeOnly newStart, TimeOnly newEnd, TimeOnly existingStart, TimeOnly existingEnd) =>
      newStart < existingEnd && newEnd > existingStart;
  ```
- **Viva Takeaway:** `CalculateOverallSummary` sums `Present` and `TotalRecorded` across all courses instead of averaging individual percentages, preventing a 1-class subject from skewing a 30-class subject! *(বাংলা: ওয়েটেড গড় ও পরপর ক্লাসের সীমা নির্ভুল রাখার একক সূত্র।)*

---

## 3. Shared Routine & Attendance Validators ([AcademicValidators.CoursesAndSchedule.cs](../../CampusMate/Services/AcademicValidators.CoursesAndSchedule.cs))
- **Purpose:** ViewModel ও Service—উভয় স্তরে `EndTime > StartTime`, অ-খালি `Room` (`ScheduleRoomMaxLength = 80`), বৈধ `CourseId`, `ClassDate`, ও `Status` (`Present`, `Absent`, `Late`; optional `Remarks` `<= 300`) যাচাই নিশ্চিত করে। *(বাংলা: ভুল সময় বা খালি রুম ডাটাবেসে ঢোকার আগেই লাল বার্তায় আটকে দেয়।)*

---

## 4. Class Routine Service ([IClassRoutineService.cs](../../CampusMate/Services/IClassRoutineService.cs) · [ClassRoutineService.cs](../../CampusMate/Services/ClassRoutineService.cs))
- **Purpose:** সাপ্তাহিক ক্লাস রুটিন CRUD, ৭ দিনের গ্রুপিং, আজকের ক্লাস খোঁজা এবং SQLite-ভিত্তিক ওভারল্যাপ প্রতিরোধ।
- **Code Example:**
  ```csharp
  var overlapping = sameDaySchedules
      .Where(existing => AttendanceCalculator.HasTimeOverlap(
          input.StartTime, input.EndTime, existing.StartTime, existing.EndTime))
      .FirstOrDefault();
  ```
- **Viva Takeaway:** `UpdateScheduleAsync` passes `excludeScheduleId: id` into `EnsureNoOverlapAsync` so updating an existing slot cleanly ignores itself while blocking collisions with other slots! *(বাংলা: এডিট করার সময় নিজের পুরোনো সময়ের সাথে যেন কনফ্লিক্ট না দেখায় সেজন্য নিজ আইডি বাদ দেওয়া হয়।)*

---

## 5. Attendance Service ([IAttendanceService.cs](../../CampusMate/Services/IAttendanceService.cs) · [AttendanceService.cs](../../CampusMate/Services/AttendanceService.cs))
- **Purpose:** হাজিরা তৈরি/আপডেট/ডিলিট, ডুপ্লিকেট `(CourseId, ClassDate)` রোধ, ইতিহাস সার্চ/ফিল্টার এবং কোর্সভিত্তিক + সামগ্রিক হিসাব তৈরি।
- **Code Example:**
  ```csharp
  var duplicateExists = await context.Attendances.AnyAsync(
      a => a.CourseId == normalized.CourseId && a.ClassDate == normalized.ClassDate, ct);
  ```
- **Viva Takeaway:** Throws `DatabaseOperationException(DatabaseErrorKind.DuplicateRecord)` on duplicate daily inserts, while `DeleteAttendanceAsync` deletes only that daily record leaving parent `Course` safe! *(বাংলা: একই দিনে দুবার এন্ট্রি হতে দেয় না, এবং রেকর্ড মুছলে কোর্স হারায় না।)*

---

## 6. Live Dashboard Service & ViewModel ([DashboardService.cs](../../CampusMate/Services/DashboardService.cs) · [DashboardViewModel.cs](../../CampusMate/ViewModels/DashboardViewModel.cs))
- **Purpose:** ড্যাশবোর্ডে আসল Student প্রোফাইল, কোর্স, আজকের ক্লাস স্ট্যাটাস (`InProgress` / `Upcoming` / `Completed`), ও ওয়েটেড অ্যাটেনডেন্স দেখানো। *(বাংলা: কোনো কাল্পনিক নমুনা ডেটা নয়—সরাসরি SQLite থেকে লাইভ অবস্থা দেখায়।)*

---

## 7. Routine & Attendance ViewModels and UI Views
- **Files:** [RoutineViewModel.cs](../../CampusMate/ViewModels/RoutineViewModel.cs), [RoutineView.axaml](../../CampusMate/Views/Routine/RoutineView.axaml), [ScheduleForm.axaml](../../CampusMate/Views/Components/ScheduleForm.axaml), [ScheduleCard.axaml](../../CampusMate/Views/Components/ScheduleCard.axaml), [AttendanceViewModel.cs](../../CampusMate/ViewModels/AttendanceViewModel.cs), [AttendanceView.axaml](../../CampusMate/Views/Attendance/AttendanceView.axaml), [AttendanceForm.axaml](../../CampusMate/Views/Components/AttendanceForm.axaml), [AttendanceSummaryCard.axaml](../../CampusMate/Views/Components/AttendanceSummaryCard.axaml).
- **Viva Takeaway:** `_suppressAutoLookup` inside `AttendanceViewModel.BeginEditHistory` keeps clicked history items cleanly loaded during edit initialization, while changing date normally switches into auto-Update mode cleanly! *(বাংলা: ইতিহাস থেকে এডিট ও নতুন তারিখে অটো-আপডেট—দুটিই ঝামেলা ছাড়া চলে।)*
