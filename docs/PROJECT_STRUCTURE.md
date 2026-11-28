# Project Structure — CampusMate

এই ডকুমেন্টে **Phase 03 (Premium UI/UX & Design System)** পর্যন্ত `/Users/nishan/CampusMate`-এর প্রতিটি ফোল্ডার ও ফাইলের অবস্থান, কাজ ও status **English + বাংলা**-তে দেওয়া হয়েছে।

---

## Directory Tree (Phase 03)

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
│   ├── ACCESSIBILITY_GUIDE.md
│   ├── ARCHITECTURE_DECISIONS.md
│   ├── CODE_EXPLANATION.md
│   ├── COMMAND_REFERENCE.md
│   ├── DEPENDENCY_INJECTION_GUIDE.md
│   ├── LEARNING_NOTES.md
│   ├── NAVIGATION_SYSTEM.md
│   ├── PROJECT_STRUCTURE.md
│   ├── REUSABLE_COMPONENTS.md
│   ├── TECHNOLOGY_STACK.md
│   ├── THEME_SYSTEM.md
│   └── screenshots/                        # Avalonia Headless Skia দ্বারা ক্যাপচার করা PNG স্ক্রিনশট
│       ├── dashboard-light.png
│       ├── dashboard-dark.png
│       ├── courses-light.png
│       └── settings-patterns-dark.png
├── CampusMate/                             # মূল Avalonia C# ডেস্কটপ অ্যাপ (.NET 10 LTS)
│   ├── CampusMate.csproj
│   ├── Program.cs
│   ├── App.axaml                           # Tokens, Icons, Fluent2Theme, AppStyles & ViewLocator
│   ├── App.axaml.cs                        # DI Composition Root
│   ├── app.manifest
│   ├── Assets/avalonia-logo.ico
│   ├── Infrastructure/
│   │   ├── IconResourceConverter.cs        # IconKey -> StreamGeometry IValueConverter
│   │   ├── ServiceRegistration.cs          # DI container registration
│   │   └── ViewLocator.cs                  # Explicit ViewModel -> View resolver
│   ├── Models/
│   │   ├── AppSection.cs                   # ১০টি navigation section enum
│   │   ├── AppThemeMode.cs                 # Light / Dark enum
│   │   ├── DashboardPreviewModels.cs       # Sample preview records (Phase 03)
│   │   └── SemanticTone.cs                 # Neutral / Primary / Accent / Success / Warning / Danger
│   ├── Services/
│   │   ├── IAppInfoService.cs & AppInfoService.cs
│   │   ├── IDashboardPreviewService.cs & DashboardPreviewService.cs
│   │   ├── INavigationService.cs & NavigationService.cs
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
│   │   ├── SettingsViewModel.cs            # Live theme switching, system info & UI patterns
│   │   └── (Profile..StudyPlanner)ViewModel.cs
│   └── Views/
│       ├── MainWindow.axaml(.cs)           # Grouped sidebar + AppHeader + ContentControl
│       ├── Components/                     # Reusable Phase 03 UI Kit
│       │   ├── AppHeader.axaml(.cs)
│       │   ├── EmptyState.axaml(.cs)
│       │   ├── FormField.cs
│       │   ├── LoadingState.axaml(.cs)
│       │   ├── PageContainer.cs
│       │   ├── SearchField.axaml(.cs)
│       │   ├── SectionHeader.axaml(.cs)
│       │   ├── StatusBadge.axaml(.cs)
│       │   └── SummaryCard.axaml(.cs)
│       ├── Shared/PageShellControl.axaml(.cs)
│       └── (Dashboard..Settings)/*View.axaml(.cs)
└── CampusMate.Tests/                       # xunit.v3 + Avalonia.Headless.XUnit (৩১টি test)
    ├── CampusMate.Tests.csproj
    ├── TestAppBuilder.cs                   # Skia + Headless test application setup
    ├── BaseViewModelTests.cs
    ├── NavigationServiceTests.cs
    ├── MainViewModelTests.cs
    ├── ViewLocatorAndDiTests.cs
    ├── ThemeAndDashboardTests.cs
    └── HeadlessUiRenderTests.cs            # Render, theme switch, resize & PNG capture tests
```

---

## Reserved Folder (এখনো তৈরি করা হয়নি)
- **`CampusMate/Data/`:** **Master Prompt 04**-এ SQLite + Entity Framework Core `DbContext` ও migrations-এর জন্য সংরক্ষিত।
