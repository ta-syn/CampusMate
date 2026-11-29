# 10 — Final University Submission Checklist (CampusMate v1.0.0 — English + বাংলা)

> **বিশ্ববিদ্যালয় চূড়ান্ত সাবমিশন ও প্রফেসর মূল্যায়ন চেকলিস্ট**  
> Items marked `[x]` already exist in the repository and passed automated/standalone verification. Items marked `[ ]` require your brief personal walkthrough or department-specific confirmation before turning in the final archive.  
> *(বাংলা নোট: নিচের `[x]` চিহ্নিত সব কাজ এর মধ্যেই সম্পন্ন ও প্রমাণিত। শুধু `[ ]` চিহ্নিত অংশগুলো—যেমন ম্যানুয়ালি অ্যাপ ক্লিক করে দেখা, প্রজেক্ট রিপোর্টের কভার পেজে আপনার নাম/রোল লেখা এবং চূড়ান্ত গিট কমিট/পুশ করা—আপনার নিজের হাতে সম্পন্ন করতে হবে।)*

---

## A. Core Repository, Packaging & Documentation Deliverables (জমা দেওয়ার ফাইলসমূহ)

- [x] **Application Source Code (Phases 01–10):** Clean C#, Offline Auth (`AuthView`), Live Header Global Search (`GlobalSearchService`), Hardened Validators, XAML Views, ViewModels, Calculators, Services & `4` Migrations ([CampusMate.csproj](../../CampusMate/CampusMate.csproj)) — *(সম্পূর্ণ সোর্স কোড, হেডার গ্লোবাল সার্চ ও অফলাইন অথেনটিকেশন প্রস্তুত)*
- [x] **Solution & Automated Test Suite:** [CampusMate.sln](../../CampusMate.sln) and `19` test suites (`108` tests) in [CampusMate.Tests.csproj](../../CampusMate.Tests/CampusMate.Tests.csproj) — *(সল্যুশন ও ১৯টি টেস্ট সুইট প্রস্তুত)*
- [x] **Root Bilingual README:** Complete setup, commands, screenshots & quick architecture links ([README.md](../../README.md)) — *(প্রজেক্টের প্রথম পাতা বাংলা ও ইংরেজিতে প্রস্তুত)*
- [x] **Academic Project Report & 16-Step Live Demo Script:** All `20` sections + demo flow ([10_FINAL_PROJECT_REPORT.md](./10_FINAL_PROJECT_REPORT.md)) — *(২০-অধ্যায়ের রিপোর্ট টেমপ্লেট ও ডেমো স্ক্রিপ্ট)*
- [x] **System Architecture & 25 Design Decisions:** Diagrams, DI lifetimes & `ADR-01`–`25` ([10_SYSTEM_ARCHITECTURE.md](./10_SYSTEM_ARCHITECTURE.md), [ARCHITECTURE_DECISIONS.md](../reference/ARCHITECTURE_DECISIONS.md)) — *(সিস্টেম আর্কিটেকচার ও সিদ্ধান্তসমূহ)*
- [x] **Database, Update Checker & Data Safety Guides:** `8` tables, ER relationships, WAL mode, in-app `Export Backup...`/`Restore Backup...` + optional `.backup` restore guide + 2s splash & GitHub update guide ([10_DATABASE_GUIDE.md](./10_DATABASE_GUIDE.md), [10_BACKUP_AND_DATA_SAFETY.md](./10_BACKUP_AND_DATA_SAFETY.md), [10_APP_UPDATES_AND_STARTUP_GUIDE.md](./10_APP_UPDATES_AND_STARTUP_GUIDE.md)) — *(ডাটাবেস, আপডেট ও ব্যাকআপ গাইড)*
- [x] **Final QA & Build/Test Reports:** `BUG-01`–`BUG-12` log & observed outputs ([10_FINAL_TEST_REPORT.md](./10_FINAL_TEST_REPORT.md), [10_FINAL_QA_REPORT.md](./10_FINAL_QA_REPORT.md)) — *(টেস্ট ও বাগ-ফিক্স প্রমাণ)*
- [x] **Student User Manual, Installation & Troubleshooting Guides:** Bilingual everyday guides ([10_USER_MANUAL.md](./10_USER_MANUAL.md), [10_INSTALLATION_GUIDE.md](./10_INSTALLATION_GUIDE.md), [10_TROUBLESHOOTING.md](./10_TROUBLESHOOTING.md)) — *(ব্যবহারকারী ও ইনস্টলেশন গাইড)*
- [x] **Learning Summary & `220`-Item Bilingual Viva Bank:** Beginner-to-Viva mastery guides ([10_PROJECT_LEARNING_SUMMARY.md](./10_PROJECT_LEARNING_SUMMARY.md), [10_VIVA_PREPARATION.md](./10_VIVA_PREPARATION.md)) — *(২০টি টপিক ও ২২০টি ভাইভা প্রশ্নোত্তর)*
- [x] **Verified Skia Visual Screenshots:** `28` Light/Dark PNG captures (including `auth-register-light.png`, `auth-login-dark.png`, and `global-search-dark.png`) stored cleanly inside `docs/screenshots/`
- [x] **Multi-OS Release Packaging & Custom Icons:** `CampusMate.icns`, `campusmate.ico`, [package-macos.sh](../../scripts/package-macos.sh) (`osx-arm64`), [package-windows.ps1](../../scripts/package-windows.ps1) + [installer-windows.iss](../../scripts/installer-windows.iss) (`win-x64`) & dual-OS CI (`ci.yml` / `release.yml`)
- [x] **Honest Scope & Limitations Disclosure:** Zero hidden gaps ([10_KNOWN_LIMITATIONS.md](./10_KNOWN_LIMITATIONS.md))

