# 06 — MVVM Data Flow (Class Routine, Attendance & Dashboard)

এই ডকুমেন্টে **Phase 06**-এ ইউজারের বাটন ক্লিক কীভাবে **View (AXAML) → ViewModel → Service → EF Core (`DbContext`) → SQLite** হয়ে আবার পর্দায় ফিরে আসে তা দুটি আসল উদাহরণসহ **English + বাংলা**-তে বোঝানো হয়েছে।

---

## 1. Complete Flow Diagram (Mermaid)

```mermaid
flowchart LR
    U["User Clicks Save / Mark"] --> V["RoutineView / AttendanceView (XAML Command)"]
    V --> VM["RoutineViewModel / AttendanceViewModel"]
    VM -->|Validates inputs| VAL["AcademicValidators"]
    VM -->|Calls async service| SVC["ClassRoutineService / AttendanceService"]
    SVC -->|Uses short-lived DbContext| DB["CampusMateDbContext + SQLite"]
    DB -->|Saves & returns entity| SVC
    SVC -->|Computes summaries / grouping| CALC["AttendanceCalculator"]
    CALC -->|Updates ObservableCollection| VM
    VM -->|INotifyPropertyChanged| V
```

---

## 2. Walkthrough A: Adding a Class Schedule

1. **View → Command:** ব্যবহারকারী `RoutineView`-এ `Add Schedule` চাপলে `BeginAddScheduleCommand` ফর্ম খোলে এবং `SelectedCourseOption`, `SelectedWeekdayOption`, `StartTimeInput`, `EndTimeInput`, `RoomInput` প্রস্তুত করে।
2. **Validation & Guard:** সেভ চাপলে `RoutineViewModel.SaveScheduleAsync()` প্রথমে `AcademicValidators.ValidateClassScheduleForm(...)` দিয়ে `EndTime > StartTime` ও `Room` যাচাই করে।
3. **Service + Conflict Check:** `IsSaving = true` করে `ClassRoutineService.CreateScheduleAsync(input)` কল করে। সার্ভিস `Course` আছে কিনা দেখে ও `EnsureNoOverlapAsync` দিয়ে SQLite-এ সংঘর্ষ খোঁজে।
4. **SQLite Save & Refresh:** `context.ClassSchedules.Add(entity)` + `SaveChangesAsync()` চালিয়ে `RefreshDataInternalAsync()` কল করে — যা `WeeklyGroups` (`Sat–Fri`), `TodaysClasses`, এবং `TodaySummaryText` আপডেট করে `FeedbackBanner` দেখায়।

---

## 3. Walkthrough B: Marking & Updating Attendance

1. **Auto-Detection Lookup:** `AttendanceForm`-এ ব্যবহারকারী `Course` বা `ClassDate` বদলানো মাত্র `AttendanceViewModel` `_attendanceService.GetAttendanceForCourseAndDateAsync(courseId, date)` চালায়।
2. **Create vs Update Switch:** আগে থেকে এন্ট্রি থাকলে `_editingAttendanceId` সেট হয়ে যায় (`Update Mode`) যেন ডুপ্লিকেট তৈরি না হয়; না থাকলে `New Entry` থাকে।
3. **Recalculation:** `SaveAttendanceAsync()` শেষে `RefreshSummariesAndHistoryAsync()` চলে, যা `AttendanceCalculator`-এর মাধ্যমে প্রতিটি কোর্সের শতকরা হার, **weighted overall percentage**, এবং ফিল্টারকৃত ইতিহাস সাথে সাথে UI-তে আপডেট করে।
