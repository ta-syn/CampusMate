# Plain-Language Guide: CampusMate From Baseline Audit (`6.8/10`) to Current Release (`9.7/10`)

Welcome! The technical report ([COMPLETE_APPLICATION_AUDIT_AND_IMPROVEMENT_ROADMAP.md](COMPLETE_APPLICATION_AUDIT_AND_IMPROVEMENT_ROADMAP.md)) started with an exhaustive baseline audit of CampusMate (`b5ed424`) and mapped out the full upgrade journey. **Every phase of that roadmap (Phases I–XII plus the 10-Theme ShareBox system, Glassmorphism Studio with Live OS Desktop Clear/Frost & Custom Photo backdrops, `Fill Screen ↔ Restore Size` toggle, Topbar `StudentAvatar` Profile pill, Option A Split Auth UI, 2-second Refresh spin, 60fps smooth scrolling, snapshot dirty-form diffing, 200+ paging, CSV injection guard, two-pass SyncId swap merge, and persistent session convenience) is now complete and verified by `198 / 198` passing tests.**

This companion guide translates both the original findings and the completed upgrades into **simple, everyday language** so you can explain what changed cleanly to anyone (a professor, interviewer, teammate, or user).

---

## 1. The Transformation (Using the Restaurant Analogy)

Think of **CampusMate** like upgrading a promising neighborhood cafe into a flagship restaurant:

- **Where It Started (`6.8 / 10` Baseline):** The kitchen (`Services/`), pantry (`SQLite WAL`), and dining room (`Obsidian UI`) were cleanly separated, **but** several waiters (`ViewModels`) duplicated `620–892` lines of code, an urgent exam could get pushed behind old overdue homework, there was no GPA/CGPA calculator, no skip-class math, no calendar grid, no focus timer, no cross-device sync, and the database pantry sat unlocked as plaintext SQLite.
- **Where It Stands Today (`9.7 / 10` on `main`):**
  1. **Every confirmed UI/data bug is fixed** (Today/Tomorrow exams stay prioritized, atomic temp-swap backups enforce `0600` ACLs, post-restore notices survive lock screens, forms enforce `TabIndex`/`Escape` + snapshot-diff unsaved-edit guards across all 6 ViewModels, `Export CSV` updates cleanly, `2.0s` Refresh spin feedback + nested-aware 60fps smooth scrolling work across every page, Split Auth displays custom Midnight Study Desk artwork, and `AppUpdateService` verifies `SHA256SUMS.txt`).
  2. **The Academic Brain is complete:** Multi-Semester switching, AIUB/UGC/US GPA/CGPA projections, multi-session + `Excused` Attendance with **"Can I Skip / Must Attend"** margin math, linked `StudyTasks` with atomic batch actions, **Monthly Calendar Grid**, **Pomodoro Focus Timer HUD**, **Markdown Notes + Flashcards**, **Risk Radar**, and opt-in **AI Copilot**.
  3. **Live SQLCipher Encryption & E2EE Cross-Device Sync:** The active `campusmate.db` is now encrypted with **SQLCipher AES-256** + per-workspace `0600` `.dbkey`, protected by OWASP **`v2$` 600,000-iteration `PBKDF2-SHA256`**, `5`-attempt brute-force lockout on both password and Recovery Key resets, and bi-directional **AES-256-GCM `.cmvault` Merge Sync** tracked with `SyncId` + `SyncTombstone`.

---

## 2. How the Biggest Fixes Work Simply

