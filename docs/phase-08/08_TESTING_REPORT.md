# 08 — Testing & Verification Report (Notes & Study Planner — English + বাংলা)

> **Phase 08 টেস্টিং, স্কিয়া পিক্সেল রেন্ডারিং ও সৎ ভেরিফিকেশন রিপোর্ট**  
> Documents the build verification, unit formulas, SQLite integration persistence, Skia screenshots, and honest testing classification at the **Phase 08 milestone (`62 / 62` passing tests)**.  
> *(বাংলা সারসংক্ষেপ: Phase 08 শেষ করার পর মোট ৬২টি অটোমেটেড টেস্ট (যা পরবর্তীতে Phase 09-এ ৬৮টিতে উন্নীত হয়), Skia লাইট/ডার্ক স্ক্রিনশট, বাংলা সার্চ এবং `SetNull` সুরক্ষা সবই পাস করেছিল—পাশাপাশি মানুষের হাতে ক্লিক করা তখন বাকি ছিল তা সৎভাবে লেখা আছে।)*

---

## 1. Phase 08 Build & Automated Verification (`62 / 62` Passing)

- **Debug & Release Builds (`--no-restore --no-incremental`):** **`0 Warning(s), 0 Error(s)`**
- **Automated xUnit Suite at Phase 08 Milestone:** **`62 Passed, 0 Failed, 0 Skipped`**:
  - **2 Suites** ([NotesManagementTests.cs](../../CampusMate.Tests/NotesManagementTests.cs)): Course & Independent filtering (`0`), SQLite `IsPinned` sorting, literal search, all `5` sort modes, `DeleteBehavior.SetNull` note survival when empty course deletes, cold `DbContext` restart check, punctuation divider guard (`"---"`), and `HasUnsavedChanges` Keep vs Discard modal. *(নোটের সব ক্রুড, পিনিং, সেট-নাল ও অসতর্ক বের হওয়া ঠেকানো পরীক্ষিত।)*
  - **3 Suites** ([StudyPlannerTests.cs](../../CampusMate.Tests/StudyPlannerTests.cs)): Examples A–D completion % (`70%`, `N/A`, `100%`, `25%`), Nov/Dec & Dec/Jan week boundaries, Complete/Reopen persistence (`20% <-> 40%`), all `5` sorts, and deletion confirmation. *(স্টাডি প্ল্যানার ও সপ্তাহ বদলানোর সব সীমানা পরীক্ষিত।)*
  - **Dashboard Verification** ([ThemeAndDashboardTests.cs](../../CampusMate.Tests/ThemeAndDashboardTests.cs)): Confirmed `8` KPI metrics (`Study Notes`, `Study Progress`), honest empty `"N/A"` metrics, and live % reload (`50% -> 75%`).
  - **Skia Visual Captures** ([HeadlessUiRenderTests.cs](../../CampusMate.Tests/HeadlessUiRenderTests.cs)): Saved Light/Dark renders (`notes-light/dark`, `note-editor-light`, `study-planner-light/dark`, `study-task-form-light`, `dashboard-light/dark`). *(ছবি দেখে UI যাচাই সম্পন্ন।)*

---

## 2. Honest Verification Separation Matrix (যা প্রমাণিত বনাম যা হাতে বাকি)

| Feature Area | Implemented & Built | Unit / SQLite Tested | Skia PNG Visually Audited | Live Manual Click-Through |
|---|---|---|---|---|
| Notes CRUD, Pinning, Search & Sort | Yes (`0` warnings) | Yes (`NotesManagementTests`) | Yes | Pending user hands-on check |
| Note Editor & Dirty-Edit Guard | Yes | Yes | Yes | Pending user hands-on check |
| Study Planner Daily, Weekly & % | Yes | Yes (`StudyPlannerTests`) | Yes | Pending user hands-on check |
| Dashboard 8-KPI & Productivity Cards | Yes | Yes (`ThemeAndDashboardTests`) | Yes | Pending user hands-on check |
| Clean Production AppData DB | Yes | Checked via `sqlite3` (`0` rows, `2` migrations) | — | *(মূল ডাটাবেসে `০` টেস্ট রো)* |
