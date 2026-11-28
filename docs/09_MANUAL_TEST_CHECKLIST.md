# 09 — Manual End-to-End Test Checklist (Hands-On Window Guide)

> **Honest Status:** Automated tests, Skia pixel captures, and binary launch (`LOG_BYTES=0`) passed cleanly. **Interactive macOS desktop window clicking, typing, VoiceOver, and multi-session restart checks below are marked `Not Tested (Pending Hands-On User Walkthrough)` until you execute them directly in the app.**

Run the app first:
```bash
dotnet run --project /Users/nishan/CampusMate/CampusMate/CampusMate.csproj
```

---

## Student End-to-End Workflow Checklist (`Steps 1–16`)

| Step | Action in Live Desktop Window | Expected Result | Current Status |
|---|---|---|---|
| `01` | Launch app (`dotnet run`) | Main window opens to clean Dashboard (`0` sample mock numbers) | Binary Launch Clean (`LOG_BYTES=0`) |
| `02` | Open **Student Profile**, create profile (`FullName`, valid Email, ID), save | Profile card displays initials, timestamps & details | Automated Only (`Not Manually Tested`) |
| `03` | Open **Courses**, add 3 courses (`CSE 3101`, `CSE 3205`, empty `CSE 4000`) | Cards render, search/credit filter/sort respond cleanly | Automated Only (`Not Manually Tested`) |
| `04` | Open **Class Routine**, add conflict vs back-to-back slots | Conflict rejected with red inline message; back-to-back saves | Automated Only (`Not Manually Tested`) |
| `05` | Open **Attendance**, mark Present, Absent & Late; reselect same date | Duplicate date switches into clean Update mode; weighted `%` updates | Automated Only (`Not Manually Tested`) |
| `06` | Open **Assignments**, create Pending, Past-due & Submitted tasks | Past-due Pending shows red Overdue badge; Submitted shows green | Automated Only (`Not Manually Tested`) |
| `07` | Open **Exams**, add Midterm (`+5 days`) & Past Quiz (`-2 days`) | Upcoming countdown shows days left; past quiz under completed | Automated Only (`Not Manually Tested`) |
| `08` | Open **Notes**, create Pinned Course note + Independent note, search `"100%"` | Pinned Showcase renders at top; Reader opens full text; dirty-cancel prompts | Automated Only (`Not Manually Tested`) |
| `09` | Open **Study Planner**, create tasks for Today & Next Week, toggle Complete/Reopen | Completion `%` & `ProgressBar` update immediately; Previous/Next week shifts Mon–Sun cleanly | Automated Only (`Not Manually Tested`) |
| `10` | Navigate to **Dashboard** | All 8 KPIs (`Courses`..`Study Progress`) + Today schedule/tasks + Notes match DB | Automated Only (`Not Manually Tested`) |
| `11` | **Edit** existing records (Course title, Exam location, Note content, Task due date) | Updated values save to SQLite cleanly without creating duplicate rows | Automated Only (`Not Manually Tested`) |
| `12` | Try deleting `CSE 3101` (has links) vs deleting `CSE 4000` (empty) | Protected course deletion blocked safely; empty course deletes cleanly (preserving linked Note) | Automated Only (`Not Manually Tested`) |
| `13` | Delete 1 Note & 1 StudyTask via confirmation modal | Only selected item removes; parent Course untouched | Automated Only (`Not Manually Tested`) |
| `14` | Switch Light <-> Dark themes in Settings & header; test Search (`"100%"` / Bengali); resize window to `920 × 600` | Smooth instant theme repaint, literal search accuracy, zero clipped buttons | Automated Skia Only (`Not Manually Tested`) |
| `15` | Quit CampusMate completely (`Cmd+Q`) | Application closes cleanly with zero hanging tasks or temp lock issues | Not Manually Tested |
| `16` | Re-run `dotnet run` and re-inspect all modules & Dashboard | Every remaining/edited record, pin & completion reappears intact from SQLite | Simulated Container Restart Passed (`Not Manually Tested`) |
