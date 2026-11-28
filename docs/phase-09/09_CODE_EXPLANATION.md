# 09 — Code Explanation: Phase 09 QA Fixes & Regression Suite (English + বাংলা)

> **Phase 09 কোড ফিক্সগুলোর বিস্তারিত লাইন-বাই-লাইন ব্যাখ্যা**  
> Understand **why** each bug occurred, **how** our fix resolved it cleanly without overengineering, and **how** [QualityAssuranceTests.cs](../../CampusMate.Tests/QualityAssuranceTests.cs) prevents regressions forever.

---

## 1. [BaseViewModel.cs](../../CampusMate/ViewModels/BaseViewModel.cs) & [NavigationService.cs](../../CampusMate/Services/NavigationService.cs) (`BUG-02` & `BUG-08`)

Why introduce `public virtual void OnNavigatedFrom()` instead of implementing `IDisposable` directly on Transient ViewModels?
```csharp
public void NavigateTo(AppSection section)
{
    var previousPage = CurrentPage;
    var nextPage = _viewModelFactory(section)
        ?? throw new InvalidOperationException(...);

    CurrentSection = section;
    CurrentPage = nextPage;
    CurrentPageChanged?.Invoke(section, nextPage);

    if (!ReferenceEquals(previousPage, nextPage))
    {
        previousPage?.OnNavigatedFrom();
    }
}
```
- **English:** When leaving Settings, `SettingsViewModel` overrides `OnNavigatedFrom()` and executes `_themeService.ThemeChanged -= OnThemeChanged;`. Because it does **not** implement `IDisposable`, Microsoft DI's root `ServiceProvider` never pins it in `_disposables` — verified cleanly via `WeakReference.TryGetTarget == false`!
- **বাংলা ব্যাখ্যা:** Microsoft DI-তে কোনো `Transient` ক্লাস `IDisposable` ইমপ্লিমেন্ট করলে রুট কন্টেইনার অ্যাপ বন্ধ না হওয়া পর্যন্ত মেমোরিতে ধরে রাখে। তাই `IDisposable`-এর বদলে `NavigationService`-এর ভেতর `OnNavigatedFrom()` কল করে ইভেন্ট ও সার্চ টোকেন পরিষ্কার করা হয়েছে যাতে Garbage Collector পেজ ছাড়ার পরই মেমোরি মুক্ত করতে পারে।

---

## 2. [AcademicValidators.Common.cs](../../CampusMate/Services/AcademicValidators.Common.cs) (`BUG-04` SQL `LIKE` Escaping)

```csharp
public static string BuildContainsLikePattern(string searchText)
{
    ArgumentNullException.ThrowIfNull(searchText);
    var escaped = searchText.Trim()
        .Replace("\\", "\\\\", StringComparison.Ordinal)
        .Replace("%", "\\%", StringComparison.Ordinal)
        .Replace("_", "\\_", StringComparison.Ordinal);
    return $"%{escaped}%";
}
```
- **Why escape `\` FIRST? (কেন আগে `\` বদলাতে হয়?)**  
  - **English:** Escaping `%` to `\%` first and then doubling `\` afterwards would convert `\%` into `\\%` — breaking the percent escape! Escaping `\` -> `%` -> `_` in strict order paired with `EF.Functions.Like(col, pattern, "\\")` searches strictly for literal `"100%"` and `"CSE_3101"`.
  - **বাংলা:** আগে `%`-কে `\%` করলে পরের ধাপে `\`-কে `\\` করার সময় সেটি `\\%` হয়ে নষ্ট হয়ে যেত! তাই সবার আগে ব্যাকস্ল্যাশ (`\`) এস্কেপ করে তারপর `%` ও `_` এস্কেপ করা হয়েছে।

---

## 3. [DatabaseInitializer.cs](../../CampusMate/Services/DatabaseInitializer.cs) & [DatabaseService.cs](../../CampusMate/Services/DatabaseService.cs) (`BUG-01`)

Removing `await using` from `var connection = context.Database.GetDbConnection();` preserves EF Core's ownership over its SQLite connection so follow-up calls (`CanConnectAsync()`, `GetAppliedMigrationsAsync()`) never hit a prematurely disposed connection. *(কেবল `DbCommand`-এর ওপর `await using` রাখা হয়েছে, `DbContext`-এর কানেকশনের ওপর নয়।)*

---

## 4. Safe Boolean Checking Across All 8 CRUD ViewModels (`BUG-03`)

```csharp
var deleted = await _noteService.DeleteNoteAsync(target.Id, cancellationToken);
...
if (deleted)
{
    ShowSuccess($"Deleted note \"{target.Title}\". Linked courses remain untouched.");
    return true;
}

ShowError($"Note \"{target.Title}\" was no longer found in SQLite. Notes refreshed.");
return false;
```
- **বাংলা:** আগে ডিলিট মেথড থেকে আসা `true`/`false` ফলাফল না দেখেই গ্রিন টোস্ট দেখানো হতো। এখন `false` এলে লাল সতর্কবার্তা দেখিয়ে তালিকা রিফ্রেশ করা হয়।

---

## 5. [QualityAssuranceTests.cs](../../CampusMate.Tests/QualityAssuranceTests.cs) (`6` Targeted QA Methods)

1. `Bug01_And_Bug02_DatabaseConnectionOwnership_And_TransientViewModelDisposal_WorkSafely` *(including GC `WeakReference` check!)*
2. `Bug03_And_Bug04_ConcurrentDeleteFeedback_And_EscapedLikeWildcards_WorkAccurately`
3. `UnicodeAndBengaliText_AndBoundaryLimits_PersistSearchAndDisplayCleanly`
4. `EndToEndStudentSemesterWorkflow_SurvivesFullContainerRestartWithoutDataLoss` *(disposes Session 1 `ServiceProvider` cleanly -> opens Session 2 on same SQLite DB)*
5. `LargeDatasetPerformance_HandlesOverOneThousandRecordsPromptly` *(`1,095` seeded rows across 6 active tables)*
6. `EditingDeletedRecordsAndNegativeEdgeCases_ThrowSafeValidationExceptionsAcrossAllModules`
