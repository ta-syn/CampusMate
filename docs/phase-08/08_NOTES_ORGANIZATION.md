# 08 — Notes Organization, Pinning, Search & Sorting Explained

The Notes workspace organizes notes across four dimensions simultaneously so a student with dozens of lecture summaries can locate a specific formula or topic immediately.

---

## 1. Course-Wise & Independent Organization (`courseFilter`)

In [INoteService.cs](../CampusMate/Services/INoteService.cs), `GetNotesAsync` uses a clean three-mode integer filter convention for `int? courseFilter`:

| `courseFilter` Value | Meaning | SQL / LINQ Translation |
|---|---|---|
| `null` | **All Notes** | No `CourseId` filter applied |
| `0` | **Independent Notes (No Course)** | `n.CourseId == null` |
| `> 0` | **Specific Course** | `n.CourseId == courseFilter.Value` |

Notice why `0` is completely safe as the sentinel for Independent Notes: SQLite auto-increment primary keys start at `1`, and `AcademicValidators.ValidateNote` rejects `CourseId <= 0`, so no real course can ever have `Id == 0`.

When courses are loaded in `NotesViewModel`, `FilterCourseOptions` is populated dynamically from SQLite via `ICourseService.GetCoursesAsync()` with:
1. `(null, "All Courses")`
2. `(0, "Independent Notes (No Course)")`
3. Each enrolled `Course` sorted cleanly as `"CODE — Name"`.

---

## 2. Pinned Study Notes & `NotePinFilter`

Pinning was upgraded from memory-only UI state into an actual SQLite column (`Notes.IsPinned`) via migration `20261128164359_AddNotePinning`.

- `NotesView` displays a dedicated **Pinned Study Notes** card section at the top whenever `PinnedNotes.Count > 0`.
- Users can also filter the main list using the segmented buttons bound to `NotePinFilter`:
  - `All` (`All Notes`)
  - `PinnedOnly` (`Pinned Only`)
  - `UnpinnedOnly` (`Unpinned`)
- Toggling Pin/Unpin on either a Pinned showcase item or a list card updates SQLite immediately (`SetNotePinnedAsync`), refreshes `PinnedCount`, and moves the card into or out of `PinnedNotes`.

---

## 3. SQLite `LIKE` Multi-Field Search

When `searchText` is non-empty, [NoteService.cs](../CampusMate/Services/NoteService.cs) trims the query and wraps it as `%pattern%`, querying SQLite across **four fields** simultaneously:

1. `n.Title`
2. `n.Content`
3. `n.Course.CourseCode` (when linked)
4. `n.Course.CourseName` (when linked)

Because `Course` can be `null`, null checks guard `n.Course != null` before translating `EF.Functions.Like(...)`. In SQLite, `LIKE` on ASCII Latin text is case-insensitive by default, matching `"MVVM"`, `"mvvm"`, `"clustered"`, or `"Database Systems"` smoothly.

---

## 4. Five Predictable `NoteSortOption` Modes

`NotesViewModel.SortOptions` exposes five explicit, deterministic sorts (with secondary tie-breakers so order never flickers):

| Option | Primary Key | Tie-Breaker | Executed Where |
|---|---|---|---|
| `RecentlyUpdated` (default) | `UpdatedAt DESC` | `Id DESC` | SQLite (`ORDER BY`) |
| `RecentlyCreated` | `CreatedAt DESC` | `Id DESC` | SQLite (`ORDER BY`) |
| `OldestFirst` | `CreatedAt ASC` | `Id ASC` | SQLite (`ORDER BY`) |
| `TitleAsc` | `Title ASC` (`OrdinalIgnoreCase`) | `UpdatedAt DESC` | Projected client sort |
| `TitleDesc` | `Title DESC` (`OrdinalIgnoreCase`) | `UpdatedAt DESC` | Projected client sort |

Why does `TitleAsc` / `TitleDesc` apply `StringComparer.OrdinalIgnoreCase` on the projected `NoteListItem` list? SQLite's default binary collation sorts uppercase `"Z"` before lowercase `"a"`; client-side `OrdinalIgnoreCase` ensures predictable A–Z / Z–A alphabetical order regardless of capitalization.
