# 07 — Reusable UI Components Explained (Phase 07 — English + বাংলা)

> **Phase 07 পুনর্ব্যবহারযোগ্য ৫টি UI কম্পোনেন্ট পরিচিতি**  
> Explains the **5 new domain UI components** built in `CampusMate/Views/Components/` alongside the Avalonia compiled-binding (`AVLN2000`) and 2-row toolbar improvements caught during visual screenshot review.  
> *(বাংলা সারসংক্ষেপ: Phase 07-এ অ্যাসাইনমেন্ট ও পরীক্ষার কার্ড, ফর্ম ও জরুরি অ্যালার্ট ব্যানারের জন্য ৫টি নতুন কম্পোনেন্ট তৈরি করা হয়েছে এবং পিক্সেল স্ক্রিনশট দেখে ২-সারির ফিল্টার বারের সমস্যা ঠিক করা হয়েছে।)*

---

## 1. Five New Components Created in `CampusMate/Views/Components/`

| Component | Binding Approach | Responsibility & Features (English + বাংলা) |
|---|---|---|
| [DeadlineAlertBanner.axaml](../../CampusMate/Views/Components/DeadlineAlertBanner.axaml) | `StyledProperty` (`Title`, `Subtitle`, `Alerts`) | Calm read-only reminder strip listing overdue, due-today/tomorrow tasks & today/tomorrow exams; collapses (`IsVisible=false`) cleanly when `Alerts.Count == 0`. *(জরুরি কাজের অ্যালার্ট ব্যানার)* |
| [AssignmentCard.axaml](../../CampusMate/Views/Components/AssignmentCard.axaml) | `StyledProperty` + item `ICommand`s | Displays Course pill, wrapped Title, Priority chip, workflow Status badge, live Deadline/Overdue pill, Due Date, Description, plus `Details`, `Edit`, `Delete`. *(অ্যাসাইনমেন্ট কার্ড)* |
| [AssignmentForm.axaml](../../CampusMate/Views/Components/AssignmentForm.axaml) | `x:DataType="vm:AssignmentsViewModel"` | Inline create/edit drawer with Course selector, `CalendarDatePicker`, Title, 3 Priority toggles (`Low`/`Medium`/`High`), 3 Workflow buttons (`Pending`/`In Progress`/`Submitted`), inline red errors, Save & Cancel. *(ইনলাইন অ্যাসাইনমেন্ট ফর্ম)* |
| [ExamCard.axaml](../../CampusMate/Views/Components/ExamCard.axaml) | `StyledProperty` + item `ICommand`s | Displays Course pill, wrapped Exam Title, `ExamType` chip, Calendar countdown pill (`Exam today`, `Exam tomorrow`, `Exam in X days`, `Exam date passed`), Venue, Notes, `Details`, `Edit`, `Delete`. *(পরীক্ষার কার্ড)* |
| [ExamForm.axaml](../../CampusMate/Views/Components/ExamForm.axaml) | `x:DataType="vm:ExamsViewModel"` | Inline form with Course, `ExamType` dropdown, Exam Date picker, Title, Room/Venue, Syllabus Notes, inline validation & Save/Cancel. *(পরীক্ষার ফর্ম)* |

### Reused Design System Primitives
`PageContainer`, `SectionHeader`, `SummaryCard` (with `TextWrapping="Wrap"`), `StatusBadge`, `FormField`, `SearchField`, `EmptyState`, `LoadingState`, `FeedbackBanner`, & `ConfirmationDialog`.

---

## 2. Style Additions & Visual Bugs Fixed in Phase 07 (ডিজাইন সিস্টেম ও বাগ ফিক্স)

1. **Added `Button.cm-choice-btn.active-primary` ([AppStyles.axaml](../../CampusMate/Styles/AppStyles.axaml)):** Pairs cleanly with `.active-success`, `.active-warning`, and `.active-danger` using high-contrast inverted Obsidian (`PrimaryBrush` / `PrimaryButtonTextBrush`) and solid semantic fills + clear hover/border feedback in both Light and Dark themes! *(লাইট ও ডার্ক দুই থিমেই সিলেক্টেড টগল, ফিল্টার ও ডে-কার্ড স্পষ্টভাবে পপ করে।)*
2. **Avalonia Compiled Binding `AVLN2000` Fix:** Assigning `DataContext="{Binding SelectedAssignmentDetail}"` directly onto the outer `<Border>` holding `IsVisible="{Binding IsDetailOpen}"` fails compilation because `IsVisible` evaluates against child `x:DataType` (`AssignmentListItem`). Moving `DataContext` onto the inner `<StackPanel>` fixed both Assignments & Exams detail cards! *(আউটার বর্ডারে `IsVisible` রেখে ইনার প্যানেলে `DataContext` বসানো হয়েছে।)*
3. **2-Row Filter Toolbar Visual Fix:** Splitting 6 cramped single-row controls (`Search + Sort + 3 Dropdowns + Clear`) into Row 1 (`Search + Sort + Clear`) and Row 2 (`*,*,*` equal Filter ComboBoxes) eliminated horizontal text clipping completely! *(টেক্সট কাটা যাওয়া সম্পূর্ণ বন্ধ করা হয়েছে।)*
