# 06 — Code Explanation (Every Key Implementation File)

এই ডকুমেন্টে **Master Prompt 06**-এর প্রতিটি গুরুত্বপূর্ণ নতুন ও আপডেটেড ফাইলের exact path, purpose, classes, properties, methods, dependencies, connections, code examples ও Viva takeaway **English + বাংলা**-তে দেওয়া হয়েছে।

---

## 1. Phase 06 Academic Models & Projections
- **Exact File Path:** [CampusMate/Models/AcademicScheduleModels.cs](../CampusMate/Models/AcademicScheduleModels.cs)
- **Purpose:** Schedule ও Attendance ইনপুট রেকর্ড, UI-বান্ধব projection (`ClassScheduleItem`, `WeekdayScheduleGroup`, `AttendanceHistoryItem`), summary রেকর্ড এবং Dashboard snapshot ধারণ করা।
- **Main Types:** `ClassScheduleInput`, `AttendanceInput`, `ScheduleTimeStatus`, `ClassScheduleItem`, `WeekdayScheduleGroup`, `CourseAttendanceSummary`, `OverallAttendanceSummary`, `AttendanceHistoryItem`, `AttendanceStatusFilter`, `DashboardSummarySnapshot`।
- **Important Properties:** `ClassScheduleItem.TimeRangeDisplay`, `WeekdayScheduleGroup.IsToday` / `IsEmptyDay`, `CourseAttendanceSummary.PercentageDisplay` / `StatusTone`, `OverallAttendanceSummary.BreakdownSummary`।
- **Dependencies:** `System`, `CampusMate.Models` (`Course`, `ClassSchedule`, `Attendance`, `AttendanceStatus`, `SemanticTone`).
- **Connection:** `ClassRoutineService`, `AttendanceService`, এবং `DashboardService` এই মডেলগুলো তৈরি করে ViewModels-এ দেয়।
- **Viva Takeaway:** Why `ClassScheduleItem` reads `CourseCode` via navigation property `schedule.Course?.CourseCode` instead of duplicating string columns in SQLite.

---

## 2. Shared Calculator & Conflict Engine
- **Exact File Path:** [CampusMate/Services/AttendanceCalculator.cs](../CampusMate/Services/AttendanceCalculator.cs)
- **Purpose:** সময় সংঘর্ষের সূত্র, আজকের ক্লাস স্ট্যাটাস (`Upcoming`/`InProgress`/`Completed`) এবং Weighted Attendance গণনা এক জায়গায় রাখা (Zero calculation duplication)।
- **Important Methods:** `HasTimeOverlap`, `ClassifyTodayStatus`, `CalculatePercentage`, `FormatPercentage`, `CalculateCourseSummary`, `CalculateOverallSummary`।
- **Important Constant / Field:** `MinimumSafeAttendanceThreshold = 80.0`, `UniversityWeekOrder` (`Saturday..Friday`)।
- **Code Example:**
  ```csharp
  public static bool HasTimeOverlap(TimeOnly newStart, TimeOnly newEnd, TimeOnly existingStart, TimeOnly existingEnd) =>
      newStart < existingEnd && newEnd > existingStart;
  ```
- **Viva Takeaway:** Explain why `CalculateOverallSummary` sums `Present` and `TotalRecorded` across courses instead of averaging individual course percentages.

---

## 3. Shared Form & Service Validation
- **Exact File Path:** [CampusMate/Services/AcademicValidators.cs](../CampusMate/Services/AcademicValidators.cs)
- **Purpose:** `ValidateClassScheduleForm`, `ValidateClassSchedule`, `NormalizeClassSchedule`, `ValidateAttendance`, ও `NormalizeAttendance` যোগ করা।
- **Important Constants:** `ScheduleRoomMaxLength = 80`, `AttendanceRemarksMaxLength = 300` (matching EF Fluent configs)।
- **Dependencies:** `CampusMate.Data.InputValidationException`, `CampusMate.Models`।
- **Viva Takeaway:** Both ViewModels (before submit) and Services (before `SaveChangesAsync`) enforce `EndTime > StartTime`, non-empty `Room`, valid `CourseId`, valid `ClassDate`, and status in `{Present, Absent, Late}`.

---

## 4. Class Routine Service
- **Exact File Paths:** [CampusMate/Services/IClassRoutineService.cs](../CampusMate/Services/IClassRoutineService.cs) · [CampusMate/Services/ClassRoutineService.cs](../CampusMate/Services/ClassRoutineService.cs)
- **Purpose:** সাপ্তাহিক ক্লাস রুটিন CRUD, ৭ দিনের গ্রুপিং, আজকের ক্লাস খোঁজা এবং SQLite-ভিত্তিক overlap প্রতিরোধ।
- **Main Class & Dependencies:** `ClassRoutineService` (`IDbContextFactory<CampusMateDbContext>`, `AttendanceCalculator`, `AcademicValidators`, `DatabaseErrorTranslator`)।
- **Important Methods:** `GetAllSchedulesAsync`, `GetWeeklyRoutineAsync`, `GetTodaysSchedulesAsync`, `FindConflictsAsync`, `CreateScheduleAsync`, `UpdateScheduleAsync`, `DeleteScheduleAsync`, `EnsureNoOverlapAsync`।
- **Code Example:**
  ```csharp
  var overlapping = sameDaySchedules
      .Where(existing => AttendanceCalculator.HasTimeOverlap(
          input.StartTime, input.EndTime, existing.StartTime, existing.EndTime))
      .FirstOrDefault();
  ```
