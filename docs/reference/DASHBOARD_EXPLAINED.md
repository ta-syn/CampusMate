# Dashboard Explained — CampusMate (Phase 03)

এই ডকুমেন্টে **Phase 03 Dashboard**-এর প্রতিটি অংশ কীভাবে তৈরি করা হয়েছে, `DashboardView`, `DashboardViewModel` এবং `IDashboardPreviewService` কীভাবে একে অপরের সাথে কাজ করে, এবং কোন ডাটাগুলো স্পষ্টভাবে **Sample / Demonstration Data** তা **English + বাংলা**-তে ব্যাখ্যা করা হয়েছে।

---

## 1. Important Data Clarification (নমুনা ডাটা বনাম আসল ডাটা)

> **CRITICAL:** Phase 03-তে **কোনো SQLite ডাটাবেস সংযুক্ত নেই।** Dashboard-এ দেখানো সব সংখ্যা, ক্লাস রুটিন, অ্যাসাইনমেন্ট ও অ্যাটেনডেন্স ডাটা কেবল UI প্রদর্শনের জন্য **Sample / Preview Data** হিসেবে `Services/DashboardPreviewService.cs` থেকে আসে — এবং UI-তেও **"SAMPLE PREVIEW DATA"**, **"Sample"** ও **"Preview Mode (Phase 03) · SQLite arrives in Phase 04"** ব্যাজ দিয়ে স্পষ্টভাবে তা উল্লেখ করা হয়েছে।

---

## 2. How Dashboard Components Work Together

1. **`Models/DashboardPreviewModels.cs`:** ৫টি পরিষ্কার immutable C# `record` (`DashboardMetric`, `ScheduleItem`, `TaskItem`, `AttendancePreviewItem`, `ActivityItem`) ডাটা কাঠামো নির্ধারণ করে।
2. **`Services/IDashboardPreviewService.cs` & `DashboardPreviewService.cs`:** এই নমুনা তালিকাগুলো সরবরাহ করে।
3. **`ViewModels/DashboardViewModel.cs`:** Constructor Injection-এর মাধ্যমে `IAppInfoService` ও `IDashboardPreviewService` নেয় এবং `DashboardView.axaml`-এর জন্য properties এক্সপোজ করে।
4. **`Views/Dashboard/DashboardView.axaml`:** `PageContainer`-এর ভেতর `SummaryCard`, `SectionHeader`, `StatusBadge`, এবং `ProgressBar` দিয়ে ডাটাগুলো প্রদর্শন করে।

---

## 3. Section-by-Section Breakdown (`DashboardView.axaml`)

### A. Welcome Section
- **কী দেখায়:** `"SAMPLE PREVIEW DATA"` ব্যাজ, লাইভ তারিখ (`DateTime.Now.ToString("dddd, MMMM d, yyyy")`), Master Prompt 01 থেকে আসা `"Welcome to CampusMate"` ও `"Your Personal University Life Manager"`, এবং ডান পাশে **Database Status** কার্ড।

### B. 4 Summary KPI Cards (`SummaryMetrics`)
- `<UniformGrid Columns="4" ColumnSpacing="14" />`-এর ভেতর ৪টি `<components:SummaryCard />`:
  1. `Total Courses`: `5` (`Fall 2026 (Sample)`)
  2. `Attendance Rate`: `91.4%` (`Above 80% target`)
  3. `Pending Assignments`: `4` (`2 due this week`)
  4. `Upcoming Exams`: `2` (`Midterm prep active`)

### C. Today's Schedule (`TodaysSchedule`)
- প্রতি ক্লাসের `CourseCode`, `CourseName`, `TimeRange`, `Classroom`, এবং `SessionType` (`Lecture` / `Lab`) দেখায়।

### D. Upcoming Tasks (`UpcomingTasks`)
- অ্যাসাইনমেন্টের নাম, কোর্স কোড, সময়সীমা এবং রঙ+ডট যুক্ত `StatusBadge` (`Due Soon`, `In Progress`, `Scheduled`, `On Track`) দেখায়।

### E. Attendance Overview (`AttendanceOverview`)
- প্রতি কোর্সের উপস্থিতির শতাংশ, `ProgressBar` (`tone-success` বা `tone-warning`), এবং `Safe` / `Watch` ব্যাজ দেখায়।

### F. Recent Activity (`RecentActivity`)
- সাম্প্রতিক নমুনা কার্যক্রমগুলো timeline rows আকারে দেখায়।

---

## 4. Phase 04–09 বাস্তবায়ন আপডেট (Live 8-Module SQLite Dashboard & Preview Retirement)
Phase 06 থেকে **Dashboard আর নমুনা preview service ব্যবহার করে না** (এবং Phase 09 QA অডিটে অব্যবহৃত `IDashboardPreviewService`/`DashboardPreviewService` DI থেকে পুরোপুরি অবসর নেওয়া হয়েছে, কেবল `DashboardMetric` রেকর্ডটি রেখে)। Phase 08–09 অনুযায়ী `DashboardViewModel` `IDashboardService`-এর মাধ্যমে সরাসরি SQLite থেকে **৮টি লাইভ KPI কার্ড** (`UniformGrid Columns="4"`), `Students`, `Courses`, **Today's Class Routine**, **Weighted Attendance**, **Pending/Overdue Assignments**, **Upcoming Exams**, **Deadline Reminders**, **Recent Study Notes**, এবং **Study Planner Overview + Progress Bar** লোড করে। বিস্তারিত দেখুন [`06_DASHBOARD_INTEGRATION.md`](../phase-06/06_DASHBOARD_INTEGRATION.md), [`07_DASHBOARD_INTEGRATION.md`](../phase-07/07_DASHBOARD_INTEGRATION.md), [`08_DASHBOARD_INTEGRATION.md`](../phase-08/08_DASHBOARD_INTEGRATION.md), এবং [`09_QA_MASTER_REPORT.md`](../phase-09/09_QA_MASTER_REPORT.md)-এ।
