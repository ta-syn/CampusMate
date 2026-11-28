# 10 — Final University Project Report Template & Live Demo Script

Complete **20-Section Academic Report** structured for university submission alongside a **16-Step Live Viva Demonstration Script**. Fill in the institutional fields marked `[Professor / Student Info]` to match your department's cover rules; **zero fabricated research, survey data, or fake user quotes exist here**.

---

## Part 1: 20-Section University Project Report Blueprint

### 1. Title Page
- **Project Title:** CampusMate — Student Life Manager (`v1.0.0`)
- **Platform & Tech Stack:** `.NET 10.0 LTS`, C#, Avalonia UI `12.2.0`, MVVM (`CommunityToolkit.Mvvm`), Entity Framework Core `10.0.15`, SQLite
- **Author / Student / ID / Course / Supervisor / Institution:** *[Adapt to your official university template]*

### 2. Abstract
An offline-first, cross-platform desktop application written in C# and Avalonia UI using strict MVVM and local SQLite persistence (`8` relational tables, `2` EF Core migrations) to unify Student Profile, Courses, Class Routine, Attendance, Assignments, Exams, Notes, Study Planner, and a Live 8-KPI Dashboard.

### 3. Introduction
Explains daily academic coordination challenges faced by university students using fragmented notes, spreadsheets, and reminders, and introduces CampusMate's desktop-first solution ([10_FINAL_PROJECT_OVERVIEW.md](./10_FINAL_PROJECT_OVERVIEW.md)).

### 4. Problem Statement
Students juggle overlapping class slots, course-wise attendance thresholds (`80%`), shifting coursework deadlines, exam countdowns, and fragmented study notes across disconnected tools without reliable referential integrity.

### 5. Project Objectives
1. Implement strict 4-layer MVVM separation without UI-coupled SQLite queries.
2. Persist all academic & productivity data safely in local SQLite (`WAL` + `ForeignKeys=True`).
3. Provide real-time derived calculations (`Attendance %`, dynamic `Overdue`, `Study Progress %`) without stored stale flags or placeholder stats.
4. Achieve clean automated QA (`68` tests) and reproducible Apple Silicon (`osx-arm64`) `.app` distribution.

### 6. Scope
Covers single-student local macOS Apple Silicon desktop usage across `10` modules (`Dashboard`, `Profile`, `Courses`, `Class Routine`, `Attendance`, `Assignments`, `Exams`, `Notes`, `Study Planner`, `Settings`). Excludes cloud sync, authentication, multi-user accounts, and Windows binary packaging ([10_KNOWN_LIMITATIONS.md](./10_KNOWN_LIMITATIONS.md)).

### 7. Requirements Analysis
Lists functional requirements per module (CRUD, overlap guard, unique attendance dates, `SetNull` note preservation, pinned notes, Mon–Sun planning) and non-functional requirements (startup safety, Fluent Light/Dark themes, `< 2 s` queries at `1,095+` rows, `110/110` accessible buttons).

### 8. Technology Selection
Justifies C# / `.NET 10.0 LTS` (vs `.NET 8` EOL Nov 2026), Avalonia UI `12.2.0` (native macOS vs Windows-only WPF/WinForms), `CommunityToolkit.Mvvm`, EF Core `10.0.15`, SQLite, and `xunit.v3` ([10_TECHNOLOGY_STACK.md](./10_TECHNOLOGY_STACK.md)).

### 9. System Architecture
Includes Mermaid layer diagram from [10_SYSTEM_ARCHITECTURE.md](./10_SYSTEM_ARCHITECTURE.md), Composition Root DI table (`Singleton` vs `Transient`), `ViewLocator`, and `OnNavigatedFrom()` lifecycle cleanup.

### 10. Database Design
Embeds schema & constraints from [10_DATABASE_GUIDE.md](./10_DATABASE_GUIDE.md): `Students`, `Courses`, `ClassSchedules`, `Attendances`, `Assignments`, `Exams`, `Notes`, `StudyTasks`, plus migrations (`InitialCreate`, `AddNotePinning`) and `WAL` configuration.

### 11. Entity Relationship Explanation
Documents the ER diagram and referential behavior: `Courses` enforces `DeleteBehavior.Restrict` on academic children (`ClassSchedules`, `Attendances`, `Assignments`, `Exams`) while using `DeleteBehavior.SetNull` on optional `Notes` so student notes survive empty course deletion.

### 12. UI/UX Design
References centralized design tokens ([Tokens.axaml](../CampusMate/Styles/Tokens.axaml)), custom SVG `StreamGeometry` icons, branded `CampusMate.icns`, non-color dot+text `StatusBadge`, and Light/Dark evidence screenshots (`dashboard-light.png`, `dashboard-dark.png`, `courses-dark.png`, `settings-patterns-dark.png`).

### 13. Module Descriptions
Covers every module's purpose, UI controls, and user workflow across all 10 desktop destinations (`Dashboard` through `Settings`) linking to [10_COMPLETE_FEATURE_GUIDE.md](./10_COMPLETE_FEATURE_GUIDE.md).

### 14. Implementation Details
Documents each ViewModel/Service pair, exact domain math (`Present / (Present + Absent + Late) * 100`, `newStart < existingEnd && newEnd > existingStart`, `(Completed / Total) * 100`), wildcard-escaped SQL `LIKE`, `OnNavigatedFrom()`, and semantic exception translation (`DatabaseErrorTranslator`).

