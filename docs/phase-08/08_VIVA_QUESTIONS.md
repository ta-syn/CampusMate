# 08 — University Viva Questions, Practical Coding & Debugging Bank

Complete viva and examination preparation guide for **Phase 08 (Notes & Study Planner)** grounded directly in CampusMate's codebase: **36 Viva Q&As + 12 Practical Coding Questions + 10 Code Explanation Questions + 8 Debugging Scenarios**.

---

## Part A: 36 Viva Questions & Answers

### 1. What are the two main modules added in Phase 08?
**Notes Management** (`INoteService` / `NotesViewModel`) and **Study Planner** (`IStudyPlannerService` / `StudyPlannerViewModel`), both persisted locally in SQLite and integrated into the Dashboard.

### 2. Why did Phase 08 add a migration (`AddNotePinning`) instead of using `EnsureCreated` or wiping the database?
`EnsureCreated` skips schema upgrades on existing SQLite files. Adding migration `20261128164359_AddNotePinning` alters `Notes` non-destructively (`IsPinned DEFAULT 0`), preserving every Phase 04–07 student record.

### 3. How does `Note.CourseId` differ from `Assignment.CourseId`?
`Assignment.CourseId` is required (`int`, `DeleteBehavior.Restrict`), whereas `Note.CourseId` is **optional** (`int?`, `DeleteBehavior.SetNull`), letting students keep standalone study notes unattached to any course.

### 4. What happens to a linked Note when its parent Course is deleted?
Because [NoteConfiguration.cs](../CampusMate/Data/Configurations/NoteConfiguration.cs) uses `DeleteBehavior.SetNull`, SQLite sets `Notes.CourseId = NULL` automatically, turning the note into an `Independent Note` without losing text.

### 5. What happens to a Course when a linked Note is deleted?
Deleting a note via `NoteService.DeleteNoteAsync` deletes **only** that `Note` row; the parent `Course` remains untouched.

### 6. How are course-filtered vs independent notes represented cleanly in `INoteService.GetNotesAsync`?
By convention on `int? courseFilter`: `null` returns all notes, `0` filters `CourseId == null` (independent notes), and `> 0` filters that specific `CourseId`.

### 7. Why can `0` safely mean "Independent Notes"?
SQLite `INTEGER PRIMARY KEY` auto-increment IDs start at `1`, and `AcademicValidators.ValidateNote` rejects `CourseId <= 0`, so no real `Course` can ever hold `Id = 0`.

### 8. Is Note Pinning temporary UI state or persisted in SQLite?
It is persisted in SQLite (`Notes.IsPinned`), indexed by `IX_Notes_IsPinned_UpdatedAt`, and toggled atomically via `NoteService.SetNotePinnedAsync`.

### 9. How does CampusMate represent Note formatting honestly?
`Notes.Content` stores UTF-8 plain text edited in a multiline Avalonia `TextBox` (`AcceptsReturn="True"`) that supports clean Markdown-style headings/bullets (`# Heading`, `- Bullet`) without claiming a fake WYSIWYG rich-text editor.

### 10. Why does `NormalizeNote` call `TrimEnd()` instead of `Trim()` on `Note.Content`?
Students indent nested bullets with leading spaces on early lines; `.TrimEnd()` strips trailing empty space cleanly while keeping intentional leading indentation intact.

### 11. Why does `ValidateNote` check `content.Any(char.IsLetterOrDigit)`?
So punctuation-only inputs like `"---..."` cannot pass off blank/dummy divider lines as valid study note content.

### 12. How does `NotesViewModel` protect against losing unsaved note edits?
It records `_originalTitle`, `_originalContent`, `_originalCourseId`, and `_originalIsPinned` on editor open, computes `HasUnsavedChanges`, and opens `IsDiscardConfirmVisible` storing `_pendingDiscardAction` before switching/closing a dirty editor.

### 13. How does Notes Search find matches across multiple fields?
`NoteService.GetNotesAsync` applies SQL `EF.Functions.Like` across four fields: `Title`, `Content`, `Course.CourseCode`, and `Course.CourseName`.

### 14. Why are `NoteSortOption.TitleAsc` and `TitleDesc` applied after projection with `StringComparer.OrdinalIgnoreCase`?
SQLite's default binary collation places uppercase `'Z'` before lowercase `'a'`. Case-insensitive .NET sorting guarantees predictable A–Z alphabetical ordering regardless of casing.

### 15. How does the inline Note Reader improve UX?
Clicking **Read** sets `SelectedNoteReader` and shows a spacious full-content reading panel without opening a blocking OS modal or navigating away from search/filter state.

