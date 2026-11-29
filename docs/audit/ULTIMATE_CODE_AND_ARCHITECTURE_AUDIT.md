# ULTIMATE CODE, ARCHITECTURE, DATABASE, SECURITY & UX AUDIT (Phases 3–7)

> Consolidates deep engineering verification across **C# Code Quality (Phase 3)**, **MVVM & Avalonia UI (Phase 4)**, **All 12 Features & UX Flows (Phase 5)**, **SQLite & EF Core Integrity (Phase 6)**, and **Security, Safety & Privacy (Phase 7)** — documenting every flaw found and every verified fix applied.

---

## 1. Phase 3 — C# Code Quality, Async Discipline & Memory Lifecycles

### Strengths Verified
- `<Nullable>enable</Nullable>` active with **`0` nullable or analyzer warnings** across both `CampusMate` and `CampusMate.Tests`.
- Services are `sealed`, constructor dependencies guarded with `ArgumentNullException.ThrowIfNull(...)`, read-only outputs return `IReadOnlyList<T>` or immutable `record` projections, and pure domain formulas live strictly inside static classes (`AttendanceCalculator`, `AcademicDeadlinesCalculator`, `ProductivityCalculator`, `AcademicValidators`, `PasswordHasher`).
- Strict `dotnet format CampusMate.sln --verify-no-changes` compliance (`Exit 0`).

### Defects Caught & Fixed During Final Audit
1. **Singleton Event & CTS Disposal (`ThemeService` & `MainViewModel`):**
   - `ThemeService` subscribed lambdas to `Application.ActualThemeVariantChanged` & `PlatformSettings.ColorValuesChanged`, and `MainViewModel` subscribed to three singleton events (`CurrentPageChanged`, `ThemeChanged`, `AuthStateChanged`) plus owned `_globalSearchCts` — yet neither implemented `IDisposable` for deterministic shutdown teardown.
   - **Fix:** Implemented `IDisposable` cleanly on both **Singletons** (`ServiceRegistration` root disposal on `desktop.Exit`) using named handler methods and explicit `_navigationService.Reset()`, while preserving the `BUG-08` `OnNavigatedFrom()` pattern on **Transient** page ViewModels so navigated-away screens never stay trapped inside root DI `_disposables`.
2. **Cooperative Cancellation Propagation Across All `11` Services + `DatabaseService` Transactions:**
   - Every async service method had `catch (Exception ex) { throw DatabaseErrorTranslator.Translate(ex, ...); }` without catching `OperationCanceledException` first — risking canceled queries (`CancellationToken` aborted mid-navigation/typing) being wrapped inside `DatabaseOperationException`! Similarly, `DatabaseService.ExecuteInTransactionAsync` caught `InputValidationException` inside `catch (Exception ex)`.
   - **Fix:** Added explicit **`catch (OperationCanceledException) { throw; }`** before every `catch (Exception ex)` across all `11` service/initializer implementations (`DatabaseService`, `DatabaseInitializer`, `AuthService`, `StudentService`, `CourseService`, `ClassRoutineService`, `AttendanceService`, `AssignmentService`, `ExamService`, `NoteService`, `StudyPlannerService`), plus **`catch (InputValidationException) { throw; }`** in `DatabaseService.ExecuteInTransactionAsync`.
3. **Debounce Cancellation Inside `RoutineViewModel` & `AttendanceViewModel`:**
   - Added `_overlapCts` (`TriggerOverlapPreviewCheck` in `RoutineViewModel`) and `_lookupCts` (`TriggerExistingRecordLookup` in `AttendanceViewModel`), canceling superseded async checks cleanly and disposing tokens inside `OnNavigatedFrom()`.

---

## 2. Phase 4 & UX — Avalonia UI, MVVM Compliance & Visual Design

### Architecture & Styling Verification
- **Strict 4-Layer MVVM:** All `50` `.axaml` files contain zero business logic or SQL queries; code-behind `.axaml.cs` files stick to visual lifecycle, bitmap cleanup (`StudentAvatar`), `SetCurrentValue` clear button behavior (`SearchField`), shortcut/backdrop/Esc handling (`MainWindow.HandleShortcut`), keyboard arrow dispatch (`StudyPlannerView`), and native OS file picker dispatch (`ProfileImagePickerService`, `DatabaseFilePickerService`). All `10` page views & components use compiled `x:DataType` bindings.
- **Obsidian Design System:** Complete Light (`#F7F7F8` canvas, `#FFFFFF` surface, `#18181B` primary CTA) and Dark (`#09090B` canvas, `#111113` surface, `#E4E4E7` inverted silver primary CTA) parity (`163` tokens each) in [ObsidianLight.axaml](../../CampusMate/Styles/Themes/ObsidianLight.axaml) & [ObsidianDark.axaml](../../CampusMate/Styles/Themes/ObsidianDark.axaml), synchronized pre-window in [App.axaml.cs](../../CampusMate/App.axaml.cs) for zero startup flash and listening live to `AppThemeMode.System`.
- **Fluent2 Overrides & Modular `Styles/Sections/*.axaml`:** `AppStyles.axaml` aggregates `4` focused stylesheets under `Styles/Sections/` (`LayoutAndTypographyStyles`, `ButtonAndChoiceStyles`, `InputAndControlStyles`, `BadgeAndSurfaceStyles`) overriding default Fluent2 blue focus glows, pink underlines in `SearchField`, light-mode dropdown bleeds, and white-on-white active hover text.

