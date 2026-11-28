# 07 — Reusable UI Components Explained (Phase 07)

This guide explains the **5 new domain UI components** created in Phase 07 alongside the existing Phase 03/05/06 components, plus the XAML layout fix caught during screenshot review.

*(সহজ বাংলা সারাংশ: Phase 07-এ ৫টি নতুন পুনর্ব্যবহারযোগ্য UI কম্পোনেন্ট তৈরি করা হয়েছে এবং Light/Dark স্ক্রিনশট পরীক্ষা করে ২-সারির ফিল্টার বার দিয়ে টেক্সট কাটা যাওয়া ঠিক করা হয়েছে।)*

---

## 1. New Components Created in `CampusMate/Views/Components/`

| Component | Binding Pattern | Responsibility & Key Properties |
|---|---|---|
| [DeadlineAlertBanner.axaml](../CampusMate/Views/Components/DeadlineAlertBanner.axaml) | `StyledProperty` (`Title`, `Subtitle`, `Alerts`) | Calm in-app alert banner showing overdue assignments, due-today/tomorrow tasks, and today/tomorrow exams. Automatically hides when `Alerts.Count == 0`. |
| [AssignmentCard.axaml](../CampusMate/Views/Components/AssignmentCard.axaml) | `StyledProperty` + `ICommand`s | Displays Course badge, wrapped Title, Priority badge, Stored Status pill, Dynamic Deadline/Overdue pill, Due Date, Description, Timestamps, plus `Details`, `Edit`, and `Delete` actions. |
| [AssignmentForm.axaml](../CampusMate/Views/Components/AssignmentForm.axaml) | `x:DataType="vm:AssignmentsViewModel"` | Inline create/edit form with Course `ComboBox`, `CalendarDatePicker`, Title, 3 Priority toggle buttons (`Low`/`Medium`/`High`), 3 Workflow Status buttons (`Pending`/`In Progress`/`Submitted`), Description box, inline errors, Save & Cancel. |
| [ExamCard.axaml](../CampusMate/Views/Components/ExamCard.axaml) | `StyledProperty` + `ICommand`s | Displays Course badge, wrapped Exam Title, ExamType badge, Calendar Countdown pill (`Exam today`, `Exam tomorrow`, `Exam in X days`, `Exam date passed`), Exam Date, Location, Notes, plus `Details`, `Edit`, and `Delete`. |
| [ExamForm.axaml](../CampusMate/Views/Components/ExamForm.axaml) | `x:DataType="vm:ExamsViewModel"` | Inline create/edit form with Course, ExamType, Exam Date picker, Exam Title, Location/Room, Syllabus Notes, inline errors, Save & Cancel. |

### Shared Design System Components Reused
`PageContainer`, `SectionHeader`, `SummaryCard` (updated with `TextWrapping="Wrap"` on titles), `StatusBadge`, `FormField`, `SearchField`, `EmptyState`, `LoadingState`, `FeedbackBanner`, and `ConfirmationDialog`.

---

## 2. Style Extension & Visual Bugs Fixed

1. **Added `Button.cm-choice-btn.active-primary` ([AppStyles.axaml](../CampusMate/Styles/AppStyles.axaml)):** Paired with existing `.active-success`, `.active-warning`, and `.active-danger` so Priority (`Low`/`Medium`/`High`) and Status (`Pending`/`In Progress`/`Submitted`) segmented buttons render distinct active borders & soft tints in both Light and Dark themes.
2. **Avalonia Compiled Binding `DataContext` Lesson:** Changing `DataContext="{Binding SelectedAssignmentDetail}"` directly on the same `<Border>` that checks `IsVisible="{Binding IsDetailOpen}"` causes `AVLN2000` compile error because `IsVisible` evaluates against the child `x:DataType`. Moving `DataContext` onto the inner `<StackPanel>` fixed both detail cards cleanly.
3. **Discovery Filter Bar 2-Row Split Caught Visually:** In the first `assignments-light.png` & `exams-light.png` renders, placing Search + Sort + 3 Filter ComboBoxes + Clear on a single 6-column row clipped `"Sort: Due Da..."` and `"All Exam Typ..."`. Splitting Search + Sort + Clear into Row 1 and 3 equal-width filter dropdowns (`*,*,*`) into Row 2 eliminated all text clipping completely.