### 16. If a user edits or pins the note currently open in `SelectedNoteReader`, what happens?
`NotesViewModel.SaveNoteAsync` and `TogglePinAsync` reload `SelectedNoteReader` by ID so the reader never displays stale text or stale pin badges.

### 17. What fields exist in `StudyTask`?
`Id`, `Title` (max 160), `Description` (optional, max 1000), `DueDate` (`DateTime?`), `Priority` (`TaskPriority`), `IsCompleted` (`bool`), `CreatedAt`, and `UpdatedAt`.

### 18. Why is `StudyTask.DueDate` nullable?
Personal study goals like *"Organize Git tags"* don't always belong to a specific calendar deadline; nullable `DueDate` makes unscheduled backlog items first-class citizens without fake dates.

### 19. Can a Study Task with `DueDate == null` become Overdue?
No. `ClassifyStudyTaskStatus` requires `dueDate.HasValue && dueDate.Value < todayLocal` alongside `!isCompleted`.

### 20. Is `"Overdue"` stored in `StudyTasks`? Why not?
No — only `IsCompleted` and `DueDate` are persisted. Calculating Overdue at read time prevents stale database labels whenever midnight passes without user interaction.

### 21. What happens when an overdue Study Task is marked Complete?
`ClassifyStudyTaskStatus` evaluates `if (isCompleted)` **first**, switching it to `Completed`, removing it from `OverdueCount`, and increasing `CompletionPercentage`.

### 22. What happens when a completed Study Task is reopened?
`SetTaskCompletionAsync(id, false)` restores `IsCompleted = false`; if its `DueDate` was earlier than `todayLocal`, `ClassifyStudyTaskStatus` automatically restores its accurate `Overdue` badge.

### 23. How do `Daily` and `Weekly` planning differ in Study Planner?
Daily planning separates **Today's Study Tasks**, **Overdue & Upcoming Tasks**, and **Tasks Scheduled For `<SelectedDay>`**; Weekly planning displays a 7-day Monday–Sunday column grid with task counts per day.

### 24. How is Monday reliably calculated for any date across month and year transitions?
`ProductivityCalculator.GetMondayOfWeek` computes `referenceDate.AddDays(-(((int)referenceDate.DayOfWeek + 6) % 7))`, anchoring Sunday `(0)` cleanly `6` days back to the previous Monday.

### 25. Why does `DateOnly` prevent off-by-one week boundary bugs?
`DateOnly` models pure calendar dates (without UTC offset shifts or DST 23-hour days), so `AddDays(-7)` and `AddDays(+7)` step identically across Nov/Dec and Dec/Jan transitions.

### 26. How does `WeekRangeDisplay` format weeks that cross years vs same month?
It adapts dynamically: `"Nov 23 – 29, 2026"` (same month), `"Nov 30 – Dec 6, 2026"` (month cross), and `"Dec 28, 2026 – Jan 3, 2027"` (year cross).

### 27. What is the exact formula for Study Completion Rate?
`Math.Round((double)completedCount / totalCount * 100.0, 2)` when `totalCount > 0`, and `null` -> `"N/A"` when `totalCount == 0`.

### 28. Why must `(double)completedCount / totalCount` cast to `double` before multiplying?
Integer division in C# (`2 / 8`) truncates to `0`, making `0 * 100 = 0` instead of `25%`. Casting first produces `0.25 * 100 = 25.0`.

### 29. Why should `0 / 0` study tasks return `"N/A"` instead of `"0%"`?
When zero tasks exist, no study performance failure occurred; `"N/A"` honestly distinguishes an empty planner from failing all tasks (`0 / 5 = 0%`).

### 30. Does CampusMate estimate "Hours Studied Today"? Why or why not?
No. Since `StudyTask` does not record actual time logs or stopwatch durations, fabricating hours studied would violate truthfulness constraints.

### 31. How many KPI cards does Dashboard display after Phase 08?
**8** KPI cards in `UniformGrid Columns="4"`: Courses, Today's Classes, Overall Attendance, Pending Assignments, Overdue Assignments, Upcoming Exams, **Study Notes**, and **Study Progress**.

### 32. Why does Dashboard show `TodayStudyTasks` including completed items at the bottom?
Checking off a task scheduled for today should show daily accomplishment (`Completed` badge below active items) rather than making it vanish immediately from today's list.

