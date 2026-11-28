# 09 — UI & Visual Testing Guide (Avalonia Headless + Skia)

UI tests verify that compiled XAML bindings, `ViewLocator` routing, styles, Light/Dark dynamic tokens, forms, confirmation overlays, and window resizing work visually without crashing.

---

## 1. Automated UI Verification Pipeline

- **[ViewLocatorAndDiTests.cs](../CampusMate.Tests/ViewLocatorAndDiTests.cs):** Confirms every `AppSection` ViewModel maps to its concrete View (`10 / 10` routes) and unmapped ViewModels show a readable red-bordered fallback message.
- **[MainViewModelTests.cs](../CampusMate.Tests/MainViewModelTests.cs):** Verifies all 4 sidebar groups (`MAIN`, `ACADEMICS`, `PRODUCTIVITY`, `SYSTEM`), active `IsSelected` sync, page titles, and commands across all `10` destinations.
- **[HeadlessUiRenderTests.cs](../CampusMate.Tests/HeadlessUiRenderTests.cs):**
  - Seeds realistic records into an isolated temp SQLite database across **all 8 tables**.
  - Opens real `MainWindow` inside Avalonia Skia headless renderer (`UseHeadlessDrawing = false`).
  - Navigates all sections in **Light** and **Dark** themes without restarting, toggles forms (`ScheduleForm`, `AssignmentForm`, `ExamForm`, `NoteEditor`, `StudyTaskForm`, `CourseForm`, `ProfileForm`), resizes down to minimum `920 × 600`, and captures **25 PNG screenshots** inside `docs/screenshots/`.

---

## 2. Visual Audit Findings (Caught During Screenshot Inspection)

Inspecting rendered frames directly led to real UI fixes in Phases 07–09:
1. Split dense single-row filter bars in `AssignmentsView` & `ExamsView` into clean 2-row layouts to stop `"Sort: Due Date"` text clipping.
2. Expanded `DashboardView` KPI strip to `UniformGrid Columns="4"` (`8` balanced KPIs) cleanly supporting Notes & Study Progress without horizontal cramping.
3. Corrected stale *"future CRUD modules (no persistence yet)"* card subtitle on `SettingsView` (`BUG-09`, caught directly by inspecting [settings-patterns-dark.png](./screenshots/settings-patterns-dark.png)).