### UI Defects Caught & Fixed During Final Audit
1. **Persistent Banner Theme Refresh ([FeedbackBanner.axaml.cs](../../CampusMate/Views/Components/FeedbackBanner.axaml.cs)):** When toggling `Light ↔ Dark ↔ System` while an error/warning banner remained visible (`AutoDismissSuccess` only dismisses success banners after `2s`), icon foreground brushes cached before theme change did not re-evaluate automatically. Attached `ActualThemeVariantChanged` on visual tree attach & detached on visual tree detach cleanly.
2. **Recycled Card Property Notification ([NoteCard.axaml.cs](../../CampusMate/Views/Components/NoteCard.axaml.cs)):** Registered `CourseBadgeToneProperty` via `AvaloniaProperty.RegisterDirect` and emitted notifications inside `OnPropertyChanged` when `HasCourseProperty` changes.
3. **Edit-While-Delete State Bug (`CoursesViewModel` & `RoutineViewModel`):** If a user opened Edit for item `A`, then triggered Delete on `A` and confirmed, `_editingCourseId` / `_editingScheduleId` stayed open on the deleted ID until Save failed later. Both `ConfirmDeleteAsync` flows now close & reset the edit form cleanly whenever deleting the actively edited record.

### Remaining Non-Critical Notes & Post-Audit Hardening Resolved (`#1`–`#4`)
- **Resolved Async Non-Blocking Startup (`App.axaml.cs` + `MainWindow.axaml`):** Replaced startup `.GetAwaiter().GetResult()` with async `App.InitializeDesktopShellAsync` (including a `2`-second minimum splash window `DefaultMinimumStartupSplashDuration` running concurrently with DB/Auth init), running `IDatabaseInitializer.InitializeAsync` off-thread (`Task.Run`) while showing the Obsidian `StartupLoadingPanel` cleanly (`DataContext == null`), still catching `DatabaseOperationException` gracefully and keeping pre-window `IThemeService` loading for zero flash.
- **Font Bundling Note:** Uses `Avalonia.Fonts.Inter` + platform fallbacks (`SF Pro Text`, `SF Mono`) rather than bundling standalone `Geist` TTF files inside `Assets/`.
- **Accessibility & Keyboard Verification:** `129 / 129` `<Button>` elements across `50` `.axaml` files expose readable labels or `AutomationProperties.Name`, `Cmd+K`/`Ctrl+K` Global Search and Study Planner arrow-key day navigation are verified by automated headless tests, while live macOS **VoiceOver** audio traversal still awaits manual human check.

---

## 3. Phase 5 — Feature-by-Feature Functional Review (`All 12 Areas`)

