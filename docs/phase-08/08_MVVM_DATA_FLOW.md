# 08 — MVVM Data Flow (`Views -> ViewModels -> Services -> SQLite` — English + বাংলা)

> **Phase 08 ডেটা ফ্লো ডায়াগ্রাম ও অ্যাসিঙ্ক ধাপসমূহ**  
> Traces the complete MVVM request lifecycle for **Notes** and **Study Planner** — from button click through local validation, EF Core SQLite transactions, cancellation-safe queries, and Dashboard sync.  
> *(বাংলা সারসংক্ষেপ: ভিউ থেকে বাটন চাপা হলে সরাসরি ডাটাবেসে না গিয়ে কীভাবে `ViewModel -> Validator -> Service -> EF Core -> SQLite` হয়ে ডেটা সেভ হয় এবং সাথে সাথে প্রগ্রেস বার ও ড্যাশবোর্ড আপডেট হয় তার সম্পূর্ণ প্রবাহচিত্র।)*

---

## 1. End-to-End Sequence Diagrams (সিকোয়েন্স ডায়াগ্রাম)

### A. Saving or Updating a Note (`NotesViewModel` -> `NoteService` -> SQLite)

```mermaid
sequenceDiagram
    actor Student
    participant Editor as NoteEditor.axaml
    participant VM as NotesViewModel
    participant Val as AcademicValidators
    participant Svc as NoteService
    participant DB as SQLite (CampusMateDbContext)

    Student->>Editor: Edits Title / Content / Course / Pin
    Editor->>VM: Updates TitleInput, ContentInput, IsPinnedInput (TwoWay)
    Student->>Editor: Clicks Save Note
    Editor->>VM: Invokes SaveNoteCommand -> SaveNoteAsync()
    VM->>Val: ValidateNote(NoteInput)
    alt Validation fails
        Val-->>VM: Dictionary of field errors
        VM-->>Editor: Preserves draft & binds inline errors
    else Validation passes
        VM->>Svc: CreateNoteAsync / UpdateNoteAsync(NoteInput)
        Svc->>DB: EnsureOptionalCourseExistsAsync + SaveChangesAsync
        DB-->>Svc: Saved Note entity
        Svc-->>VM: Returns Note
        VM->>Svc: GetNotesOverviewAsync() + GetNotesAsync(activeFilters)
        Svc-->>VM: Updated metrics & filtered list
        VM-->>Editor: Closes editor & updates PinnedNotes + FilteredNotes
    end
```

### B. Toggling Study Task Completion (`StudyPlannerViewModel`)

```mermaid
sequenceDiagram
    actor Student
    participant Card as StudyTaskCard.axaml
    participant VM as StudyPlannerViewModel
    participant Svc as StudyPlannerService
    participant Calc as ProductivityCalculator
    participant DB as SQLite

    Student->>Card: Clicks Complete / Reopen button
    Card->>VM: ToggleCompletionCommand(CommandItem)
    VM->>Svc: SetTaskCompletionAsync(id, !item.IsCompleted)
    Svc->>DB: Loads StudyTask -> flips IsCompleted + UpdatedAt -> SaveChangesAsync
    VM->>Svc: GetPlannerOverviewAsync(weekStartMonday)
    Svc->>DB: Queries StudyTasks AsNoTracking
    Svc->>Calc: SummarizeStudyTasks + ToStudyTaskListItem
    Calc-->>Svc: Updated completion % + overdue counts
    VM->>Calc: BuildWeeklyPlannerDays(...)
    VM-->>Card: Weekly columns, TodayTasks, KPI cards & ProgressBar refresh
```

---

## 2. Cancellation-Safe Rapid Typing (`TriggerQueryReload`)

Typing quickly inside Notes or Study Planner search calls `_queryCts?.Cancel()` to abort any in-flight SQLite query before firing the newest one, silently returning cleanly on `OperationCanceledException`, while exposing `PendingQueryTask` so automated tests `await vm.PendingQueryTask` deterministically without flaky `Thread.Sleep` delays.  
*(বাংলা: দ্রুত টাইপ করলে পুরোনো অসমাপ্ত সার্চ বাতিল করে সর্বশেষ শব্দের ফলাফলই কেবল পর্দায় দেখানো হয়, এবং টেস্ট কোডও নির্দিষ্ট টাস্কের জন্য অপেক্ষা করতে পারে।)*

---

## 3. DI Lifetimes & Fresh Reload Guarantee (লাইফটাইম সমন্বয়)

- **Singletons (`ServiceRegistration`):** `INoteService`, `IStudyPlannerService`, `IDashboardService`, `IDbContextFactory<CampusMateDbContext>`. *(পুরো অ্যাপে একবারই তৈরি হয়।)*
- **Transients:** All `10` screen ViewModels (`NotesViewModel`, `StudyPlannerViewModel`, `DashboardViewModel`, etc.) — returning to `Dashboard` allocates a fresh ViewModel pulling accurate live SQLite totals automatically without holding stale state! *(পেজে ঢুকলেই নতুন ইনস্ট্যান্স হয়ে টাটকা ডেটা দেখায়।)*
