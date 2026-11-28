# 08 — Dashboard Integration (Notes & Study Planner — English + বাংলা)

> **ড্যাশবোর্ডে নোটস ও স্টাডি প্ল্যানারের লাইভ ইন্টিগ্রেশন**  
> Explains how **Phase 08** elevates CampusMate's home screen into an **8-KPI live SQLite Dashboard** ([DashboardService.cs](../../CampusMate/Services/DashboardService.cs), [DashboardViewModel.cs](../../CampusMate/ViewModels/DashboardViewModel.cs), [DashboardView.axaml](../../CampusMate/Views/Dashboard/DashboardView.axaml)) displaying fresh Notes & Study Planner progress automatically.  
> *(বাংলা সারসংক্ষেপ: Phase 08-এ ড্যাশবোর্ড এখন ৪×২ গ্রিডে ৮টি রিয়েল-টাইম কার্ড দেখায়—যেখানে কোর্স-রুটিনের পাশাপাশি মোট পিনড নোট এবং স্টাডি প্ল্যানারের শতকরা অগ্রগতিও স্বয়ংক্রিয়ভাবে আপডেট হয়।)*  
> **Rendered UI Previews:** [dashboard-light.png](../screenshots/dashboard-light.png) · [dashboard-dark.png](../screenshots/dashboard-dark.png)

---

## 1. Single-Pass Query Strategy & 8-KPI Grid (`UniformGrid Columns="4"`)

Navigating onto Dashboard invokes one async `GetDashboardSnapshotAsync` query across all `8` tables (`Students`, `Courses`, `ClassSchedules`, `Attendances`, `Assignments`, `Exams`, `Notes`, `StudyTasks`) with `.AsNoTracking()`, keeping timestamps consistent cleanly:

| Slot | KPI Card Title | Live SQLite Source | Supporting Caption & Empty Behavior (EN + বাংলা) |
|---|---|---|---|
| `0` | Enrolled Courses | `courses.Count` | Sum of enrolled credit hours *(মোট কোর্স ও ক্রেডিট)* |
| `1` | Today's Classes | `todaysClasses.Count` | Active/next class slot or finished indicator *(আজকের ক্লাস সংখ্যা)* |
| `2` | Overall Attendance | Weighted `%` (`"N/A"` on `0`) | Present / Absent / Late breakdown *(ওয়েটেড উপস্থিতির %)* |
| `3` | Pending Assignments | `Pending + InProgress` | Nearest upcoming assignment title *(অবশিষ্ট অ্যাসাইনমেন্ট)* |
| `4` | Overdue Assignments | `!IsSubmitted && DueDate < Today` | Submitted count vs total assignments *(মেয়াদোত্তীর্ণ সংখ্যা)* |
| `5` | Upcoming Exams | `ExamDate >= Today` | Nearest upcoming exam & days left *(আসন্ন পরীক্ষার কাউন্টডাউন)* |
| **`6`** | **Study Notes** | `noteSummary.TotalCount` | `"{Pinned} pinned · {CourseLinked} course notes"` *(মোট ও পিন করা নোট)* |
| **`7`** | **Study Progress** | `CompletionPercentageDisplay` (`"N/A"` on `0`) | `"{Completed}/{Total} done · {Overdue} overdue"` *(পড়াশোনার অগ্রগতির %)* |

---

## 2. Two Productivity Cards & Automatic Fresh Reload (অটো-রিফ্রেশ সিস্টেম)

1. **Recent Study Notes:** Displays up to `5` most recently updated notes carrying their Course badge (or `Independent`) and `Pinned` tag, or an honest `"No Notes Created"` empty card. *(সাম্প্রতিক নোট বা খালি অবস্থা পরিষ্কারভাবে দেখায়।)*
2. **Study Planner Overview:** Renders the completion % pill, live `ProgressBar` (`0..100`), Today's tasks, and Overdue/Upcoming queue. *(আজকের পড়া ও প্রগ্রেস বার লাইভ দেখায়।)*
3. **Why Dashboard Always Reflects Fresh Edits Without Polling:**  
   Because `DashboardViewModel` is registered **`Transient`** inside [ServiceRegistration.cs](../../CampusMate/Infrastructure/ServiceRegistration.cs), switching from **Notes** or **Study Planner** back to **Dashboard** instantiates a brand-new `DashboardViewModel` that queries live SQLite tables immediately (`Dashboard` never shows stale cached counts!). *(বাংলা: প্রতিবার ড্যাশবোর্ড খুললে নতুন `Transient` ViewModel তৈরি হয়ে SQLite থেকে সরাসরি টাটকা ডেটা নিয়ে আসে।)*