| Feature Area | Core Behaviors Verified | Validation / Edge Consistency | Honest Limitation / Gap |
|---|---|---|---|
| **Offline Auth & Lock Gate** | `Register` (`PBKDF2-SHA256`), legacy `SetPassword`, `Sign In` (ID or Email), `Sign Out / Lock` | Anti-dummy rules reject `"11"`, `"111111"`, `"---"`; requires `6+` alphanumeric chars; preserves Bangla marks; in-UI Settings **Change Password** form clears secrets silently in `OnNavigatedFrom()` | Single local account per DB (no cloud Forgot-Password email). |
| **Header Global Search** | Live `120 ms` debounced SQLite `LIKE` (`ESCAPE '\'`) across all `7` entity tables + round-robin merge (`21` hits max), triggered via click or **`Cmd+K` / `Ctrl+K`** | Clears cleanly on `×`, `Clear`, & `Logout`; reopens on focus or `Cmd+K`; handles `"100%"`, `"CSE_3101"`, Bangla | Searches local text columns sequentially (fast `< 2 ms`, local only). |
| **Dashboard (`8` KPIs)** | Aggregates `Students`, `Courses`, `Today's Classes`, `Weighted Attendance`, `Assignments`, `Exams`, `Notes`, `StudyTasks` | Shows `"N/A"` on `0/0` ratios; never invents placeholder study hours | None. |
| **Student Profile + Avatar** | Single-profile CRUD + device image picker (`PNG/JPG/WEBP/BMP`, scaled `<= 256px` PNG `AvatarData BLOB`, edit-mode only) + live sidebar sync | Enforces single profile row & unique ID/Email; deleting signed-in row executes `Logout()` safely | None. |
| **Courses** | Full CRUD, search/credit filter/4 sorts, linked record warning | **Audit fix:** unified `ValidateCourse` lower bound from `<= 0` to `< MinCreditHours` (`0.5`), matching message `"Credit hours must be between 0.5 and 10."` | DB `CHECK` constraint remains `> 0 AND <= 10` for backward compatibility. |
| **Class Routine** | Saturday–Friday sorted timetable, Today indicators, interval overlap check | Half-open rule allows touching slots (`10:30 == 10:30`); audit added CTS preview check & delete-edit guard | None. |
| **Attendance** | `Present`, `Absent`, `Late`, `Excused`, composite auto-Update mode, weighted `%` | Weighted `(P / (P+A+L)) * 100` excludes unconducted `0`-denominator division (`N/A`); audit added CTS lookup cancellation | None. |
| **Assignments** | CRUD + `Pending`/`InProgress`/`Submitted`, quick Submit, dynamic local `Overdue` | `Submitted` never turns `Overdue`; local calendar day prevents UTC midnight drift | None. |
| **Exams** | CRUD across 7 categories, chronological `Upcoming` vs `Completed` & countdowns | Past exams move to History without fabricating scores/Pass/Fail | Clock time column (`ExamTime`) omitted intentionally (calendar-day accurate). |
| **Notes** | Optional `CourseId` (`SetNull`), SQLite `IsPinned`, inline Reader, dirty-edit guard | **Audit fix:** aligned `ValidateNote` `MaxLength (10,000)` check to `TrimEnd().Length` matching stored `NormalizeNote` output | Plain-text editor (no Markdown preview pane). |
| **Study Planner** | Daily (`Today`, `Overdue`, `Upcoming`) + `Mon–Sun` Weekly board with `Left`/`Right`/`Home`/`End` keyboard arrow navigation, Complete/Reopen | `Dec 28..Jan 3` week anchor exact; arrow step crosses Mon/Sun week boundaries cleanly; completed tasks never `Overdue` | None (keyboard strip + `Tab` verified). |
| **Settings** | Persistent Light/Dark/System (`campusmate.db.prefs.json`), inline **Change Password** (`PBKDF2-SHA256`), WAL-safe **Export Backup...** & validated **Restore Backup...**, DB/WAL status & paths | Displays startup DB error banner if AppData fails; multi-stage restore rejects corrupt/foreign SQLite files cleanly, keeps rollback snapshot & relocks session | Non-password tables use OS file ACLs rather than full-disk SQLCipher encryption. |

---

## 4. Phase 6 — Database, EF Core & Data Persistence Integrity

- **Storage Isolation:** Stored at `~/Library/Application Support/CampusMate/campusmate.db` + `campusmate.db.prefs.json` outside git and `.app` bundles. Verified real user database (`1` active Student row `NISHAN`, `4` migrations, `0` Courses/Notes) remained **100% untouched** across all tests and package verifications.
- **Schema & Constraints:** `8` tables (`Students`, `Courses`, `ClassSchedules`, `Attendances`, `Assignments`, `Exams`, `Notes`, `StudyTasks`), `4` additive migrations (`InitialCreate`, `AddNotePinning`, `AddStudentAuthentication`, `AddStudentAvatar`), `ForeignKeys = true`, `PRAGMA journal_mode = WAL;`, `DeleteBehavior.Restrict` across `ClassSchedules`/`Attendances`/`Assignments`/`Exams`, and `DeleteBehavior.SetNull` on `Notes.CourseId`.
- **Query Discipline:** `.AsNoTracking()` on all reads, `.Include()` + single-pass `.GroupBy()` preventing N+1 queries, parameterized LINQ (`0` `FromSqlRaw` calls), and `AcademicValidators.BuildContainsLikePattern` (`\` escaped first -> `%` -> `_`, passed with `ESCAPE '\'`).

---

## 5. Phase 7 — Security, Input Hygiene & Deployment Safety

- **Authentication & Cryptography:** `16`-byte `RandomNumberGenerator.GetBytes` salt + `100,000`-iteration `Rfc2898DeriveBytes.Pbkdf2` (`SHA256`, `32`-byte digest) + `CryptographicOperations.FixedTimeEquals`.
- **Attack Surface:** Zero HTTP clients, zero external sockets, zero telemetry, zero `Process.Start` shell execution, zero secrets inside source code (`grep` & manual review confirmed), and **`0` known vulnerable transitive NuGet packages**.
- **Media Upload Hardening ([AvatarImageCodec.cs](../../CampusMate/Services/AvatarImageCodec.cs)):** Enforces `8 MB` max file read limit, validates header & decodes with Skia before re-encoding cleanly to normalized `<= 256px` PNG bytes (`<= 2 MB`), mitigating malformed non-image binary uploads and stripping metadata.
- **Packaging Safety ([package-macos.sh](../../scripts/package-macos.sh)):** Strips any `*.pdb` / `*.db*` files before assembling `CampusMate.app`, compiles single-file `osx-arm64`, verifies `codesign --verify --deep --strict` (`Exit 0`), and transparently documents local ad-hoc signing (`Done` -> `Privacy & Security -> Open Anyway`) vs full Apple notarization.
