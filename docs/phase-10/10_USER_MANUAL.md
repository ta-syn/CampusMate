# 10 — CampusMate v1.0.0 User Manual (ব্যবহারকারীর সম্পূর্ণ ম্যানুয়াল)

> **English + বাংলা ব্যবহারিক গাইড**  
> Complete workflow instructions for students and university evaluators using every feature inside **CampusMate v1.0.0**.

---

## 1. Authentication, Lock Screen & Navigation Overview (রেজিস্ট্রেশন, লগইন ও নেভিগেশন)

- **First-Time Offline Setup & Login Screen (`AuthView`):**
  - **New Users (`Register`):** On very first launch, CampusMate opens **Create Your CampusMate Account** where you enter Name (`2+` letters, rejects digits-only or repeated `"11"`/`"---"`), Student ID (`5+` chars — e.g., `23-53919-3`, or `8+` pure digits; blocks dummy repeats like `111111`), valid Email (e.g., `23-53919-3@student.aiub.edu`), meaningful Department, University, Semester (`3+` letters), and a local password (minimum `6` characters combining **letters & numbers**, stored with salted `PBKDF2-SHA256`). Bangla script with vowel marks is supported cleanly! *(প্রথমবার চালু হলে সঠিক তথ্য ও অক্ষর+সংখ্যাসহ ৬+ অক্ষরের পাসওয়ার্ড দিয়ে অফলাইন অ্যাকাউন্ট তৈরি করুন।)*
  - **Returning Users (`Sign In`):** Every relaunch asks for your Student ID (or Email) + Password before unlocking your Dashboard. *(অ্যাপ রিস্টার্ট করলে লগইন পর্দা আসে।)*
  - **Legacy Upgrade:** Existing passwordless `Students` profiles automatically see **Protect Your Existing Profile** once to add a password without losing any saved courses or notes.
- **Left Sidebar (`4` Groups, `10` Destinations + Footer Lock):**
  - **MAIN:** `Dashboard` (ড্যাশবোর্ড), `Student Profile` (শিক্ষার্থীর প্রোফাইল)
  - **ACADEMICS:** `Courses` (কোর্স), `Class Routine` (রুটিন), `Attendance` (উপস্থিতি)
  - **PRODUCTIVITY:** `Assignments` (অ্যাসাইনমেন্ট), `Exams` (পরীক্ষা), `Notes` (নোটস), `Study Planner` (পড়াশোনার পরিকল্পনা)
  - **SYSTEM:** `Settings` (সেটিংস)
  - **Sidebar Footer:** Displays signed-in student name/meta plus **`Sign Out / Lock`** to lock the workspace immediately and return to Sign In. *(ফুটারে **`Sign Out / Lock`** বোতাম চেপে তাৎক্ষণিক লক বা লগআউট করা যায়।)*
- **Top Header Bar:**
  - Shows active module title/subtitle, **Live `Global search... (⌘K)`** (press `Cmd+K` on macOS or `Ctrl+K` anytime to focus search) querying SQLite in real time across `Courses`, `Class Routine`, `Attendance`, `Assignments`, `Exams`, `Notes`, and `Study Planner` (click any result row to jump straight to that module; press `Esc`, click outside, or click `Clear` / `×` to dismiss), conditional **`Update vX.Y.Z`** pill button when a newer GitHub Release exists, **Obsidian `ThemeSwitcher` (`Light` | `Dark` | `Auto`)** syncing with OS appearance and saved persistently across restarts in `campusmate.db.prefs.json`, and quick **Profile** jump button. *(উপরে লাইভ গ্লোবাল সার্চ বার (`Cmd+K`), নতুন ভার্সন এলে `Update` পিল, স্থায়ী অবসিডিয়ান Light/Dark/Auto থিম ও প্রোফাইল শর্টকাট আছে।)*

---

## 2. Recommended Step-by-Step Workflow (ধাপে ধাপে ব্যবহারের নিয়ম)

1. **Create Account, Manage Profile & Upload Avatar (`Register` -> `Student Profile`):**  
   Fill in your Name, structured Student ID (e.g., `23-53919-3`), Email (e.g., `23-53919-3@student.aiub.edu`), Department, University (e.g., `American International University-Bangladesh (AIUB)`), Semester, and alphanumeric password (`6+` chars with letters and numbers) on the welcome Registration screen to enter Dashboard immediately, then click **Edit Profile** inside **Student Profile** and use **Choose Photo...** / **Change Photo...** (or **Remove**) inside the form to pick a `PNG`/`JPG`/`WEBP`/`BMP` picture directly from your Mac (`AvatarData` stored offline in SQLite and synced live to the sidebar footer when clicking **Save Changes**). Editing keeps your password hash intact; deleting the active profile signs out cleanly back to Registration without erasing Courses. *(রেজিস্ট্রেশনের পর **Student Profile -> Edit Profile**-এ গিয়ে যেকোনো সময় ডিভাইসের ছবি আপলোড/পরিবর্তন/রিমুভ ও প্রোফাইল এডিট করতে পারবেন।)*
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
   Create dated or undated study tasks, toggle **Complete / Reopen** with one click, inspect Daily sections (`Today`, `Overdue & Upcoming`), switch Monday–Sunday weeks using `Previous Week` / `This Week` / `Next Week`, and step across days in the weekly strip using **`Left` / `Right` / `Home` / `End` arrow keys**. *(দৈনিক তালিকা ও সোম–রবিবার সাপ্তাহিক বোর্ড এবং কীবোর্ড অ্যারো-কি ব্যবহার করে দিন বদলানো যায়।)*
8. **Manage Password, App Updates, Backup/Restore, Obsidian Theme & Lock (`Settings` -> `Sign Out / Lock`):**  
   Return to **Dashboard** (`Refresh Dashboard` if needed) to verify all `8` KPIs and urgent alerts, switch smoothly between **Light**, **Dark**, or **Auto (OS System Sync)** via the segmented `ThemeSwitcher` in Auth, Header, or **Settings** (with zero startup flash across restarts), use **Settings -> Change Password** to rotate your local account password (`PBKDF2-SHA256`), use **Settings -> App Updates & Version** to check GitHub Releases manually or toggle automatic launch checks ([10_APP_UPDATES_AND_STARTUP_GUIDE.md](./10_APP_UPDATES_AND_STARTUP_GUIDE.md)), use **Export Backup...** / **Restore Backup...** for WAL-safe SQLite backups, and click **`Sign Out / Lock`** in the sidebar footer anytime to return cleanly to Sign In. *(ড্যাশবোর্ড দেখা, থিম বদল, পাসওয়ার্ড পরিবর্তন, অ্যাপ আপডেট চেক, ডাটাবেস ব্যাকআপ/রিস্টোর এবং ফুটারের `Sign Out / Lock` দিয়ে অ্যাপ লক করা যায়।)*
