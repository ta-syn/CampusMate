# 09 — Accessibility & UI Usability Review

Audits keyboard accessibility, screen-reader semantics, color independence, Contrast, and desktop responsiveness across all `38` AXAML files.

---

## 1. Automated & Visual Inspection Findings

| Accessibility Criterion | Check Method | Finding |
|---|---|---|
| **Interactive Button Accessibility (`AutomationProperties.Name`)** | Python audit across all `38` `.axaml` views & components | **`110 / 110` accessible buttons (`0` unnamed icon-only buttons)** |
| **Non-Color Status Indicators** | Inspected [StatusBadge.axaml](../CampusMate/Views/Components/StatusBadge.axaml) + card views + Skia PNGs | Attendance (`Safe`/`Below 80%`), Assignments (`Overdue`/`Submitted`), Priority (`Low`/`Medium`/`High`), Exams (`Upcoming`/`Completed`), Notes (`• Pinned`), and Study Tasks all pair color with **text labels** and dot indicators — never color alone |
| **Light & Dark Theme Contrast** | Visual pixel audit across Skia screenshots in `docs/screenshots/` | Explicit separate `PrimaryButtonTextBrush` (`#0F131E` Dark vs `#FFFFFF` Light) + semantic soft badges (`SuccessSoftBrush`, `DangerSoftBrush`, `WarningSoftBrush`) ensure readable contrast in both themes |
| **Keyboard Form Ordering & Focus** | Code audit of `TabIndex` + `:focus-visible` style in [AppStyles.axaml](../CampusMate/Styles/AppStyles.axaml) | Forms define explicit sequential `TabIndex` progression and high-contrast focus borders |
| **Minimum Desktop Viewport** | [HeadlessUiRenderTests.cs](../CampusMate.Tests/HeadlessUiRenderTests.cs) resize verification (`920 × 600`) | Layout renders cleanly without crashes or unrecoverable clipping |

---

## 2. Honest Accessibility Limitations
- Full OS-level macOS **VoiceOver** live screen-reader traversal requires interactive manual testing inside the macOS desktop app window and was not automated inside headless Skia tests.
- Keyboard `Arrow` shortcuts between weekly planner columns are currently handled via `Tab` focus stops (`UniformGrid Columns="7"` `Button`s).
