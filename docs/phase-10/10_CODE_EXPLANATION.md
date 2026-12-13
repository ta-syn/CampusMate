# 10 — Final Code Explanation (Important Files Walkthrough — English + বাংলা)

> **প্রজেক্টের মূল ফাইলগুলোর সহজ ব্যাখ্যা (`main`)**
> Line-by-line overview of how **CampusMate (`v1.5.0` — Phases I–XII + Glassmorphism Studio Complete)** starts up, encrypts storage with **SQLCipher**, cleans up memory, calculates academic formulas safely, pages queries via `PagerBar`, renders translucent glass backdrops, and packages cleanly.

---

## 1. [CampusMate.csproj](../../CampusMate/CampusMate.csproj) & [App.axaml.cs](../../CampusMate/App.axaml.cs) (Startup & Packaging Config)

- **English:** Configures `.NET 10.0` (`WinExe`), sets `Version 1.5.0`, custom `ApplicationIcon` (`Assets\campusmate.ico`), and `RuntimeIdentifiers` (`osx-arm64;win-x64;win-arm64`), alongside `Directory.Build.props` (`latest-recommended` analyzers, `Deterministic` builds) and `SQLitePCLRaw.bundle_e_sqlcipher` (`2.1.11`). Excludes `*.icns` from `<AvaloniaResource>` so the multi-resolution macOS Finder icon isn't embedded twice inside `CampusMate.dll`, excludes DevTools in Release builds (`Configuration != Debug`), and keeps `EFCore.Design` private.
- **বাংলা ব্যাখ্যা:** `.csproj` ও `Directory.Build.props` ফাইলই নির্ধারণ করে প্রজেক্ট কীভাবে কম্পাইল ও প্যাকেজ হবে (`0` warnings, SQLCipher, Mac/Windows আইকন, Release মোডে DevTools বাদ)।

```csharp
public static async Task InitializeDesktopShellAsync(
    Window mainWindow,
    IServiceProvider serviceProvider,
    CancellationToken cancellationToken = default)
{
    try
    {
        var initializer = serviceProvider.GetRequiredService<IDatabaseInitializer>();
        await Task.Run(() => initializer.InitializeAsync(cancellationToken), cancellationToken);
    }
    catch (OperationCanceledException)
    {
        return;
    }
    catch (DatabaseOperationException ex)
    {
        Trace.TraceError($"Database startup initialization failed: {ex.TechnicalDetails}");
    }

    mainWindow.DataContext = serviceProvider.GetRequiredService<MainViewModel>();
}
```
- **Why this matters:** While SQLite initializes off the UI thread via `Task.Run`, `MainWindow` renders `StartupLoadingPanel` cleanly (no UI-thread `.GetAwaiter().GetResult()` stall), and even if folder permissions fail, `MainWindow` transitions safely to Settings with a friendly diagnostic banner!

---

## 2. [ServiceRegistration.cs](../../CampusMate/Infrastructure/ServiceRegistration.cs) & [ViewLocator.cs](../../CampusMate/Infrastructure/ViewLocator.cs) (DI, Auth & Routing)

- **English:** Registers `IDbContextFactory<CampusMateDbContext>`, domain/infra **Singletons** (including `IAuthService`, `IAppPreferencesService`, `IThemeService`, `AuthViewModel`, and `MainViewModel`), all `10` page ViewModels as **Transients**, and a typed delegate `Func<AppSection, BaseViewModel>`. `ViewLocator` uses an explicit static dictionary instead of reflection string matching so compiled bindings remain fast and NativeAOT/trim-safe.
- **বাংলা ব্যাখ্যা:** যখন ইউজার সফলভাবে `AuthView` থেকে লগইন করেন ও সাইডবারে বাটনে ক্লিক করেন, `NavigationService` নতুন পেজের ViewModel বানিয়ে আনে এবং `ViewLocator` ডিকশনারি দেখে ঠিক সেই ViewModel-এর জোড়া `.axaml` ভিউ (`DashboardView`, `NotesView`) স্ক্রিনে বসিয়ে দেয়।

---

