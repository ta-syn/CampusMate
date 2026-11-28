# 07 — Live Dashboard Integration (Assignments, Exams & Reminders)

This guide explains how **Phase 07** extends the existing SQLite-powered Dashboard ([DashboardService.cs](../CampusMate/Services/DashboardService.cs), [DashboardViewModel.cs](../CampusMate/ViewModels/DashboardViewModel.cs), and [DashboardView.axaml](../CampusMate/Views/Dashboard/DashboardView.axaml)) with live Assignment, Exam, and Reminder summaries without duplicating database queries or redesigning the app shell.

*(সহজ বাংলা সারাংশ: Phase 07-এ Dashboard এখন SQLite থেকে ছাত্রের প্রোফাইল, কোর্স, আজকের ক্লাস, উপস্থিতির শতকরা হারের পাশাপাশি Pending/Overdue অ্যাসাইনমেন্ট, পরবর্তী পরীক্ষার Countdown এবং জরুরি রিমাইন্ডার লাইভ দেখায়।)*

---

## 1. What Was Added to the Live Dashboard

1. **6 Live KPI Cards (`SummaryMetrics` in a 3×2 `UniformGrid`):**
   - `Enrolled Courses` (`Courses` count & credit hours)
   - `Today's Classes` (Today's slot count & running/next class status)
   - `Overall Attendance` (Weighted percentage / `N/A`)
   - `Pending Assignments` (`Pending + InProgress` count + nearest assignment deadline caption)
   - `Overdue Assignments` (`OverdueCount` strictly excluding submitted assignments + `"X submitted of Y total"`)
   - `Upcoming Exams` (`UpcomingCount` excluding past dates + `"Next: CSE 3101 · Quiz (Exam tomorrow)"`)
2. **Urgent Reminders Banner (`DeadlineAlertBanner`):**
   - Displays overdue / due-today / due-tomorrow assignments and today/tomorrow exams cleanly at the top when any exist.
3. **Upcoming & Active Assignments Section:**
   - Displays up to 5 active unsubmitted assignments ordered by `DueDate` & priority, or `"No Pending Assignments"` empty state.
4. **Upcoming Exams Section:**
   - Displays up to 5 upcoming exams (`IsUpcoming == true`, never past exams) with `ExamType`, `ExamDate`, `Location`, and live calendar countdown badge, or `"No Upcoming Exams"` empty state.

---

## 2. Single-Pass Query Efficiency & Automatic Refresh

- `DashboardService.GetDashboardSnapshotAsync` executes **one** call to `_assignmentService.GetAssignmentOverviewAsync(now, ct)` and **one** call to `_examService.GetExamOverviewAsync(now, ct)` — returning both the summary metrics AND item lists from a single SQLite read per table.
- Because `DashboardViewModel` is registered as **Transient** in [ServiceRegistration.cs](../CampusMate/Infrastructure/ServiceRegistration.cs), navigating back to Dashboard after creating, updating, or deleting an assignment or exam automatically reloads fresh SQLite data, alongside an explicit **Refresh Dashboard** button.

---

## 3. Visual Previews (Light & Dark Themes)

![Dashboard Live Light Theme Phase 07](./screenshots/dashboard-light.png)
![Dashboard Live Dark Theme Phase 07](./screenshots/dashboard-dark.png)
