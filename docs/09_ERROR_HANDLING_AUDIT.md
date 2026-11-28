# 09 — Error Handling & Reliability Audit

Reviews exception boundaries, cancellation tokens, user-facing messages, form data preservation, and startup safety across all services and ViewModels.

---

## 1. Error-Handling Architecture

1. **Boundary Translation (`Services` Layer):**
   - Low-level SQLite / EF Core / file-system exceptions are translated inside [DatabaseErrorTranslator.cs](../CampusMate/Data/DatabaseErrorTranslator.cs) into semantic `DatabaseOperationException` (`InvalidPath`, `FileUnavailable`, `DatabaseLocked`, `DuplicateRecord`, `ForeignKeyConstraint`, `ConstraintViolation`, `MigrationFailed`).
   - Validation rules throw `InputValidationException` carrying field-level `Dictionary<string, string>` mappings.
2. **Presentation Handling (`ViewModels` Layer):**
   - ViewModels catch `InputValidationException` (populating inline `FormField.ErrorMessage` without closing forms or wiping user input!) and `DatabaseOperationException` (displaying `FeedbackBanner` without exposing raw stack traces).
   - `OperationCanceledException` from debounced search cancellation (`TriggerQueryReload` / `TriggerFilterReload`) is handled cleanly so rapid typing never flashes error banners.
3. **Resilient Startup (`App.axaml.cs`):**
   - `InitializeDatabaseSafely` catches `DatabaseOperationException` and traces `TechnicalDetails` without crashing the desktop shell; `SettingsViewModel` surfaces `DatabaseInitializer.LastErrorMessage` directly inside Settings.

---

## 2. Issues Found & Hardened in Phase 09

- **`BUG-03` False Deletion Success:** Fixed all 8 ViewModels to inspect the `bool` returned by `Delete*Async` before deciding between `ShowSuccess` and `ShowError`.
- **`BUG-02` / `BUG-08` Navigation Cancellation & Memory Hygiene:** Replaced `IDisposable` captive root-DI pattern with `BaseViewModel.OnNavigatedFrom()` so search `CancellationTokenSource` tokens and event handlers release immediately when navigating away.
- **Zero Swallowed Production Exceptions:** Audited all catch blocks across `CampusMate/` (only temp file deletion cleanup inside test `Dispose()` uses `catch { /* ignore cleanup races */ }`).
