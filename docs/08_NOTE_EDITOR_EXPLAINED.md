# 08 — Note Editor & Unsaved-Change Protection Explained

[NoteEditor.axaml](../CampusMate/Views/Components/NoteEditor.axaml) and [NotesViewModel.cs](../CampusMate/ViewModels/NotesViewModel.cs) provide an inline workspace for writing and revising study notes while protecting students against accidental edits loss.

> **Rendered Screenshot:** [note-editor-light.png](./screenshots/note-editor-light.png)

---

## 1. Honest Text Format Scope

The editor uses Avalonia's multiline `TextBox` (`AcceptsReturn="True"`, `TextWrapping="Wrap"`, minimum height `210px`) stored as clean **UTF-8 plain text** in SQLite (`Notes.Content`).

It supports structured **Markdown-style line organization** — for example:
- `# Section Heading`
- `- Bullet points`
- `1. Numbered steps`

CampusMate honestly states this in the editor subtitle (*"Supports clean plain text & Markdown-style lines (# Heading, - Bullet, 1. Step); stored safely in SQLite"*) rather than claiming a fake WYSIWYG HTML/rich-text toolbar that does not exist.

---

## 2. Field Validation & Normalization Rules

All checks live centrally in [AcademicValidators.cs](../CampusMate/Services/AcademicValidators.cs):

| Field | Constant / Rule | Error Trigger | Normalization (`NormalizeNote`) |
|---|---|---|---|
| **Course (`CourseId`)** | Optional `int?`; if provided must be `> 0` and exist in `Courses` | `<= 0` or missing course in DB | `input.CourseId is > 0 ? input.CourseId : null` |
| **Title (`Title`)** | Required; max `NoteTitleMaxLength = 160` | Empty / whitespace, or `> 160` chars | `.Trim()` |
| **Content (`Content`)** | Required; max `NoteContentMaxLength = 10000`; must contain at least one letter or digit | Empty/whitespace, punctuation-only (e.g. `"---..."`), or `> 10000` chars | `.TrimEnd()` (preserves intentional leading indentation & Markdown line breaks) |
| **Pin Flag (`IsPinned`)** | Boolean | — | Copied directly to `Note.IsPinned` |

Why `.TrimEnd()` instead of `.Trim()` on `Content`? Students often indent nested bullets (`  - Subpoint`); `.Trim()` would strip leading indentation on line 1, while `.TrimEnd()` removes trailing empty lines cleanly without mangling indentation.

---

## 3. Dirty-Edit Detection & Discard Confirmation

A common frustration in note apps is clicking `+ Create Note` or `Cancel` while typing and silently losing work. `NotesViewModel` tracks original editor snapshots:

- `_originalTitle`
- `_originalContent`
- `_originalCourseId`
- `_originalIsPinned`

Whenever `IsEditorOpen` is `true`, the computed `HasUnsavedChanges` property compares the current input controls against those original values:

```csharp
TitleInput != _originalTitle
|| ContentInput != _originalContent
|| SelectedEditorCourse.Value != _originalCourseId
|| IsPinnedInput != _originalIsPinned
```

If the user clicks **Cancel**, **+ Create Note**, or **Edit** on another note while `HasUnsavedChanges == true`:
1. The intended continuation (close editor, open new note, or load clicked note) is stored in `_pendingDiscardAction`.
2. `IsDiscardConfirmVisible = true` opens an inline warning banner with **Keep Editing** and **Discard Changes**.
3. Choosing **Keep Editing** clears `_pendingDiscardAction` and leaves all draft text untouched (`NotesManagementTests.cs` verifies this behavior directly).
4. Choosing **Discard Changes** invokes `_pendingDiscardAction` cleanly.
