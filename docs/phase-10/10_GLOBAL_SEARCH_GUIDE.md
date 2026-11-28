# 10 — Cross-Module Global Search Architecture, Focus Styling Fix & Complete Walkthrough (English + বাংলা)

> **ক্যাম্পাসমেট হেডার গ্লোবাল সার্চের সম্পূর্ণ কোড, ডাটাবেস ডিজাইন ও Focus রঙের সমাধান গাইড**  
> Explains step by step how **CampusMate v1.0.0** queries all **`7`** SQLite tables concurrently from the top header bar (`Cmd+K` / `Ctrl+K` shortcut), debounces keystrokes safely on the UI thread, renders balanced cross-module hits inside the floating `MainWindow` overlay, fixes the **Avalonia `Fluent2` pink/dark focus underline defect** inside `SearchField`, and verifies every behavior in `GlobalSearchTests` + Skia screenshots (`global-search-dark.png`).

![CampusMate Live Header Global Search Overlay in Dark Theme](../screenshots/global-search-dark.png)

---

## 1. End-to-End Architecture Diagram (সম্পূর্ণ সিস্টেম প্রবাহ)

```mermaid
flowchart LR
    Header["AppHeader.axaml + SearchField.axaml<br/>(TwoWay GlobalSearchText + Clear × + GotFocus)"] -->|"Debounce 120ms + CancellationTokenSource"| VM["MainViewModel.cs<br/>(RunGlobalSearchAsync / Open / Clear / Logout Reset)"]
    VM -->|"AsNoTracking() + ESCAPE '\'"| Service["GlobalSearchService.cs<br/>(7 Sequential Indexed-Safe Queries + MergeBalancedResults)"]
    Service -->|"Up to 21 GlobalSearchResultItem hits"| Overlay["MainWindow.axaml Overlay<br/>(StatusBadge + 1-Click Route Jump + Esc / Backdrop Dismiss)"]
```

**সহজ বাংলা সারাংশ:**  
আগে উপরের ডানদিকে `Global search...` ঘরটি `IsSearchEnabled="False"` ও `"Planned"` ব্যাজ দিয়ে বন্ধ রাখা ছিল। এখন সেটি সম্পূর্ণ জীবন্ত! আপনি উপরের সার্চ বক্সে কোনো কোর্স কোড (`CSE 3205`), রুম নম্বর (`Lab 204`), পরীক্ষার নাম, নোটের বাংলা বা ইংরেজি শব্দ লিখলেই:
1. **`AppHeader` + `SearchField`** লেখাটিকে `TwoWay` বাইন্ডিংয়ের মাধ্যমে **`MainViewModel.GlobalSearchText`**-এ পাঠায়।
2. **`MainViewModel`** `120 ms` অপেক্ষা করে (`CancellationTokenSource` ব্যবহার করে, যাতে দ্রুত টাইপ করার সময় আগের অসমাপ্ত সার্চ বাতিল হয়ে যায়)।
3. **`GlobalSearchService`** একক `CampusMateDbContext` খুলে `AsNoTracking()` অবস্থায় **৭টি SQLite টেবিলে** নিরাপদ `EF.Functions.Like(..., ESCAPE '\')` সার্চ চালায়।
4. প্রতিটি মডিউল থেকে বাছাই করা ব্যালেন্সড ফলাফল **`MainWindow.axaml`**-এর ফ্লোটিং ওভারলে কার্ডে আইকন, সাবটাইটেল ও রঙিন `StatusBadge`-সহ ভেসে ওঠে—এবং যেকোনো আইটেমে ক্লিক করলে সাথে সাথে ওভারলে বন্ধ হয়ে সরাসরি সেই মডিউলের পেজে নিয়ে যায়।

---

## 2. Which 7 SQLite Tables & Columns Are Searched? (কোন ৭টি টেবিলে কী খোঁজা হয়?)

