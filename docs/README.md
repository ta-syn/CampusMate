# CampusMate Documentation Hub (`docs/` — English + বাংলা)

> **ক্যাম্পাসমেট সম্পূর্ণ ডকুমেন্টেশন ইনডেক্স (`v1.2.0`)**  
> All **129** repository documentation & engineering audit Markdown guides inside `docs/` (`104` phase guides + `18` reference manuals + `1` docs index + `6` audit reports) are organized cleanly by project phase (`phase-01/` through `phase-10/`), cross-cutting reference manuals (`reference/`), full-project audit reports (`audit/`), and real Skia UI captures (`screenshots/`) instead of cluttering one flat folder!  
> *(বাংলা নির্দেশনা: সব ফাইল যেন খুঁজে পেতে কষ্ট না হয়, সেজন্য ফেজ অনুযায়ী আলাদা `phase-01` থেকে `phase-10` ফোল্ডার, সাধারণ আর্কিটেকচারের জন্য `reference/`, এবং স্ক্রিনশটের জন্য `screenshots/` ফোল্ডারে সাজানো হয়েছে। প্রজেক্ট জমা ও ভাইভার জন্য **Phase 10** ও **Reference** থেকে শুরু করাই সবচেয়ে ভালো।)*

---

## Folder Map (ডকুমেন্টেশন ফোল্ডার কাঠামো)

| Folder | Contents | Count | Quick Start Link |
|---|---|---|---|
| **`docs/phase-10/`** | Final Release `v1.0.0+`, Startup Splash & Update Checker Guide, Global Search Guide, 20-Section Report, **`220` Viva Q&As**, User/Install Guides | `21` | [10_FINAL_PROJECT_OVERVIEW.md](./phase-10/10_FINAL_PROJECT_OVERVIEW.md) |
| **`docs/reference/`** | Cross-phase ADRs (`01`–`25`), Architecture, DB Schema, Theme System, Code & Learning Index | `18` | [ARCHITECTURE_DECISIONS.md](./reference/ARCHITECTURE_DECISIONS.md) |
| **`docs/phase-09/`** | QA Master Report, `BUG-01`–`09`, GC/Scale/Security/Accessibility Audits, **`97` QA Viva Q&As** | `19` | [09_QA_MASTER_REPORT.md](./phase-09/09_QA_MASTER_REPORT.md) |
| **`docs/phase-08/`** | Notes Management, Pinning, Dirty-Edit Guard, Daily/Weekly Study Planner, **`66` Viva items** | `15` | [08_NOTES_MANAGEMENT.md](./phase-08/08_NOTES_MANAGEMENT.md) |
| **`docs/phase-07/`** | Assignments, Dynamic `Overdue`, Non-Mutating Reminders, Exams & Countdowns, Viva Bank | `13` | [07_ASSIGNMENT_MANAGEMENT.md](./phase-07/07_ASSIGNMENT_MANAGEMENT.md) |
| **`docs/phase-06/`** | Class Routine Conflict Detection, Weighted Attendance (`Present/Total`), Live Dashboard | `12` | [06_CLASS_ROUTINE_MANAGEMENT.md](./phase-06/06_CLASS_ROUTINE_MANAGEMENT.md) |
| **`docs/phase-05/`** | Student Profile, Course Management, Input Validation, Search/Filter/Sort & `Restrict` FKs | `12` | [05_STUDENT_MANAGEMENT.md](./phase-05/05_STUDENT_MANAGEMENT.md) |
| **`docs/phase-04/`** | SQLite Engine Setup, EF Core Code-First Schema, Entity Configs & Transactions | `6` | [04_DATABASE_ARCHITECTURE.md](./phase-04/04_DATABASE_ARCHITECTURE.md) |
| **`docs/phase-03/`** | Design System Tokens (`Dark`/`Light`), Vector Icons, Reusable Control Kit & XAML Guide | `2` | [03_UI_UX_DESIGN_SYSTEM.md](./phase-03/03_UI_UX_DESIGN_SYSTEM.md) |
| **`docs/phase-02/`** | Layered Architecture, Navigation Routing, `ViewLocator`, DI & MVVM Patterns | `2` | [02_PROJECT_ARCHITECTURE.md](./phase-02/02_PROJECT_ARCHITECTURE.md) |
| **`docs/phase-01/`** | macOS Apple Silicon `.NET 10` & Avalonia Environment Setup | `2` | [01_ENVIRONMENT_SETUP.md](./phase-01/01_ENVIRONMENT_SETUP.md) |
| **`docs/audit/`** | Complete Project-Wide Engineering Audit (`Initial Discovery`, `File-by-File`, `Unused Code`, `Code & Architecture`, `Documentation`, & `Final Score Report`) | `6` | [ULTIMATE_FINAL_EVALUATION_AND_SCORE_REPORT.md](./audit/ULTIMATE_FINAL_EVALUATION_AND_SCORE_REPORT.md) |
| **`docs/screenshots/`** | Verified Light & Dark Headless Skia PNG UI Captures (Auth, Global Search, Forms & All 10 Views) | `28 PNGs` | [auth-login-dark.png](./screenshots/auth-login-dark.png) |

