# CampusMate Documentation Hub (`docs/` — English + বাংলা)

> **ক্যাম্পাসমেট সম্পূর্ণ ডকুমেন্টেশন ইনডেক্স (Phases I–XII + 10-Theme System & Glassmorphism Studio Complete)**
> All **129** guides inside `docs/` (`104` phase guides + `18` reference manuals + `1` docs index + `6` audit reports — **`135` total `.md` files repository-wide** incl. `.github/PULL_REQUEST_TEMPLATE.md`) are organized cleanly by project phase (`phase-01/` through `phase-10/`), cross-cutting reference manuals (`reference/`), full-project audit reports (`audit/`), and Skia UI captures (`screenshots/`).
> *(বাংলা নির্দেশনা: সব ফাইল যেন খুঁজে পেতে কষ্ট না হয়, সেজন্য ফেজ অনুযায়ী আলাদা `phase-01` থেকে `phase-10` ফোল্ডার, আর্কিটেকচারের জন্য `reference/`, সম্পূর্ণ অডিটের জন্য `audit/`, এবং স্ক্রিনশটের জন্য `screenshots/` ফোল্ডারে সাজানো হয়েছে। প্রজেক্ট জমা ও ভাইভার জন্য **Audit**, **Phase 10** ও **Reference** থেকে শুরু করাই সবচেয়ে ভালো।)*

---

## Folder Map (ডকুমেন্টেশন ফোল্ডার কাঠামো)

| Folder | Contents | Count | Quick Start Link |
|---|---|---:|---|
| **`docs/audit/`** | Complete Engineering Audit Reports (`1105976` final evaluation `9.5 / 10`, File-by-File, Dead Code, Architecture, Security, & Documentation sync) | `6` | [ULTIMATE_FINAL_EVALUATION_AND_SCORE_REPORT.md](./audit/ULTIMATE_FINAL_EVALUATION_AND_SCORE_REPORT.md) |
| **`docs/phase-10/`** | Final Release (`SQLCipher`, `.cmvault` Sync, Paging, Multi-Semester, Risk Radar, Pomodoro), Update Checker, Search Guide, Report, **`220` Viva Q&As**, User/Install Guides | `21` | [10_FINAL_PROJECT_OVERVIEW.md](./phase-10/10_FINAL_PROJECT_OVERVIEW.md) |
| **`docs/reference/`** | Cross-phase ADRs (`ADR-01`–`ADR-33`), Architecture, `10`-Table Schema, `10` Migrations, **10-Theme ShareBox & Glassmorphism Studio**, Stack, & Structure | `18` | [ARCHITECTURE_DECISIONS.md](./reference/ARCHITECTURE_DECISIONS.md) |
| **`docs/phase-09/`** | QA Master Report (`198` tests verified on `main`), Bug Fixes, GC/Performance/Security (`SQLCipher` + `600k` PBKDF2)/Accessibility Audits, **`97` QA Viva Q&As** | `19` | [09_QA_MASTER_REPORT.md](./phase-09/09_QA_MASTER_REPORT.md) |
| **`docs/phase-08/`** | Notes Management (Markdown + tags + flashcards), Pinning, Dirty-Edit Guard, Daily/Weekly Study Planner, **`66` Viva items** | `15` | [08_NOTES_MANAGEMENT.md](./phase-08/08_NOTES_MANAGEMENT.md) |
| **`docs/phase-07/`** | Assignments, Dynamic `Overdue`, Priority-Sorted Reminders, Exams & Countdowns, Viva Bank | `13` | [07_ASSIGNMENT_MANAGEMENT.md](./phase-07/07_ASSIGNMENT_MANAGEMENT.md) |
| **`docs/phase-06/`** | Class Routine Conflict Detection, Monthly Calendar, Weighted & Multi-Session Attendance (`Present/Absent/Late/Excused` + Skip Math), Live Dashboard | `12` | [06_CLASS_ROUTINE_MANAGEMENT.md](./phase-06/06_CLASS_ROUTINE_MANAGEMENT.md) |
| **`docs/phase-05/`** | Student Profile, Multi-Semester Courses, Input Validation, Search/Filter/Sort & `Restrict` FKs | `12` | [05_STUDENT_MANAGEMENT.md](./phase-05/05_STUDENT_MANAGEMENT.md) |
| **`docs/phase-04/`** | SQLite/SQLCipher Engine Setup, EF Core Code-First Schema, Entity Configs & Transactions | `6` | [04_DATABASE_ARCHITECTURE.md](./phase-04/04_DATABASE_ARCHITECTURE.md) |
| **`docs/phase-03/`** | Design System Tokens (`10` ShareBox Themes · `Light`/`Dark`/`System` + Glassmorphism), Vector Icons, Reusable Control Kit & XAML Guide | `2` | [03_UI_UX_DESIGN_SYSTEM.md](./phase-03/03_UI_UX_DESIGN_SYSTEM.md) |
| **`docs/phase-02/`** | Layered Architecture, Navigation Routing, `ViewLocator`, DI & MVVM Patterns | `2` | [02_PROJECT_ARCHITECTURE.md](./phase-02/02_PROJECT_ARCHITECTURE.md) |
| **`docs/phase-01/`** | `.NET 10` & Avalonia Cross-Platform Environment Setup | `2` | [01_ENVIRONMENT_SETUP.md](./phase-01/01_ENVIRONMENT_SETUP.md) |
| **`docs/screenshots/`** | Verified Light, Dark, Multi-Theme & **Glassmorphism** Headless Skia PNG UI Captures (Auth, Command Palette, Forms, Views & Custom Wallpapers) | `38 PNGs` | [glass-custom-dashboard-dark.png](./screenshots/glass-custom-dashboard-dark.png) |