### 33. How does `MainViewModel` refresh Dashboard metrics after editing Notes or Study Tasks?
Because `DashboardViewModel`, `NotesViewModel`, and `StudyPlannerViewModel` are registered **Transient** in DI, returning to Dashboard builds a fresh instance querying live SQLite data via `DashboardService`.

### 34. Why did `DashboardService` wrap all 8 module queries inside one snapshot method?
So `DashboardViewModel` performs a single coordinated async load (`IsLoading = true` -> snapshot -> `IsLoading = false`) with consistent local `todayLocal` across every metric.

### 35. How do `NotesViewModel` and `StudyPlannerViewModel` handle rapid typing in search boxes cleanly?
Through `CancellationTokenSource` replacement (`_queryCts?.Cancel()`) paired with `PendingQueryTask` so stale queries cancel safely and tests can await deterministic completion.

### 36. Why do `CampusMate.Tests` avoid touching the user's real AppData SQLite file?
Every test instantiates a fresh `ServiceCollection` with a unique `Path.GetTempPath()/CampusMateTests/...db` path passed into `ServiceRegistration.ConfigureServices(services, tempDbPath)` and deletes all temp files on `Dispose`.

---

## Part B: 12 Practical Coding Questions (With Model Solutions)

### P1. Write `ProductivityCalculator.CalculateCompletionPercentage(int completed, int total)` safely handling `total <= 0`.
```csharp
public static double? CalculateCompletionPercentage(int completedCount, int totalCount)
{
    if (totalCount <= 0)
    {
        return null;
    }

    return Math.Round((double)completedCount / totalCount * 100.0, 2);
}
```

### P2. Write `GetMondayOfWeek(DateOnly date)` returning Monday for every weekday including Sunday.
```csharp
public static DateOnly GetMondayOfWeek(DateOnly referenceDate)
{
    var daysSinceMonday = ((int)referenceDate.DayOfWeek + 6) % 7;
    return referenceDate.AddDays(-daysSinceMonday);
}
```

### P3. Classify a `StudyTask` dynamically into `Pending`, `Completed`, or `Overdue`.
```csharp
public static (StudyTaskStatusState Status, string Label, SemanticTone Tone) ClassifyStudyTaskStatus(
    DateOnly? dueDate, bool isCompleted, DateOnly todayLocal)
{
    if (isCompleted)
        return (StudyTaskStatusState.Completed, "Completed", SemanticTone.Success);
    if (dueDate.HasValue && dueDate.Value < todayLocal)
    {
        var days = todayLocal.DayNumber - dueDate.Value.DayNumber;
        return (StudyTaskStatusState.Overdue, days == 1 ? "Overdue · 1 day" : $"Overdue · {days} days", SemanticTone.Danger);
    }
    if (dueDate.HasValue && dueDate.Value == todayLocal)
        return (StudyTaskStatusState.Pending, "Due Today", SemanticTone.Warning);
    return (StudyTaskStatusState.Pending, "Pending", SemanticTone.Primary);
}
```

### P4. Write EF Core configuration for nullable `Note.CourseId` with `DeleteBehavior.SetNull`.
```csharp
builder.HasOne(n => n.Course)
    .WithMany(c => c.Notes)
    .HasForeignKey(n => n.CourseId)
    .OnDelete(DeleteBehavior.SetNull);
```

### P5. Implement SQLite `EF.Functions.Like` multi-field note search in LINQ.
```csharp
if (!string.IsNullOrWhiteSpace(searchText))
{
    var pattern = $"%{searchText.Trim()}%";
    query = query.Where(n =>
        EF.Functions.Like(n.Title, pattern) ||
        EF.Functions.Like(n.Content, pattern) ||
        (n.Course != null && EF.Functions.Like(n.Course.CourseCode, pattern)) ||
        (n.Course != null && EF.Functions.Like(n.Course.CourseName, pattern)));
}
```

### P6. Filter Notes for All (`null`), Independent (`0`), or Specific Course (`> 0`).
```csharp
if (courseFilter == 0)
    query = query.Where(n => n.CourseId == null);
else if (courseFilter is > 0)
    query = query.Where(n => n.CourseId == courseFilter.Value);
```

### P7. Build a dirty-check expression for `NoteEditor` preventing silent edit loss.
```csharp
public bool HasUnsavedChanges =>
    IsEditorOpen &&
    (TitleInput != _originalTitle ||
     ContentInput != _originalContent ||
     SelectedEditorCourse.Value != _originalCourseId ||
     IsPinnedInput != _originalIsPinned);
```