- **Viva Takeaway:** Why `UpdateScheduleAsync` passes `excludeScheduleId: id` into `EnsureNoOverlapAsync` so editing a slot does not conflict with itself.

---

## 5. Attendance Service
- **Exact File Paths:** [CampusMate/Services/IAttendanceService.cs](../CampusMate/Services/IAttendanceService.cs) · [CampusMate/Services/AttendanceService.cs](../CampusMate/Services/AttendanceService.cs)
- **Purpose:** হাজিরা এন্ট্রি তৈরি/আপডেট/ডিলিট, ডুপ্লিকেট `(CourseId, ClassDate)` প্রতিরোধ, হিস্টোরি ফিল্টারিং ও সারাংশ গণনা।
- **Main Class & Dependencies:** `AttendanceService` (`IDbContextFactory<CampusMateDbContext>`, `AttendanceCalculator`, `DatabaseErrorTranslator`)।
- **Important Methods:** `GetAttendanceForCourseAndDateAsync`, `GetAttendanceByIdAsync`, `GetAttendanceHistoryAsync`, `GetAttendanceSummariesAsync`, `CreateAttendanceAsync`, `UpdateAttendanceAsync`, `DeleteAttendanceAsync`।
- **Code Example:**
  ```csharp
  var duplicateExists = await context.Attendances.AnyAsync(
      a => a.CourseId == normalized.CourseId && a.ClassDate == normalized.ClassDate, ct);
  ```
- **Viva Takeaway:** Explain why `CreateAttendanceAsync` throws `DatabaseOperationException(DatabaseErrorKind.DuplicateRecord)` when `(CourseId, ClassDate)` already exists and how `DeleteAttendanceAsync` preserves the parent `Course`.

---

## 6. Live Dashboard Service & ViewModel
- **Exact File Paths:** [CampusMate/Services/IDashboardService.cs](../CampusMate/Services/IDashboardService.cs) · [CampusMate/Services/DashboardService.cs](../CampusMate/Services/DashboardService.cs) · [CampusMate/ViewModels/DashboardViewModel.cs](../CampusMate/ViewModels/DashboardViewModel.cs) · [CampusMate/Views/Dashboard/DashboardView.axaml](../CampusMate/Views/Dashboard/DashboardView.axaml)
- **Purpose:** ড্যাশবোর্ডে আসল Student প্রোফাইল, কোর্স, আজকের ক্লাস রুটিন ও Weighted Attendance দেখানো।
- **Dependencies:** `IStudentService`, `ICourseService`, `IClassRoutineService`, `IAttendanceService`, `IDatabaseInitializer`।
- **Viva Takeaway:** How `DashboardViewModel` determines `InProgress` / `Upcoming` / `Completed` from real `TimeOnly` without hardcoding today's classes or fake attendance rates.

---

## 7. Routine & Attendance ViewModels and Views
- **Exact File Paths:**
  - [CampusMate/ViewModels/RoutineViewModel.cs](../CampusMate/ViewModels/RoutineViewModel.cs) · [CampusMate/Views/Routine/RoutineView.axaml](../CampusMate/Views/Routine/RoutineView.axaml) · [ScheduleForm.axaml](../CampusMate/Views/Components/ScheduleForm.axaml) · [ScheduleCard.axaml](../CampusMate/Views/Components/ScheduleCard.axaml)
  - [CampusMate/ViewModels/AttendanceViewModel.cs](../CampusMate/ViewModels/AttendanceViewModel.cs) · [CampusMate/Views/Attendance/AttendanceView.axaml](../CampusMate/Views/Attendance/AttendanceView.axaml) · [AttendanceForm.axaml](../CampusMate/Views/Components/AttendanceForm.axaml) · [AttendanceSummaryCard.axaml](../CampusMate/Views/Components/AttendanceSummaryCard.axaml)
- **Purpose:** MVVM কমান্ড, লোডিং/এম্পটি/কনফার্মেশন স্টেট, ফর্ম ভ্যালিডেশন, auto-update detection, এবং ইতিহাস অনুসন্ধান পরিচালনা।
- **Important Properties & Commands:** `WeeklyGroups`, `TodaysClasses`, `OverlapPreviewWarning`, `SaveScheduleCommand`; `CourseSummaries`, `OverallSummary`, `AttendanceHistory`, `IsExistingRecordLoaded`, `SaveAttendanceCommand`, `ClearHistoryFiltersCommand`।
- **Viva Takeaway:** How `_suppressAutoLookup` in `AttendanceViewModel.BeginEditHistory` keeps the selected history row intact when switching into edit mode.
