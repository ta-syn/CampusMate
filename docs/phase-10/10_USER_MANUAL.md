# 10 — CampusMate v1.0.0 User Manual (ব্যবহারকারীর সম্পূর্ণ ম্যানুয়াল)

> **English + বাংলা ব্যবহারিক গাইড**  
> Complete workflow instructions for students and university evaluators using every feature inside **CampusMate v1.0.0**.

---

## 1. Navigation & Global Header Overview (নেভিগেশন পরিচিতি)

- **Left Sidebar (`4` Groups, `10` Destinations):**
  - **MAIN:** `Dashboard` (ড্যাশবোর্ড), `Student Profile` (শিক্ষার্থীর প্রোফাইল)
  - **ACADEMICS:** `Courses` (কোর্স), `Class Routine` (রুটিন), `Attendance` (উপস্থিতি)
  - **PRODUCTIVITY:** `Assignments` (অ্যাসাইনমেন্ট), `Exams` (পরীক্ষা), `Notes` (নোটস), `Study Planner` (পড়াশোনার পরিকল্পনা)
  - **SYSTEM:** `Settings` (সেটিংস)
- **Top Header Bar:**
  - Shows active module title/subtitle, **Theme Switcher (`Dark` / `Light`)**, quick **Profile** jump button, and the **`Global search... (Planned)`** indicator pill *(per-module live SQLite search works directly inside Courses, Attendance, Assignments, Exams, Notes, and Study Planner)*.

---

## 2. Recommended Step-by-Step Workflow (ধাপে ধাপে ব্যবহারের নিয়ম)

1. **Create Student Profile (`Student Profile`):**  
   Click **Create Profile** -> fill in Name, Student ID, Email, Department, University, Semester -> click **Save**. Your profile initials and university summary now appear on Dashboard. *(একজন শিক্ষার্থীর একক প্রোফাইল এখানে সেভ থাকে।)*
2. **Add Courses (`Courses`):**  
   Click **Add Course** -> enter unique code (`CSE 3101`), title, numeric credit hours (`0.5–10`), instructor, and optional notes. Search by code/name/instructor, filter by credits, or sort anytime. *(কোর্স যোগ করলে অন্য সব মডিউলের ড্রপডাউনে স্বয়ংক্রিয়ভাবে চলে আসে।)*
3. **Configure Class Routine (`Class Routine`):**  
   Click **Add Class** -> choose Course, Weekday, Start Time, End Time, and Room. Overlapping slots on the same day are blocked cleanly, while back-to-back slots (`10:30` end -> `10:30` start) save smoothly. *(একই দিনে ওভারল্যাপ রুটিন আটকায়, তবে পরপর ক্লাস সেভ হয়।)*
4. **Mark Attendance (`Attendance`):**  
   Select Course & Class Date -> mark `Present`, `Absent`, or `Late` -> Save. Selecting a `(Course, Date)` already logged switches cleanly into **Update** mode instead of creating duplicate rows. Check `Safe (>=80%)` vs `Below 80%` status cards immediately. *(একই তারিখে ডুপ্লিকেট না বানিয়ে আপডেট মোডে চলে যায় ও ওয়েটেড % দেখায়।)*
5. **Manage Assignments & Exams (`Assignments` & `Exams`):**  
   - **Assignments:** Set due dates & Priorities (`Low`, `Medium`, `High`). Pending past deadlines turn `Overdue` automatically; click **Quick Submit** when done. *(সাবমিট না করা অতীত অ্যাসাইনমেন্ট স্বয়ংক্রিয়ভাবে `Overdue` দেখায়।)*
   - **Exams:** Track Quizzes, Class Tests, Midterms, Finals, Practicals & Presentations with venues and live day countdowns. *(পরীক্ষার দিন গণনা ও পূর্বের তারিখ আলাদাভাবে দেখায়।)*
6. **Capture & Pin Study Notes (`Notes`):**  
   Link notes to a Course or save as **Independent Note**. Toggle **Pin** on exam revision sheets so they stay prioritized cleanly, read inside the inline Reader, and confirm before discarding unsaved edits. *(নোট পিন করা, রিডার ও সেভ ছাড়া বের হওয়ায় সতর্কতা।)*
7. **Plan Daily & Weekly Tasks (`Study Planner`):**  
   Create dated or undated study tasks, toggle **Complete / Reopen** with one click, inspect Daily sections (`Today`, `Overdue & Upcoming`) and switch Monday–Sunday weeks using `Previous Week` / `This Week` / `Next Week`. *(দৈনিক তালিকা ও সোম–রবিবার সাপ্তাহিক বোর্ড ব্যবহার।)*
8. **Review Live Dashboard & Switch Themes:**  
   Return to **Dashboard** (`Refresh Dashboard` if needed) to verify all `8` KPIs and urgent alerts, and switch between **Light** and **Dark** themes seamlessly in Header or **Settings**. *(ড্যাশবোর্ডে ৮টি কার্ড দেখা ও তাৎক্ষণিক লাইট/ডার্ক থিম বদল।)*
