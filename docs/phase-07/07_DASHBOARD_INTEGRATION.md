# 07 — Live Dashboard Integration (Assignments, Exams & Reminders — English + বাংলা)

> **Phase 07 লাইভ ড্যাশবোর্ড ইন্টিগ্রেশন**  
> Explains how **Phase 07** wired Assignment summaries, Exam countdowns, and Urgent Deadline Reminders cleanly into [DashboardService.cs](../../CampusMate/Services/DashboardService.cs), [DashboardViewModel.cs](../../CampusMate/ViewModels/DashboardViewModel.cs), and [DashboardView.axaml](../../CampusMate/Views/Dashboard/DashboardView.axaml).  
> *(বাংলা সারসংক্ষেপ: Phase 07-এ ড্যাশবোর্ডে ছাত্রের প্রোফাইল, কোর্স ও উপস্থিতির পাশাপাশি বাকি অ্যাসাইনমেন্ট, Overdue সংখ্যা, পরবর্তী পরীক্ষার দিন এবং জরুরি সতর্কবার্তা (Reminders) সরাসরি SQLite থেকে যুক্ত করা হয়েছে।)*

---

## 1. Live Dashboard Sections Added in Phase 07 (ড্যাশবোর্ডে যুক্ত নতুন অংশসমূহ)

1. **Assignment & Exam KPI Cards (Expanded from `3` to `6` in Phase 07, and `8` in Phase 08):**
   - **Pending Assignments:** `Pending + InProgress` count + nearest assignment deadline caption *(অবশিষ্ট কাজ ও নিকটতম তারিখ)*
   - **Overdue Assignments:** Strictly `!IsSubmitted && DueDate < Today` count + `"X submitted of Y total"` *(মেয়াদোত্তীর্ণ ও সাবমিট সংখ্যা)*
   - **Upcoming Exams:** `ExamDate >= Today` count + `"Next: CSE 3101 · Quiz (Exam tomorrow)"` *(আসন্ন পরীক্ষার কাউন্টডাউন)*
2. **Urgent Reminders Banner (`DeadlineAlertBanner`):**
   - Collects overdue, due-today, and due-tomorrow assignments alongside today/tomorrow exams in one calm header alert (`IsVisible = Alerts.Count > 0`). *(আজ বা কাল থাকা জরুরি পরীক্ষা ও অ্যাসাইনমেন্টের ব্যানার।)*
3. **Upcoming & Active Assignments Panel:**
   - Displays up to `5` prioritized unsubmitted tasks ordered cleanly by deadline & priority, or honest `"No Pending Assignments"` empty view. *(সর্বোচ্চ ৫টি আসন্ন অ্যাসাইনমেন্ট বা খালি অবস্থা।)*
4. **Upcoming Exams Panel:**
   - Displays up to `5` upcoming exams (`IsUpcoming == true`, never completed past dates) with type badge, calendar date, venue, and live countdown pill, or `"No Upcoming Exams"` empty state. *(শুধু আসন্ন পরীক্ষাগুলোই দেখাবে, পুরোনো নয়।)*

---

## 2. Single-Pass Efficiency & Automatic Fresh Reload (অটো-রিফ্রেশ সুবিধা)

- `DashboardService.GetDashboardSnapshotAsync` calls `_assignmentService.GetAssignmentOverviewAsync` and `_examService.GetExamOverviewAsync` **once each**, deriving both KPI summaries AND upcoming card lists from a single SQLite pass per table! *(প্রতি টেবিল একবার পড়ে সামারি ও তালিকা দুই-ই তৈরি হয়।)*
- Because `DashboardViewModel` is registered **`Transient`** inside [ServiceRegistration.cs](../../CampusMate/Infrastructure/ServiceRegistration.cs), switching back from Assignments or Exams immediately reloads live SQLite counts alongside the manual **Refresh** button. *(পেজে ফিরলেই নতুন ভিউমডেল তৈরি হয়ে তাজা ডেটা লোড করে।)*

---

## 3. Visual Previews (Light & Dark Themes)

![Dashboard Live Light Theme](../screenshots/dashboard-light.png)
![Dashboard Live Dark Theme](../screenshots/dashboard-dark.png)