---

## Top Essential Reads for Submission, Viva & Engineering Review

1. **Complete Engineering Audit & Honest Evaluation (`9.5 / 10`):** [ULTIMATE_FINAL_EVALUATION_AND_SCORE_REPORT.md](./audit/ULTIMATE_FINAL_EVALUATION_AND_SCORE_REPORT.md) · [ULTIMATE_CODE_AND_ARCHITECTURE_AUDIT.md](./audit/ULTIMATE_CODE_AND_ARCHITECTURE_AUDIT.md)
2. **Executive Summary & Feature Guide:** [10_FINAL_PROJECT_OVERVIEW.md](./phase-10/10_FINAL_PROJECT_OVERVIEW.md) · [10_COMPLETE_FEATURE_GUIDE.md](./phase-10/10_COMPLETE_FEATURE_GUIDE.md)
3. **Final Verification & `198`-Test Report:** [10_FINAL_TEST_REPORT.md](./phase-10/10_FINAL_TEST_REPORT.md) · [09_QA_MASTER_REPORT.md](./phase-09/09_QA_MASTER_REPORT.md)
4. **Startup Splash, Updates, 10-Theme & Glassmorphism System:** [10_APP_UPDATES_AND_STARTUP_GUIDE.md](./phase-10/10_APP_UPDATES_AND_STARTUP_GUIDE.md) · [THEME_SYSTEM.md](./reference/THEME_SYSTEM.md)
5. **Global Search / Command Palette & Focus Styling:** [10_GLOBAL_SEARCH_GUIDE.md](./phase-10/10_GLOBAL_SEARCH_GUIDE.md)
6. **SQLCipher Encryption, `.cmvault` Sync & WAL Backup:** [10_BACKUP_AND_DATA_SAFETY.md](./phase-10/10_BACKUP_AND_DATA_SAFETY.md) · [10_DATABASE_GUIDE.md](./phase-10/10_DATABASE_GUIDE.md)
7. **macOS & Windows Install & Troubleshooting:** [10_INSTALLATION_GUIDE.md](./phase-10/10_INSTALLATION_GUIDE.md) · [10_TROUBLESHOOTING.md](./phase-10/10_TROUBLESHOOTING.md)
8. **20-Section Report & Demo Flow + 220 Viva Q&As:** [10_FINAL_PROJECT_REPORT.md](./phase-10/10_FINAL_PROJECT_REPORT.md) · [10_VIVA_PREPARATION.md](./phase-10/10_VIVA_PREPARATION.md)
9. **20 Core Learning Concepts & Manual QA Checklist:** [10_PROJECT_LEARNING_SUMMARY.md](./phase-10/10_PROJECT_LEARNING_SUMMARY.md) · [09_MANUAL_TEST_CHECKLIST.md](./phase-09/09_MANUAL_TEST_CHECKLIST.md)
10. **System Architecture, `ADR-01`–`ADR-33` & Repository Map:** [ARCHITECTURE_DECISIONS.md](./reference/ARCHITECTURE_DECISIONS.md) · [PROJECT_STRUCTURE.md](./reference/PROJECT_STRUCTURE.md) · [DATABASE_SCHEMA.md](./reference/DATABASE_SCHEMA.md)
