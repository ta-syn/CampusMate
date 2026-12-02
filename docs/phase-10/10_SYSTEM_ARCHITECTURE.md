# 10 — System Architecture (CampusMate `1105976` — Phases I–XII Complete)

> **English + বাংলা বিস্তারিত আর্কিটেকচার গাইড**
> CampusMate implements strict **4-Layer MVVM (Model-View-ViewModel)** separation where dependencies flow **downward** (`Views -> ViewModels -> Services -> Data / Models`). Zero XAML views touch SQLite/SQLCipher directly.

---

## 1. Visual Layer Diagram

```mermaid
flowchart TB
    subgraph Views["Views Layer (54 AXAML Files - Zero Business Logic)"]
        MW["MainWindow + AppHeader (Command Palette Cmd+K / > + Bell) + AuthView"]
        PAGES["Page Views (Dashboard, Profile, Courses, Routine + Calendar Grid, Attendance, Assignments, Exams, Notes, StudyPlanner, Settings)"]
        COMPS["Reusable UI Kit (PagerBar, Vector Charts, Pomodoro HUD, Risk Radar, Forms, Modals)"]
    end

    subgraph ViewModels["ViewModels Layer (18 Files - CommunityToolkit.Mvvm)"]
        MVM["MainViewModel (Singleton Shell + Auth Gate) + AuthViewModel"]
        PVM["Page VMs inheriting WorkspacePageViewModelBase + FilterableQueryCoordinator (PagerBar + TryLeavePage)"]
    end

    subgraph Infrastructure["Infrastructure & Pure Logic (8 Infra + 78 Services)"]
        DI["ServiceRegistration + ViewLocator + TopLevelResolver + FileSecurityHelper (0600)"]
        CALC["Pure Calculators, Partial AcademicValidators, PasswordHasher (v2$ 600k + Lockout)"]
    end

    subgraph Data["Data Layer, EF Core 10 & SQLCipher (10 Configs, 10 Migrations)"]
        SVC["EncryptedVaultService (.cmvault Merge Sync), Backup, Advisor, Copilot, Pomodoro, Reminders"]
        CTX["IDbContextFactory<CampusMateDbContext> + CampusMateCompiledQueries + SqliteQueryExtensions + SqliteHardeningInterceptor"]
        DB[("SQLCipher AES-256 WAL + .dbkey + .prefs.json + profiles.json")]
    end

    Views --> ViewModels
    ViewModels --> SVC
    ViewModels --> CALC
    DI --> ViewModels
    DI --> SVC
    SVC --> CTX
    CTX --> DB
```

---

## 2. How Each Layer Works (`1105976`)

1. **Views (`CampusMate/Views/` & `Styles/` — `54` `.axaml` files):** Compiled `x:DataType` bindings, Obsidian Light/Dark/System themes, `<components:PagerBar />`, 30-day Monthly Calendar Grid, 7-day Timetable, `4` native vector charts, and **`220 / 220` `<Button>` elements** accessibility-verified.
2. **ViewModels (`CampusMate/ViewModels/` — `18` files):** Share `WorkspacePageViewModelBase` & `FilterableQueryCoordinator` across workspace pages for paging, filtering, CTS cancellation, loading/saving states, and `TryLeavePage` dirty-form navigation guards.
3. **Services, Security & Sync (`CampusMate/Services/` — `78` files):** Short-lived `IDbContextFactory` scopes wrapped via `DatabaseErrorTranslator.ExecuteAsync`, `v2$` `600k` PBKDF2-SHA256 + lockouts, AES-256-GCM `.cmvault` bi-directional merge sync (`MergeEncryptedVaultAsync`), atomic batch tasks, persistent `.prefs.json` notifications, Risk Radar, Pomodoro, `.ics`, opt-in AI Copilot, and zero-PII Diagnostics.
4. **Data & Infrastructure (`CampusMate/Data/` & `Infrastructure/`):** Live **SQLCipher AES-256 (`2.1.11`)** via `SqliteCipherHelper` + `.dbkey`, `SqliteHardeningInterceptor`, **`10` entity configurations**, **`9` additive migrations** + snapshot, `EF.CompileAsyncQuery` (`CampusMateCompiledQueries`), `SqliteQueryExtensions` SQL paging, and `FileSecurityHelper` (`0600` ACLs).

---

## 3. Crucial Lifecycle & Safety Patterns

- **Singleton `IDisposable` vs Transient `OnNavigatedFrom()`:** Singletons (`MainViewModel`, `ThemeService`, `App`, `SecureCredentialStore`) implement deterministic `IDisposable`, while Transient workspace pages clean up CTS tokens & listeners inside `OnNavigatedFrom()` (`NavigationService`) so Garbage Collection never stalls in root DI `_disposables`.
- **Analyzer Discipline (`Directory.Build.props`):** `<EnableNETAnalyzers>true</EnableNETAnalyzers>`, `<AnalysisLevel>latest-recommended</AnalysisLevel>`, `<Deterministic>true</Deterministic>`, and `<Nullable>enable</Nullable>` maintain **0 warnings** across Debug and Release builds.
