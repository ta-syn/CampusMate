# 10 — Troubleshooting Guide (`1105976` — বিস্তারিত সমস্যা ও সমাধান গাইড)

> **Practical Bilingual Troubleshooting Guide (Phases I–XII Complete)**
> ব্যবহারকারী ও ডেভেলপারদের জন্য macOS Gatekeeper / Windows SmartScreen, **SQLCipher `.dbkey`**, **Recovery Key লকআউট**, `.cmvault` সিঙ্ক, রুটিন/অ্যাটেনডেন্স, ও বিল্ড-সংক্রান্ত সাধারণ সমস্যা ও প্রমাণিত সমাধান:

---

## 1. Quick Reference Table (সমস্যা ও সমাধানের সংক্ষিপ্ত তালিকা)

| Symptom / Error Message (সমস্যা) | Root Cause (কেন হচ্ছে?) | Exact Verified Fix (সঠিক সমাধান) |
|---|---|---|
| **macOS shows *`"CampusMate" Not Opened`* (`Done` / `Move to Bin`)** | Open-source bundle carries local ad-hoc signature (`-`), not paid Apple notarization. | Click **`Done`** -> **System Settings -> Privacy & Security** -> **`Open Anyway`** -> confirm (`Open` / Touch ID). Never disable Gatekeeper globally. |
| **Windows shows *`Windows protected your PC`* (SmartScreen)** | Unsigned open-source `.exe`/installer lacks paid Authenticode EV certificate. | Click **`More info`** -> **`Run anyway`** once on first launch. |
| **Locked out after 5 failed password / Recovery Key attempts** | Security brute-force protection triggers a **`30`-second lockout** after `5` wrong tries on Sign In or Recovery Key reset. | Wait `30` seconds cleanly, verify your Student ID/Email + password or 24-character **Recovery Key**, then retry. |
| **Plain `sqlite3` CLI says *"file is not a database"* on `campusmate.db`** | Active `campusmate.db` is encrypted with **SQLCipher AES-256** + `<db>.dbkey` (`2.1.11`). | Expected behavior! Use **Settings -> Diagnostics** (zero-PII health), **Export Backup...** (portable SQLite `.db`), or **Export Vault... (`.cmvault`)** instead of raw `sqlite3`. |
| **Settings shows *"Database unavailable / locked"*** | Folder permissions denied, missing `.dbkey`, or duplicate app lock. | Close duplicate instances and check `0600` owner permissions inside `~/Library/Application Support/CampusMate/` (macOS) or `%LocalAppData%\CampusMate\` (Windows). |
| **Course deletion blocked (`Foreign key constraint`)** | Course still owns Schedules, Attendance, Assignments, or Exams (`DeleteBehavior.Restrict`). | Remove/move child academic records first (`Notes` survive safely as `CourseId = null` via `SetNull`). |
| **Prompted *"Unsaved changes — discard?"* when leaving page (`TryLeavePage`)** | Dirty-form guard prevents losing unsaved typing across Courses, Routine, Assignments, Exams, Study Planner, & Notes. | Save your draft first or confirm discard intentionally. |
| **`dotnet test --no-build` fails after `-c Release`** | `--no-build` defaults to `bin/Debug/`. | Run `dotnet build CampusMate.sln -c Debug` before `dotnet test CampusMate.sln -c Debug --no-build`. |
| **`dotnet format --verify-no-changes` exits non-zero** | Minor style/indentation drift (`latest-recommended` / `.editorconfig`). | Run `dotnet format CampusMate.sln` and re-verify `0` warnings across Debug & Release. |

---

## 2. Architecture & Domain Tips

- **Multi-Session Attendance:** `(CourseId, ClassDate, SessionType)` lets you log separate Lecture & Lab attendance on the same calendar day (`Excused` excluded cleanly from absent penalties).
- **Cross-Device Sync Conflict Behavior:** Using **Settings -> Merge Sync...** on `.cmvault` applies Last-Write-Wins timestamps paired with `Guid SyncId` and `SyncTombstones` so deleted/renamed records sync cleanly without resurrecting.
- **Database Cleanup:** Run **Settings -> Compact & Optimize** (`DatabaseService.CompactAndOptimizeAsync`) periodically to run `wal_checkpoint(TRUNCATE)`, `optimize`, `VACUUM`, and prune 90-day old tombstones.