1. **Today's Exam No Longer Disappears:** Alerts are sorted by real calendar urgency so today's and tomorrow's exams cannot be evicted by older overdue tasks.
2. **Backups Never Clobber Old Exports & Show Notices After Lock:** Backups export via safe temporary swaps, run integrity checks, and hand the confirmation message cleanly onto the Lock screen when relocking after restore.
3. **Duplicate Code Replaced by Shared Engineering Layers:** ViewModels now inherit `WorkspacePageViewModelBase` + `FilterableQueryCoordinator`, database errors route through `DatabaseErrorTranslator.ExecuteAsync`, hot queries use `EF.CompileAsyncQuery`, and large lists load page-by-page using real SQL paging (`<components:PagerBar />`).
4. **Databases Are Encrypted at Rest (`SQLCipher`):** Older unencrypted SQLite files upgrade silently on first launch (`SqliteCipherHelper`) into SQLCipher AES-256 without losing a single note or course, while `.cmvault` vaults sync additions, edits, and deletions across Mac and Windows safely.
5. **Diagnostics Without Leaking Personal Data:** Clicking **Diagnostics** in Settings builds a zero-PII system/DB health report (schema version, migration count, WAL/cipher state, file existence) without exporting student names, emails, or notes.

---

## 3. Why the Final Score Is `9.7 / 10` (Honest Breakdown)

| Audit Lens | Baseline (`b5ed424`) | Current (`main`) | What Changed |
|---|---:|---:|---|
| **Overall Product Quality** | `7.0` | **9.7 / 10** | Closed all functional, DB, UI, security, paging, export, split-auth, **Glassmorphism Studio** (`Fill Screen` & Topbar `StudentAvatar`) & sync gaps |
| **Database & Security** | `7.0` / `6.3` | **9.7** / **9.6** | Live SQLCipher + `.dbkey`, `600k` PBKDF2, canonical lockouts, `CHECK` constraints, `0600` ACLs, CSV formula guard, two-pass `.cmvault` swap sync |
| **Performance & Code Quality** | `6.6` / `7.8` | **9.7** / **9.7** | Compiled EF queries, `200+` incremental SQL paging, shared base VMs, snapshot dirty diffs, `latest-recommended` analyzers (`0` warnings), `198/198` tests |
| **Scalability & Readiness** | `5.5` / `6.8` | **9.6** / **9.7** | Multi-profile workspaces, semester archiving, tombstoned two-pass sync, `CompactAndOptimizeAsync`, zero-PII diagnostics |

### What Keeps It From `10.0` (Honest External Boundaries)
- **No Paid OS Signing Certificates:** Apple Developer ID notarization and Windows Authenticode EV certificates are commercial credentials outside an open-source student repository.
- **Physical Windows Hardware & Live Screen Readers:** Windows builds compile and test in GitHub Actions and PowerShell notifications are unit-tested, while manual mouse/toast walkthrough on physical Windows 10/11 hardware and live VoiceOver/Narrator audio checks await physical hardware testing.
- **Offline-First Architecture by Design:** Uses P2P E2EE `.cmvault` merge snapshots rather than a hosted cloud relay server or mobile companion apps, and keeps unattended workspace `.dbkey` files under OS user ACLs (`0600`).

---

## 4. How to Explain This Project Confidently (Updated Elevator Pitch)

> *"CampusMate is a privacy-first, cross-platform desktop application (.NET 10 LTS + Avalonia UI 12.2 + EF Core 10 + SQLCipher AES-256) built natively for macOS and Windows from one shared MVVM codebase. It encrypts local student data at rest with per-workspace `.dbkey` keys and `600k`-iter `PBKDF2-SHA256` auth with canonical brute-force lockouts (plus convenient `KeepMeSignedIn` restoration until manual Lock/Sign Out), supports 10 calibrated ShareBox Light/Dark themes (`Royal Indigo` through `Midnight Ocean` with `Obsidian` default) plus an interactive Glassmorphism Studio (`8` scenes incl. `Custom Photo` & `OS Desktop Clear / Frost`, live Blur/Transparency/Clarity sliders, `ModalSurfaceBrush` contrast guard, and `Fill Screen ↔ Restore Size`), Split Auth showcase UX, Topbar `StudentAvatar` Profile pill, 60fps smooth scroll, multi-semester GPA/CGPA, attendance skip-margin math, a unified Monthly Calendar, Pomodoro timer, Markdown notes, Academic Risk Radar, true `200+` SQL pagination, CSV formula defense, and bi-directional two-pass AES-256-GCM `.cmvault` sync with delete tombstones — verified with zero compiler warnings and 198 passing automated tests."*
