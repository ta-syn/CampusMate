# 10 — Complete Feature Guide (All Modules & Enhancements — English + বাংলা)

> Every capability below exists in verified C#/XAML code (**Phases I–XII + KeepMeSignedIn + 10-Theme ShareBox + Glassmorphism Studio**) — powered by live **SQLCipher AES-256**, OWASP `600k` `PBKDF2-SHA256`, **`10` SQLCipher tables**, true SQL pagination (`PagerBar`), and bi-directional AES-256-GCM **`.cmvault` Merge Sync**.

---

## Module & Capability Matrix

| # | Module / System | English Capabilities (`1105976`) | বাংলা মূল বৈশিষ্ট্য |
|---|---|---|---|
| **0** | **Auth, Recovery & Multi-Profile** | `v2$` `600,000`-iter `PBKDF2-SHA256`, `5`-attempt/`30s` lockouts (Sign In + 24-char **Recovery Key** reset), `KeepMeSignedIn` local session persistence, Multi-Profile switcher (`profiles.json`), Settings Change Password, Sign Out / Lock | ৬০০k PBKDF2 পাসওয়ার্ড ও রিকাভারি কী লকআউট, `KeepMeSignedIn` সেশন, একাধিক প্রোফাইল ওয়ার্কস্পেস, সেটিংসে পাসওয়ার্ড বদল ও লক |
| **G** | **Command Palette (`Cmd+K` / `>`)** | Debounced SQLite search (`ESCAPE '\'`) across modules, `>` quick action commands, deep-linked `RecordId` focus jump, Bangla UTF-8 support, auto-clear on lock | `Cmd+K`/`Ctrl+K` সার্চ, `>` কমান্ড রানার, সরাসরি নির্দিষ্ট রেকর্ডে জাম্প ও বাংলা UTF-8 সাপোর্ট |
| **1** | **Dashboard, Onboarding & Risk Radar** | Concurrent `Task.WhenAll` snapshot, **4-step First-Run Checklist**, priority-sorted Urgent Deadline/Exam alerts (`Today`/`Tomorrow` protected), **Risk Radar** + 1-click Schedule Block, **4 native vector charts**, **Pomodoro HUD**, tactile Refresh (`RefreshSpinBehavior`) | প্রথম-ব্যবহার চেকলিস্ট, অগ্রাধিকারভিত্তিক জরুরি অ্যালার্ট, Risk Radar, ৪টি ভেক্টর চার্ট ও Pomodoro টাইমার |
| **2** | **Semesters & GPA Gradebook** | Multi-semester `Semester` scoping & archive filters; weighted GPA & cumulative CGPA projections across **AIUB**, **UGC**, and **US** grading scales | একাধিক সেমিস্টার আলাদা রাখা ও AIUB/UGC/US স্কেলে GPA/CGPA হিসাব |
| **3** | **Student Profile** | Isolated per-student workspaces + bounded device avatar picker (`SKCodec` guard, `<= 256px` PNG `AvatarData`) synced live to **both** sidebar & Topbar `StudentAvatar` Profile pill | প্রোফাইল এডিট, নিরাপদ অবতার ছবি আপলোড ও সাইডবার/টপবার লাইভ সিঙ্ক |
| **4** | **Courses & Routine + Calendar Grid** | Multi-semester Course CRUD (`0` or `0.5–10` credits, `COLLATE NOCASE`, dirty-form `TryLeavePage`), **Unified 30-day Monthly Calendar Grid**, **7-day Timetable Grid**, `.ics` two-way import/export, syllabus importer & half-open slot overlap guard | কোর্স CRUD, ৩০-দিনের মাসিক ক্যালেন্ডার গ্রিড, সাপ্তাহিক রুটিন, `.ics` ইম্পোর্ট/এক্সপোর্ট ও ওভারল্যাপ গার্ড |
| **5** | **Attendance** | Multi-session `(CourseId, ClassDate, SessionType)` + `Excused`, 1-click Today check-in, weighted `%`, **"Safe to Miss / Must Attend"** margin math & `<components:PagerBar />` history paging | Lecture/Lab মাল্টি-সেশন, Excused, ১-ক্লিক চেক-ইন, স্কিপ-মার্জিন ও SQL পেজিং |
| **6** | **Assignments & Exams** | Full CRUD with `<components:PagerBar />` paging, dynamic local-date `Overdue`, 1-click Submit, 7 exam categories, chronological countdowns & dirty-form `TryLeavePage` guards | SQL-পেজড অ্যাসাইনমেন্ট/পরীক্ষা, লাইভ Overdue, কাউন্টডাউন ও আন-সেভড সতর্কতা |
| **7** | **Notes & Flashcards** | Optional `CourseId` (`SetNull`), **Markdown Notes**, `#tags`, Flashcards, `IsPinned`, `<components:PagerBar />` paging & dirty-edit guard | Markdown নোটস, `#tag`, ফ্ল্যাশকার্ড, পিনিং ও SQL পেজিং |
| **8** | **Study Planner & Notifications** | Linked tasks, `Mon–Sun` weekly board (`Left`/`Right`/`Home`/`End`), atomic **`Complete Due Today`** & **`Clear Completed`** batches, Bell Notification Center persisted in `.prefs.json` (`30`-day pruning) + OS notifications | লিংকড স্টাডি প্ল্যানার, অ্যাটমিক ব্যাচ অ্যাকশন, কীবোর্ড স্ট্রিপ ও স্থায়ী নোটিফিকেশন ইনবক্স |
| **9** | **AI Copilot (Opt-In)** | Paste syllabus -> preview schedule/tasks/notes; strict HTTPS / loopback-only Ollama URI validation | ঐচ্ছিক BYOK / লোকাল Ollama সিলেবাস সহায়তা (নিরাপদ URI গার্ডসহ) |
| **10** | **Settings, 10 Themes, Glass Studio, Sync & Diagnostics** | **10 curated ShareBox themes** (`Royal Indigo`–`Midnight Ocean`, `Obsidian` default) + Light/Dark/System + full **Glassmorphism Studio** (`8` scenes incl. `Custom Photo` & `OS Desktop Clear / Frost`, `0–40px` Blur / `12–85%` Clear / `50–130%` Clarity sliders, `ModalSurfaceBrush` readability shield, **`Fill Screen ↔ Restore Size`** toggle, Prism header pill & `>` commands), **SHA-256 verified** GitHub updates, WAL/SQLCipher backup & restore, **Bi-directional `.cmvault` AES-256-GCM Merge Sync** (`SyncId` + `SyncTombstone`), `CompactAndOptimizeAsync`, & **Zero-PII Diagnostics** | ১০টি থিম, Glassmorphism Studio, `Fill Screen`, SHA-256 আপডেটার, `.cmvault` সিঙ্ক, DB অপ্টিমাইজ ও Zero-PII ডায়াগনস্টিকস |

---

## Key Business Formula Quick Reference

1. **Routine Overlap:** `newStart < existingEnd && newEnd > existingStart` (back-to-back touching slots allowed).
2. **Weighted Attendance & Skip Margin:** `Total == 0 -> null ("N/A")`, else `Present * 100.0 / (Present + Absent + Late)` (with `Excused` excluded cleanly from conducted penalty).
3. **Assignment `Overdue`:** Derived live using local calendar days when `Status != Submitted && DueDate < todayLocal`.
4. **Sync Merge Conflict Rule:** Deterministic Last-Write-Wins via immutable `Guid SyncId` paired with `SyncTombstone` records for deletes/renames.
