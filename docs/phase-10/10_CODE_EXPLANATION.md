# 10 — Final Code Explanation (Important Files Walkthrough — English + বাংলা)

> **প্রজেক্টের মূল ফাইলগুলোর সহজ ব্যাখ্যা**  
> Line-by-line overview of how **CampusMate v1.0.0** starts up, resolves services, cleans up memory, calculates academic formulas safely, and packages cleanly.

---

## 1. [CampusMate.csproj](../../CampusMate/CampusMate.csproj) & [App.axaml.cs](../../CampusMate/App.axaml.cs) (Startup & Packaging Config)

- **English:** Configures `.NET 10.0` (`WinExe`), sets `Version 1.0.0`, custom `ApplicationIcon` (`Assets\campusmate.ico`), and `RuntimeIdentifiers` (`osx-arm64`). Excludes `*.icns` from `<AvaloniaResource>` so the `113 KB` macOS Finder icon isn't embedded twice inside `CampusMate.dll`, excludes DevTools in Release builds (`Configuration != Debug`), and keeps `EFCore.Design` private.
- **বাংলা ব্যাখ্যা:** `.csproj` ফাইলই নির্ধারণ করে প্রজেক্ট কীভাবে কম্পাইল ও প্যাকেজ হবে। এখানে ভার্সন `1.0.0`, Mac কাস্টম আইকন, এবং Release মোডে DevTools বাদ দেওয়ার শর্তগুলো সেট করা হয়েছে।

```csharp
private static void InitializeDatabaseSafely(IServiceProvider serviceProvider)
{
    try
    {
        var initializer = serviceProvider.GetRequiredService<IDatabaseInitializer>();
        initializer.InitializeAsync().GetAwaiter().GetResult();
    }
    catch (DatabaseOperationException ex)
    {
        Trace.TraceError($"Database startup initialization failed: {ex.TechnicalDetails}");
    }
}
```
- **Why this matters:** Even if SQLite folder permissions fail, `MainWindow` still opens safely and **Settings** displays the translated friendly error message cleanly instead of crashing silently at startup!

---

## 2. [ServiceRegistration.cs](../../CampusMate/Infrastructure/ServiceRegistration.cs) & [ViewLocator.cs](../../CampusMate/Infrastructure/ViewLocator.cs) (DI, Auth & Routing)

- **English:** Registers `IDbContextFactory<CampusMateDbContext>`, domain/infra **Singletons** (including `IAuthService`, `IAppPreferencesService`, `IThemeService`, `AuthViewModel`, and `MainViewModel`), all `10` page ViewModels as **Transients**, and a typed delegate `Func<AppSection, BaseViewModel>`. `ViewLocator` uses an explicit static dictionary instead of reflection string matching so compiled bindings remain fast and NativeAOT/trim-safe.
- **বাংলা ব্যাখ্যা:** যখন ইউজার সফলভাবে `AuthView` থেকে লগইন করেন ও সাইডবারে বাটনে ক্লিক করেন, `NavigationService` নতুন পেজের ViewModel বানিয়ে আনে এবং `ViewLocator` ডিকশনারি দেখে ঠিক সেই ViewModel-এর জোড়া `.axaml` ভিউ (`DashboardView`, `NotesView`) স্ক্রিনে বসিয়ে দেয়।

---

## 3. Offline Auth, Theme Persistence & Memory Hygiene

- **Cryptographic Password Hashing ([PasswordHasher.cs](../../CampusMate/Services/PasswordHasher.cs)):**  
  Uses `RandomNumberGenerator.GetBytes(16)` (`128`-bit per-user salt) + `Rfc2898DeriveBytes.Pbkdf2(..., 100_000, HashAlgorithmName.SHA256, 32)` and compares hashes via `CryptographicOperations.FixedTimeEquals` to mitigate timing attacks.
- **Auth State Machine, Hardened Validation & Service ([AuthModels.cs](../../CampusMate/Models/AuthModels.cs), [AuthService.cs](../../CampusMate/Services/AuthService.cs), [AcademicValidators.cs](../../CampusMate/Services/AcademicValidators.cs)):**  
  - `GetStartupStateAsync()` inspects `Students`: empty DB -> `AuthMode.Register`, legacy passwordless student -> `AuthMode.SetPassword`, existing hashed student -> `AuthMode.Login`.
  - `RegisterAsync()` validates with `AcademicValidators.ValidateRegistration` (blocking repeated dummy inputs like `"11"`, `"111111"`, `"---"`, `"test@a.1"`, requiring `6+` char alphanumeric passwords combining letters & numbers, supporting IDs like `23-53919-3`, emails like `23-53919-3@student.aiub.edu`, and Bangla Unicode combining marks), enforces single-account creation, stores salted `PBKDF2` hashes, and signs in automatically.
  - `CompletePasswordSetupAsync()` upgrades legacy profiles in place cleanly without touching `Courses` or `Notes`.
  - `LoginAsync()` matches `StudentId` or `Email` case-insensitively and verifies via `PasswordHasher.Verify`.
  - `ChangePasswordAsync()` verifies the current password and rotates hashes cleanly at the service layer (`AuthAndPreferencesTests`); UI form wiring inside Profile/Settings is planned.
