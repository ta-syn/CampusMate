# 10 — Final University Submission Checklist (`1105976` — English + বাংলা)

> **বিশ্ববিদ্যালয় চূড়ান্ত সাবমিশন ও প্রফেসর মূল্যায়ন চেকলিস্ট (`Phases I–XII Complete`)**
> Items marked `[x]` exist in the repository and passed fresh post-commit verification on `main` (`1105976`). Items marked `[ ]` are brief manual user/department steps.

---

## A. Core Repository, Packaging & Documentation Deliverables

- [x] **Application Source Code (Phases I–XII + 10-Theme & Glassmorphism System):** **`249` `.cs` files**, **`55` `.axaml` files**, `10` SQLCipher entities, **`10` additive migrations** + snapshot, & `Directory.Build.props` (`latest-recommended` analyzers).
- [x] **Automated Test Suite (`CampusMate.Tests`):** **`33` `.cs` files (`31` test suites)** achieving **`198 / 198` passing tests** (`0` failed, `0` skipped) on isolated SQLCipher temp DBs.
- [x] **Root Showcase & Security Docs:** [README.md](../../README.md), [SECURITY.md](../../SECURITY.md), [CONTRIBUTING.md](../../CONTRIBUTING.md), [explanation.md](../../explanation.md), & [COMPLETE_APPLICATION_AUDIT_AND_IMPROVEMENT_ROADMAP.md](../../COMPLETE_APPLICATION_AUDIT_AND_IMPROVEMENT_ROADMAP.md).
- [x] **Audit, Reference & Phase Guides (`135` repo `.md` docs / `129` in `docs/`):** `6` reports in `docs/audit/`, `18` manuals in `docs/reference/` (`ADR-01`–`ADR-33`), and `104` phase guides (`docs/phase-01..10/`) with **`0` broken links**.
- [x] **Packaging & CI Pipelines:** `package-macos.sh`, `package-windows.ps1`, `installer-windows.iss`, `ci.yml`, `release.yml`, and **`38` Skia UI PNGs** (`docs/screenshots/`, incl. `6` Glassmorphism PNGs).

---

## B. Technical Verification Status (`1105976`)

- [x] **`dotnet format --verify-no-changes`:** Exits `0` (`CLEAN`)
- [x] **Debug & Non-Incremental Release Builds (`latest-recommended`):** **`0 Warning(s), 0 Error(s)`**
- [x] **`198 / 198` Automated Tests Passing:** **10 ShareBox Themes (`Light` & `Dark` Skia pixels)** + **Glassmorphism Studio (`GlassThemeSystemTests`)**, `KeepMeSignedIn`, SQLCipher (`2.1.11`), `.dbkey`, `0600` ACLs, `600k` PBKDF2 + lockouts + Recovery Key, `.cmvault` merge sync (`SyncId` + `SyncTombstone`), SQL `PagerBar` paging, Semester/GPA/Skip-Math/Calendar/Pomodoro/Risk Radar/Copilot, Global Search, Skia renders, & GC proofs.
- [x] **Accessibility & Clean Code:** **`231` `<Button>` elements across `55` `.axaml` files** verified cleanly (`0` CI failures; `0` build warnings in Debug & Release).
- [ ] **Optional Physical Windows Check & Live VoiceOver/Narrator Audio:** Walk through [09_MANUAL_TEST_CHECKLIST.md](../phase-09/09_MANUAL_TEST_CHECKLIST.md) on physical Windows 10/11 hardware and live screen reader audio if required.

---

## C. Student Final Actions Before Submission

- [ ] **Fill Cover Page Metadata:** Enter your Full Name, Student ID, Course Code & Supervisor Name in [10_FINAL_PROJECT_REPORT.md](./10_FINAL_PROJECT_REPORT.md).
- [ ] **Build Local Installers / Push Release Tag (if distributing binaries):** Run `./scripts/package-macos.sh` / tag `v*` on GitHub so [release.yml](../../.github/workflows/release.yml) generates fresh signed/checksummed bundles.
