# 10 — System Architecture (CampusMate v1.0.0)

> **English + বাংলা বিস্তারিত আর্কিটেকচার গাইড**  
> CampusMate implements strict **4-Layer MVVM (Model-View-ViewModel)** separation where dependencies flow cleanly **downward** (`Views -> ViewModels -> Services -> Data / Models`). No XAML View ever touches SQLite or `DbContext`.

**বাংলা মূল ধারণা:**  
সফটওয়্যার আর্কিটেকচার মানে হলো কোডকে এমনভাবে ভাগ করা যাতে UI-এর ডিজাইন বদলালে ডাটাবেস নষ্ট না হয়, আবার ডাটাবেসের কোড বদলালে UI ভেঙে না যায়। CampusMate-এ প্রতিটি লেয়ারের কাজ আলাদা ও সুনির্দিষ্ট।

---

## 1. Visual Layer Diagram

```mermaid
flowchart TB
    subgraph Views["Views Layer (Avalonia AXAML - Zero Business Logic)"]
        MW["MainWindow + AppHeader + AuthView"]
        PAGES["10 Page Views (Dashboard, Profile, Courses, Routine, Attendance, Assignments, Exams, Notes, StudyPlanner, Settings)"]
        COMPS["Reusable UI Kit (Cards, Forms, FormField, StatusBadge, FeedbackBanner, ConfirmationDialog, EmptyState)"]
    end

    subgraph ViewModels["ViewModels Layer (CommunityToolkit.Mvvm)"]
        MVM["MainViewModel (Singleton Shell + Auth Gate) + AuthViewModel"]
        PVM["10 Transient Page ViewModels (BaseViewModel.OnNavigatedFrom lifecycle cleanup)"]
    end

    subgraph Infrastructure["Infrastructure & Pure Logic"]
        DI["ServiceRegistration + TopLevelResolver"]
        NAV["NavigationService + ViewLocator"]
        CALC["Pure Calculators, Partial AcademicValidators & PasswordHasher (PBKDF2-SHA256)"]
    end

    subgraph Data["Services, EF Core 10 & SQLite"]
        SVC["Domain & Infra Services (AuthService, DatabaseBackupService, AppPreferencesService, Student..Dashboard, DB Init/Service)"]
        CTX["IDbContextFactory<CampusMateDbContext> + 8 Entity Configs + 4 Migrations"]
        DB[("SQLite DB + .prefs.json (~Library/Application Support/CampusMate/)")]
    end

    Views --> ViewModels
    ViewModels --> SVC
    ViewModels --> CALC
    ViewModels --> NAV
    DI --> ViewModels
    DI --> SVC
    SVC --> CTX
    CTX --> DB
```

---

## 2. How Each Layer Works (প্রতিটি লেয়ারের কাজ)

1. **Views (`CampusMate/Views/` & `Styles/`):**
   - **English:** Pure `.axaml` visual markup using `x:DataType` compiled bindings and `{DynamicResource}` Light/Dark color tokens. Code-behind (`.axaml.cs`) calls only `InitializeComponent()`.
   - **বাংলা:** স্ক্রিনে কী দেখাবে তা এখানে থাকে। কোনো SQL বা ব্যবসার হিসাব এখানে লেখা নেই।
2. **ViewModels (`CampusMate/ViewModels/`):**
   - **English:** Holds UI properties (`SearchText`, `IsLoading`, `IsSaving`, form fields), `AsyncRelayCommand` actions with double-click guards (`!IsSaving`), inline error fields, and confirmation modal toggles.
   - **বাংলা:** ভিউ ও সার্ভিসের মাঝে সেতু হিসেবে কাজ করে। বাটন ক্লিকে কী হবে, লোডিং বা এরর মেসেজ কখন দেখাবে — সব এখানে নিয়ন্ত্রিত হয়।
3. **Services, Auth & Pure Calculators (`CampusMate/Services/`):**
   - **English:** Domain services orchestrate validation (`AcademicValidators`), EF Core reads (`.AsNoTracking()`, escaped `EF.Functions.Like`), and writes. `AuthService` and `PasswordHasher` enforce salted `PBKDF2-SHA256` (`100,000` iterations) offline accounts, `AppPreferencesService` persists Light/Dark preferences to `campusmate.db.prefs.json`, and pure static calculators compute Attendance `%`, Overdue/Countdown dates, Conflict intervals, and Weekly Planner progress deterministically.
   - **বাংলা:** আসল নিয়ম-কানুন, অফলাইন `PBKDF2` পাসওয়ার্ড যাচাই, থিম প্রেফারেন্স সেভ ও ডাটাবেস লেনদেন এখানে হয়। ক্যালকুলেটর ক্লাসগুলো পুরোপুরি স্ট্যাটিক ও ডাটাবেস-মুক্ত হওয়ায় মিলিসেকেন্ডে ইউনিট টেস্ট করা যায়।
4. **Data & Infrastructure (`CampusMate/Data/`, `Infrastructure/`):**
   - **English:** `CampusMateDbContext`, Fluent configurations, `4` Code-First migrations (`InitialCreate`, `AddNotePinning`, `AddStudentAuthentication`, `AddStudentAvatar`), semantic `DatabaseErrorTranslator`, explicit `ViewLocator`, and DI `ServiceRegistration`.

---

## 3. Crucial Design Patterns Explained

### A. Composition Root & Lifetimes ([ServiceRegistration.cs](../../CampusMate/Infrastructure/ServiceRegistration.cs))
- **`Singleton`:** `MainViewModel`, `AuthViewModel`, `INavigationService`, `IAuthService`, `IDatabaseBackupService`, `IDatabaseFilePicker`, `IGlobalSearchService`, `IProfileImagePicker`, `IAppPreferencesService`, `IThemeService`, `IAppInfoService`, `IDatabasePathProvider`, and domain services share one stateless or global instance for the app's entire run (with `MainViewModel` and `ThemeService` implementing `IDisposable` cleanly at shutdown alongside `App.axaml.cs`'s `InitializeDesktopShellAsync` startup CTS).
- **`Transient`:** All 10 Page ViewModels (`DashboardViewModel`..`SettingsViewModel`) are created fresh on each navigation click so stale form validation or scroll states never carry over accidentally (and `NavigationService.Reset()` cleans up the active page cleanly upon Logout).

### B. Lifecycle Cleanup Hook (`OnNavigatedFrom()`) vs `IDisposable`
- **Problem Solved (`BUG-08`):** Implementing `IDisposable` directly on Transient objects resolved from root Microsoft DI causes the root container (`_disposables`) to hold them permanently in RAM!
- **Solution ([BaseViewModel.cs](../../CampusMate/ViewModels/BaseViewModel.cs) & [NavigationService.cs](../../CampusMate/Services/NavigationService.cs)):**
  ```csharp
  if (!ReferenceEquals(previousPage, nextPage))
  {
      previousPage?.OnNavigatedFrom();
  }
  ```
- **বাংলা ব্যাখ্যা:** এক পেজ থেকে অন্য পেজে গেলে `NavigationService` স্বয়ংক্রিয়ভাবে আগের পেজের `OnNavigatedFrom()` কল করে ইভেন্ট (`ThemeChanged`) ও চলমান সার্চ `CancellationToken` মুক্ত করে দেয় — ফলে .NET Garbage Collector পুরোনো পেজ মেমোরি থেকে পরিষ্কার করতে পারে।
