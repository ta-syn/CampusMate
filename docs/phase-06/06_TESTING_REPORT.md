# 06 — Testing & Verification Report (Class Routine & Attendance — English + বাংলা)

> **Phase 06 টেস্টিং, গণনা প্রমাণ ও ভিজ্যুয়াল UI ভেরিফিকেশন রিপোর্ট**  
> Presents automated suite results (**`51 / 51` passing** at Phase 06 milestone), verified Attendance & Conflict mathematical examples, Skia layout fixes, and honest manual verification boundaries in **English + বাংলা**.  
> *(বাংলা সারসংক্ষেপ: Phase 06 শেষে রুটিন সংঘর্ষ (Examples A–C), ওয়েটেড অ্যাটেনডেন্স (Examples A–D), লং-টাইটেল কার্ড র‍্যাপিং এবং স্কিয়া PNG স্ক্রিনশট সবকিছু ৫১টি টেস্টে প্রমাণিত হয়েছিল।)*

---

## 1. Phase 06 Build & Automated Test Results (`51 / 51` Passing)

- **Debug & Release Builds (`dotnet build CampusMate.sln`):** **`0 Warning(s), 0 Error(s)`** (also upgraded Avalonia 12 `CalendarDatePicker.Watermark` -> `PlaceholderText` warning cleanly).
- **Automated Tests at Phase 06 Milestone:** **`51 Passed, 0 Failed, 0 Skipped`**:
  - **31 Tests:** Phases 01–03 UI shell, Navigation, MVVM, DI, `ViewLocator`, Skia rendering.
  - **6 Tests:** Phase 04 SQLite engine ([DatabaseTests.cs](../../CampusMate.Tests/DatabaseTests.cs)).
  - **8 Tests:** Phase 05 Student Profile & Course management suites.
  - **3 New Class Routine Tests** ([ClassRoutineTests.cs](../../CampusMate.Tests/ClassRoutineTests.cs)): CRUD, Saturday–Friday grouping, `StartTime` ordering, Today `InProgress`/`Upcoming`/`Completed`, `EndTime <= StartTime` & `Room > 80` rejections, conflict Examples A–C, self-edit exclusion, & deletion modal. *(রুটিন সংঘর্ষ ও সাপ্তাহিক ক্রম যাচাই সম্পন্ন।)*
  - **3 New Attendance & Formula Tests** ([AttendanceManagementTests.cs](../../CampusMate.Tests/AttendanceManagementTests.cs)): Examples A–D math, zero-record `N/A`, duplicate `(CourseId, ClassDate)` auto-update & DB protection, multi-filters, date sorts, and Course survival after row delete. *(হাজিরা গণনা ও ডুপ্লিকেট প্রোটেকশন যাচাই সম্পন্ন।)*
  - **Live Dashboard Verification** ([ThemeAndDashboardTests.cs](../../CampusMate.Tests/ThemeAndDashboardTests.cs)): Verified single-pass queries & real SQLite updates.

---

## 2. Exact Mathematical & Conflict Examples Verified (প্রমাণিত গাণিতিক উদাহরণ)

### Attendance Formula ([AttendanceManagementTests.cs](../../CampusMate.Tests/AttendanceManagementTests.cs))
- **Example A (`P=7, A=2, L=1`):** **`70%`** (`7 / 10.0 * 100`) — `Late` counts inside total denominator cleanly!
- **Example B (`P=0, A=0, L=0`):** **`"N/A"`** (`null`, zero divide-by-zero exception!)
- **Example C (`Course A: 9/10` + `Course B: 1/2`):** Weighted overall **`83.33%`** (`10 / 12`), never naive unweighted `70%`!
- **Example D (`P=5, A=3, L=2`):** **`50%`** (`5 / 10`).

### Routine Conflict Detection ([ClassRoutineTests.cs](../../CampusMate.Tests/ClassRoutineTests.cs))
- **Example A (`09:00–10:30` vs `10:00–11:30` same day):** Blocked via `InputValidationException`! *(সংঘর্ষ আটকানো হয়েছে)*
- **Example B (`09:00–10:30` vs `10:30–12:00` back-to-back):** Allowed & persisted cleanly! *(পরপর ক্লাস বৈধ)*
- **Example C (`Mon 09:00–10:30` vs `Tue 09:00–10:30`):** Allowed across different days!
- **Self-Edit Exclusion:** Updating existing `09:00–10:30` -> `09:00–10:15` excludes self `Id` and succeeds.

---

## 3. Skia Visual Audit & Thread-Safety Fixes (ছবি দেখে ধরা পড়া উন্নতি)

Headless Skia rendered Light & Dark screenshots ([routine-light.png](../screenshots/routine-light.png), [routine-dark.png](../screenshots/routine-dark.png), [routine-form-light.png](../screenshots/routine-form-light.png), [attendance-light.png](../screenshots/attendance-light.png), [attendance-dark.png](../screenshots/attendance-dark.png), [dashboard-light.png](../screenshots/dashboard-light.png), [dashboard-dark.png](../screenshots/dashboard-dark.png)), catching two subtle bugs:
1. Long course titles overlapping time/percentage chips in compact cards -> fixed cleanly via `Grid ColumnDefinitions="Auto,*"` + `TextWrapping="Wrap"`. *(লম্বা কোর্স নামে লেখা চাপা পড়া বন্ধ হয়েছে।)*
2. Parallel UI tests colliding on global `Application.Current.RequestedThemeVariant` -> serialized cleanly via `[Collection("AvaloniaUiState")]`. *(প্যারালাল থিম রেস কন্ডিশন সমাধান হয়েছে।)*

---

## 4. Verification Distinction Table (সৎ ও স্বচ্ছ ফলাফল)

| Feature Area (কার্যক্ষেত্র) | Clean Build | Automated SQLite / VM Tests | Headless Skia PNG Verified | Manual Live Mouse Click |
|---|---|---|---|---|
| Class Routine CRUD, Week Grouping, Conflict Check & Today Status | Yes | Yes | Yes | Pending user hands-on check |
| Attendance Marking, Duplicate Guard, Edit/Delete, Filters & Weighted % | Yes | Yes | Yes | Pending user hands-on check |
| Live SQLite Dashboard (`TodayClasses`, Attendance, Empty States) | Yes | Yes | Yes | Pending user hands-on check |
