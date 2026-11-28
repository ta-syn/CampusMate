# 08 — Notes Management Architecture

The **Notes Management** module turns CampusMate's Notes page into a local SQLite-backed student knowledge base where you can create lecture summaries, organize notes by course or standalone, pin exam formula sheets, search across note contents and course names, read notes comfortably in an inline reader, and delete notes safely without touching enrolled courses.

> **Rendered UI:** [notes-light.png](./screenshots/notes-light.png) · [note-editor-light.png](./screenshots/note-editor-light.png) · [notes-dark.png](./screenshots/notes-dark.png)

---

## 1. End-to-End Architecture

```mermaid
flowchart LR
    UI["NotesView.axaml + NoteCard + NoteEditor"] -->|Compiled Bindings + Commands| VM["NotesViewModel"]
    VM -->|Calls INoteService| SVC["NoteService"]
    VM -->|Calls ICourseService| CSVC["CourseService"]
    SVC -->|Validates| VAL["AcademicValidators"]
    SVC -->|Computes Summaries| CALC["ProductivityCalculator"]
    SVC -->|Short-lived DbContext| DB[("SQLite: Notes & Courses")]
```

---

## 2. Core Components & Responsibilities

| Layer | File | Responsibility |
|---|---|---|
| **Domain Entity** | [Note.cs](../CampusMate/Models/Note.cs) | Persists `Id`, optional `CourseId`, `Title`, `Content`, `IsPinned`, `CreatedAt`, `UpdatedAt`. |
| **DTOs & Projections** | [ProductivityModels.cs](../CampusMate/Models/ProductivityModels.cs) | `NoteInput`, `NotePinFilter`, `NoteSortOption`, `NoteListItem` (preview + course badge labels), `NoteSummaryMetrics`. |
| **EF Configuration** | [NoteConfiguration.cs](../CampusMate/Data/Configurations/NoteConfiguration.cs) | Nullable FK `CourseId` with `DeleteBehavior.SetNull`; composite index `(IsPinned, UpdatedAt)`. |
| **Schema Migration** | [AddNotePinning](../CampusMate/Data/Migrations/20261128164359_AddNotePinning.cs) | Additive SQLite migration adding `IsPinned INTEGER NOT NULL DEFAULT 0` and `IX_Notes_IsPinned_UpdatedAt`. |
| **Validator** | [AcademicValidators.cs](../CampusMate/Services/AcademicValidators.cs) | `ValidateNote` & `NormalizeNote` (max length 160 title / 10,000 content; meaningful text guard). |
| **Service** | [NoteService.cs](../CampusMate/Services/NoteService.cs) | Async CRUD, course existence guard, SQLite pinning (`SetNotePinnedAsync`), SQL `LIKE` search, 5 sort modes. |
| **ViewModel** | [NotesViewModel.cs](../CampusMate/ViewModels/NotesViewModel.cs) | Orchestrates KPIs, Pinned Notes showcase, inline Reader drawer, Note Editor, dirty-edit guard, and delete confirmation. |
| **Reusable UI** | [NoteCard.axaml](../CampusMate/Views/Components/NoteCard.axaml), [NoteEditor.axaml](../CampusMate/Views/Components/NoteEditor.axaml), [NotesView.axaml](../CampusMate/Views/Notes/NotesView.axaml) | Accessible Dark & Light cards, filter toolbar, reader panel, and editor form. |

---

## 3. Optional Course Relationship (`DeleteBehavior.SetNull`)

Unlike `Assignment` or `Exam` (which require a valid `CourseId` and use `DeleteBehavior.Restrict`), a student note may describe general study habits, cross-subject exam formulas, or lab commands not tied to one course.

In [NoteConfiguration.cs](../CampusMate/Data/Configurations/NoteConfiguration.cs):

- `Note.CourseId` is `int?` (`nullable` in SQLite).
- Foreign key targets `Course.Id` with `DeleteBehavior.SetNull`.
- **Result when deleting a Course:** `Notes` linked to that course are **not deleted** and do **not** block course deletion when only `SetNull` relationships remain — instead their `CourseId` becomes `NULL`, converting them into `Independent Note` entries automatically.
- **Result when deleting a Note:** `DeleteNoteAsync` removes **only** that single `Note` row; the parent `Course` remains intact.

---

## 4. CRUD Lifecycle Walkthrough

1. **Create:** User clicks `+ Create Note` -> `NotesViewModel.BeginCreateNote()` -> fills Title, Content, optional Course, and Pin toggle -> `SaveNoteAsync()` validates -> `NoteService.CreateNoteAsync()` verifies optional `CourseId` exists in SQLite -> saves UTC `CreatedAt` & `UpdatedAt`.
2. **Read:** `GetNotesOverviewAsync()` loads `Notes` with `.Include(n => n.Course)` and computes `NoteSummaryMetrics`; clicking **Read** on any [NoteCard](../CampusMate/Views/Components/NoteCard.axaml) toggles `SelectedNoteReader` cleanly without leaving the page.
3. **Update:** Clicking **Edit** pre-populates `TitleInput`, `ContentInput`, `SelectedEditorCourse`, and `IsPinnedInput`. Saving calls `NoteService.UpdateNoteAsync()` preserving `Id` and `CreatedAt`, updating `UpdatedAt = DateTime.UtcNow`.
4. **Pin / Unpin:** Clicking **Pin** / **Unpin** calls `NoteService.SetNotePinnedAsync(id, !item.IsPinned)`, persisting immediately in SQLite (`Notes.IsPinned`) and refreshing `PinnedNotes` + KPI counters.
5. **Delete:** Clicking **Delete** opens a visible confirmation banner (`IsDeleteConfirmVisible`) before invoking `NoteService.DeleteNoteAsync()`.
