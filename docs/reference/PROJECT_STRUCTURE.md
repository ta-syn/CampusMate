# Project Structure — CampusMate

এই ডকুমেন্টে **Phase 10 — Cross-Platform Release (`v1.2.0`)** পর্যন্ত `/Users/nishan/CampusMate`-এর প্রতিটি ফোল্ডার ও ফাইলের অবস্থান, কাজ ও status **English + বাংলা**-তে দেওয়া হয়েছে।

---

## Directory Tree (Current Release `v1.2.0`)

```text
CampusMate/                                 # Workspace & Git Root (/Users/nishan/CampusMate)
├── .gitignore
├── CampusMate.sln
├── README.md
├── docs/                                   # সুসজ্জিত English + বাংলা ডকুমেন্টেশন ও screenshots
│   ├── README.md                           # Master Documentation Navigation Hub
│   ├── phase-01/                           # ২টি ফাইল (Environment & Initial Project Setup)
│   │   ├── 01_ENVIRONMENT_SETUP.md
│   │   └── 01_PROJECT_SETUP_EXPLAINED.md
│   ├── phase-02/                           # ২টি ফাইল (Architecture & MVVM Basics)
│   │   ├── 02_MVVM_EXPLAINED.md
│   │   └── 02_PROJECT_ARCHITECTURE.md
│   ├── phase-03/                           # ২টি ফাইল (Design Tokens, XAML & UI/UX)
│   │   ├── 03_UI_UX_DESIGN_SYSTEM.md
│   │   └── 03_XAML_GUIDE.md
│   ├── phase-04/                           # ৬টি ফাইল (SQLite, EF Core Schema & Viva)
│   │   ├── 04_CODE_EXPLANATION.md
│   │   ├── 04_DATABASE_ARCHITECTURE.md
│   │   ├── 04_EF_CORE_EXPLAINED.md
│   │   ├── 04_LEARNING_NOTES.md
│   │   ├── 04_SQLITE_SETUP.md
│   │   └── 04_VIVA_QUESTIONS.md
│   ├── phase-05/                           # ১২টি ফাইল (Student Profile & Courses)
│   │   ├── 05_CODE_EXPLANATION.md
│   │   ├── 05_COURSE_MANAGEMENT.md
│   │   ├── 05_CRUD_OPERATIONS_EXPLAINED.md
│   │   ├── 05_DATABASE_INTEGRATION.md
│   │   ├── 05_FORM_VALIDATION_GUIDE.md
│   │   ├── 05_LEARNING_NOTES.md
│   │   ├── 05_MVVM_DATA_FLOW.md
│   │   ├── 05_SEARCH_FILTER_SORT.md
│   │   ├── 05_STUDENT_MANAGEMENT.md
│   │   ├── 05_TESTING_REPORT.md
│   │   ├── 05_UI_COMPONENTS_EXPLAINED.md
│   │   └── 05_VIVA_QUESTIONS.md
│   ├── phase-06/                           # ১২টি ফাইল (Class Routine, Attendance & Live Dashboard)
│   │   ├── 06_ATTENDANCE_CALCULATION.md
│   │   ├── 06_ATTENDANCE_MANAGEMENT.md
│   │   ├── 06_CLASS_ROUTINE_MANAGEMENT.md
│   │   ├── 06_CODE_EXPLANATION.md
│   │   ├── 06_DASHBOARD_INTEGRATION.md
│   │   ├── 06_DATABASE_INTEGRATION.md
│   │   ├── 06_LEARNING_NOTES.md
│   │   ├── 06_MVVM_DATA_FLOW.md
│   │   ├── 06_SCHEDULE_CONFLICT_DETECTION.md
│   │   ├── 06_TESTING_REPORT.md
│   │   ├── 06_UI_COMPONENTS_EXPLAINED.md
│   │   └── 06_VIVA_QUESTIONS.md
│   ├── phase-07/                           # ১৩টি ফাইল (Assignments, Exams & Deadlines)
│   │   ├── 07_ASSIGNMENT_MANAGEMENT.md
│   │   ├── 07_ASSIGNMENT_STATUS_SYSTEM.md
│   │   ├── 07_CODE_EXPLANATION.md
│   │   ├── 07_DASHBOARD_INTEGRATION.md
│   │   ├── 07_DATABASE_INTEGRATION.md
│   │   ├── 07_DEADLINE_TRACKING.md
│   │   ├── 07_EXAM_MANAGEMENT.md
│   │   ├── 07_EXAM_SCHEDULING.md
│   │   ├── 07_LEARNING_NOTES.md
│   │   ├── 07_MVVM_DATA_FLOW.md
│   │   ├── 07_TESTING_REPORT.md
│   │   ├── 07_UI_COMPONENTS_EXPLAINED.md
│   │   └── 07_VIVA_QUESTIONS.md
│   ├── phase-08/                           # ১৫টি ফাইল (Notes, Pinning & Daily/Weekly Planner)
│   │   ├── 08_CODE_EXPLANATION.md
│   │   ├── 08_DAILY_PLANNING.md
│   │   ├── 08_DASHBOARD_INTEGRATION.md
│   │   ├── 08_DATABASE_INTEGRATION.md
│   │   ├── 08_LEARNING_NOTES.md
│   │   ├── 08_MVVM_DATA_FLOW.md
│   │   ├── 08_NOTES_MANAGEMENT.md
│   │   ├── 08_NOTES_ORGANIZATION.md
│   │   ├── 08_NOTE_EDITOR_EXPLAINED.md
│   │   ├── 08_STUDY_PLANNER.md
│   │   ├── 08_STUDY_PROGRESS_CALCULATION.md
│   │   ├── 08_TESTING_REPORT.md
│   │   ├── 08_UI_COMPONENTS_EXPLAINED.md
│   │   ├── 08_VIVA_QUESTIONS.md
│   │   └── 08_WEEKLY_PLANNING.md
│   ├── phase-09/                           # ১৯টি ফাইল (QA, BUG-01..09, 97 Viva QAs & Audits)
│   │   ├── 09_ACCESSIBILITY_REVIEW.md
│   │   ├── 09_BUG_FIX_LOG.md
│   │   ├── 09_CODE_EXPLANATION.md
│   │   ├── 09_CODE_QUALITY_REPORT.md
│   │   ├── 09_DATABASE_TESTING.md
│   │   ├── 09_DATA_INTEGRITY_REPORT.md
│   │   ├── 09_EDGE_CASE_TESTING.md
│   │   ├── 09_ERROR_HANDLING_AUDIT.md
│   │   ├── 09_INTEGRATION_TESTING_GUIDE.md
│   │   ├── 09_LEARNING_NOTES.md
│   │   ├── 09_MANUAL_TEST_CHECKLIST.md
│   │   ├── 09_PERFORMANCE_REVIEW.md
│   │   ├── 09_QA_MASTER_REPORT.md
│   │   ├── 09_REGRESSION_TEST_REPORT.md
│   │   ├── 09_SECURITY_REVIEW.md
│   │   ├── 09_TESTING_STRATEGY.md
│   │   ├── 09_UI_TESTING_GUIDE.md
│   │   ├── 09_UNIT_TESTING_GUIDE.md
│   │   └── 09_VIVA_QUESTIONS.md
│   ├── phase-10/                           # ২১টি ফাইল (v1.0.0 Release, Startup/Updates Guide, Search Guide, 220 Viva QAs & Report)
│   │   ├── 10_APP_UPDATES_AND_STARTUP_GUIDE.md
│   │   ├── 10_BACKUP_AND_DATA_SAFETY.md
│   │   ├── 10_BUILD_AND_RUN_GUIDE.md
│   │   ├── 10_CODE_EXPLANATION.md
│   │   ├── 10_COMPLETE_FEATURE_GUIDE.md
│   │   ├── 10_DATABASE_GUIDE.md
│   │   ├── 10_FINAL_PROJECT_OVERVIEW.md
│   │   ├── 10_FINAL_PROJECT_REPORT.md
│   │   ├── 10_FINAL_QA_REPORT.md
│   │   ├── 10_FINAL_TEST_REPORT.md
│   │   ├── 10_GLOBAL_SEARCH_GUIDE.md
│   │   ├── 10_INSTALLATION_GUIDE.md
│   │   ├── 10_KNOWN_LIMITATIONS.md
│   │   ├── 10_PROJECT_LEARNING_SUMMARY.md
│   │   ├── 10_RELEASE_AND_PACKAGING.md
│   │   ├── 10_SYSTEM_ARCHITECTURE.md
│   │   ├── 10_TECHNOLOGY_STACK.md
│   │   ├── 10_TROUBLESHOOTING.md
│   │   ├── 10_UNIVERSITY_SUBMISSION_CHECKLIST.md
│   │   ├── 10_USER_MANUAL.md
│   │   └── 10_VIVA_PREPARATION.md
│   ├── reference/                          # ১৮টি ফাইল (Cross-Phase Reference Manuals)
│   │   ├── ACCESSIBILITY_GUIDE.md
│   │   ├── ARCHITECTURE_DECISIONS.md
│   │   ├── CODE_EXPLANATION.md
│   │   ├── COMMAND_REFERENCE.md
│   │   ├── DASHBOARD_EXPLAINED.md
│   │   ├── DATA_PERSISTENCE_GUIDE.md
│   │   ├── DATABASE_ERROR_HANDLING.md
│   │   ├── DATABASE_RELATIONSHIPS.md
│   │   ├── DATABASE_SCHEMA.md
│   │   ├── DATABASE_TESTING_GUIDE.md
│   │   ├── DEPENDENCY_INJECTION_GUIDE.md
│   │   ├── LEARNING_NOTES.md
│   │   ├── MIGRATIONS_GUIDE.md
│   │   ├── NAVIGATION_SYSTEM.md
│   │   ├── PROJECT_STRUCTURE.md
│   │   ├── REUSABLE_COMPONENTS.md
│   │   ├── TECHNOLOGY_STACK.md
│   │   └── THEME_SYSTEM.md
│   └── screenshots/                        # Avalonia Headless Skia দ্বারা ক্যাপচার করা ২৮টি PNG স্ক্রিনশট
│       ├── assignment-form-light.png
│       ├── assignments-dark.png
│       ├── assignments-light.png
│       ├── attendance-dark.png
│       ├── attendance-light.png
│       ├── auth-login-dark.png
│       ├── auth-register-light.png
│       ├── course-form-dark.png
│       ├── courses-dark.png
│       ├── courses-light.png
│       ├── dashboard-dark.png
│       ├── dashboard-light.png
│       ├── exam-form-light.png
│       ├── exams-dark.png
│       ├── exams-light.png
│       ├── global-search-dark.png
│       ├── note-editor-light.png
│       ├── notes-dark.png
│       ├── notes-light.png
│       ├── profile-form-light.png
│       ├── profile-light.png
│       ├── routine-dark.png
│       ├── routine-form-light.png
│       ├── routine-light.png
│       ├── settings-patterns-dark.png
│       ├── study-planner-dark.png
│       ├── study-planner-light.png
│       └── study-task-form-light.png
├── CampusMate/                             # মূল Avalonia C# ডেস্কটপ অ্যাপ (.NET 10 LTS)
│   ├── CampusMate.csproj
│   ├── Program.cs
│   ├── App.axaml                           # Tokens, Icons, Fluent2Theme, AppStyles & ViewLocator
│   ├── App.axaml.cs                        # DI Composition Root + Safe DB Startup Init
│   ├── app.manifest
│   ├── Assets/
│   │   ├── CampusMate.icns                 # Custom macOS Finder/Dock bundle icon (v1.0.0)
│   │   └── campusmate.ico                  # Branded multi-size desktop Window icon
│   ├── Data/                               # EF Core + SQLite Infrastructure
│   │   ├── CampusMateDbContext.cs
│   │   ├── CampusMateDbContextFactory.cs
│   │   ├── DatabaseErrorTranslator.cs
│   │   ├── DatabaseException.cs
│   │   ├── DatabasePathProvider.cs
│   │   ├── IDatabasePathProvider.cs
│   │   ├── InputValidationException.cs     # Field-level validation exception (Phase 05)
│   │   ├── Configurations/                 # ৮টি Fluent API IEntityTypeConfiguration<T>
│   │   │   ├── AssignmentConfiguration.cs
│   │   │   ├── AttendanceConfiguration.cs
│   │   │   ├── ClassScheduleConfiguration.cs
│   │   │   ├── CourseConfiguration.cs
│   │   │   ├── ExamConfiguration.cs
│   │   │   ├── NoteConfiguration.cs
│   │   │   ├── StudentConfiguration.cs
│   │   │   └── StudyTaskConfiguration.cs
│   │   └── Migrations/                     # EF Core Code-First Migrations (4 Migrations)
│   │       ├── 20261128153532_InitialCreate.cs
│   │       ├── 20261128153532_InitialCreate.Designer.cs
│   │       ├── 20261128164359_AddNotePinning.cs
│   │       ├── 20261128164359_AddNotePinning.Designer.cs
│   │       ├── 20261128185430_AddStudentAuthentication.cs
│   │       ├── 20261128185430_AddStudentAuthentication.Designer.cs
│   │       ├── 20261128205739_AddStudentAvatar.cs
│   │       ├── 20261128205739_AddStudentAvatar.Designer.cs
│   │       └── CampusMateDbContextModelSnapshot.cs
│   ├── Infrastructure/
│   │   ├── IconResourceConverter.cs        # IconKey -> StreamGeometry IValueConverter
│   │   ├── RefreshSpinBehavior.cs          # Attached clockwise spin on refresh buttons + active spin loop
│   │   ├── ServiceRegistration.cs          # DI + AddDbContextFactory registration
│   │   ├── TopLevelResolver.cs             # Shared Avalonia TopLevel / StorageProvider resolver
│   │   └── ViewLocator.cs                  # Explicit ViewModel -> View resolver
│   ├── Models/
│   │   ├── AppSection.cs                   # ১০টি navigation section enum
│   │   ├── AppThemeMode.cs                 # Light / Dark / System enum
│   │   ├── AppUpdateModels.cs              # AppUpdateStatus, AppUpdateCheckResult & SemVer comparer
│   │   ├── AuthModels.cs                   # AuthMode, RegisterStudentInput, AuthStartupState, LoginResult
│   │   ├── AcademicInputs.cs               # StudentInput, CourseInput, Filters, Sort (Phase 05)
│   │   ├── AcademicScheduleModels.cs       # Routine/Attendance/Dashboard SQLite models (Phase 06–08)
│   │   ├── AssignmentExamModels.cs         # Assignment & Exam inputs, filter/sort & countdowns (Phase 07)
│   │   ├── DatabaseBackupModels.cs         # DatabaseBackupSummary & DatabaseRestoreSummary records
│   │   ├── GlobalSearchModels.cs           # GlobalSearchResultItem cross-module search hit projection
│   │   ├── ProductivityModels.cs           # Note & StudyTask inputs, filters, sorts, day columns & summaries (Phase 08)
│   │   ├── Assignment.cs                   # Course assignment entity
│   │   ├── Attendance.cs                   # Class attendance entity
│   │   ├── ClassSchedule.cs                # Weekly routine slot entity
│   │   ├── Course.cs                       # Course root entity
│   │   ├── CourseListItem.cs               # UI course projection & combo options (Phase 05)
│   │   ├── DashboardPreviewModels.cs       # Live DashboardMetric KPI record (v1.0.0)
│   │   ├── DatabaseEnums.cs                # AttendanceStatus, AssignmentStatus, TaskPriority, ExamType
│   │   ├── DatabaseHealthStatus.cs         # DB health & migration summary record
│   │   ├── Exam.cs                         # Course exam entity
│   │   ├── Note.cs                         # Optional course-linked note entity (+ IsPinned)
│   │   ├── SemanticTone.cs                 # Neutral / Primary / Accent / Success / Warning / Danger
│   │   ├── Student.cs                      # Authenticated student profile entity (+ PasswordHash/Salt + AvatarData)
│   │   └── StudyTask.cs                    # Personal study task entity
│   ├── Services/
│   │   ├── AcademicDeadlinesCalculator.cs  # Assignment overdue & exam countdown math (Phase 07)
│   │   ├── AcademicValidators.AuthAndProfile.cs   # Student, Password & Auth partial validators
│   │   ├── AcademicValidators.Common.cs           # Shared constants, unicode/dummy guards & SQL LIKE escape
│   │   ├── AcademicValidators.CoursesAndSchedule.cs # Course, Routine & Attendance partial validators
│   │   ├── AcademicValidators.TasksAndNotes.cs    # Assignment, Exam, Note & StudyTask partial validators
│   │   ├── AttendanceCalculator.cs         # Shared conflict check & weighted attendance formulas
│   │   ├── PasswordHasher.cs               # Salted 100k-iteration PBKDF2-SHA256 helper
│   │   ├── ProductivityCalculator.cs       # Shared zero-safe completion math, Mon-Sun week math & task status (Phase 08)
│   │   ├── IDatabaseBackupService.cs & DatabaseBackupService.cs   # WAL-safe BackupDatabase export & validated restore
│   │   ├── IDatabaseFilePicker.cs & DatabaseFilePickerService.cs  # Native Save/Open .db file picker via StorageProvider
│   │   ├── IAppInfoService.cs & AppInfoService.cs
│   │   ├── IAppPreferencesService.cs & AppPreferencesService.cs
│   │   ├── IAppUpdateService.cs & AppUpdateService.cs               # GitHub Releases API check & SemVer matcher
│   │   ├── IExternalLauncherService.cs & ExternalLauncherService.cs # Trusted HTTPS release link launcher
│   │   ├── IAssignmentService.cs & AssignmentService.cs
│   │   ├── IAttendanceService.cs & AttendanceService.cs
│   │   ├── IAuthService.cs & AuthService.cs
│   │   ├── IClassRoutineService.cs & ClassRoutineService.cs
│   │   ├── ICourseService.cs & CourseService.cs
│   │   ├── IDashboardService.cs & DashboardService.cs
│   │   ├── IDatabaseInitializer.cs & DatabaseInitializer.cs
│   │   ├── IDatabaseService.cs & DatabaseService.cs
│   │   ├── IExamService.cs & ExamService.cs
│   │   ├── IGlobalSearchService.cs & GlobalSearchService.cs
│   │   ├── INavigationService.cs & NavigationService.cs
│   │   ├── INoteService.cs & NoteService.cs
│   │   ├── IStudentService.cs & StudentService.cs
│   │   ├── IStudyPlannerService.cs & StudyPlannerService.cs
│   │   ├── IProfileImagePicker.cs & ProfileImagePickerService.cs
│   │   ├── ProfileAvatarPickResult.cs & AvatarImageCodec.cs
│   │   └── IThemeService.cs & ThemeService.cs
│   ├── Styles/
│   │   ├── Sections/
│   │   │   ├── BadgeAndSurfaceStyles.axaml # Cards, hero panels, alerts & SemanticTone badges
│   │   │   ├── ButtonAndChoiceStyles.axaml # 150ms CTA transitions, choice pills & contrast rules
│   │   │   ├── InputAndControlStyles.axaml # Form inputs, SearchShell Fluent2 overrides & ComboBox styles
│   │   │   └── LayoutAndTypographyStyles.axaml # Page canvas, sidebar spacing, typography & table chrome
│   │   ├── Themes/
│   │   │   ├── ObsidianDark.axaml          # Obsidian Dark palette (#09090B canvas, #111113 surface, #E4E4E7 primary)
│   │   │   └── ObsidianLight.axaml         # Obsidian Light palette (#F7F7F8 canvas, #FFFFFF surface, #18181B primary)
│   │   ├── Tokens.axaml                    # Radii (6/8/12/16), Sans/Mono FontFamily & ThemeDictionaries includes
│   │   ├── Icons.axaml                     # Vector StreamGeometry icon paths (+ IconSystem, IconKey, IconDownload, IconUpload)
│   │   └── AppStyles.axaml                 # Thin <StyleInclude> aggregator loading Styles/Sections/*.axaml
│   ├── ViewModels/
│   │   ├── AuthViewModel.cs                # Offline Registration, Sign In & Legacy Upgrade gate
│   │   ├── BaseViewModel.cs
│   │   ├── PageViewModelBase.cs
│   │   ├── NavigationGroupViewModel.cs     # MAIN, ACADEMICS, PRODUCTIVITY, SYSTEM groups
│   │   ├── NavigationItemViewModel.cs      # Section, Title, IconKey, IsSelected
│   │   ├── MainViewModel.cs                # Shell, Auth Lock Gate, Header Global Search, Sign Out, Theme toggle, Navigation
│   │   ├── DashboardViewModel.cs           # Live SQLite Dashboard snapshot & Today view (Phase 06)
│   │   ├── ProfileViewModel.cs             # Active Student Profile CRUD + Password change
│   │   ├── CoursesViewModel.cs             # Courses CRUD, search, filter, sort (Phase 05)
│   │   ├── RoutineViewModel.cs             # Weekly Routine CRUD, Today, conflicts (Phase 06)
│   │   ├── AttendanceViewModel.cs          # Attendance mark, duplicate guard, summaries (Phase 06)
│   │   ├── AssignmentsViewModel.cs         # Assignment CRUD, overdue alerts, filters & details (Phase 07)
│   │   ├── ExamsViewModel.cs               # Exam CRUD, countdowns, upcoming/completed split (Phase 07)
│   │   ├── NotesViewModel.cs               # Notes CRUD, pinning, search, sort, reader & discard guard (Phase 08)
│   │   ├── StudyPlannerViewModel.cs        # Daily/Weekly Study Planner CRUD, completion & progress (Phase 08)
│   │   └── SettingsViewModel.cs            # Persistent theme switching, in-UI Change Password, WAL Backup/Restore & environment health
│   └── Views/
│       ├── MainWindow.axaml(.cs)           # AuthView lock gate + StartupLoadingPanel + Sidebar + Cmd+K Search Overlay + AppHeader + ContentControl
│       ├── Auth/AuthView.axaml(.cs)        # Offline Register, Sign In, Set Password & Obsidian ThemeSwitcher
│       ├── Components/                     # Reusable Phase 03, 05, 06, 07, 08 & 10 UI Kit (30 components: 28 .axaml, 30 .cs)
│       │   ├── AppHeader.axaml(.cs)
│       │   ├── AssignmentCard.axaml(.cs)
│       │   ├── AssignmentForm.axaml(.cs)
│       │   ├── AttendanceForm.axaml(.cs)
│       │   ├── AttendanceSummaryCard.axaml(.cs)
│       │   ├── ConfirmationDialog.axaml(.cs)
│       │   ├── CourseCard.axaml(.cs)
│       │   ├── CourseForm.axaml(.cs)
│       │   ├── DeadlineAlertBanner.axaml(.cs)
│       │   ├── EmptyState.axaml(.cs)
│       │   ├── ExamCard.axaml(.cs)
│       │   ├── ExamForm.axaml(.cs)
│       │   ├── FeedbackBanner.axaml(.cs)
│       │   ├── FormField.cs
│       │   ├── LoadingState.axaml(.cs)
│       │   ├── NoteCard.axaml(.cs)
│       │   ├── NoteEditor.axaml(.cs)
│       │   ├── PageContainer.cs
│       │   ├── ScheduleCard.axaml(.cs)
│       │   ├── ScheduleForm.axaml(.cs)
│       │   ├── SearchField.axaml(.cs)
│       │   ├── SectionHeader.axaml(.cs)
│       │   ├── StatusBadge.axaml(.cs)
│       │   ├── StudentAvatar.axaml(.cs)      # Circular device portrait / obsidian initials badge
│       │   ├── StudentProfileCard.axaml(.cs)
│       │   ├── StudentProfileForm.axaml(.cs)
│       │   ├── StudyTaskCard.axaml(.cs)
│       │   ├── StudyTaskForm.axaml(.cs)
│       │   ├── SummaryCard.axaml(.cs)
│       │   └── ThemeSwitcher.axaml(.cs)      # Shared Obsidian Light | Dark | Auto segmented control
│       └── (Dashboard..Settings)/*View.axaml(.cs)
└── CampusMate.Tests/                       # xunit.v3 + Avalonia.Headless.XUnit (108 passing tests)
    ├── CampusMate.Tests.csproj
    ├── AvaloniaUiStateCollection.cs        # Serializes global Application.Current tests
    ├── TestAppBuilder.cs                   # Skia + Headless test application setup
    ├── AppUpdateTests.cs                   # SemVer 2.0, mocked GitHub HTTP, URL allow-list & update VM tests
    ├── AuthAndPreferencesTests.cs          # PBKDF2 hashing, auth lifecycle, legacy upgrade & prefs tests
    ├── BaseViewModelTests.cs
    ├── NavigationServiceTests.cs
    ├── MainViewModelTests.cs
    ├── ViewLocatorAndDiTests.cs
    ├── ThemeAndDashboardTests.cs
    ├── HeadlessUiRenderTests.cs            # Render, Auth/Global Search/Theme screens, resize & 28 PNG captures
    ├── GlobalSearchTests.cs                # 7-table cross-module search, SQL escape, Bangla UTF-8 & overlay tests
    ├── DatabaseTests.cs                    # Isolated SQLite persistence, constraints & error tests
    ├── StudentProfileManagementTests.cs    # Student service & ProfileViewModel tests (Phase 05)
    ├── CourseManagementTests.cs          # Course CRUD, search, filter, sort & FK tests (Phase 05)
    ├── ClassRoutineTests.cs                # Routine CRUD, grouping, Today, conflict tests (Phase 06)
    ├── AttendanceManagementTests.cs        # Attendance CRUD, weighted math, filter tests (Phase 06)
    ├── AssignmentManagementTests.cs        # Assignment CRUD, overdue math, filters & VM tests (Phase 07)
    ├── ExamManagementTests.cs              # Exam CRUD, calendar countdown, schedule tests (Phase 07)
    ├── NotesManagementTests.cs             # Notes CRUD, pinning, search, sort & discard guard (Phase 08)
    ├── StudyPlannerTests.cs                # Mon-Sun week math, completion %, daily/weekly VM (Phase 08)
    └── QualityAssuranceTests.cs            # Regressions, GC WeakRef, LIKE escape, Unicode, E2E & perf (Phase 09)
├── scripts/
│   ├── package-macos.sh                    # Reproducible self-contained osx-arm64 .app/.zip/.dmg builder
│   ├── package-windows.ps1                 # Reproducible self-contained win-x64 single-file .zip & setup builder
│   └── installer-windows.iss               # Inno Setup 6 per-user wizard script (CampusMate-<ver>-win-x64-setup.exe)
└── releases/                               # Git-ignored local release outputs (.app, .dmg, -setup.exe, .zip)
```

