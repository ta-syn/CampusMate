# Project Structure — CampusMate

এই ডকুমেন্টে বর্তমান **`v1.5.0`** (`main`) পর্যন্ত `/Users/nishan/CampusMate`-এর প্রতিটি ফোল্ডার ও ফাইলের অবস্থান, কাজ ও verified সংখ্যা **English + বাংলা**-তে দেওয়া হয়েছে।

---

## Directory Tree (Current Verified `main`)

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
│   └── screenshots/                        # Avalonia Headless Skia দ্বারা ক্যাপচার করা ৩২টি PNG স্ক্রিনশট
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
│       ├── glass-auth-light.png
│       ├── glass-custom-dashboard-dark.png
│       ├── glass-custom-studio-dark.png
│       ├── glass-dashboard-dark.png
│       ├── glass-dashboard-light.png
│       ├── glass-studio-dark.png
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
│       ├── study-task-form-light.png
│       ├── theme-emerald-luxe-light.png
│       ├── theme-midnight-purple-dark.png
│       ├── theme-royal-indigo-settings-dark.png
│       └── theme-sunset-glow-light.png
├── CampusMate/                             # মূল Avalonia C# ডেস্কটপ অ্যাপ (.NET 10 LTS)
│   ├── CampusMate.csproj
│   ├── Program.cs
│   ├── App.axaml                           # Tokens, Icons, Fluent2Theme, AppStyles & ViewLocator
│   ├── App.axaml.cs                        # DI Composition Root + Safe DB Startup Init
│   ├── app.manifest
│   ├── Assets/
│   │   ├── CampusMate.icns                 # Custom macOS Finder/Dock bundle icon
│   │   ├── campusmate.ico                  # Branded multi-size desktop Window icon
│   │   ├── brand-mark.png                  # Titanium Obsidian graduation crest brand mark
│   │   └── auth-showcase.png               # Option A Midnight Study Desk Auth split artwork
│   ├── Data/                               # EF Core + SQLite Infrastructure
│   │   ├── CampusMateDbContext.cs
│   │   ├── CampusMateDbContextFactory.cs
│   │   ├── DatabaseErrorTranslator.cs
│   │   ├── DatabaseException.cs
│   │   ├── DatabasePathProvider.cs
│   │   ├── IDatabasePathProvider.cs
│   │   ├── InputValidationException.cs     # Field-level validation exception (Phase 05)
│   │   ├── Configurations/                 # ১০টি Fluent API IEntityTypeConfiguration<T>
│   │   │   ├── AssignmentConfiguration.cs
│   │   │   ├── AttendanceConfiguration.cs
│   │   │   ├── ClassScheduleConfiguration.cs
│   │   │   ├── CourseConfiguration.cs
│   │   │   ├── ExamConfiguration.cs
│   │   │   ├── NoteConfiguration.cs
│   │   │   ├── SemesterConfiguration.cs
│   │   │   ├── StudentConfiguration.cs
│   │   │   ├── StudyTaskConfiguration.cs
│   │   │   └── SyncTombstoneConfiguration.cs
│   │   └── Migrations/                     # EF Core Code-First Migrations (10 Migrations + Snapshot)
│   │       ├── 20261128153532_InitialCreate.cs
│   │       ├── 20261128164359_AddNotePinning.cs
│   │       ├── 20261128185430_AddStudentAuthentication.cs
│   │       ├── 20261128205739_AddStudentAvatar.cs
│   │       ├── 20261201140837_AddPhaseTwoPerfAndSecurity.cs
│   │       ├── 20261201145439_AddPhaseThreeAcademicIntelligence.cs
│   │       ├── 20261201152757_AddPhaseFourRichWorkspace.cs
│   │       ├── 20261201173355_AddPhaseTenCheckConstraintsAndIndexes.cs
│   │       ├── 20261201180314_AddPhaseTwelveSyncIdsAndTombstones.cs
│   │       ├── 20261201235638_AddPhaseThirteenSyncTimestamps.cs
│   │       └── CampusMateDbContextModelSnapshot.cs
│   ├── Infrastructure/                     # 12 files (DI, ViewLocator, ThemeDictionaryBuilder, GlassBackdropRenderer, SmoothScrollBehavior, FileSecurityHelper, etc.)
│   │   ├── FileSecurityHelper.cs           # Enforces 0600 POSIX / user-only Windows ACLs
│   │   ├── GlassBackdropRenderer.cs        # SkiaSharp Glass backdrop compositing, clarity & edge-clamped blur
│   │   ├── IconResourceConverter.cs        # IconKey -> StreamGeometry IValueConverter
│   │   ├── RefreshSpinBehavior.cs          # Attached 2.0s minimum clockwise spin on refresh buttons
│   │   ├── ResponsiveShellBehavior.cs      # Compact 920px viewport & keyboard shortcut shell adapter
│   │   ├── SecureCredentialStore.cs        # Local keystore with IDisposable cleanup
│   │   ├── ServiceRegistration.cs          # DI + AddDbContextFactory registration
│   │   ├── SmoothScrollBehavior.cs         # Nested-aware 60fps interpolated wheel scroll behavior
│   │   ├── ThemeResourceDictionaryBuilder.cs # Generates Light, Dark & Glass ResourceDictionaries for all 10 ShareBox themes
│   │   ├── ThemeResourceHelper.cs          # Shared chart/Markdown brush resolver & live theme refresh helper
│   │   ├── TopLevelResolver.cs             # Shared Avalonia TopLevel / StorageProvider resolver
│   │   └── ViewLocator.cs                  # Explicit ViewModel -> View resolver
│   ├── Models/                             # 39 files incl. 10 Entities, Auth, Update, VaultSync, Calendar, ThemeModels, GlassThemeModels, etc.
│   │   ├── AppSection.cs                   # ১০টি navigation section enum
│   │   ├── AppThemeMode.cs                 # Light / Dark / System enum
│   │   ├── GlassThemeModels.cs             # GlassBackdropKind (8 scenes), GlassPresetKind (3 presets) & GlassThemeSettings
│   │   ├── ThemeModels.cs                  # AppColorTheme (10 ShareBox themes), ThemePreviewSwatches, ThemePaletteSpec, ThemeDefinition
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
│   │   ├── PasswordHasher.cs               # Salted v2$ 600k-iteration PBKDF2-SHA256 + recovery/lockout helper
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
│   │   ├── IWallpaperImagePicker.cs & WallpaperImagePickerService.cs # Custom Glass wallpaper picker & SKCodec guard
│   │   ├── ProfileAvatarPickResult.cs & AvatarImageCodec.cs
│   │   ├── ThemeCatalog.cs                 # Exact 10 ShareBox themes (Series 22.1–22.10, Obsidian default)
│   │   └── IThemeService.cs & ThemeService.cs # 10-theme + Glass dynamic dictionary swapper & Light/Dark/System sync
│   ├── Styles/
│   │   ├── Sections/
│   │   │   ├── BadgeAndSurfaceStyles.axaml # Cards, hero panels, alerts & SemanticTone badges
│   │   │   ├── ButtonAndChoiceStyles.axaml # 150ms CTA transitions, choice pills, .cm-theme-card / .cm-theme-pill & contrast rules
│   │   │   ├── InputAndControlStyles.axaml # Form inputs, SearchShell Fluent2 overrides & ComboBox styles
│   │   │   └── LayoutAndTypographyStyles.axaml # Page canvas, sidebar spacing, typography & table chrome
│   │   ├── Themes/
│   │   │   ├── ObsidianDark.axaml          # Default Obsidian Dark palette (#09090B canvas, #111113 surface, #E4E4E7 primary)
│   │   │   └── ObsidianLight.axaml         # Default Obsidian Light palette (#F7F7F8 canvas, #FFFFFF surface, #18181B primary)
│   │   ├── Tokens.axaml                    # Radii (6/8/12/16), Sans/Mono FontFamily & ThemeDictionaries includes
│   │   ├── Icons.axaml                     # Vector StreamGeometry icon paths (+ IconPalette, IconSystem, IconGlassPrism, IconKey, etc.)
│   │   └── AppStyles.axaml                 # Thin <StyleInclude> aggregator loading Styles/Sections/*.axaml
│   ├── ViewModels/                         # 20 files incl. ThemeOptionViewModel, GlassOptionViewModels & WorkspacePageViewModelBase
│   │   ├── AuthViewModel.cs                # Offline Registration, Sign In, KeepMeSignedIn & ColorThemeOptions
│   │   ├── GlassOptionViewModels.cs        # GlassPresetOptionViewModel & GlassBackdropOptionViewModel
│   │   ├── ThemeOptionViewModel.cs         # 10-theme selector item with visual swatches & active state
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
│       │   ├── GlassBackdropView.cs        # Async Skia backdrop & custom wallpaper surface host behind UI chrome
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
│       │   ├── ColorThemePicker.axaml(.cs) # Compact 10-theme swatch Flyout selector (AppHeader & AuthView)
│       │   └── ThemeSwitcher.axaml(.cs)      # Shared Light | Dark | Auto segmented control
│       └── (Dashboard..Settings)/*View.axaml(.cs)
└── CampusMate.Tests/                       # xunit.v3 + Avalonia.Headless.XUnit (33 .cs files, 31 suites, 198 passing tests)
    ├── CampusMate.Tests.csproj
    ├── AvaloniaUiStateCollection.cs        # Serializes global Application.Current tests
    ├── TestAppBuilder.cs                   # Skia + Headless test application setup
    ├── GlassThemeSystemTests.cs            # Glass Studio alphas, ModalSurfaceBrush floor, CustomPhoto codec, Skia checks
    ├── TenThemesSystemTests.cs             # 10 ShareBox themes, contrast, persistence & Light/Dark Skia pixel checks
    ├── AcademicIntelligencePhaseThreeTests.cs # Multi-semester, GPA/CGPA, skip math & linked study
    ├── AppUpdateTests.cs                   # SemVer 2.0, mocked GitHub HTTP, SHA256SUMS, URL allow-list
    ├── AuthAndPreferencesTests.cs          # 600k PBKDF2 hashing, lockout, Recovery Key & prefs
    ├── BaseViewModelTests.cs
    ├── NavigationServiceTests.cs
    ├── MainViewModelTests.cs
    ├── ViewLocatorAndDiTests.cs
    ├── ThemeAndDashboardTests.cs
    ├── HeadlessUiRenderTests.cs            # Render, Light/Dark & Glass parity, resize & 38 PNG captures
    ├── GlobalSearchTests.cs                # Cross-module search, SQL escape, Bangla UTF-8 & Cmd+K
    ├── DatabaseTests.cs                    # Isolated SQLCipher persistence, constraints & WAL backup
    ├── StudentProfileManagementTests.cs    # Student service, multi-profile & avatar codec tests
    ├── CourseManagementTests.cs          # Course CRUD, search, filter, sort & FK tests
    ├── ClassRoutineTests.cs                # Routine CRUD, grouping, Today & conflict tests
    ├── AttendanceManagementTests.cs        # Multi-session attendance, Excused, weighted & skip math
    ├── AssignmentManagementTests.cs        # Assignment CRUD, overdue math, filters & VM tests
    ├── ExamManagementTests.cs              # Exam CRUD, calendar countdown & schedule tests
    ├── NotesManagementTests.cs             # Markdown Notes CRUD, tags, flashcards, pinning & guard
    ├── StudyPlannerTests.cs                # Mon-Sun week math, completion % & daily/weekly VM
    ├── PhaseFourRichWorkspaceTests.cs      # Pomodoro timer, charts & notification center tests
    ├── PhaseFiveAdvisorAiVaultTests.cs     # Risk Radar, AI Copilot URI guard & .cmvault tests
    ├── PhaseSixPolishAndAnalyticsTests.cs  # ICS import/export, Windows toast escaping & heatmaps
    ├── PhaseSevenCalendarModalsAndPagingTests.cs # Monthly Calendar Grid, modals & initial paging
    ├── PhaseEightTrayAndUiPolishTests.cs   # Compact sidebar, tray & shell polish tests
    ├── PhaseNineSyncTransactionsAndStressTests.cs # E2EE merge sync, atomic batches & .prefs notifications
    ├── PhaseTenDatabaseAndSecurityTests.cs # Live SQLCipher, .dbkey, 0600 ACLs & 12 CHECK constraints
    ├── PhaseElevenPagingAndPerformanceTests.cs # PagerBar SQL paging, compiled queries & disposal
    ├── PhaseTwelveSyncIdsUxAndReadinessTests.cs # SyncId/SyncTombstone merge, TryLeavePage & diagnostics
    └── QualityAssuranceTests.cs            # Regressions, GC WeakRef, LIKE escape, Unicode & perf
├── scripts/
│   ├── package-macos.sh                    # Reproducible self-contained osx-arm64 .app/.zip/.dmg builder
│   ├── package-windows.ps1                 # Reproducible self-contained win-x64 single-file .zip & setup builder
│   └── installer-windows.iss               # Inno Setup 6 per-user wizard script (CampusMate-<ver>-win-x64-setup.exe)
├── Directory.Build.props                   # EnableNETAnalyzers=true, latest-recommended, Deterministic=true
└── releases/                               # Git-ignored local release outputs (.app, .dmg, -setup.exe, .zip)
```

---

## Runtime Database & Preferences Location (Outside Git Repository)
- **macOS Local SQLCipher & Prefs Files:** `~/Library/Application Support/CampusMate/campusmate.db` (+ `<db>.dbkey`, `.prefs.json`, `profiles.json`, `.secrets.json` with `0600` ACLs — never committed to source control).
- **Windows Local SQLCipher & Prefs Files:** `%LocalAppData%\CampusMate\campusmate.db` (+ `.dbkey`, `.prefs.json`, `profiles.json`, kept separate from `%LocalAppData%\Programs\CampusMate\CampusMate.exe`).

---

## Folder Role Summary (`main` — Verified Counts)

| Folder / File | Role in CampusMate (`English + বাংলা`) |
|---|---|
| **`CampusMate/`** | Core desktop application project (**`249` `.cs` files + `55` `.axaml` files**). |
| **`CampusMate/Assets/`** | Branded custom application icons & Auth artwork (`CampusMate.icns`, `campusmate.ico`, `brand-mark.png`, and `auth-showcase.png`). |
| **`CampusMate/Data/`** | EF Core `CampusMateDbContext`, `CampusMateCompiledQueries`, `SqliteCipherHelper`, `SqliteHardeningInterceptor`, `SqliteQueryExtensions`, `DatabaseErrorTranslator`, `10` Entity configs, and **`10` additive migrations** + snapshot. |
| **`CampusMate/Infrastructure/`** | DI wiring (`ServiceRegistration.cs`), `ViewLocator.cs`, `ThemeResourceDictionaryBuilder.cs`, `ThemeResourceHelper.cs`, `GlassBackdropRenderer.cs`, `TopLevelResolver.cs`, `RefreshSpinBehavior.cs`, `SmoothScrollBehavior.cs`, `ResponsiveShellBehavior.cs`, `FileSecurityHelper.cs`, `IconResourceConverter.cs`, `SecureCredentialStore.cs` (`12` files). |
| **`CampusMate/Models/`** | `10` SQLCipher entities, Auth/Sync/Paging/Calendar/RiskRadar/Theme/`GlassThemeModels`/Copilot/Backup DTOs & enums (`39` files). |
| **`CampusMate/Services/`** | Pure calculators, `ThemeCatalog` (10 ShareBox themes), `ThemeService`, `WallpaperImagePickerService`, `PasswordHasher` (`600k` + lockout), `EncryptedVaultService` (`.cmvault` two-pass AES-256-GCM merge), `AppUpdateService` (`SHA256SUMS.txt`), `DatabaseBackupService`, `ReminderSchedulerService`, `PomodoroService`, `AcademicAdvisorService`, `AcademicCopilotService`, validators (`81` files). |
| **`CampusMate/ViewModels/`** | `BaseViewModel`, `WorkspacePageViewModelBase`, `FilterableQueryCoordinator`, `ThemeOptionViewModel`, `GlassOptionViewModels`, `MainViewModel`, `AuthViewModel`, and page ViewModels (`20` files). |
| **`CampusMate/Views/` & `Styles/`** | `45` Views/Components `.axaml` + `9` Style `.axaml` + `App.axaml` = **`55` `.axaml` files** (`GlassBackdropView`, `ColorThemePicker`, Topbar `StudentAvatar`, split `AuthView` & all theme-aware surfaces verified). |
| **`CampusMate.Tests/`** | Isolated `xunit.v3` + `Avalonia.Headless.XUnit` verification (`33` `.cs` files / `31` test suites / **`198 / 198` passing tests**). |
| **`docs/` & `docs/screenshots/`** | `129` guides in `docs/` (`135` repo `.md` total incl. `.github/PULL_REQUEST_TEMPLATE.md`) + **`38` Skia screenshots** (incl. `6` Glassmorphism PNGs). |
| **`scripts/` & `releases/`** | Multi-platform packaging scripts (`package-macos.sh`, `package-windows.ps1`, `installer-windows.iss`) outputting to git-ignored `releases/`. |