- **Cross-Module Global Search (`GlobalSearchService` + `MainViewModel` + `AppHeader` + `MainWindow`):**  
  - Typing into header `SearchField` triggers debounced (`120 ms` cancellable `CancellationTokenSource`) SQLite `LIKE` queries across `Courses`, `ClassSchedules`, `Attendances`, `Assignments`, `Exams`, `Notes`, and `StudyTasks` (`GlobalSearchService.SearchAsync`) via `MergeBalancedResults`, surfaces hits inside the floating `MainWindow` overlay with 1-click navigation (`OpenGlobalSearchResultCommand`), reopens cleanly on focus, closes via `Esc`/backdrop/`×`, and resets cleanly on `Logout`.
- **Workspace Lock Gate & Profile Sync ([MainViewModel.cs](../../CampusMate/ViewModels/MainViewModel.cs), [AuthViewModel.cs](../../CampusMate/ViewModels/AuthViewModel.cs), [StudentService.cs](../../CampusMate/Services/StudentService.cs)):**  
  - `MainViewModel` locks `NavigateCommand` / `OpenProfileCommand` whenever `!IsAuthenticated`, displays `AuthView` (`ShowAuthGate`), unlocks directly into `Dashboard`, and on `LogoutCommand` calls `_navigationService.Reset()` (triggering `CurrentPage?.OnNavigatedFrom()`) + clears active auth cleanly.
  - `StudentService.UpdateProfileAsync()` updates identity fields while preserving `PasswordHash`/`PasswordSalt` and notifies `SyncAuthenticatedStudent(...)` so the sidebar footer refreshes live; `DeleteProfileAsync()` calls `Logout()` if the deleted row was signed in.
- **Persistent Theme Preferences ([AppPreferencesService.cs](../../CampusMate/Services/AppPreferencesService.cs), [ThemeService.cs](../../CampusMate/Services/ThemeService.cs)):**  
  Stores `ThemeMode` JSON at `$"{DatabaseFilePath}.prefs.json"` (`campusmate.db.prefs.json` beside the DB; test temp paths auto-isolate cleanly). `LoadThemeMode()` falls back safely to `AppThemeMode.Light` on missing or corrupt JSON, and `[ActivatorUtilitiesConstructor]` restores saved themes on startup without rewriting disk unnecessarily.

```csharp
if (!ReferenceEquals(previousPage, nextPage))
{
    previousPage?.OnNavigatedFrom();
}
```
- **English (`BUG-02` + `BUG-08`):** Calling `OnNavigatedFrom()` instead of implementing `IDisposable` on root-resolved Transient ViewModels avoids Microsoft DI keeping old visited pages trapped in `_disposables` — letting GC collect old screens immediately while detaching `ThemeChanged` & search cancellation tokens (`NavigationService.Reset()` triggers cleanup automatically on Sign Out too)!
- **বাংলা ব্যাখ্যা:** নতুন যুক্ত হওয়া অফলাইন `PBKDF2-SHA256` রেজিস্ট্রেশন/লগইন, `AuthViewModel` ও `MainViewModel`-এর লক গেট, প্রোফাইল ডিলিটে অটো-লগআউট, স্থায়ী থিম প্রেফারেন্স (`campusmate.db.prefs.json`), এবং `OnNavigatedFrom()` মেমোরি ক্লিনআপ কীভাবে একসাথে কাজ করে তা এখানে কোডসহ ব্যাখ্যা করা হয়েছে।

---

## 4. Shared Calculators & [AcademicValidators.cs](../../CampusMate/Services/AcademicValidators.cs)

- **Pure Static Calculators (ডাটাবেস-মুক্ত গণনা):**
  - `AttendanceCalculator`: `(Present / (Present + Absent + Late)) * 100` (`N/A` on `0`) & interval overlap `newStart < existingEnd && newEnd > existingStart`.
  - `AcademicDeadlinesCalculator`: Calendar-date normalization preventing timezone off-by-one bugs + separating submitted assignments from Overdue.
  - `ProductivityCalculator`: `(Completed / Total) * 100` & Monday-start modulo arithmetic across Dec/Jan transitions.
- **`AcademicValidators.BuildContainsLikePattern` (`BUG-04`):** Escapes `\` first (`\ -> \\`), then `% -> \%`, then `_ -> \_` before passing `ESCAPE '\'` cleanly to EF Core SQLite.