## 3. Offline Auth, Theme Persistence & Memory Hygiene

- **Cryptographic Password Hashing ([PasswordHasher.cs](../../CampusMate/Services/PasswordHasher.cs)):**
  Uses `RandomNumberGenerator.GetBytes(16)` (`128`-bit per-user salt) + `Rfc2898DeriveBytes.Pbkdf2(..., 100_000, HashAlgorithmName.SHA256, 32)` and compares hashes via `CryptographicOperations.FixedTimeEquals` to mitigate timing attacks.
- **Auth State Machine, Hardened Validation & Service ([AuthModels.cs](../../CampusMate/Models/AuthModels.cs), [AuthService.cs](../../CampusMate/Services/AuthService.cs), [AcademicValidators.AuthAndProfile.cs](../../CampusMate/Services/AcademicValidators.AuthAndProfile.cs)):**
  - `GetStartupStateAsync()` inspects `Students`: empty DB -> `AuthMode.Register`, legacy passwordless student -> `AuthMode.SetPassword`, existing hashed student -> `AuthMode.Login`.
  - `RegisterAsync()` validates with `AcademicValidators.ValidateRegistration` (blocking repeated dummy inputs like `"11"`, `"111111"`, `"---"`, `"test@a.1"`, requiring `6+` char alphanumeric passwords combining letters & numbers, supporting IDs like `23-53919-3`, emails like `23-53919-3@student.aiub.edu`, and Bangla Unicode combining marks), enforces single-account creation, stores salted `PBKDF2` hashes, and signs in automatically.
  - `CompletePasswordSetupAsync()` upgrades legacy profiles in place cleanly without touching `Courses` or `Notes`.
  - `LoginAsync()` matches `StudentId` or `Email` case-insensitively and verifies via `PasswordHasher.Verify`.
  - `ChangePasswordAsync()` verifies the current password and rotates hashes cleanly via **Settings -> Account Security & Password -> Change Password** (`SettingsViewModel` clears secrets cleanly on submit, Cancel, or `OnNavigatedFrom()`).
- **WAL-Safe SQLite Backup & Validated Restore ([DatabaseBackupService.cs](../../CampusMate/Services/DatabaseBackupService.cs), [DatabaseFilePickerService.cs](../../CampusMate/Services/DatabaseFilePickerService.cs), [TopLevelResolver.cs](../../CampusMate/Infrastructure/TopLevelResolver.cs)):**
  - Uses `SqliteConnection.BackupDatabase(...)` for live WAL-safe exports and verifies magic `"SQLite format 3\0"` header bytes + isolated temp-copy `PRAGMA quick_check` + CampusMate table checks + rollback snapshot + `IDatabaseInitializer.InitializeAsync()` + `_authService.Logout()` before committing any restore!
- **Cross-Module Global Search & Keyboard Navigation (`GlobalSearchService` + `MainViewModel` + `AppHeader` + `MainWindow` + `StudyPlannerView`):**
  - Typing into header `SearchField` (or pressing **`Cmd+K`** / **`Ctrl+K`** via `MainWindow.HandleShortcut`) triggers debounced (`120 ms` cancellable `CancellationTokenSource`) SQLite `LIKE` queries across all `7` core tables via `MergeBalancedResults`; inside Study Planner, `WeeklyDaysStrip` handles `Left`/`Right`/`Home`/`End` arrows (`StepSelectedDay` / `SelectWeekBoundaryDay`) across week boundaries!
