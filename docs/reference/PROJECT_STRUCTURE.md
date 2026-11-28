# Project Structure — CampusMate

এই ডকুমেন্টে **Phase 10 — Final Production & University Submission (`v1.0.0`)** পর্যন্ত `/Users/nishan/CampusMate`-এর প্রতিটি ফোল্ডার ও ফাইলের অবস্থান, কাজ ও status **English + বাংলা**-তে দেওয়া হয়েছে।

---

## Directory Tree (Final Release `v1.0.0`)

```text
CampusMate/                                 # Workspace & Git Root (/Users/nishan/CampusMate)
├── .gitignore
├── CampusMate.sln
├── README.md
├── docs/                                   # English + বাংলা ডকুমেন্টেশন ও বাস্তব screenshots
│   ├── 01_ENVIRONMENT_SETUP.md
│   ├── 01_PROJECT_SETUP_EXPLAINED.md
│   ├── 02_PROJECT_ARCHITECTURE.md
│   ├── 02_MVVM_EXPLAINED.md
│   ├── 03_UI_UX_DESIGN_SYSTEM.md
│   ├── 03_XAML_GUIDE.md
│   ├── 04_CODE_EXPLANATION.md
│   ├── 04_DATABASE_ARCHITECTURE.md
│   ├── 04_EF_CORE_EXPLAINED.md
│   ├── 04_LEARNING_NOTES.md
│   ├── 04_SQLITE_SETUP.md
│   ├── 04_VIVA_QUESTIONS.md
│   ├── 05_CODE_EXPLANATION.md
│   ├── 05_COURSE_MANAGEMENT.md
│   ├── 05_CRUD_OPERATIONS_EXPLAINED.md
│   ├── 05_DATABASE_INTEGRATION.md
│   ├── 05_FORM_VALIDATION_GUIDE.md
│   ├── 05_LEARNING_NOTES.md
│   ├── 05_MVVM_DATA_FLOW.md
│   ├── 05_SEARCH_FILTER_SORT.md
│   ├── 05_STUDENT_MANAGEMENT.md
│   ├── 05_TESTING_REPORT.md
│   ├── 05_UI_COMPONENTS_EXPLAINED.md
│   ├── 05_VIVA_QUESTIONS.md
│   ├── 06_ATTENDANCE_CALCULATION.md
│   ├── 06_ATTENDANCE_MANAGEMENT.md
│   ├── 06_CLASS_ROUTINE_MANAGEMENT.md
│   ├── 06_CODE_EXPLANATION.md
│   ├── 06_DASHBOARD_INTEGRATION.md
│   ├── 06_DATABASE_INTEGRATION.md
│   ├── 06_LEARNING_NOTES.md
│   ├── 06_MVVM_DATA_FLOW.md
│   ├── 06_SCHEDULE_CONFLICT_DETECTION.md
│   ├── 06_TESTING_REPORT.md
│   ├── 06_UI_COMPONENTS_EXPLAINED.md
│   ├── 06_VIVA_QUESTIONS.md
│   ├── 07_ASSIGNMENT_MANAGEMENT.md
│   ├── 07_ASSIGNMENT_STATUS_SYSTEM.md
│   ├── 07_CODE_EXPLANATION.md
│   ├── 07_DASHBOARD_INTEGRATION.md
│   ├── 07_DATABASE_INTEGRATION.md
│   ├── 07_DEADLINE_TRACKING.md
│   ├── 07_EXAM_MANAGEMENT.md
│   ├── 07_EXAM_SCHEDULING.md
│   ├── 07_LEARNING_NOTES.md
│   ├── 07_MVVM_DATA_FLOW.md
│   ├── 07_TESTING_REPORT.md
│   ├── 07_UI_COMPONENTS_EXPLAINED.md
│   ├── 07_VIVA_QUESTIONS.md
│   ├── 08_CODE_EXPLANATION.md
│   ├── 08_DAILY_PLANNING.md
│   ├── 08_DASHBOARD_INTEGRATION.md
│   ├── 08_DATABASE_INTEGRATION.md
│   ├── 08_LEARNING_NOTES.md
│   ├── 08_MVVM_DATA_FLOW.md
│   ├── 08_NOTES_MANAGEMENT.md
│   ├── 08_NOTES_ORGANIZATION.md
│   ├── 08_NOTE_EDITOR_EXPLAINED.md
│   ├── 08_STUDY_PLANNER.md
│   ├── 08_STUDY_PROGRESS_CALCULATION.md
│   ├── 08_TESTING_REPORT.md
│   ├── 08_UI_COMPONENTS_EXPLAINED.md
│   ├── 08_VIVA_QUESTIONS.md
│   ├── 08_WEEKLY_PLANNING.md
│   ├── 09_ACCESSIBILITY_REVIEW.md
│   ├── 09_BUG_FIX_LOG.md
│   ├── 09_CODE_EXPLANATION.md
│   ├── 09_CODE_QUALITY_REPORT.md
│   ├── 09_DATABASE_TESTING.md
│   ├── 09_DATA_INTEGRITY_REPORT.md
│   ├── 09_EDGE_CASE_TESTING.md
│   ├── 09_ERROR_HANDLING_AUDIT.md
│   ├── 09_INTEGRATION_TESTING_GUIDE.md
│   ├── 09_LEARNING_NOTES.md
│   ├── 09_MANUAL_TEST_CHECKLIST.md
│   ├── 09_PERFORMANCE_REVIEW.md
│   ├── 09_QA_MASTER_REPORT.md
│   ├── 09_REGRESSION_TEST_REPORT.md
│   ├── 09_SECURITY_REVIEW.md
│   ├── 09_TESTING_STRATEGY.md
│   ├── 09_UI_TESTING_GUIDE.md
│   ├── 09_UNIT_TESTING_GUIDE.md
│   ├── 09_VIVA_QUESTIONS.md
│   ├── 10_BACKUP_AND_DATA_SAFETY.md
│   ├── 10_BUILD_AND_RUN_GUIDE.md
│   ├── 10_CODE_EXPLANATION.md
│   ├── 10_COMPLETE_FEATURE_GUIDE.md
│   ├── 10_DATABASE_GUIDE.md
│   ├── 10_FINAL_PROJECT_OVERVIEW.md
│   ├── 10_FINAL_PROJECT_REPORT.md
│   ├── 10_FINAL_QA_REPORT.md
│   ├── 10_FINAL_TEST_REPORT.md
│   ├── 10_INSTALLATION_GUIDE.md
│   ├── 10_KNOWN_LIMITATIONS.md
│   ├── 10_PROJECT_LEARNING_SUMMARY.md
│   ├── 10_RELEASE_AND_PACKAGING.md
│   ├── 10_SYSTEM_ARCHITECTURE.md
│   ├── 10_TECHNOLOGY_STACK.md
│   ├── 10_TROUBLESHOOTING.md
│   ├── 10_UNIVERSITY_SUBMISSION_CHECKLIST.md
│   ├── 10_USER_MANUAL.md
│   ├── 10_VIVA_PREPARATION.md
│   ├── ACCESSIBILITY_GUIDE.md
│   ├── ARCHITECTURE_DECISIONS.md
│   ├── CODE_EXPLANATION.md
│   ├── COMMAND_REFERENCE.md
│   ├── DASHBOARD_EXPLAINED.md
│   ├── DATA_PERSISTENCE_GUIDE.md
│   ├── DATABASE_ERROR_HANDLING.md
│   ├── DATABASE_RELATIONSHIPS.md
│   ├── DATABASE_SCHEMA.md
│   ├── DATABASE_TESTING_GUIDE.md
│   ├── DEPENDENCY_INJECTION_GUIDE.md
│   ├── LEARNING_NOTES.md
│   ├── MIGRATIONS_GUIDE.md
│   ├── NAVIGATION_SYSTEM.md
│   ├── PROJECT_STRUCTURE.md
│   ├── REUSABLE_COMPONENTS.md
│   ├── TECHNOLOGY_STACK.md
│   ├── THEME_SYSTEM.md
│   └── screenshots/                        # Avalonia Headless Skia দ্বারা ক্যাপচার করা PNG স্ক্রিনশট
│       ├── assignment-form-light.png
│       ├── assignments-dark.png
│       ├── assignments-light.png
│       ├── attendance-dark.png
│       ├── attendance-light.png
│       ├── course-form-dark.png
│       ├── courses-dark.png
│       ├── courses-light.png
│       ├── dashboard-dark.png
│       ├── dashboard-light.png
│       ├── exam-form-light.png
│       ├── exams-dark.png
│       ├── exams-light.png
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
│   │   ├── campusmate-icon.png             # Branded 512px icon preview asset
│   │   └── campusmate.ico                  # Branded multi-size desktop Window icon
│   ├── Data/                               # EF Core + SQLite Infrastructure (Phase 04)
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
│   │   └── Migrations/                     # EF Core Code-First Migrations
│   │       ├── 20261128153532_InitialCreate.cs
│   │       ├── 20261128153532_InitialCreate.Designer.cs
│   │       ├── 20261128164359_AddNotePinning.cs
│   │       ├── 20261128164359_AddNotePinning.Designer.cs
│   │       └── CampusMateDbContextModelSnapshot.cs
│   ├── Infrastructure/
│   │   ├── IconResourceConverter.cs        # IconKey -> StreamGeometry IValueConverter
│   │   ├── ServiceRegistration.cs          # DI + AddDbContextFactory registration
│   │   └── ViewLocator.cs                  # Explicit ViewModel -> View resolver
│   ├── Models/
│   │   ├── AppSection.cs                   # ১০টি navigation section enum
│   │   ├── AppThemeMode.cs                 # Light / Dark enum
│   │   ├── AcademicInputs.cs               # StudentInput, CourseInput, Filters, Sort (Phase 05)
│   │   ├── AcademicScheduleModels.cs       # Routine/Attendance/Dashboard SQLite models (Phase 06–08)
│   │   ├── AssignmentExamModels.cs         # Assignment & Exam inputs, filter/sort & countdowns (Phase 07)
│   │   ├── ProductivityModels.cs           # Note & StudyTask inputs, filters, sorts, day columns & summaries (Phase 08)
│   │   ├── Assignment.cs                   # Course assignment entity
│   │   ├── Attendance.cs                   # Class attendance entity
│   │   ├── ClassSchedule.cs                # Weekly routine slot entity
│   │   ├── Course.cs                       # Course root entity
│   │   ├── CourseListItem.cs               # UI course projection & combo options (Phase 05)
│   │   ├── DashboardPreviewModels.cs       # Sample preview records (Phase 03)
│   │   ├── DatabaseEnums.cs                # AttendanceStatus, AssignmentStatus, TaskPriority, ExamType
│   │   ├── DatabaseHealthStatus.cs         # DB health & migration summary record
│   │   ├── Exam.cs                         # Course exam entity
│   │   ├── Note.cs                         # Optional course-linked note entity (+ IsPinned)
│   │   ├── SemanticTone.cs                 # Neutral / Primary / Accent / Success / Warning / Danger
│   │   ├── Student.cs                      # Student profile entity
│   │   └── StudyTask.cs                    # Personal study task entity
│   ├── Services/
│   │   ├── AcademicDeadlinesCalculator.cs  # Assignment overdue & exam countdown math (Phase 07)
│   │   ├── AcademicValidators.cs           # Shared validation across all 6 core modules (Phase 05–08)
│   │   ├── AttendanceCalculator.cs         # Shared conflict check & weighted attendance formulas
│   │   ├── ProductivityCalculator.cs       # Shared zero-safe completion math, Mon-Sun week math & task status (Phase 08)
│   │   ├── IAppInfoService.cs & AppInfoService.cs
│   │   ├── IAssignmentService.cs & AssignmentService.cs
│   │   ├── IAttendanceService.cs & AttendanceService.cs
│   │   ├── IClassRoutineService.cs & ClassRoutineService.cs
│   │   ├── ICourseService.cs & CourseService.cs
│   │   ├── IDashboardService.cs & DashboardService.cs
│   │   ├── IDatabaseInitializer.cs & DatabaseInitializer.cs
│   │   ├── IDatabaseService.cs & DatabaseService.cs
│   │   ├── IExamService.cs & ExamService.cs
│   │   ├── INavigationService.cs & NavigationService.cs
│   │   ├── INoteService.cs & NoteService.cs
│   │   ├── IStudentService.cs & StudentService.cs
│   │   ├── IStudyPlannerService.cs & StudyPlannerService.cs
│   │   └── IThemeService.cs & ThemeService.cs
│   ├── Styles/
│   │   ├── Tokens.axaml                    # Colors (Dark/Light), Spacing, Radius, Typography
│   │   ├── Icons.axaml                     # Vector StreamGeometry icon paths
│   │   └── AppStyles.axaml                 # Styles, Button states, Inputs, ControlTemplates
│   ├── ViewModels/
│   │   ├── BaseViewModel.cs
│   │   ├── PageViewModelBase.cs
│   │   ├── NavigationGroupViewModel.cs     # MAIN, ACADEMICS, PRODUCTIVITY, SYSTEM groups
│   │   ├── NavigationItemViewModel.cs      # Section, Title, IconKey, IsSelected
│   │   ├── MainViewModel.cs                # Shell, Theme toggle, Profile shortcut, Navigation
│   │   ├── DashboardViewModel.cs           # Live SQLite Dashboard snapshot & Today view (Phase 06)
│   │   ├── ProfileViewModel.cs             # Active Student Profile CRUD + validation (Phase 05)
│   │   ├── CoursesViewModel.cs             # Courses CRUD, search, filter, sort (Phase 05)
│   │   ├── RoutineViewModel.cs             # Weekly Routine CRUD, Today, conflicts (Phase 06)
│   │   ├── AttendanceViewModel.cs          # Attendance mark, duplicate guard, summaries (Phase 06)
│   │   ├── AssignmentsViewModel.cs         # Assignment CRUD, overdue alerts, filters & details (Phase 07)
│   │   ├── ExamsViewModel.cs               # Exam CRUD, countdowns, upcoming/completed split (Phase 07)
│   │   ├── NotesViewModel.cs               # Notes CRUD, pinning, search, sort, reader & discard guard (Phase 08)
│   │   ├── StudyPlannerViewModel.cs        # Daily/Weekly Study Planner CRUD, completion & progress (Phase 08)
│   │   └── SettingsViewModel.cs            # Live theme switching, SQLite DB status & UI patterns
│   └── Views/
│       ├── MainWindow.axaml(.cs)           # Grouped sidebar + AppHeader + ContentControl
│       ├── Components/                     # Reusable Phase 03, 05, 06, 07 & 08 UI Kit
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
│       │   ├── StudentProfileCard.axaml(.cs)
│       │   ├── StudentProfileForm.axaml(.cs)
│       │   ├── StudyTaskCard.axaml(.cs)
│       │   ├── StudyTaskForm.axaml(.cs)
│       │   └── SummaryCard.axaml(.cs)
│       ├── Shared/PageShellControl.axaml(.cs)
│       └── (Dashboard..Settings)/*View.axaml(.cs)
└── CampusMate.Tests/                       # xunit.v3 + Avalonia.Headless.XUnit (৬৮টি test)
    ├── CampusMate.Tests.csproj
    ├── AvaloniaUiStateCollection.cs        # Serializes global Application.Current tests
    ├── TestAppBuilder.cs                   # Skia + Headless test application setup
    ├── BaseViewModelTests.cs
    ├── NavigationServiceTests.cs
    ├── MainViewModelTests.cs
    ├── ViewLocatorAndDiTests.cs
    ├── ThemeAndDashboardTests.cs
    ├── HeadlessUiRenderTests.cs            # Render, theme switch, resize & PNG capture tests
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
│   └── package-macos.sh                    # Reproducible self-contained osx-arm64 .app/.zip/.dmg builder
└── releases/                               # Git-ignored local release outputs (.app, .zip, .dmg)
```

---

## Runtime Database Location (Outside Git Repository)
- **macOS Local SQLite File:** `~/Library/Application Support/CampusMate/campusmate.db` (created and migrated safely at runtime / via `dotnet ef database update`, never committed to source control).