### P8. Update only `IsCompleted` and `UpdatedAt` safely inside `StudyPlannerService`.
```csharp
var existing = await context.StudyTasks.FirstOrDefaultAsync(st => st.Id == id, cancellationToken)
    ?? throw new InputValidationException("The selected study task could not be found.");

existing.IsCompleted = isCompleted;
existing.UpdatedAt = DateTime.UtcNow;
await context.SaveChangesAsync(cancellationToken);
return existing;
```

### P9. Sort `StudyTaskListItem` records by DueDate with incomplete tasks first and undated tasks last.
```csharp
items.OrderBy(t => t.IsCompleted)
     .ThenBy(t => t.DueDate ?? DateOnly.MaxValue)
     .ThenByDescending(t => t.Priority)
     .ThenBy(t => t.Title, StringComparer.OrdinalIgnoreCase);
```

### P10. Build the 7-column `Mon–Sun` weekly board from a single dictionary lookup (`O(N)` instead of `7 × N`).
```csharp
var tasksByDate = allTasks
    .Where(t => t.DueDate.HasValue)
    .GroupBy(t => t.DueDate!.Value)
    .ToDictionary(g => g.Key, g => g.OrderBy(t => t.IsCompleted).ThenByDescending(t => t.Priority).ToList());
```

### P11. Validate note content requiring at least one letter or digit (max 10,000 chars).
```csharp
var content = (input.Content ?? string.Empty).Trim();
if (string.IsNullOrEmpty(content))
    errors[nameof(Note.Content)] = "Note content is required.";
else if (!content.Any(char.IsLetterOrDigit))
    errors[nameof(Note.Content)] = "Note content must contain meaningful text (letters or numbers).";
else if (content.Length > NoteContentMaxLength)
    errors[nameof(Note.Content)] = $"Note content cannot exceed {NoteContentMaxLength} characters.";
```

### P12. Register new Phase 08 services and Transient ViewModels in DI cleanly.
```csharp
services.AddSingleton<INoteService, NoteService>();
services.AddSingleton<IStudyPlannerService, StudyPlannerService>();
services.AddTransient<NotesViewModel>();
services.AddTransient<StudyPlannerViewModel>();
```

---

## Part C: 10 Code Explanation Questions

1. **Explain why `Note.CourseId` uses `DeleteBehavior.SetNull` while `Assignment.CourseId` uses `DeleteBehavior.Restrict`.**
   - Graded assignments cannot legally exist detached from a course syllabus, so `Restrict` guards course deletion. Study notes frequently contain cross-topic exam hints and remain useful as Independent Notes when a course is removed, so `SetNull` preserves them safely.

2. **Explain why `NoteService.GetNotesAsync` sorts `TitleAsc` and `TitleDesc` after projecting rather than inside SQLite.**
   - SQLite's default binary string comparison ranks uppercase ASCII ahead of lowercase ASCII (`'Z' < 'a'`). Calling `StringComparer.OrdinalIgnoreCase` on projected results ensures true case-insensitive alphabetical ordering.

3. **Explain the role of `_pendingDiscardAction` in `NotesViewModel`.**
   - It captures a delegate (e.g. close editor, create new note, or edit clicked note) paused by `HasUnsavedChanges`. If the student clicks **Discard Changes**, `ConfirmDiscardChanges()` runs that exact continuation cleanly.

4. **Explain why `StudyTask.Priority` stores a string in SQLite (`HasConversion<string>()`).**
   - Storing `"High"`, `"Medium"`, `"Low"` makes inspected SQLite database rows human-readable and prevents silent corruption if an enum member order ever shifts.

5. **Explain how `NoteListItem.CourseCode` handles orphaned vs unlinked notes.**
   - `note.Course?.CourseCode ?? (note.CourseId.HasValue ? $"Course #{note.CourseId}" : "Independent")`. Normal linked notes display the course code; unlinked notes show `"Independent"`; an unexpected missing navigation property still falls back informatively instead of throwing `NullReferenceException`.

6. **Explain why `DashboardService.GetDashboardSnapshotAsync` queries `AsNoTracking()`.**
   - Dashboard display snapshots are read-only. Disabling EF Core change tracking avoids allocating tracking snapshots across all 8 tables, reducing memory allocations and improving speed.

7. **Explain how `BuildContentPreview` turns multiline Markdown notes into clean 1-line previews.**
   - Replacing `"\r\n"` and `'\n'` with single spaces, trimming, and slicing `..147` + `"..."` keeps cards uniform in height while letting the inline Reader show the complete formatted multi-line text.

