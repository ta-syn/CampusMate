# 10 — CampusMate User Manual (`1105976` — ব্যবহারকারীর সম্পূর্ণ ম্যানুয়াল)

> **English + বাংলা ব্যবহারিক গাইড (Phases I–XII Complete)**
> Complete workflow instructions for using every workspace, analytics, encryption, and cross-device sync capability inside **CampusMate**.

---

## 1. Registration, Lock Gate, Recovery Key & Navigation

- **First-Time Offline Account (`AuthView`):**
  - Enter your Name (supports international apostrophes like `O'Connor` and Bangla Unicode marks), Student ID, Email, Department, University (short codes like `DU` supported), Semester, and password (**`v2$` `600,000`-iter `PBKDF2-SHA256`**).
  - Copy and save your generated **24-character offline Recovery Key** immediately — both password Sign In and Recovery Key reset enforce a **5-attempt / 30-second brute-force lockout**.
  - Use **Multi-Profile Switcher** (`profiles.json`) anytime to keep separate encrypted workspaces for different users or terms on the same computer.
- **Top Header Bar & Sidebar:**
  - **Collapsible Compact Sidebar:** Collapse/expand freely on smaller viewports (`Sign Out / Lock` in footer locks the app immediately).
  - **Command Palette (`Cmd+K` macOS / `Ctrl+K` Windows, or type `>`):** Instant debounced SQLite search across modules (`RecordId` deep-linking) + quick commands (`Up`/`Down`/`Enter`).
  - **Bell Notification Inbox + Pomodoro HUD:** Track upcoming urgent deadlines (with `.prefs.json` persistence & OS alerts) and start focused Pomodoro study sessions from the top bar.

---

## 2. Recommended Daily Student Workflow

1. **Follow the 4-Step Dashboard Checklist (`ShowFirstRunChecklist`):** On an empty workspace, the Dashboard shows a step-by-step onboarding checklist (Profile -> Semester & Courses -> Timetable -> First Assignment/Attendance).
2. **Semesters & GPA/CGPA Gradebook:** Create or switch active Semesters and track course weights across **AIUB**, **UGC**, and **US** grading scales.
3. **Courses, 30-Day Monthly Calendar Grid & 7-Day Routine:** Add courses (`0` or `0.5–10` credits), import/export `.ics` calendars or parse syllabi via opt-in AI Copilot, and build clash-free weekly slots (`half-open` overlap guard allows back-to-back classes).
4. **Attendance (`1-Click` Check-In + Skip Math):** Log multi-session `(CourseId, ClassDate, SessionType)` classes (`Present`, `Absent`, `Late`, **`Excused`**), use **"Safe to Miss / Must Attend"** margin cards, and browse long history via `<components:PagerBar />`.
5. **Assignments, Exams & Markdown Notes:** Manage deadlines (`Overdue` auto-derived locally, paged with `PagerBar`), Exams countdowns, and **Markdown Notes** + `#tags` + **Flashcards** (`TryLeavePage` guards unsaved typing across all major forms!).
6. **Study Planner & Risk Radar:** Step `Mon–Sun` days with `Left`/`Right`/`Home`/`End`, click **`Complete Due Today`** or **`Clear Completed`** batch buttons, and schedule catch-up blocks straight from Dashboard **Risk Radar**.
7. **Settings, 10 Themes, Glassmorphism Studio, Sync & Diagnostics:** Switch instantly across all **10 ShareBox themes** (`Obsidian`, `Royal Indigo`, `Emerald Luxe`, `Ocean Blue`, `Rose Quartz`, `Midnight Purple`, `Sunset Glow`, `Arctic Teal`, `Champagne`, `Midnight Ocean`) in **Light / Dark / System** modes via the top **ColorThemePicker**, **Prism Glass toggle**, **Topbar `StudentAvatar` Profile pill**, `Settings -> Appearance & Theme`, or `Cmd+K` (`>`). Enable **Glassmorphism Studio** to pick **8 scenes** (including **Custom Photo**, **OS Desktop Clear**, and **OS Desktop Frost**), fine-tune **Blur Intensity (`0–40 px`)**, **Transparency (`12%–85% Clear`)**, and **Background Clarity (`50%–130%`)**, keep **Protect Modal & Dropdown Readability** enabled, or toggle **`Fill Screen ↔ Restore Size`** cleanly on your desktop Space; export/restore SQLite backups, export or **Merge Sync...** AES-256-GCM **`.cmvault`** snapshots across Mac & Windows, run **Compact & Optimize**, or generate a **Zero-PII Diagnostics Report**.
