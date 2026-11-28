# 07 — Testing & Verification Report (Assignments & Exams — English + বাংলা)

> **Phase 07 বিল্ড, অটোমেটেড টেস্ট ও Skia পিক্সেল UI রিপোর্ট**  
> Documents exact build status, xUnit + SQLite test results, Skia PNG screenshot layout fixes, and honest manual verification gaps at the **Phase 07 milestone (`57 / 57` passing tests)**.  
> *(বাংলা সারসংক্ষেপ: Phase 07 শেষে অ্যাসাইনমেন্ট ও পরীক্ষার ৫৭টি অটোমেটেড টেস্ট, লাইট/ডার্ক স্ক্রিনশট অডিট এবং `Sort: Due Date` লেখা কাটা যাওয়া ঠিক করার পূর্ণ রিপোর্ট এখানে সংরক্ষিত আছে।)*

---

## 1. Phase 07 Milestone Test & Build Summary (`57 / 57` Passing)

- **Debug & Release Builds (`dotnet build CampusMate.sln`):** **`0 Warning(s), 0 Error(s)`**
- **Automated Suite at Phase 07 Milestone (`dotnet test CampusMate.sln`):** **`57 Passed, 0 Failed, 0 Skipped`**:
  - **31 Tests:** Phases 01–03 UI shell, navigation routing, DI wiring, `ViewLocator`, Skia rendering.
  - **6 Tests:** Phase 04 SQLite engine ([DatabaseTests.cs](../../CampusMate.Tests/DatabaseTests.cs)).
  - **8 Tests:** Phase 05 Student & Course CRUD suites.
  - **6 Tests:** Phase 06 Class Routine & Attendance suites.
  - **3 New Assignment Tests** ([AssignmentManagementTests.cs](../../CampusMate.Tests/AssignmentManagementTests.cs)): CRUD, allowing past deadlines while blocking manual `Overdue`, Submitted exclusion from `OverdueCount`, status/priority/course filters, 5 sorts, quick-submit, detail card toggle & delete confirmation. *(অ্যাসাইনমেন্টের ডাইনামিক Overdue ও সাবমিট পরীক্ষা সম্পন্ন।)*
  - **3 New Exam Tests** ([ExamManagementTests.cs](../../CampusMate.Tests/ExamManagementTests.cs)): Calendar day countdowns (`0`, `1`, `3`, `7`, `-2`), upcoming vs historical separation, CRUD, type filters, sorting & confirmation delete. *(পরীক্ষার দিন গণনা ও অতীত ইতিহাস যাচাই সম্পন্ন।)*
  - **Dashboard Integration** ([ThemeAndDashboardTests.cs](../../CampusMate.Tests/ThemeAndDashboardTests.cs)): Live `6`-KPI strip, alert pill visibility, empty states & refresh accuracy.

---

## 2. Visual Toolbar Fix Caught Directly via Skia PNGs (ছবি দেখে ধরা পড়া বাগ ফিক্স)

- Headless Skia rendered real Light & Dark frames (`assignments-light/dark`, `assignment-form-light`, `exams-light/dark`, `exam-form-light`).
- **UI Defect Caught & Resolved:** Placing Search, Sort, 3 ComboBoxes, and Clear on **1 cramped horizontal row** clipped `"Sort: Due Date"` and `"All Exam Types"`! Splitting into a crisp **2-row filter bar** fixed every label completely across Light and Dark themes! *(বাংলা: স্ক্রিনশট দেখে প্রথমবারেই ফিল্টার বারের কাটা টেক্সট ধরা পড়ে এবং ২ সারিতে এনে সম্পূর্ণ সমাধান করা হয়।)*

---

## 3. Honest Verification Classification Matrix (সৎ ও স্পষ্ট অবস্থা)

| Feature Area | Implemented | Clean Build | Automated SQLite Tests | Headless Skia Visual | Manual Interactive Click-Through |
|---|---|---|---|---|---|
| Assignment CRUD, Overdue, Filters & Details | Yes | Yes (`0` warnings) | Yes | Yes | Pending user walkthrough |
| Exam CRUD, Countdowns & History Split | Yes | Yes (`0` warnings) | Yes | Yes | Pending user walkthrough |
| Dashboard KPIs & Urgent Alerts | Yes | Yes | Yes | Yes | Pending user walkthrough |
| Clean Production DB (`0` rows) | Yes | — | Verified via `sqlite3` | *(মূল `campusmate.db` স্পর্শমুক্ত)* | — |