8. **Explain how `TriggerQueryReload` in `NotesViewModel` and `StudyPlannerViewModel` avoids race conditions.**
   - Each call cancels the previous `CancellationTokenSource`, creates a fresh `CancellationTokenSource`, and tracks `PendingQueryTask`. Even if typing rapidly overlaps queries, superseded SQL loads abort cleanly and cannot overwrite fresher UI results.

9. **Explain why `SelectedEditorCourse` and `SelectedCourseFilter` share `SelectionOption<int?>` but differ at `null` vs `0`.**
   - In the editor, `null` directly means `Independent Note (CourseId = null)`. In the filter dropdown, `null` means `All Courses` (no SQL filter), so `0` cleanly disambiguates `Independent Notes Only`.

10. **Explain why `StudyTaskCard` declares `StyledProperty` dependencies instead of casting `DataContext` inside code-behind.**
    - `StyledProperty` exposes bindable Avalonia XAML attributes (`Title="{Binding Title}"`, `ToggleCompletionCommand="..."`) matching Avalonia's compiled binding system and works seamlessly both inside `ItemsControl` templates and static previews.

---

## Part D: 8 Debugging Scenarios & Fixes

### D1. Bug: Updating `Note` does not move it to the top of `RecentlyUpdated`.
- **Root Cause:** `UpdatedAt` wasn't bumped in `UpdateNoteAsync` or `SetNotePinnedAsync`, or two operations within <1ms had equal `UpdatedAt` without a secondary `ThenByDescending(n => n.Id)`.
- **Fix:** Always assign `existing.UpdatedAt = DateTime.UtcNow;` on update/pin, and order by `OrderByDescending(n => n.UpdatedAt).ThenByDescending(n => n.Id)`.

### D2. Bug: `CalculateCompletionPercentage(2, 8)` returns `0` instead of `25`.
- **Root Cause:** Integer division `(2 / 8) * 100` evaluates `2 / 8 == 0` in C#.
- **Fix:** Cast numerator to `double`: `Math.Round((double)completedCount / totalCount * 100.0, 2)`.

### D3. Bug: Empty planner throws `DivideByZeroException` or displays `"NaN%"` on Dashboard.
- **Root Cause:** Dividing by `totalCount` when `totalCount == 0`.
- **Fix:** Guard `if (totalCount <= 0) return null;` and format `null` as `"N/A"`.

### D4. Bug: Navigating from Dec 30, 2026 (`Wednesday`) to Monday jumps forward into Sunday instead of Dec 28.
- **Root Cause:** Computing `date.AddDays(-(int)date.DayOfWeek)` anchors to **Sunday** (`0`), and Sunday itself doesn't shift back 6 days!
- **Fix:** Use Monday offset `((int)referenceDate.DayOfWeek + 6) % 7` inside `GetMondayOfWeek`.

### D5. Bug: `StudyTaskCard` throws compile error `CS0117: 'SemanticTone' does not contain a definition for 'Medium'`.
- **Root Cause:** Using task priority name `Medium` instead of design token `SemanticTone.Neutral` as the default `StyledProperty` value (actually caught and fixed during our Phase 08 build!).
- **Fix:** Align `AvaloniaProperty.Register<StudyTaskCard, SemanticTone>(..., SemanticTone.Neutral)`.

### D6. Bug: Completed study task due yesterday appears in Overdue badge count.
- **Root Cause:** Checking `dueDate < todayLocal` before checking `isCompleted`.
- **Fix:** Always evaluate `if (isCompleted) return Completed;` **first** inside `ClassifyStudyTaskStatus`.

### D7. Bug: Editing or creating a Note then immediately clicking Dashboard shows old KPI counts.
- **Root Cause:** Registering `DashboardViewModel` as `Singleton` caches snapshot state in memory, OR mutating an in-memory collection without reloading from SQLite.
- **Fix:** Register all page ViewModels as `Transient` in `ServiceRegistration` so `NavigateTo(AppSection.Dashboard)` runs `LoadDashboardAsync()` against SQLite every visit.

### D8. Bug: Deleting a Course crashes or wipes Notes with foreign-key error.
- **Root Cause:** Configuring `OnDelete(DeleteBehavior.Cascade)` (wipes notes) or `DeleteBehavior.Restrict` without nullifying optional `CourseId`.
- **Fix:** Set nullable `int? CourseId` in `Note`, configure `DeleteBehavior.SetNull`, and check `CourseService.GetRestrictedRelatedRecordCountAsync` only for required academic tables (`Routine`, `Attendance`, `Assignments`, `Exams`).
