# 10 — System Architecture (CampusMate v1.0.0)

CampusMate enforces strict **Model-View-ViewModel (MVVM)** layered separation where dependencies flow strictly downward (`Views -> ViewModels -> Services -> Data / Models`).

---

## 1. Architecture Diagram

```mermaid
flowchart TB
    subgraph Views["Views Layer (Avalonia AXAML - Zero Business Logic)"]
        MW["MainWindow + AppHeader"]
        PAGES["10 Page Views (Dashboard, Profile, Courses, Routine, Attendance, Assignments, Exams, Notes, StudyPlanner, Settings)"]
        COMPS["Reusable UI Kit (Cards, Forms, FormField, StatusBadge, FeedbackBanner, ConfirmationDialog, EmptyState)"]
    end

    subgraph ViewModels["ViewModels Layer (CommunityToolkit.Mvvm)"]
        MVM["MainViewModel (Singleton Shell)"]
        PVM["10 Transient Page ViewModels (BaseViewModel.OnNavigatedFrom lifecycle cleanup)"]
    end

    subgraph Infrastructure["Infrastructure & Calculators"]
        DI["ServiceRegistration (Microsoft.Extensions.DependencyInjection)"]
        NAV["NavigationService + ViewLocator"]
        CALC["Pure Calculators (AttendanceCalculator, AcademicDeadlinesCalculator, ProductivityCalculator) & AcademicValidators"]
    end

    subgraph Data["Services, EF Core 10 & SQLite"]
        SVC["11 Domain Services (Student, Course, Routine, Attendance, Assignment, Exam, Note, StudyPlanner, Dashboard, DB Init/Service)"]
        CTX["IDbContextFactory<CampusMateDbContext> + Fluent API Configs + 2 Migrations"]
        DB[("SQLite File: ~/Library/Application Support/CampusMate/campusmate.db (WAL + ForeignKeys=True)")]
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

## 2. Key Architectural Decisions

1. **Composition Root ([App.axaml.cs](../CampusMate/App.axaml.cs) & [ServiceRegistration.cs](../CampusMate/Infrastructure/ServiceRegistration.cs)):** Registers DB services, Calculators, `NavigationService`, `ThemeService`, `AppInfoService`, and `MainViewModel` as `Singleton`; registers all 10 page ViewModels as `Transient`.
2. **Short-Lived `DbContext` Factory (`IDbContextFactory<CampusMateDbContext>`):** Every service method opens a fresh short-lived `CampusMateDbContext`, preventing stale entity tracking or cross-operation locks.
3. **Explicit `ViewLocator` (`[typeof(TViewModel)] => new TView()`):** Avoids slow runtime reflection/naming magic so NativeAOT/trim-friendly compiled bindings stay predictable (`10/10` routes unit-tested).
4. **Navigation Lifecycle Hook (`BaseViewModel.OnNavigatedFrom()`):** Releases event handlers (`ThemeChanged`) and `CancellationTokenSource` tokens cleanly on leave without pinning transient objects in Microsoft root DI's `_disposables` list.