---

## Top Essential Reads for University Submission & Viva (ভাইভা ও জমার জন্য সেরা ফাইলসমূহ)

1. **Full Executive Summary:** [10_FINAL_PROJECT_OVERVIEW.md](./phase-10/10_FINAL_PROJECT_OVERVIEW.md) — পুরো প্রজেক্ট কী করে এবং কেন তৈরি।
2. **Header Global Search Architecture & Styling Fix:** [10_GLOBAL_SEARCH_GUIDE.md](./phase-10/10_GLOBAL_SEARCH_GUIDE.md) — ৭-টেবিল গ্লোবাল সার্চ কোড ও Fluent2 ফোকাস রঙ সমাধানের বিস্তারিত ব্যাখ্যা।
3. **2-Second Startup Splash & Platform-Aware GitHub Update Checker:** [10_APP_UPDATES_AND_STARTUP_GUIDE.md](./phase-10/10_APP_UPDATES_AND_STARTUP_GUIDE.md) — ২-সেকেন্ডের স্প্ল্যাশ স্ক্রিন, GitHub Releases ভার্সন চেক, SemVer তুলনা ও `.dmg` / `-setup.exe` আপডেট ফ্লো।
4. **20-Section Report & 16-Step Live Demo:** [10_FINAL_PROJECT_REPORT.md](./phase-10/10_FINAL_PROJECT_REPORT.md) — প্রিন্ট/PDF রিপোর্ট টেমপ্লেট ও প্রফেসরের সামনে দেখানোর ধাপ।
5. **220 Viva Q&As & Practical Coding:** [10_VIVA_PREPARATION.md](./phase-10/10_VIVA_PREPARATION.md) — ইংরেজি ও বাংলায় সম্পূর্ণ ভাইভা প্রস্তুতি।
6. **20 Core Coding Concepts Summary:** [10_PROJECT_LEARNING_SUMMARY.md](./phase-10/10_PROJECT_LEARNING_SUMMARY.md) — শিক্ষার্থী হিসেবে কোড শেখার সহজ গাইড।
7. **macOS & Windows Install & Troubleshooting:** [10_INSTALLATION_GUIDE.md](./phase-10/10_INSTALLATION_GUIDE.md) · [10_TROUBLESHOOTING.md](./phase-10/10_TROUBLESHOOTING.md)
8. **Pre-Submission & Manual Test Checklists:** [10_UNIVERSITY_SUBMISSION_CHECKLIST.md](./phase-10/10_UNIVERSITY_SUBMISSION_CHECKLIST.md) · [09_MANUAL_TEST_CHECKLIST.md](./phase-09/09_MANUAL_TEST_CHECKLIST.md)
9. **System Architecture, Decisions & DB Schema:** [ARCHITECTURE_DECISIONS.md](./reference/ARCHITECTURE_DECISIONS.md) · [PROJECT_STRUCTURE.md](./reference/PROJECT_STRUCTURE.md) · [DATABASE_SCHEMA.md](./reference/DATABASE_SCHEMA.md)
10. **Complete Engineering Audit & Final Evaluation:** [ULTIMATE_FINAL_EVALUATION_AND_SCORE_REPORT.md](./audit/ULTIMATE_FINAL_EVALUATION_AND_SCORE_REPORT.md) · [ULTIMATE_FILE_BY_FILE_AUDIT.md](./audit/ULTIMATE_FILE_BY_FILE_AUDIT.md) · [ULTIMATE_CODE_AND_ARCHITECTURE_AUDIT.md](./audit/ULTIMATE_CODE_AND_ARCHITECTURE_AUDIT.md)
