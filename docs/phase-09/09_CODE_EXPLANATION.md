# 09 — Code Explanation: Phase 09 QA Fixes & Regression Suite

Line-by-line walkthrough of every code change applied in Phase 09 to harden reliability, memory safety, search accuracy, and test coverage.

---

## 1. [BaseViewModel.cs](../CampusMate/ViewModels/BaseViewModel.cs) & [NavigationService.cs](../CampusMate/Services/NavigationService.cs) (`BUG-02` & `BUG-08`)

Why did we introduce `public virtual void OnNavigatedFrom()` instead of `IDisposable` on transient ViewModels?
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
When `SettingsViewModel` overrides `OnNavigatedFrom()`, it detaches `_themeService.ThemeChanged -= OnThemeChanged;` immediately upon leaving Settings. And because `SettingsViewModel` does **not** implement `IDisposable`, `Microsoft.Extensions.DependencyInjection` does not hold it inside the root container's `_disposables` list — proven by `WeakReference.TryGetTarget == false` in `QualityAssuranceTests`!

---

## 2. [AcademicValidators.cs](../CampusMate/Services/AcademicValidators.cs) (`BUG-04`)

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
Notice why escaping `\` happens **first**: if you escaped `%` (`\%`) before escaping `\`, the backslash step would double-escape `\%` into `\\%`, breaking literal matching! Ordering `\` -> `%` -> `_` plus passing `AcademicValidators.LikeEscapeCharacter` (`"\\"`) to `EF.Functions.Like(col, pattern, "\\")` ensures `"100%"` and `"CSE_3101"` search strictly for literal characters.

---

## 3. [DatabaseInitializer.cs](../CampusMate/Services/DatabaseInitializer.cs) & [DatabaseService.cs](../CampusMate/Services/DatabaseService.cs) (`BUG-01`)

Removing `await using` from `var connection = context.Database.GetDbConnection();` prevents premature connection disposal while `context` remains alive for `CanConnectAsync()` / `GetAppliedMigrationsAsync()`.

---

## 4. Safe Boolean Checking in All 8 ViewModels (`BUG-03`)

In `NotesViewModel`, `StudyPlannerViewModel`, `CoursesViewModel`, `RoutineViewModel`, `AttendanceViewModel`, `AssignmentsViewModel`, `ExamsViewModel`, and `ProfileViewModel`:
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

---

## 5. [QualityAssuranceTests.cs](../CampusMate.Tests/QualityAssuranceTests.cs)

Houses 6 comprehensive regression & QA test methods:
1. `Bug01_And_Bug02_DatabaseConnectionOwnership_And_TransientViewModelDisposal_WorkSafely` (including GC `WeakReference` memory leak check!)
2. `Bug03_And_Bug04_ConcurrentDeleteFeedback_And_EscapedLikeWildcards_WorkAccurately`
3. `UnicodeAndBengaliText_AndBoundaryLimits_PersistSearchAndDisplayCleanly`
4. `EndToEndStudentSemesterWorkflow_SurvivesFullContainerRestartWithoutDataLoss` (disposing Session 1 `ServiceProvider` cleanly and opening Session 2 on the same SQLite DB)
5. `LargeDatasetPerformance_HandlesOverOneThousandRecordsPromptly` (`1,095` seeded rows across 6 active tables)
6. `EditingDeletedRecordsAndNegativeEdgeCases_ThrowSafeValidationExceptionsAcrossAllModules`