### 15. Testing Methodology
Explains the five-tier verification pyramid: pure unit tests, isolated temp-SQLite integration tests (no `InMemory` fake), `Avalonia.Headless.XUnit` Skia UI rendering, GC `WeakReference` regression tests, and standalone packaged `.app` Launch 1/Launch 2 startup checks.

### 16. Testing Results
Cites actual verified numbers: **`68 / 68` passing automated tests**, `0` Debug/Release build warnings/errors, `0` vulnerable packages, `1,095`-row scale check `< 2 s`, `25` genuine PNG screenshots, and clean `codesign`/`hdiutil` verification ([10_FINAL_TEST_REPORT.md](./10_FINAL_TEST_REPORT.md)).

### 17. Limitations
Discloses session-scoped theme persistence, planned header global search (`IsSearchEnabled="False"`), local ad-hoc signing (`Right-click -> Open`), offline unencrypted SQLite storage, macOS arm64-only build verification, and pending hands-on desktop walkthrough ([10_KNOWN_LIMITATIONS.md](./10_KNOWN_LIMITATIONS.md)).

### 18. Future Improvements
Outlines realistic next upgrades cleanly without breaking current architecture: persistent JSON theme preferences, an in-app SQLite backup/restore utility, global header cross-module search, Windows/Intel CI build verification, and live macOS VoiceOver walkthrough.

### 19. Conclusion
Summarizes verified completion across Phases 01–10 and architectural readiness for academic evaluation.

### 20. References *(Factual Official Tooling Docs Only — Add University Formatting If Required)*
- Microsoft .NET 10 & Entity Framework Core Official Documentation
- Avalonia UI `12.2` Documentation & Fluent2 Theme Guides
- SQLite Documentation (`WAL` Mode & Foreign Key Support)
- xUnit v3 Testing Documentation

---

## Part 2: 16-Step Live University Demonstration Script (`10–12 Minutes`)

| Step | What the Professor Sees | Action & What Happens Internally | Technical Concepts Demonstrated |
|---|---|---|---|
| **01** | Finder / Applications launch | Open `CampusMate.app` (`v1.0.0`, branded icon) -> `App.axaml.cs` runs `InitializeDatabaseSafely` (`MigrateAsync` + `WAL`) | Self-contained `.NET 10` single-file packaging, non-destructive startup |
| **02** | Clean empty Dashboard | Explain offline SQLite status badge (`Connected · 8 tables · 2 migrations`) and honest zero/N/A states | Honest empty states, zero fake mock metrics |
| **03** | **Student Profile** | Create active profile -> SQLite `Students` inserts row -> profile card shows initials | Single-profile invariant, email/ID uniqueness, `InputValidationException` |
| **04** | **Courses** | Add `CSE 3101`, `CSE 3205`, empty `CSE 4000` -> test search `"100%"` or invalid credit `0` rejection | Preserved form draft, SQL `LIKE` escaping (`BUG-04`), `Courses` CRUD |
| **05** | **Class Routine** | Add `9:00–10:30`; attempt conflicting `10:00–11:00` (blocked cleanly!), then save back-to-back `10:30–12:00` | Half-open overlap formula `newStart < existingEnd && newEnd > existingStart` |
| **06** | **Attendance** | Mark Present, Absent, Late -> reselect same course/date to show auto-Update guard | Composite index `(CourseId, ClassDate)`, weighted overall `(P / Total) * 100` |
| **07** | **Assignments** | Create past-due Pending (shows **Overdue** red badge), upcoming task, & quick-Submit another | Dynamic derived `Overdue` status without storing stale DB flags |
| **08** | **Exams** | Add upcoming Midterm (+3 days) & past Quiz (-2 days) showing countdown vs history split | Calendar `DayNumber` math without fabricating pass/fail grades |
| **09** | **Notes** | Create Pinned Course note + Standalone note -> click Reader -> show dirty-cancel modal | Optional `Note.CourseId`, `IsPinned` index, dirty snapshot guard |
| **10** | **Study Planner** | Add Today's tasks, toggle **Complete**, inspect Progress Bar `%`, step `Previous / Next Week` | Zero-safe completion `(Completed / Total) * 100`, Mon–Sun modulo week math |
| **11** | **Dashboard Overview** | Click **Dashboard** -> inspect all `8` live KPIs, Urgent Alerts, Today schedule, Attendance & Study overview | Single-pass `DashboardService` SQLite aggregation across 8 tables |
| **12** | **Theme Switching** | Toggle top-right **Dark / Light** button across crowded views cleanly without restart | `{DynamicResource}` `ThemeVariant` live re-evaluation + contrast tokens |
| **13** | **Referential Integrity Demo** | Try deleting linked `CSE 3101` (safely blocked!); delete empty `CSE 4000` (succeeds, linked Note remains!) | `DeleteBehavior.Restrict` vs `DeleteBehavior.SetNull` in SQLite |
| **14** | **Settings Inspection** | Open **Settings** -> verify `Version 1.0.0`, `Runtime Platform`, and live `~/Library/.../campusmate.db` path | `IAppInfoService` + `IDatabasePathProvider` + `WeakReference`-safe cleanup |
| **15** | **Quit Application (`Cmd+Q`)** | Quit `CampusMate` completely cleanly (`desktop.Exit` disposes `ServiceProvider`) | Clean resource shutdown & `WAL` checkpoint durability |
| **16** | **Reopen to Prove Persistence** | Relaunch `CampusMate.app` -> every student, course, pin, attendance & completed study task loads directly from SQLite | End-to-end real disk persistence across process restarts |
