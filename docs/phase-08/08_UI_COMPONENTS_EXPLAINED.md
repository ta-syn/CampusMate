# 08 — Reusable UI Components Explained

Phase 08 adds four reusable Avalonia `UserControl` components under `CampusMate/Views/Components/` styled exclusively via CampusMate's centralized theme tokens (`ThemeBrushes.axaml`, `ComponentStyles.axaml`) so every view adapts seamlessly to **Light** and **Dark** themes.

---

## 1. Component Inventory

| Component | Files | Where Used | Purpose |
|---|---|---|---|
| **NoteCard** | [NoteCard.axaml](../CampusMate/Views/Components/NoteCard.axaml) / [.axaml.cs](../CampusMate/Views/Components/NoteCard.axaml.cs) | `NotesView` (both Pinned showcase & main Notes library) | Renders Course/Independent pill, Pinned pill, Title, single-line trimmed preview, timestamps, and Read/Pin/Edit/Delete actions. |
| **NoteEditor** | [NoteEditor.axaml](../CampusMate/Views/Components/NoteEditor.axaml) / [.axaml.cs](../CampusMate/Views/Components/NoteEditor.axaml.cs) | `NotesView` (Create/Edit mode) | Renders Course dropdown, `Pin This Note` toggle, required Title box, large multiline plain-text Content area (`AcceptsReturn="True"`), inline validation feedback, and dirty-edit discard confirmation banner. |
| **StudyTaskCard** | [StudyTaskCard.axaml](../CampusMate/Views/Components/StudyTaskCard.axaml) / [.axaml.cs](../CampusMate/Views/Components/StudyTaskCard.axaml.cs) | `StudyPlannerView` (Weekly selected-day list, Today tasks, Overdue & Upcoming, and All Tasks list) | Displays priority badge (`Low`/`Medium`/`High`), dynamic status pill (`Pending` / `Due Today` / `Overdue · X days` / `Completed`), formatted target date column, Complete/Reopen button, Edit, and Delete buttons. |
| **StudyTaskForm** | [StudyTaskForm.axaml](../CampusMate/Views/Components/StudyTaskForm.axaml) / [.axaml.cs](../CampusMate/Views/Components/StudyTaskForm.axaml.cs) | `StudyPlannerView` (Add/Edit mode) | Provides required Title box, `CalendarDatePicker` + **Clear Date** button for nullable `DueDate`, segmented Priority selector (`Low`/`Medium`/`High`), optional Description multiline field, and inline validation errors. |

---

## 2. Two Binding Strategies in Avalonia `UserControl`s

Why do `NoteCard` and `StudyTaskCard` define `StyledProperty<T>` properties with `{Binding $parent[UserControl]...}`, while `NoteEditor` and `StudyTaskForm` inherit their parent `DataContext` directly?

1. **Card Controls (`NoteCard`, `StudyTaskCard`) are rendered inside `ItemsControl.ItemTemplate`:**
   - Inside an `ItemsControl`, each item's `DataContext` is the row DTO (`NoteListItem` or `StudyTaskListItem`), which **does not hold ViewModel commands** like `ReadNoteCommand` or `ToggleCompletionCommand`.
   - Defining `StyledProperty` dependencies (`TitleProperty`, `CommandItemProperty`, `EditCommandProperty`, `DeleteCommandProperty`, `ToggleCompletionCommandProperty`) lets the card pull row fields from each list item AND pull commands cleanly via `$parent[ItemsControl].((vm:NotesViewModel)DataContext)...` without breaking compiled XAML type checking (`x:DataType`)!

2. **Form Controls (`NoteEditor`, `StudyTaskForm`) live outside item templates:**
   - Placed directly inside `NotesView` and `StudyPlannerView`, they inherit `NotesViewModel` / `StudyPlannerViewModel` automatically and set `x:DataType="vm:NotesViewModel"` / `x:DataType="vm:StudyPlannerViewModel"` on the root `<UserControl>`.
   - Moving 140+ lines of editor/form XAML out into dedicated components keeps [NotesView.axaml](../CampusMate/Views/Notes/NotesView.axaml) and [StudyPlannerView.axaml](../CampusMate/Views/StudyPlanner/StudyPlannerView.axaml) clean and modular.
