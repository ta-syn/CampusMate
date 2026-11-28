# 09 — Error Handling & Reliability Audit (English + বাংলা)

> **এরর হ্যান্ডলিং ও সিস্টেম নির্ভরযোগ্যতা অডিট**  
> Documents how CampusMate translates low-level SQLite failures, preserves half-typed form drafts on validation errors, ignores expected search cancellations, protects startup against DB file locks, and surfaces accurate feedback banners (`BUG-03`).  
> *(বাংলা সারসংক্ষেপ: ভালো সফটওয়্যার কখনো ব্যবহারকারীর সামনে কঠিন ক্র্যাশ বা stack trace ছুঁড়ে দেয় না, টাইপ করা ফর্ম মুছে দেয় না কিংবা ভুল ডিলিটে মিথ্যা সবুজ মেসেজ দেখায় না। এখানে সেই পুরো নিরাপত্তা স্তর ব্যাখ্যা করা হয়েছে।)*

---

## 1. Three-Layer Exception & Validation Architecture (৩-স্তরের এরর সুরক্ষা)

```csharp
// Layer 1 (Data / Services): Low-level SqliteException -> DatabaseErrorTranslator -> DatabaseOperationException
// Layer 2 (Validators): Invalid inputs -> InputValidationException (dictionary keyed by field name)
// Layer 3 (ViewModels): Catch safely -> keep half-typed user inputs -> show inline red field errors OR FeedbackBanner!
```

1. **Boundary Translation (`Data` & `Services` Layers):**
   - SQLite & EF Core errors pass cleanly through [DatabaseErrorTranslator.cs](../../CampusMate/Data/DatabaseErrorTranslator.cs) into semantic `DatabaseOperationException` categories (`InvalidPath`, `FileUnavailable`, `DatabaseLocked`, `DuplicateRecord`, `ForeignKeyConstraint`, `ConstraintViolation`, `MigrationFailed`).
   - Shared rules inside [AcademicValidators.Common.cs](../../CampusMate/Services/AcademicValidators.Common.cs) & partial `AcademicValidators.*.cs` files throw dictionary-keyed `InputValidationException` so UI ViewModels map every message onto the matching `FormField.ErrorMessage`.
   - *(বাংলা: নিচের স্তরের SQLite কোড `19` বা `5`-কে মানুষের বোধগম্য বার্তায় রূপান্তর করে এবং প্রতিটি ইনপুট ভ্যালিডেশন সংশ্লিষ্ট ফিল্ডের নিচে লাল অক্ষরে দেখায়।)*
2. **Draft-Preserving UI & Silent Search Cancellation (`ViewModels` Layer):**
   - Catching `InputValidationException` leaves modal/inline editors open with **all typed user text intact**, letting students adjust just the mistaken field.
   - Catching `OperationCanceledException` when rapid typing supersedes `_queryCts` returns quietly without flashing scary red errors.
   - *(বাংলা: একটি ঘর ভুল হলে ফর্মের বাকি লেখা মোছে না, আর দ্রুত টাইপ করার কারণে বাতিল হওয়া সার্চকে এরর হিসেবে দেখায় না।)*
3. **Crash-Safe Startup (`App.axaml.cs`):**
   - `InitializeDatabaseSafely` catches `DatabaseOperationException`, records technical traces via `Trace`, and shows clean diagnostic text via `DatabaseInitializer.LastErrorMessage` inside **Settings** rather than crashing the window.
   - *(বাংলা: ডাটাবেস ফোল্ডারে কোনো বাধা থাকলেও অ্যাপ ক্র্যাশ না করে নিরাপদ এরর স্ট্যাটাস Settings-এ দেখায়।)*

---

## 2. Concrete Error-Handling Improvements Completed in Phase 09

- **`BUG-03` False Success Prevention:** Updated all 8 CRUD ViewModels (`Profile`, `Courses`, `Routine`, `Attendance`, `Assignments`, `Exams`, `Notes`, `StudyPlanner`) to check `bool deleted = await ...Delete*Async(...)` before calling `ShowSuccess` vs `ShowError` + list reload. *(আগে ডিলিট হয়ে যাওয়া রেকর্ডে সবুজ মেসেজ বন্ধ করা হয়েছে।)*
- **`BUG-02` / `BUG-08` Clean Exit Cancellation:** Moving CTS cancellation/disposal and event unsubscription to `BaseViewModel.OnNavigatedFrom()` prevents background callbacks from touching disposed pages. *(পেজ ছাড়ার পর পুরোনো কলব্যাক আর অস্তিত্বহীন UI-তে হাত দেয় না।)*
- **Zero Silent Swallowed Runtime Exceptions:** Audited all `try/catch` blocks inside `CampusMate/` confirming every production error is either handled meaningfully, translated, or traced cleanly (only temp cleanup inside test `Dispose()` ignores OS file-lock deletion races cleanly). *(প্রজেক্টের মূল কোডে কোনো এরর লুকানো হয়নি।)*