---

## B. Technical Verification Status (প্রযুক্তিগত যাচাইয়ের অবস্থা)

- [x] **`dotnet format --verify-no-changes`:** Exits `0` (`CLEAN`)
- [x] **Debug & Release Builds (`0 Warning(s), 0 Error(s)`):** Verified cleanly with incremental disabled
- [x] **`108 / 108` Automated Tests Passing:** Auth/PBKDF2/Change-Password, WAL-safe Backup & Validated Restore, Platform-Aware GitHub Release Update Checker + DI resolution, `Cmd+K`/`Ctrl+K` Global Search, Study Planner keyboard navigation, `2s` async startup splash, device profile photo (`AvatarData`), Obsidian hover contrast, `FeedbackBanner` `2s` auto-dismiss & theme listener, hardened anti-dummy rules, persistent theme/update prefs, math, real temp SQLite CRUD/FKs, Skia UI, GC `WeakReference`, Bengali UTF-8, `1,095`-row perf & cancellation propagation (`0` skipped)
- [x] **Packaging & Cross-Platform Verification (`v1.2.0`):** macOS `.app` (`123.1 MB`), `.zip` (`48.3 MB`), `.dmg` (`48.6 MB`) verified (`LOG_BYTES=0`, `codesign --verify --deep --strict` Exit `0`, `hdiutil verify` VALID) + `win-x64` `CampusMate.exe` (`114.3 MB`), `-setup.exe` (`37.0 MB` CI) & `.zip` (`49.7 MB` CI) published cleanly via `release.yml` & `ci.yml` (`windows-latest`)
- [x] **Clean Production Database:** `~/Library/Application Support/CampusMate/campusmate.db` confirmed untouched (`0` test rows)
- [ ] **Manual Interactive Desktop Click-Through & Windows Check:** Walk through the `16` steps inside [09_MANUAL_TEST_CHECKLIST.md](../phase-09/09_MANUAL_TEST_CHECKLIST.md) using your mouse/keyboard (plus verify on Windows 10/11 PC once published via `release.yml`)! *(এখনো আপনার নিজের হাতে ম্যাক/উইন্ডোজে ক্লিক করে ও VoiceOver চালিয়ে দেখা বাকি আছে।)*

---

## C. Student & Department Final Actions (সাবমিশনের ঠিক আগে আপনার ৪টি কাজ)

- [ ] **Complete Report Cover Page:** Fill your **Full Name, Student ID, Course Code, Supervisor Name & Date** in [10_FINAL_PROJECT_REPORT.md](./10_FINAL_PROJECT_REPORT.md) (and print/export PDF if your department wants hardcopy/PDF). *(রিপোর্টে আপনার নাম, আইডি ও শিক্ষকের নাম বসান।)*
- [ ] **Target OS Formats Confirmed:** Dual-OS macOS (`osx-arm64`) & Windows (`win-x64`) packaging scripts and GitHub CI/Release pipelines are ready; run `./scripts/package-macos.sh` / tag the next release when pushing final deliverables! *(macOS ও Windows উভয়ের জন্য বিল্ড স্ক্রিপ্ট ও GitHub CI/Release তৈরি আছে।)*
- [ ] **Review 5-Minute Viva Demo Flow:** Practice the 16-step sequence in `10_FINAL_PROJECT_REPORT.md` using a clean test DB (`Protect` your real data by backing up before demo). *(প্রফেসরের সামনে যেভাবে ক্লিক করে দেখাবেন তা ১ বার অনুশীলন করুন।)*
- [ ] **Git Commit & Remote Push (`commit koren`):** Review local cleanup changes (`git status`), commit cleanly when ready, and push to GitHub/LMS portal (`Note:` large `releases/*.dmg` / `.app` binaries are git-ignored by default — attach `.zip` or `.dmg` directly in GitHub Releases or Google Drive/LMS if required!). *(সবশেষে লোকাল পরিবর্তন কমিট ও পুশ করুন।)*
