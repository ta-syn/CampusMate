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

## 2. [ServiceRegistration.cs](../../CampusMate/Infrastructure/ServiceRegistration.cs) & [ViewLocator.cs](../../CampusMate/Infrastructure/ViewLocator.cs) (DI & Routing)

- **English:** Registers `IDbContextFactory<CampusMateDbContext>`, all `11` domain services & `MainViewModel` as **Singletons**, all `10` page ViewModels as **Transients**, and a typed delegate `Func<AppSection, BaseViewModel>`. `ViewLocator` uses an explicit static dictionary instead of reflection string matching so compiled bindings remain fast and NativeAOT/trim-safe.
- **বাংলা ব্যাখ্যা:** যখন ইউজার সাইডবারে বাটনে ক্লিক করে, `NavigationService` নতুন পেজের ViewModel বানিয়ে আনে এবং `ViewLocator` ডিকশনারি দেখে ঠিক সেই ViewModel-এর জোড়া `.axaml` ভিউ (`DashboardView`, `NotesView`) স্ক্রিনে বসিয়ে দেয়।

---

## 3. [BaseViewModel.cs](../../CampusMate/ViewModels/BaseViewModel.cs) & [NavigationService.cs](../../CampusMate/Services/NavigationService.cs) (Memory Hygiene)

```csharp
if (!ReferenceEquals(previousPage, nextPage))
{
    previousPage?.OnNavigatedFrom();
}
```
- **English (`BUG-02` + `BUG-08`):** Calling `OnNavigatedFrom()` instead of implementing `IDisposable` on root-resolved Transient ViewModels avoids Microsoft DI keeping old visited pages trapped in `_disposables` — letting GC collect old screens immediately while detaching `ThemeChanged` & search cancellation tokens!
- **বাংলা ব্যাখ্যা:** আগের ভার্সনে `IDisposable` ব্যবহার করায় root DI কন্টেইনার পুরোনো পেজ ধরে রাখত (মেমোরি লিক)। `OnNavigatedFrom()` হুক যোগ করায় পেজ ছাড়ার সাথে সাথেই ইভেন্ট ও ব্যাকগ্রাউন্ড টোকেন মুক্ত হয়ে যায়।

---

## 4. Shared Calculators & [AcademicValidators.cs](../../CampusMate/Services/AcademicValidators.cs)

- **Pure Static Calculators (ডাটাবেস-মুক্ত গণনা):**
  - `AttendanceCalculator`: `(Present / (Present + Absent + Late)) * 100` (`N/A` on `0`) & interval overlap `newStart < existingEnd && newEnd > existingStart`.
  - `AcademicDeadlinesCalculator`: Calendar-date normalization preventing timezone off-by-one bugs + separating submitted assignments from Overdue.
  - `ProductivityCalculator`: `(Completed / Total) * 100` & Monday-start modulo arithmetic across Dec/Jan transitions.
- **`AcademicValidators.BuildContainsLikePattern` (`BUG-04`):** Escapes `\` first (`\ -> \\`), then `% -> \%`, then `_ -> \_` before passing `ESCAPE '\'` cleanly to EF Core SQLite.