- **Workspace Lock Gate, Profile Sync & Device Avatar ([MainViewModel.cs](../../CampusMate/ViewModels/MainViewModel.cs), [ProfileViewModel.cs](../../CampusMate/ViewModels/ProfileViewModel.cs), [StudentService.cs](../../CampusMate/Services/StudentService.cs), [ProfileImagePickerService.cs](../../CampusMate/Services/ProfileImagePickerService.cs), [AvatarImageCodec.cs](../../CampusMate/Services/AvatarImageCodec.cs)):**
  - `MainViewModel` locks `NavigateCommand` / `OpenProfileCommand` whenever `!IsAuthenticated`, displays `AuthView` (`ShowAuthGate`), navigates into `Dashboard` on initial sign-in (`CurrentPage is null` — preserving current active route when `SyncAuthenticatedStudent` updates profile fields or avatar live!), and on `LogoutCommand` calls `_navigationService.Reset()` + clears active auth cleanly.
  - `ProfileImagePickerService` uses Avalonia `StorageProvider.OpenFilePickerAsync` (`PNG`/`JPG`/`JPEG`/`WEBP`/`BMP`/`GIF`), `AvatarImageCodec` validates image headers (`<= 8 MB`) and downscales cleanly to `<= 256px` Retina PNG bytes (`<= 2 MB`), `StudentService.UpdateAvatarAsync()` stores `AvatarData BLOB` in SQLite (`AddStudentAvatar` migration) + syncs `StudentAvatar` across both `StudentProfileCard`/`StudentProfileForm` and the `MainWindow` sidebar footer, and `DeleteProfileAsync()` calls `Logout()` if the deleted row was signed in.
- **Persistent Obsidian Theme Preferences & Zero-Flash Startup ([AppPreferencesService.cs](../../CampusMate/Services/AppPreferencesService.cs), [ThemeService.cs](../../CampusMate/Services/ThemeService.cs), [App.axaml.cs](../../CampusMate/App.axaml.cs)):**
  Stores `ThemeMode` JSON (`Light`, `Dark`, or `System`) at `$"{DatabaseFilePath}.prefs.json"` (`campusmate.db.prefs.json` beside the DB; test temp paths auto-isolate cleanly). `LoadThemeMode()` falls back safely to `AppThemeMode.System` on missing or corrupt JSON, `[ActivatorUtilitiesConstructor]` restores saved themes inside `App.OnFrameworkInitializationCompleted()` **before** constructing `MainWindow` (preventing startup theme flash), and `AttachOsThemeListener()` updates `ThemeVariant.Default` live whenever OS appearance changes.

```csharp
if (!ReferenceEquals(previousPage, nextPage))
{
    previousPage?.OnNavigatedFrom();
}
```
- **English (`BUG-02` + `BUG-08`):** Calling `OnNavigatedFrom()` instead of implementing `IDisposable` on root-resolved Transient ViewModels avoids Microsoft DI keeping old visited pages trapped in `_disposables` — letting GC collect old screens immediately while detaching `ThemeChanged` & search cancellation tokens (`NavigationService.Reset()` triggers cleanup automatically on Sign Out too)!
- **বাংলা ব্যাখ্যা:** নতুন যুক্ত হওয়া অফলাইন `PBKDF2-SHA256` রেজিস্ট্রেশন/লগইন, `AuthViewModel` ও `MainViewModel`-এর লক গেট, প্রোফাইল ডিলিটে অটো-লগআউট, স্থায়ী থিম প্রেফারেন্স (`campusmate.db.prefs.json`), এবং `OnNavigatedFrom()` মেমোরি ক্লিনআপ কীভাবে একসাথে কাজ করে তা এখানে কোডসহ ব্যাখ্যা করা হয়েছে।

---

## 4. Shared Calculators & Partial `AcademicValidators.*.cs` ([AcademicValidators.Common.cs](../../CampusMate/Services/AcademicValidators.Common.cs))

- **Pure Static Calculators (ডাটাবেস-মুক্ত গণনা):**
  - `AttendanceCalculator`: `(Present / (Present + Absent + Late)) * 100` (`N/A` on `0`) & interval overlap `newStart < existingEnd && newEnd > existingStart`.
  - `AcademicDeadlinesCalculator`: Calendar-date normalization preventing timezone off-by-one bugs + separating submitted assignments from Overdue.
  - `ProductivityCalculator`: `(Completed / Total) * 100` & Monday-start modulo arithmetic across Dec/Jan transitions.
- **`AcademicValidators.BuildContainsLikePattern` (`BUG-04`):** Escapes `\` first (`\ -> \\`), then `% -> \%`, then `_ -> \_` before passing `ESCAPE '\'` cleanly to EF Core SQLite.
