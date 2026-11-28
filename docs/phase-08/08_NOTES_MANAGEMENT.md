# 08 — Notes Management Architecture (English + বাংলা)

> **নোটস ম্যানেজমেন্ট আর্কিটেকচার**  
> The **Notes Management** module provides a SQLite-backed student knowledge base supporting course-linked lecture summaries, standalone study notes, SQLite-persisted pinning, inline reading, multi-field search, and safe deletion without touching enrolled courses.

**বাংলা মূল ধারণা:**  
CampusMate-এর Notes মডিউলে শিক্ষার্থীরা নির্দিষ্ট কোর্সের লেকচার নোট বা কোর্স-নিরপেক্ষ সাধারণ নোট তৈরি করতে পারে। গুরুত্বপূর্ণ নোট **Pin** করে ওপরে রাখা যায়, নিরাপদ রিডার প্যানেলে পড়া যায়, এবং কোনো খালি কোর্স ডিলিট করলেও তার নোট মুছে যায় না (`SetNull`)।

> **Rendered UI:** [notes-light.png](../screenshots/notes-light.png) · [note-editor-light.png](../screenshots/note-editor-light.png) · [notes-dark.png](../screenshots/notes-dark.png)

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

## 2. Core Components & Responsibilities (কোন ফাইলের কী কাজ?)

| Layer | File | Responsibility (ইংরেজি ও বাংলা বিবরণ) |
|---|---|---|
| **Domain Entity** | [Note.cs](../../CampusMate/Models/Note.cs) | Persists `Id`, optional `CourseId`, `Title`, `Content`, `IsPinned`, `CreatedAt`, `UpdatedAt`. |
| **DTOs & Projections** | [ProductivityModels.cs](../../CampusMate/Models/ProductivityModels.cs) | `NoteInput`, `NotePinFilter`, `NoteSortOption`, `NoteListItem`, `NoteSummaryMetrics`. |
| **EF Configuration** | [NoteConfiguration.cs](../../CampusMate/Data/Configurations/NoteConfiguration.cs) | Nullable FK `CourseId` with `DeleteBehavior.SetNull`; composite index `(IsPinned, UpdatedAt)`. |
| **Schema Migration** | [AddNotePinning](../../CampusMate/Data/Migrations/20261128164359_AddNotePinning.cs) | Additive SQLite migration adding `IsPinned INTEGER NOT NULL DEFAULT 0` and `IX_Notes_IsPinned_UpdatedAt`. |
| **Validator** | [AcademicValidators.TasksAndNotes.cs](../../CampusMate/Services/AcademicValidators.TasksAndNotes.cs) | `ValidateNote` & `NormalizeNote` (160 title / 10,000 content; meaningful text guard; SQL `LIKE` escaping in `Common.cs`). |
| **Service** | [NoteService.cs](../../CampusMate/Services/NoteService.cs) | Async CRUD, course guard, SQLite pinning (`SetNotePinnedAsync`), SQL `LIKE` search, 5 sorts. |
| **ViewModel** | [NotesViewModel.cs](../../CampusMate/ViewModels/NotesViewModel.cs) | Manages KPIs, Pinned Notes showcase, Reader drawer, Editor, dirty-edit guard, and delete modal. |
| **Reusable UI** | [NoteCard.axaml](../../CampusMate/Views/Components/NoteCard.axaml), [NoteEditor.axaml](../../CampusMate/Views/Components/NoteEditor.axaml), [NotesView.axaml](../../CampusMate/Views/Notes/NotesView.axaml) | Light/Dark cards, filter toolbar, reader panel, and editor form. |

---

## 3. Optional Course Relationship (`DeleteBehavior.SetNull`)

Unlike `Assignment` or `Exam` (which require a valid `CourseId` via `DeleteBehavior.Restrict`), `Note.CourseId` is nullable (`int?`):
- **Result when deleting a Course:** `Notes` linked to that course are **never deleted** — SQLite automatically turns `CourseId = NULL`, converting them cleanly into `Independent Note` items.
- **Result when deleting a Note:** Removes only that single `Note` row while keeping the parent `Course` intact.

**বাংলা ব্যাখ্যা:** পরীক্ষার রেকর্ড কোর্স ছাড়া অর্থহীন তাই `Restrict` রাখা হয়েছে, কিন্তু পড়ার নোট কোর্স মুছে দিলেও দরকারি থাকে বলে `SetNull` ব্যবহার করা হয়েছে!

---

## 4. CRUD & Pinning Lifecycle (কাজ করার ধাপসমূহ)

1. **Create:** Click `+ Create Note` -> fill Title, Content, optional Course & Pin -> `ValidateNote` + DB course check -> inserts UTC `CreatedAt` & `UpdatedAt`. *(নতুন নোট তৈরি)*
2. **Read:** `GetNotesOverviewAsync()` loads `Notes` (`.Include(n => n.Course)`); clicking **Read** populates `SelectedNoteReader` inline cleanly. *(পুরো নোট পড়া)*
3. **Update:** Clicking **Edit** loads current fields + tracks originals; saving updates `UpdatedAt` while keeping `CreatedAt`. *(সেভ ছাড়া বের হলে সতর্ক করে)*
4. **Pin / Unpin:** Calls `NoteService.SetNotePinnedAsync(id, !item.IsPinned)`, persisting `IsPinned` immediately in SQLite across restarts. *(জরুরি নোট ওপরে পিন)*
5. **Delete:** Requires `ConfirmationDialog` approval, then calls `DeleteNoteAsync()` checking the returned `bool` accurately (`BUG-03` fix). *(নিরাপদ নিশ্চিত ডিলিট)*
