# 10 — Final Code Explanation (Important Production Files)

Complete beginner-friendly walkthrough of how key **CampusMate v1.0.0** files connect together in production.

---

## 1. [CampusMate.csproj](../CampusMate/CampusMate.csproj) & [App.axaml.cs](../CampusMate/App.axaml.cs)
- **`CampusMate.csproj`** configures `.NET 10.0` (`WinExe`), sets Release metadata (`Version = 1.0.0`, `Product`, `RuntimeIdentifiers = osx-arm64`, `ApplicationIcon = Assets\campusmate.ico`), embeds `Assets/**` (while excluding `*.icns` so macOS Finder icon isn't duplicated inside the managed DLL), excludes debug-only `AvaloniaUI.DiagnosticsSupport` in Release builds, and pins `EFCore.Design` as `<PrivateAssets>all</PrivateAssets>`.
- **`App.axaml.cs`** builds the DI container via `ServiceRegistration.ConfigureServices(services)`, safely calls `InitializeDatabaseSafely` before displaying `MainWindow`, sets `DataContext = mainViewModel`, and disposes `_serviceProvider` cleanly when `desktop.Exit` fires.

---

## 2. [ServiceRegistration.cs](../CampusMate/Infrastructure/ServiceRegistration.cs) & [ViewLocator.cs](../CampusMate/Infrastructure/ViewLocator.cs)
- **`ServiceRegistration`** wires `IDatabasePathProvider` (production AppData path vs isolated test path), `AddDbContextFactory<CampusMateDbContext>`, all **11 Services** (`Singleton`), `MainViewModel` (`Singleton`), and all **10 Page ViewModels** (`Transient`) plus the typed `Func<AppSection, BaseViewModel>` delegate factory.
- **`ViewLocator`** maps each `BaseViewModel` subclass cleanly via an explicit dictionary to its concrete Avalonia View (`[typeof(DashboardViewModel)] => new DashboardView()`), returning a clear diagnostic `Border` if any route is missing.

---

## 3. [BaseViewModel.cs](../CampusMate/ViewModels/BaseViewModel.cs) & [NavigationService.cs](../CampusMate/Services/NavigationService.cs)
- When transitioning away from any screen, `NavigationService.NavigateTo(section)` calls `previousPage?.OnNavigatedFrom()`.
- `SettingsViewModel` uses this to detach `ThemeChanged`, and 6 query-filtering ViewModels cancel & dispose active `_queryCts` tokens cleanly without pinning instances in root DI's `_disposables` collection (`BUG-02` + `BUG-08`).

---

## 4. Domain Calculators & Validation ([AcademicValidators.cs](../CampusMate/Services/AcademicValidators.cs))
- Pure static helpers keep business formulas free of UI or database side effects:
  - **`AttendanceCalculator`**: `Present / (Present + Absent + Late) * 100` (`N/A` on 0), weighted overall summary, and routine interval overlap (`newStart < existingEnd && newEnd > existingStart`).
  - **`AcademicDeadlinesCalculator`**: local-date normalization, Submitted exclusion from Overdue, and exact Exam calendar countdowns.
  - **`ProductivityCalculator`**: `(Completed / Total) * 100` (`N/A` on 0) and Monday-start weekly anchoring (`((int)dayOfWeek + 6) % 7`).
  - **`AcademicValidators`**: validates every input field with property-keyed `InputValidationException` maps and escapes `\`, `%`, `_` (`BuildContainsLikePattern`) for safe SQL `LIKE` queries.