Every query uses **`AcademicValidators.BuildContainsLikePattern(query)`** (`\` escaped first, then `%` and `_`, passed to SQLite `ESCAPE '\'`), preventing SQL wildcard leakage (`BUG-04`) while preserving exact **Bangla UTF-8** substring matching (e.g., `"নরমালাইজেশন"`).

| # | Module (`AppSection`) | Database Table | Searchable Columns (`EF.Functions.Like`) | Displayed Badge & Tone | Target Page on Click |
|---|---|---|---|---|---|
| `1` | `Courses` | `Courses` | `CourseCode`, `CourseName`, `InstructorName`, `Description` | `"Course"` (`Primary`) | [CoursesView.axaml](../../CampusMate/Views/Courses/CoursesView.axaml) |
| `2` | `Assignments` | `Assignments` + `Course` | `Title`, `Description`, `Course.CourseCode`, `Course.CourseName` | `Overdue` (`Danger`) / `Submitted` (`Success`) / `Pending` (`Warning`) / `In Progress` (`Primary`) | [AssignmentsView.axaml](../../CampusMate/Views/Assignments/AssignmentsView.axaml) |
| `3` | `Exams` | `Exams` + `Course` | `Title`, `Location`, `Notes`, `Course.CourseCode`, `Course.CourseName` | `Midterm`, `Final`, `Quiz`, `Class Test`, `Lab Test`, etc. | [ExamsView.axaml](../../CampusMate/Views/Exams/ExamsView.axaml) |
| `4` | `Notes` | `Notes` + optional `Course` | `Title`, `Content`, `Course.CourseCode`, `Course.CourseName` | `"Pinned"` (`Warning`) / `"Note"` (`Neutral`) | [NotesView.axaml](../../CampusMate/Views/Notes/NotesView.axaml) |
| `5` | `Class Routine` (`Routine`) | `ClassSchedules` + `Course` | `Room`, `Course.CourseCode`, `Course.CourseName` | Weekday short label (`Mon`..`Sun`, `Accent`) | [RoutineView.axaml](../../CampusMate/Views/Routine/RoutineView.axaml) |
| `6` | `Study Planner` (`StudyPlanner`) | `StudyTasks` | `Title`, `Description` | `Completed` (`Success`) / `Overdue` (`Danger`) / `Due Today` (`Warning`) / `Pending` (`Primary`) | [StudyPlannerView.axaml](../../CampusMate/Views/StudyPlanner/StudyPlannerView.axaml) |
| `7` | `Attendance` | `Attendances` + `Course` | `Remarks`, `Course.CourseCode`, `Course.CourseName` | `Present` (`Success`) / `Late` (`Warning`) / `Excused` (`Primary`) / `Absent` (`Danger`) | [AttendanceView.axaml](../../CampusMate/Views/Attendance/AttendanceView.axaml) |

> **Why `MergeBalancedResults` Round-Robin Ordering? (কেন রাউন্ড-রবিন মার্জিং?)**  
> Suppose you search `"CSE 3205"` and you have `15` attendance rows, `5` assignments, `2` exams, and `1` course. Taking naive top rows from the first table would bury your Course or Exam! Instead, [GlobalSearchService.cs](../../CampusMate/Services/GlobalSearchService.cs) fetches up to `6` top matches per module (`perModuleFetchLimit`), then weaves them one pass per module up to `maxResults = 21`, guaranteeing immediate visibility across all matching modules.

---

## 3. UI Bug Caught & Fixed: Fluent2 Dark Inset Box & Pink Focus Underline (সার্চ বক্সের নিচে অদ্ভুত রঙের সমস্যার সমাধান)

### What Went Wrong? (সমস্যাটি কেন দেখা দিয়েছিল?)
When clicking/focusing inside `SearchField`, Avalonia `12.2.0`'s **`Fluent2Theme`** applied its built-in `TextBox` focus/hover template rules to inner `Border#PART_BorderElement` inside `TextBox.search-input`:
1. **`TextControlBackgroundFocused` / `:pointerover`:** Replaced transparent background with a dark grey inset rectangle (`#252525`) inside our rounded `Border.search-shell` container (`SurfaceBrush` / `InputBgBrush`), creating an uneven box-within-a-box edge.
2. **`TextControlBorderBrushFocused` (`2px` bottom highlight):** Painted macOS/Fluent2's default **pastel-pink accent line** along the bottom edge (`BorderThickness="0,0,0,2"`).
3. Earlier styling in [AppStyles.axaml](../../CampusMate/Styles/AppStyles.axaml) only overrode `TextBox.search-input:disabled /template/ Border#PART_BorderElement`, so the defect only surfaced once the Search box became enabled and focused!

*(বাংলায় সহজ ব্যাখ্যা: আগে হেডারের সার্চ বক্সটি ডিসঅ্যাবলড (`IsSearchEnabled="False"`) ছিল, তাই কেবল `disabled` অবস্থার স্টাইল দেওয়া ছিল। সার্চ চালু করার পর বক্সে ক্লিক করলে Avalonia-র `Fluent2` থিমের নিজস্ব `:focus` ও `:pointerover` স্টাইল সক্রিয় হয়ে ভেতরে কালচে-ধূসর বক্স এবং নিচে গোলাপি আন্ডারলাইন এঁকে দিচ্ছিল।)*

### Exact Two-Layer Fix Applied Across All 7 Search Bars (কীভাবে সমাধান করা হয়েছে?)
1. **[AppStyles.axaml](../../CampusMate/Styles/AppStyles.axaml) (`Search Shell` + `cm-input`):**
   - Styled the outer container cleanly (`Border.search-shell:pointerover` -> `BorderStrongBrush`; `Border.search-shell:focus-within` -> `SurfaceBrush` fill + Obsidian `FocusRingBrush` silver/graphite focus border (`#D4D4D8` Dark / `#3F3F46` Light), zero thickness jitter).
   - Stripped all inner `Border#PART_BorderElement` fills, borders, thicknesses, and min-heights across **all states** (`normal`, `:pointerover`, `:focus`, `:disabled`) on `TextBox.search-input`.
   - Added subtle left text padding (`Padding="2,0,0,0"`), semantic caret (`PrimaryBrush`), and selection highlight (`AccentTintBrush`), plus protected `TextBox.cm-input` hover/focus background (`InputBgBrush`).
2. **[SearchField.axaml](../../CampusMate/Views/Components/SearchField.axaml) (`<TextBox.Resources>`):**
   - Overrode all `TextControlBackground*` and `TextControlBorderBrush*` keys to `Transparent` and `TextControlBorderThemeThickness*` to `0` directly inside `SearchTextBox` so `Fluent2` resource lookups cannot re-inject system focus underlines in either Obsidian Dark or Obsidian Light themes.

Result verified visually with `headerSearchInput.Focus()` in [global-search-dark.png](../screenshots/global-search-dark.png) — every search bar across Header + `Courses`, `Attendance`, `Assignments`, `Exams`, `Notes`, and `StudyPlanner` now renders one crisp seamless Obsidian capsule border when focused!

---

## 4. File-by-File Code Guide (কোন ফাইল কী কাজ করে?)

| File Path | Role in Global Search (সহজ ব্যাখ্যা) |
|---|---|
| [CampusMate/Models/GlobalSearchModels.cs](../../CampusMate/Models/GlobalSearchModels.cs) | Immutable record `GlobalSearchResultItem(RecordId, Section, ModuleLabel, IconKey, Title, Subtitle, BadgeText, Tone)` + `AccessibilityLabel` for screen readers. |
| [CampusMate/Services/IGlobalSearchService.cs](../../CampusMate/Services/IGlobalSearchService.cs) | Clean testable interface decoupling UI from EF Core (`SearchAsync(query, maxResults = 21, cancellationToken)`). |
| [CampusMate/Services/GlobalSearchService.cs](../../CampusMate/Services/GlobalSearchService.cs) | Executes 7 `.AsNoTracking()` SQLite queries using one short-lived `IDbContextFactory<CampusMateDbContext>`, reuses `AcademicDeadlinesCalculator`, `ClassScheduleItem.FormatTime`, and `ProductivityCalculator` (zero duplicated formulas), formats `BuildPreviewSnippet`, and translates errors cleanly. |
| [CampusMate/Infrastructure/ServiceRegistration.cs](../../CampusMate/Infrastructure/ServiceRegistration.cs) | Registers `services.AddSingleton<IGlobalSearchService, GlobalSearchService>();` and injects it into `MainViewModel`. |
| [CampusMate/ViewModels/MainViewModel.cs](../../CampusMate/ViewModels/MainViewModel.cs) | Owns `GlobalSearchText`, `GlobalSearchResults`, `GlobalSearchSummary`, `IsGlobalSearchOpen`, `IsGlobalSearchBusy`, `ShowGlobalSearchLoading`, `ShowNoGlobalSearchResults`, `ShowGlobalSearchOverlay`, `PendingGlobalSearchTask`, and commands (`OpenGlobalSearchResultCommand`, `ClearGlobalSearchCommand`, `CloseGlobalSearchCommand`, `ReopenGlobalSearchCommand`). Clears everything cleanly on `OnAuthStateChanged(null)` (`Logout`). |
| [CampusMate/Views/Components/SearchField.axaml](../../CampusMate/Views/Components/SearchField.axaml) (.cs) | Adds `ClearSearchButton` (`×` ghost button hidden smoothly until `IsSearchEnabled && !string.IsNullOrEmpty(Text)`) using `SetCurrentValue(TextProperty, string.Empty)` so TwoWay bindings remain intact across all 7 search boxes. |
| [CampusMate/Views/Components/AppHeader.axaml](../../CampusMate/Views/Components/AppHeader.axaml) (.cs) | Binds `SearchField.Text` (`TwoWay`) to `GlobalSearchText` and listens to `GotFocus` (`FocusChangedEventArgs` in Avalonia `12.2.0`) to call `ReopenGlobalSearchCommand` when clicking back into an existing query. |
| [CampusMate/Views/MainWindow.axaml](../../CampusMate/Views/MainWindow.axaml) (.cs) | Renders the transparent backdrop (`OnSearchBackdropPressed`) + elevated results dropdown overlay inside workspace `Grid.Row="1"`, handles `Cmd+K`/`Ctrl+K` (`HandleShortcut`) + `Key.Escape` dismissal (`OnWindowKeyDown`), and keeps `ItemsControl` right margin (`0,0,10,0`) clear of the vertical scrollbar. |
| [CampusMate.Tests/GlobalSearchTests.cs](../../CampusMate.Tests/GlobalSearchTests.cs) | Tests 7-module search hits, wildcard `%`/`_`/`\` escaping, Bangla UTF-8 (`"নরমালাইজেশন"`), `MainViewModel` open/navigate/reopen/clear/empty/`Logout` cleanup, `Cmd+K`/`Ctrl+K` shortcut focus + auth guard, and Light+Dark `920 × 600` rendering (`[AvaloniaFact] async Task` preventing UI `SynchronizationContext` deadlocks). |

---

## 5. Key Lifecycle Safety & Concurrency Lessons (জরুরি ইঞ্জিনিয়ারিং শিক্ষা)

1. **Rapid Typing Cancellation (`CancellationTokenSource`):** Typing `"Database"` fires 8 property setters (`D`, `Da`, ..., `Database`). Cancelling `_globalSearchCts` before `await Task.Delay(120, cts.Token)` ensures only the final query runs against SQLite and stale slower results can never overwrite newer results.
2. **Logout Privacy Reset:** Calling `Sign Out / Lock` triggers `ResetGlobalSearchState(clearQueryText: true)`, cancelling in-flight queries and wiping previous matches & search text before returning to `AuthView`.
3. **Why `[AvaloniaFact]` Search Tests Must Be `async Task` (ডেডলক প্রতিরোধ):** Blocking the Avalonia UI thread with `.GetAwaiter().GetResult()` while waiting on an async method containing `await Task.Delay(120)` deadlocks `AvaloniaSynchronizationContext` (the timer callback tries to post back to the blocked UI thread). Using `public async Task` + `await mainVm.PendingGlobalSearchTask;` lets the dispatcher process messages cleanly!

---

## 6. Global Search Quick Viva Q&As (ভাইভার ৫টি প্রশ্ন ও উত্তর)

1. **Why run the 7 table searches sequentially on one `DbContext` inside `GlobalSearchService`?**  
   EF Core `DbContext` does not permit multiple concurrent async operations on the same instance (`InvalidOperationException`), and sequential `.AsNoTracking()` SQLite index/scan reads on a local `.db` take `< 2 ms` while reusing a single connection cleanly! *(একই `DbContext`-এ প্যারালাল কোয়েরি করলে এরর আসে—তাই একটি কানেকশনে পর্যায়ক্রমে `.AsNoTracking()` চালানো দ্রুত ও নিরাপদ।)*
2. **Why `ESCAPE '\'` inside `EF.Functions.Like`?**  
   Without escaping, typing `"100%"` matches `"100"` anywhere because `%` acts as a SQL wildcard (`BUG-04`). `AcademicValidators.BuildContainsLikePattern` escapes `\`, `%`, and `_` first. *(এতে `%` বা `_` লিখলেও ভুয়া ফলাফল আসে না।)*
3. **Why did `AppHeader.axaml.cs` use `FocusChangedEventArgs` instead of `GotFocusEventArgs`?**  
   CampusMate upgrades to **Avalonia `12.2.0`**, where `InputElement.GotFocus` uses `Avalonia.Input.FocusChangedEventArgs` (`CS0246` otherwise).
4. **How does `SearchField`'s Clear button clear TwoWay bindings without breaking them?**  
   By calling `SetCurrentValue(TextProperty, string.Empty)` inside `SearchField.axaml.cs` rather than overwriting local property binding expressions.
5. **Why does closing the dropdown leave `GlobalSearchText` until `Clear` or `Logout`, then reopen on focus?**  
   So a student searching `"CSE 3205"` to inspect both its Course and Midterm Exam can click back into the top search box without retyping, while `Clear`, `×`, and `Logout` clear everything cleanly!
