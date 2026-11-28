# Project Structure — CampusMate

এই ডকুমেন্টে **Phase 05 (Student & Course Management)** পর্যন্ত `/Users/nishan/CampusMate`-এর প্রতিটি ফোল্ডার ও ফাইলের অবস্থান, কাজ ও status **English + বাংলা**-তে দেওয়া হয়েছে।

---

## Directory Tree (Phase 05)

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
│       ├── course-form-dark.png
│       ├── courses-dark.png
│       ├── courses-light.png
│       ├── dashboard-dark.png
│       ├── dashboard-light.png
│       ├── profile-form-light.png
│       ├── profile-light.png
│       └── settings-patterns-dark.png
├── CampusMate/                             # মূল Avalonia C# ডেস্কটপ অ্যাপ (.NET 10 LTS)
│   ├── CampusMate.csproj
│   ├── Program.cs
│   ├── App.axaml                           # Tokens, Icons, Fluent2Theme, AppStyles & ViewLocator
│   ├── App.axaml.cs                        # DI Composition Root + Safe DB Startup Init
│   ├── app.manifest
│   ├── Assets/avalonia-logo.ico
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
│   │       └── CampusMateDbContextModelSnapshot.cs
│   ├── Infrastructure/
│   │   ├── IconResourceConverter.cs        # IconKey -> StreamGeometry IValueConverter
│   │   ├── ServiceRegistration.cs          # DI + AddDbContextFactory registration
│   │   └── ViewLocator.cs                  # Explicit ViewModel -> View resolver
│   ├── Models/
│   │   ├── AppSection.cs                   # ১০টি navigation section enum
│   │   ├── AppThemeMode.cs                 # Light / Dark enum
│   │   ├── AcademicInputs.cs               # StudentInput, CourseInput, Filters, Sort (Phase 05)
│   │   ├── Assignment.cs                   # Course assignment entity
│   │   ├── Attendance.cs                   # Class attendance entity
│   │   ├── ClassSchedule.cs                # Weekly routine slot entity
│   │   ├── Course.cs                       # Course root entity
│   │   ├── CourseListItem.cs               # UI course projection & combo options (Phase 05)
│   │   ├── DashboardPreviewModels.cs       # Sample preview records (Phase 03)
│   │   ├── DatabaseEnums.cs                # AttendanceStatus, AssignmentStatus, TaskPriority, ExamType
│   │   ├── DatabaseHealthStatus.cs         # DB health & migration summary record
│   │   ├── Exam.cs                         # Course exam entity
│   │   ├── Note.cs                         # Optional course-linked note entity
│   │   ├── SemanticTone.cs                 # Neutral / Primary / Accent / Success / Warning / Danger
│   │   ├── Student.cs                      # Student profile entity
│   │   └── StudyTask.cs                    # Personal study task entity
│   ├── Services/
│   │   ├── AcademicValidators.cs           # Shared Student & Course validation (Phase 05)
│   │   ├── IAppInfoService.cs & AppInfoService.cs
│   │   ├── ICourseService.cs & CourseService.cs
│   │   ├── IDashboardPreviewService.cs & DashboardPreviewService.cs
│   │   ├── IDatabaseInitializer.cs & DatabaseInitializer.cs
│   │   ├── IDatabaseService.cs & DatabaseService.cs
│   │   ├── INavigationService.cs & NavigationService.cs
│   │   ├── IStudentService.cs & StudentService.cs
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
│   │   ├── DashboardViewModel.cs           # Sample Dashboard data + Welcome greeting
│   │   ├── ProfileViewModel.cs             # Active Student Profile CRUD + validation (Phase 05)
│   │   ├── CoursesViewModel.cs             # Courses CRUD, search, filter, sort (Phase 05)
│   │   ├── SettingsViewModel.cs            # Live theme switching, SQLite DB status & UI patterns
│   │   └── (Routine..StudyPlanner)ViewModel.cs
│   └── Views/
│       ├── MainWindow.axaml(.cs)           # Grouped sidebar + AppHeader + ContentControl
│       ├── Components/                     # Reusable Phase 03 & Phase 05 UI Kit
│       │   ├── AppHeader.axaml(.cs)
│       │   ├── ConfirmationDialog.axaml(.cs)
│       │   ├── CourseCard.axaml(.cs)
│       │   ├── CourseForm.axaml(.cs)
│       │   ├── EmptyState.axaml(.cs)
│       │   ├── FeedbackBanner.axaml(.cs)
│       │   ├── FormField.cs
│       │   ├── LoadingState.axaml(.cs)
│       │   ├── PageContainer.cs
│       │   ├── SearchField.axaml(.cs)
│       │   ├── SectionHeader.axaml(.cs)
│       │   ├── StatusBadge.axaml(.cs)
│       │   ├── StudentProfileCard.axaml(.cs)
│       │   ├── StudentProfileForm.axaml(.cs)
│       │   └── SummaryCard.axaml(.cs)
│       ├── Shared/PageShellControl.axaml(.cs)
│       └── (Dashboard..Settings)/*View.axaml(.cs)
└── CampusMate.Tests/                       # xunit.v3 + Avalonia.Headless.XUnit (৪৫টি test)
    ├── CampusMate.Tests.csproj
    ├── TestAppBuilder.cs                   # Skia + Headless test application setup
    ├── BaseViewModelTests.cs
    ├── NavigationServiceTests.cs
    ├── MainViewModelTests.cs
    ├── ViewLocatorAndDiTests.cs
    ├── ThemeAndDashboardTests.cs
    ├── HeadlessUiRenderTests.cs            # Render, theme switch, resize & PNG capture tests
    ├── DatabaseTests.cs                    # Isolated SQLite persistence, constraints & error tests
    ├── StudentProfileManagementTests.cs    # Student service & ProfileViewModel tests (Phase 05)
    └── CourseManagementTests.cs          # Course CRUD, search, filter, sort & FK tests (Phase 05)
```

---

## Runtime Database Location (Outside Git Repository)
- **macOS Local SQLite File:** `~/Library/Application Support/CampusMate/campusmate.db` (created and migrated safely at runtime / via `dotnet ef database update`, never committed to source control).
