# 06 — Testing & Verification Report (CampusMate)

এই ডকুমেন্টে **Phase 06 Class Routine, Attendance & Live Dashboard**-এর অটোমেটেড টেস্ট স্যুট (**51/51 Passing**), সূত্র ও সংঘর্ষ পরীক্ষার প্রমাণ, হেডলেস UI রেন্ডারিং যাচাই এবং Section 14 ম্যানুয়াল চেকলিস্ট **English + বাংলা**-তে দেওয়া হলো।

---

## 1. Build & Automated Test Results

- **Release & Debug Build:** `dotnet build CampusMate.sln` → **`0 Warning(s), 0 Error(s)`** (Avalonia 12 `CalendarDatePicker.Watermark` warning ঠিক করে `PlaceholderText` করা হয়েছে)।
- **Total Automated Tests (`dotnet test CampusMate.sln`):** **51 Passed, 0 Failed, 0 Skipped**:
  - **31 Tests** (Phases 01–03 UI, Navigation, MVVM, DI, ViewLocator, Skia Headless Rendering)
  - **6 Tests** (Phase 04 [DatabaseTests.cs](../CampusMate.Tests/DatabaseTests.cs))
  - **8 Tests** (Phase 05 [StudentProfileManagementTests.cs](../CampusMate.Tests/StudentProfileManagementTests.cs) & [CourseManagementTests.cs](../CampusMate.Tests/CourseManagementTests.cs))
  - **3 New Routine Tests** ([ClassRoutineTests.cs](../CampusMate.Tests/ClassRoutineTests.cs)) — CRUD, Saturday–Friday ordering, chronological `StartTime` sorting, `GetScheduleByIdAsync`, Today's `InProgress` / `Upcoming` / `Completed` states, `EndTime <= StartTime` and `Room > 80` validation, conflict Examples A–C, self-edit exclusion, nonexistent course blocking, and VM confirmation delete.
  - **3 New Attendance & Formula Tests** ([AttendanceManagementTests.cs](../CampusMate.Tests/AttendanceManagementTests.cs)) — calculation Examples A–D, zero-record `N/A`, duplicate `(CourseId, ClassDate)` prevention at service + VM levels, filtering by course/status/date/search, ascending & descending date sort, summary refresh on edit/delete, and course preservation.
  - **Live SQLite Dashboard Integration Tests** inside updated [ThemeAndDashboardTests.cs](../CampusMate.Tests/ThemeAndDashboardTests.cs) — plus single-pass weekly+today query reuse inside `DashboardService`.

---

## 2. Exact Section 13 Formula & Conflict Examples Verified

### Calculation Verification ([AttendanceManagementTests.cs](../CampusMate.Tests/AttendanceManagementTests.cs))
- **Example A:** Present `7`, Absent `2`, Late `1` → Verified **`70%`** (`70.0`)
- **Example B:** Present `0`, Absent `0`, Late `0` → Verified **`N/A`** (`null`, no divide-by-zero)
- **Example C:** Course A `9/10` + Course B `1/2` → Verified Weighted Overall **`83.33%`** (not `70%`)
- **Example D:** Present `5`, Absent `3`, Late `2` → Verified **`50%`** (`50.0`)

### Conflict Verification ([ClassRoutineTests.cs](../CampusMate.Tests/ClassRoutineTests.cs))
- **Example A:** `09:00–10:30` vs `10:00–11:30` (same weekday) → Blocked with `InputValidationException`
- **Example B:** `09:00–10:30` vs `10:30–12:00` (back-to-back) → Allowed & persisted
- **Example C:** Monday `09:00–10:30` vs Tuesday `09:00–10:30` → Allowed & persisted
- **Edit Exclusion:** Updating existing slot `09:00–10:30` → `09:00–10:15` excludes its own `Id` and succeeds

---

## 3. Headless Visual Verification & Real UI Fixes

`HeadlessUiRenderTests` seeded isolated temp records (`Student`, `2 Courses`, `3 ClassSchedules`, `5 Attendance logs`), rendered Light & Dark themes across all 10 routes, and captured 11 verified PNGs including [routine-light.png](./screenshots/routine-light.png), [routine-dark.png](./screenshots/routine-dark.png), [routine-form-light.png](./screenshots/routine-form-light.png), [attendance-light.png](./screenshots/attendance-light.png), [attendance-dark.png](./screenshots/attendance-dark.png), [dashboard-light.png](./screenshots/dashboard-light.png), and [dashboard-dark.png](./screenshots/dashboard-dark.png).

Visual inspection caught & fixed:
1. Long course titles overlapping time/percentage badges in narrower Dashboard/Summary columns (fixed by switching horizontal `StackPanel` -> `Grid ColumnDefinitions="Auto,*"` + `TextWrapping="Wrap"`).
2. Parallel test races mutating global `Avalonia.Application.Current.RequestedThemeVariant` (isolated via `AvaloniaUiStateCollection`).

---

## 4. Section 14 Verification Distinction (Automated vs Manual Interactive GUI)

| Workflow Area | Build Verified | Automated Service / VM / SQLite Verified | Headless Skia Visual Verified | Manual Interactive Mouse Click Verified |
|---|---|---|---|---|
| Class Routine CRUD, Week Grouping, Conflict Detection & Today Status | Yes | Yes | Yes (`routine-light/dark/form-light.png`) | Pending user hands-on click-through |
| Attendance Marking, Duplicate Guard, Editing, Deleting, Filters & Weighted Math | Yes | Yes | Yes (`attendance-light/dark.png`) | Pending user hands-on click-through |
| Live SQLite Dashboard (Today's Classes, Weighted Attendance, Empty States) | Yes | Yes | Yes (`dashboard-light/dark.png`) | Pending user hands-on click-through |
