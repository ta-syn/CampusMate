# 10 — Final University Submission Checklist (CampusMate v1.0.0)

Status reflects strictly verified files and executions. **Professor-specific submission constraints are separated cleanly below.**

---

## A. Core Repository & Build Deliverables

- [x] **Application Source Code:** Complete `CampusMate/` C#/XAML codebase across Phases 01–10 ([CampusMate.csproj](../CampusMate/CampusMate.csproj)).
- [x] **Solution & Test Project Files:** Verified [CampusMate.sln](../CampusMate.sln) and [CampusMate.Tests.csproj](../CampusMate.Tests/CampusMate.Tests.csproj).
- [x] **Final Root README:** Complete production overview, build/run/test/release commands & links ([README.md](../README.md)).
- [x] **Structured University Project Report:** 20-section submission template + 16-step live demo script ([10_FINAL_PROJECT_REPORT.md](./10_FINAL_PROJECT_REPORT.md)).
- [x] **Architecture Documentation:** System diagram, ADRs `01`–`22`, DI & Navigation guides ([10_SYSTEM_ARCHITECTURE.md](./10_SYSTEM_ARCHITECTURE.md), [ARCHITECTURE_DECISIONS.md](./ARCHITECTURE_DECISIONS.md)).
- [x] **Database Documentation:** Complete 8-table schema, ER relationships, 2 migrations & backup guide ([10_DATABASE_GUIDE.md](./10_DATABASE_GUIDE.md), [10_BACKUP_AND_DATA_SAFETY.md](./10_BACKUP_AND_DATA_SAFETY.md)).
- [x] **Testing & QA Documentation:** Phase 09 & Phase 10 reports covering builds, unit, integration, Skia UI, security, perf & regression ([10_FINAL_TEST_REPORT.md](./10_FINAL_TEST_REPORT.md), [10_FINAL_QA_REPORT.md](./10_FINAL_QA_REPORT.md)).
- [x] **User Manual & Installation Guide:** Beginner macOS install + workflow usage + troubleshooting ([10_USER_MANUAL.md](./10_USER_MANUAL.md), [10_INSTALLATION_GUIDE.md](./10_INSTALLATION_GUIDE.md), [10_TROUBLESHOOTING.md](./10_TROUBLESHOOTING.md)).
- [x] **Viva & Learning Materials:** Concept summaries + **`220+` Viva Q&As/practicals/debugging scenarios** ([10_PROJECT_LEARNING_SUMMARY.md](./10_PROJECT_LEARNING_SUMMARY.md), [10_VIVA_PREPARATION.md](./10_VIVA_PREPARATION.md)).
- [x] **Genuine Application Screenshots:** `25` freshly rendered Light & Dark PNGs in `docs/screenshots/`.
- [x] **Release Build & Packaged Deliverables:** Versioned `v1.0.0`, self-contained `osx-arm64` binary, branded `CampusMate.icns` / `campusmate.ico`, [package-macos.sh](../scripts/package-macos.sh), verified `releases/CampusMate.app` + `.zip` + `.dmg`.
- [x] **Known Limitations Disclosed Honestly:** [10_KNOWN_LIMITATIONS.md](./10_KNOWN_LIMITATIONS.md).

---

## B. Runtime & Quality Verification Status

- [x] **Code Formatting (`dotnet format --verify-no-changes`):** Exit `0`.
- [x] **Debug & Release Builds (`0 Warning(s), 0 Error(s)`):** Verified cleanly (`--no-restore --no-incremental`).
- [x] **Automated Test Verification (`68 / 68` Passing):** All unit, real temp SQLite integration, E2E container restart, GC `WeakReference`, `1,095`-row scale & Skia PNG checks green.
- [x] **Packaged Standalone Launch & Persistence Verification:** `CampusMate.app` launched outside repo in isolated `HOME` across Launch 1 (DB creation + 2 migrations) and Launch 2 (preserved rows across restart) with `0` stderr bytes; `codesign --verify --deep --strict` valid.
- [x] **Production DB Hygiene:** `~/Library/Application Support/CampusMate/campusmate.db` confirmed untouched (`0` test rows).
- [ ] **Hands-On Interactive Desktop Click-Through & Live VoiceOver Test:** Remains for you to run manually using [09_MANUAL_TEST_CHECKLIST.md](./09_MANUAL_TEST_CHECKLIST.md) inside the desktop GUI window.

---

## C. Professor-Specific Requirements (Verify Manually Against Course Guidelines)

- [ ] Cover page formatting, course code, student ID, supervisor name, and institutional PDF/Word export rules filled inside [10_FINAL_PROJECT_REPORT.md](./10_FINAL_PROJECT_REPORT.md).
- [ ] Target OS confirmation: Verify whether your department accepts macOS `osx-arm64` `.app`/`.zip`/`.dmg` + source repo, OR additionally requires compiling a Windows `.exe` on a Windows/CI machine.
- [ ] Submission portal upload (`GitHub` push / `Google Classroom` / USB ZIP — **remember repo is NOT pushed automatically** per your rules!).
