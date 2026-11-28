# 10 — Troubleshooting Guide (Build, Runtime & macOS)

Solutions to common issues when building, launching, or packaging **CampusMate v1.0.0**.

| Problem / Symptom | Likely Cause | Exact Fix |
|---|---|---|
| **macOS warns *"CampusMate cannot be verified"*** | App bundle uses an ad-hoc local signature rather than paid Apple notarization | **Right-click** `CampusMate.app` -> click **Open** -> confirm **Open** (never disable Gatekeeper system-wide). |
| **Cannot delete a Course (`Foreign key constraint` / error banner)** | Course still owns Classes, Attendance logs, Assignments, or Exams (`DeleteBehavior.Restrict`) | Review or delete the linked child records first so academic history isn't silently lost. *(Course Notes preserve cleanly via `SetNull` once other child tables are empty.)* |
| **Form does not close and red text stays visible on Save** | Validation rule triggered (`InputValidationException`) — e.g. empty title, duplicate `CourseCode`, invalid email, or `EndTime <= StartTime` | Read the red inline message beneath the highlighted field, fix the value, and Save (your typed text stays preserved). |
| **`dotnet test --no-build` behaves oddly right after Release build** | `--no-build` tests `bin/Debug/` unless Debug was built after changes or `-c Release` is specified | Always run `dotnet build CampusMate.sln` before `dotnet test CampusMate.sln --no-build`, or omit `--no-build`. |
| **`dotnet format --verify-no-changes` fails in CI** | Indentation/whitespace formatting drifted after manual editing | Run `dotnet format CampusMate.sln` and inspect `git diff` cleanly before committing. |
| **Database locked or unavailable startup banner in Settings** | Two instances writing concurrently or restricted folder permissions on `~/Library/Application Support/CampusMate/` | Close duplicate windows, verify user write permissions (`ls -ld "$HOME/Library/Application Support/CampusMate"`), and inspect Settings **SQLite Database** status badge. |
| **Theme switches to Dark but resets to Light after quitting** | Session-scoped `ThemeService` initializes to `Light` cleanly; theme persistence is not yet implemented | Documented intentional v1.0.0 scope ([10_KNOWN_LIMITATIONS.md](./10_KNOWN_LIMITATIONS.md)). Toggle via the top-right **Dark/Light** button or Settings. |
| **Search box in top header (`Global search...`) cannot be typed into** | Top-header box displays `Planned` badge cleanly (`IsSearchEnabled="False"`) | Use the active per-module **Search** box directly inside Courses, Attendance, Assignments, Exams, Notes, or Study Planner. |
