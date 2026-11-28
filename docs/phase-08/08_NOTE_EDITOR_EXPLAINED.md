# 08 — Note Editor & Unsaved-Change Protection Explained (English + বাংলা)

> **নোট এডিটর এবং অসংরক্ষিত পরিবর্তন সুরক্ষা**  
> [NoteEditor.axaml](../../CampusMate/Views/Components/NoteEditor.axaml) and [NotesViewModel.cs](../../CampusMate/ViewModels/NotesViewModel.cs) let students compose study summaries cleanly while preventing accidental loss of half-typed drafts.

> **Rendered Screenshot:** [note-editor-light.png](../screenshots/note-editor-light.png)

---

## 1. Honest Text Format Scope (সৎ টেক্সট ফরম্যাট নীতি)

- **English:** Uses Avalonia's multiline `TextBox` (`AcceptsReturn="True"`, `TextWrapping="Wrap"`, min height `210px`) stored as clean **UTF-8 plain text** in SQLite (`Notes.Content`), supporting Markdown-style headings (`# Heading`), bullets (`- Bullet`), and steps (`1. Step`) honestly without claiming a fake WYSIWYG rich-text toolbar.
- **বাংলা ব্যাখ্যা:** নোটসগুলো সাধারণ UTF-8 টেক্সট হিসেবে SQLite-এ সেভ হয় যেখানে শিক্ষার্থী সহজে `# Heading` বা `- Bullet` স্টাইলে লিখতে পারেন; কোনো অসত্য HTML/WYSIWYG দাবি করা হয়নি।

---

## 2. Field Validation & Normalization Rules (`AcademicValidators`)

| Field | Constant / Rule | Error Trigger | Normalization (`NormalizeNote`) |
|---|---|---|---|
| **Course (`CourseId`)** | Optional `int?` (`> 0` if set, must exist in `Courses`) | Missing course in DB or `<= 0` | `input.CourseId is > 0 ? input.CourseId : null` |
| **Title (`Title`)** | Required; `NoteTitleMaxLength = 160` | Blank / `> 160` chars | `.Trim()` |
| **Content (`Content`)** | Required; `NoteContentMaxLength = 10000`; `content.Any(char.IsLetterOrDigit)` | Empty, punctuation-only (`"---..."`), or `> 10,000` chars | **`.TrimEnd()`** *(leading spaces preserved for nested bullet indentation!)* |
| **Pin Flag (`IsPinned`)** | Boolean (`false` default) | — | Copied cleanly to SQLite |

**Why `.TrimEnd()` instead of `.Trim()`?**  
*বাংলা:* ছাত্রছাত্রীরা অনেক সময় সাব-পয়েন্ট লেখার জন্য লাইনের শুরুতে স্পেস দেয় (`  - Subpoint`)। `.Trim()` শুরু ও শেষ দুদিক থেকেই স্পেস কাটে, তাই কেবল শেষের বাড়তি খালি লাইন সরাতে `.TrimEnd()` ব্যবহার করা হয়েছে।

---

## 3. Dirty-Edit Detection & Discard Confirmation (`HasUnsavedChanges`)

`NotesViewModel` snapshots original values when opening the editor (`_originalTitle`, `_originalContent`, `_originalCourseId`, `_originalIsPinned`):
```csharp
TitleInput != _originalTitle
|| ContentInput != _originalContent
|| SelectedEditorCourse.Value != _originalCourseId
|| IsPinnedInput != _originalIsPinned
```
When `HasUnsavedChanges == true` and the user clicks **Cancel**, **+ Create Note**, or **Edit** on another note:
1. Intended next action is stored inside `_pendingDiscardAction`.
2. `IsDiscardConfirmVisible = true` shows **Keep Editing** and **Discard Changes**.
3. **Keep Editing** keeps every typed character untouched (`NotesManagementTests.cs` verifies this!). *(বাংলা: ভুলে Cancel চাপলেও টাইপ করা লেখা হারিয়ে যায় না!)*
4. **Discard Changes** executes `_pendingDiscardAction` cleanly.
