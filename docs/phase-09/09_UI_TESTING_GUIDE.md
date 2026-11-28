# 09 — UI & Visual Testing Guide (Avalonia Headless + Skia — English + বাংলা)

> **UI, রেন্ডারিং ও Skia পিক্সেল স্ক্রিনশট টেস্টিং গাইড**  
> Explains how CampusMate automatically compiles XAML bindings, tests `ViewLocator` routes, toggles Light/Dark themes dynamically, verifies `920 × 600` desktop bounds, and captures `25` Phase-09 (`28` final `v1.0.0`) genuine Skia PNG screenshots without human clicks.  
> *(বাংলা সারসংক্ষেপ: কোড কম্পাইল হলেও স্ক্রিনে লেখা কেটে যাওয়া বা ডার্ক থিমে বাটনের লেখা অস্পষ্ট হয়ে যাওয়া কম্পাইলার ধরতে পারে না। তাই `Avalonia.Headless.XUnit` এবং আসল Skia ইঞ্জিন দিয়ে ২৫টি বাস্তব PNG ছবি তুলে পিক্সেল-বাই-পিক্সেল UI যাচাই করা হয়েছে।)*

---

## 1. Automated UI Verification Pipeline (অটোমেটেড UI পরীক্ষা পদ্ধতি)

1. **[ViewLocatorAndDiTests.cs](../../CampusMate.Tests/ViewLocatorAndDiTests.cs):**
   - Verifies all `10 / 10` `AppSection` ViewModels resolve to exact UserControls (`DashboardView`..`SettingsView`), and asserts unmapped test ViewModels return a clean red diagnostic fallback instead of crashing.
   - *(বাংলা: ১০টি মেনু সেকশনের সব ভিউ ঠিকমতো খুঁজে পাওয়া যায় কি না এবং ভুল ভিউ এলে নিরাপদ এরর কার্ড দেখায় কি না তা পরীক্ষা করে।)*
2. **[MainViewModelTests.cs](../../CampusMate.Tests/MainViewModelTests.cs):**
   - Verifies all 4 navigation groups (`MAIN`, `ACADEMICS`, `PRODUCTIVITY`, `SYSTEM`), single-selected sidebar highlight exclusivity, page titles/subtitles, theme toggle labels, and the header Profile shortcut.
   - *(বাংলা: সাইডবারের ৪টি গ্রুপ, এক সাথে একটি মাত্র বাটন Active থাকা ও হেডার শর্টকাট যাচাই করে।)*
3. **[HeadlessUiRenderTests.cs](../../CampusMate.Tests/HeadlessUiRenderTests.cs):**
   - Seeds realistic data across modules inside isolated GUID temp SQLite.
   - Opens real `MainWindow` inside Avalonia's genuine Skia renderer (`UseHeadlessDrawing = false`).
   - Saves **`25` Phase-09 (`28` final `v1.0.0`) real PNG screenshots** into [docs/screenshots/](../screenshots) covering both **Light** and **Dark** themes live without restarting, exercises inline edit/detail forms (`ProfileForm`, `CourseForm`, `ScheduleForm`, `AssignmentForm`, `ExamForm`, `NoteEditor`, `StudyTaskForm`), and renders a compact `920 × 600` window to check responsive clipping.
   - *(বাংলা: আসল Skia গ্রাফিক্স ইঞ্জিন ব্যবহার করে লাইট/ডার্ক থিম, সব ইনলাইন ফর্ম এবং ছোট উইন্ডোতে ২৫টি আসল PNG স্ক্রিনশট তৈরি করে।)*

---

## 2. Real Visual Defects Caught Directly via Skia PNG Audit (ছবি দেখে ধরা পড়া বাগসমূহ)

Inspecting rendered screenshots visually uncovered UI flaws that compiled with `0` build warnings:
1. **Filter Bar Text Truncation (Phase 07):** In single-row mode inside `AssignmentsView` & `ExamsView`, `"Sort: Due Date"` clipped horizontally -> fixed cleanly by splitting controls across 2 clean rows! *(এক সারির ফিল্টার বারে কাটা লেখা ২-সারিতে এনে ঠিক করা হয়।)*
2. **Balanced 8-KPI Dashboard Grid (Phase 08):** Adjusted `UniformGrid` from 3 to **4 columns (`UniformGrid Columns="4"`)** so `Study Notes` and `Study Progress` form two symmetrical rows cleanly. *(ড্যাশবোর্ডের ৮টি কার্ডকে ৪×২ সুষম গ্রিডে সাজানো হয়েছে।)*
3. **Stale Settings Copy Spotted Visually (`BUG-09`):** Reviewing [settings-patterns-dark.png](../screenshots/settings-patterns-dark.png) exposed outdated *"future CRUD modules (no persistence yet)"* copy -> updated honestly cleanly. *(স্ক্রিনশট দেখে পুরোনো ভুল বর্ণনা সংশোধন করা হয়।)*
4. **Module Count & Hidden Version Metadata (`BUG-10`, Phase 10):** Caught `"All 6 Core Modules Active"` above an 8-module subtitle inside Dashboard and added visible `Version 1.0.0` inside Settings UI. *(ড্যাশবোর্ডে ৮ মডিউলের সঠিক সংখ্যা ও Settings-এ `Version 1.0.0` প্রদর্শন নিশ্চিত করা হয়েছে।)*