---

## Runtime Database & Preferences Location (Outside Git Repository)
- **macOS Local SQLite & Prefs Files:** `~/Library/Application Support/CampusMate/campusmate.db` and `campusmate.db.prefs.json` (never committed to source control).
- **Windows Local SQLite & Prefs Files:** `%LocalAppData%\CampusMate\campusmate.db` and `campusmate.db.prefs.json` (kept separate from `%LocalAppData%\Programs\CampusMate\CampusMate.exe`).

---

## Folder Role Summary (প্রতিটি প্রধান ফোল্ডারের সহজ বাংলা ও ইংরেজি কাজ)

| Folder / File | Role in CampusMate (`English + বাংলা`) |
|---|---|
| **`CampusMate/`** | Core desktop application project (.NET 10 + Avalonia UI 12.2 + MVVM). *(মূল ডেস্কটপ অ্যাপের সমস্ত সোর্স কোড ও XAML ভিউ এখানে থাকে।)* |
| **`CampusMate/Assets/`** | Branded custom application icons (`CampusMate.icns` for macOS Finder, `campusmate.ico` for Windows `.exe`/shortcuts & app windows, plus Titanium Obsidian `brand-mark.png`). *(নিজস্ব ব্র্যান্ডেড আইকন অ্যাসেট।)* |
| **`CampusMate/Data/`** | EF Core `CampusMateDbContext`, SQLite path provider, error translator, 8 Fluent entity configurations, and `4` additive migrations (`InitialCreate`, `AddNotePinning`, `AddStudentAuthentication`, `AddStudentAvatar`). *(ডাটাবেস সংযোগ, সুরক্ষা নিয়ম ও মাইগ্রেশন স্তর।)* |
| **`CampusMate/Infrastructure/`** | Dependency Injection wiring (`ServiceRegistration.cs`), `ViewLocator.cs`, shared `TopLevelResolver.cs`, `RefreshSpinBehavior.cs`, and SVG icon converters (`5` files). *(কোন ক্লাস কখন তৈরি হবে, কোন ভিউ কোন মডেলের সাথে বসবে ও TopLevel/রিফ্রেশ স্পিন অ্যানিমেশন সমাধান করে।)* |
| **`CampusMate/Models/`** | Strongly-typed SQLite entities (`Student`..`StudyTask`), Auth models, `AppUpdateModels`, `DatabaseBackupModels`, `GlobalSearchModels`, immutable input DTOs (`record`), enums, and display projections (`23` files). *(টেবিলের মডেল, আপডেট ও অপরিবর্তনীয় ডেটা প্যাকেট।)* |
| **`CampusMate/Services/`** | Pure static calculators (`AttendanceCalculator`, `AcademicDeadlinesCalculator`, `ProductivityCalculator`), `PasswordHasher`, platform-aware `AppUpdateService`, `ExternalLauncherService`, 4 partial `AcademicValidators.*.cs` files, WAL `DatabaseBackupService`, native `DatabaseFilePickerService`, and async domain/auth/search/preferences services (`54` files). *(ব্যবসার আসল হিসাব, পাসওয়ার্ড হ্যাশিং, রিলিজ আপডেট, ব্যাকআপ/রিস্টোর, ভ্যালিডেশন ও SQLite সেবা।)* |
| **`CampusMate/ViewModels/`** | `BaseViewModel`, `PageViewModelBase`, `AuthViewModel`, `MainViewModel`, and all 10 page ViewModels holding state, commands, and `OnNavigatedFrom()` cleanup (`16` files). *(UI-এর বাটন অ্যাকশন ও প্রোপার্টি নিয়ন্ত্রণ।)* |
| **`CampusMate/Views/`** | Declarative `.axaml` UI screens (`MainWindow`, `AuthView`, 10 Page Views) plus reusable components (`Views/Components/`) consuming `Tokens.axaml` & modular `Styles/Sections/*.axaml` (`82` files). *(লাইট ও ডার্ক থিমে সাজানো পর্দার ডিজাইন।)* |
| **`CampusMate.Tests/`** | Isolated `xunit.v3` + `Avalonia.Headless.XUnit` verification project (`108` passing tests across `19` suites using temp GUID SQLite DBs, mocked HTTP & Skia rendering). *(আসল ডাটাবেস স্পর্শ না করেই ১০৮টি স্বয়ংক্রিয় পরীক্ষা।)* |
| **`docs/` & `docs/screenshots/`** | Organized Phases 01–10 bilingual guides (`phase-01..10/`, `reference/`, `docs/README.md` = `123` docs + `audit/` engineering reports = `129` guides in `docs/` + `28` genuine Skia screenshots). *(ফেজ অনুযায়ী সাজানো বাংলা-ইংরেজি গাইড, অডিট রিপোর্ট ও স্ক্রিনশট।)* |
| **`scripts/` & `releases/`** | Dynamic SemVer macOS (`package-macos.sh`) & Windows (`package-windows.ps1` + `installer-windows.iss`) packaging pipelines producing `.app`/`.dmg` and `-setup.exe`/`.zip` inside git-ignored `releases/`. *(macOS ও Windows পোর্টেবল/ইনস্টলার রিলিজ স্ক্রিপ্ট।)* |
