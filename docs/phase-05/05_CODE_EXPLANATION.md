# 05 — Code Explanation (Every Key Implementation File)

এই ডকুমেন্টে **Phase 05**-এর প্রতিটি গুরুত্বপূর্ণ ফাইলের জন্য exact file path, purpose, main classes, important methods/properties, dependencies, interaction flow, code example ও Viva takeaway **English + বাংলা**-তে দেওয়া হয়েছে।

---

## 1. Input & Projection Models
- **Exact File Paths:** [CampusMate/Models/AcademicInputs.cs](../CampusMate/Models/AcademicInputs.cs) · [CampusMate/Models/CourseListItem.cs](../CampusMate/Models/CourseListItem.cs)
- **Purpose:** ViewModel থেকে সার্ভিসে নিরাপদ trimmed ইনপুট পাঠানো (`StudentInput`, `CourseInput`), filter/sort enum দেওয়া, এবং `Course` এনটিটিকে XAML-বান্ধব প্রজেকশনে (`CourseListItem`, `SelectionOption<T>`) রূপান্তর করা।
- **Main Types:** `StudentInput`, `CourseInput`, `CourseCreditFilter`, `CourseSortOption`, `CourseListItem`, `SelectionOption<T>`।
- **Important Properties:** `CourseListItem.CreditHoursLabel` (`"3 Credits"`), `InstructorDisplay`, `HasDescription`, `TimestampsSummary`।
- **Dependencies:** Pure .NET `record`/`enum` + [Course.cs](../CampusMate/Models/Course.cs); zero external/UI dependencies।
- **Interaction:** `ProfileViewModel`/`CoursesViewModel` create `StudentInput`/`CourseInput` for services and bind `ObservableCollection<CourseListItem>` to `<components:CourseCard />`।
- **Code Example:**
  ```csharp
  var input = new CourseInput("CSE 3101", "Software Engineering", 3.0, "Dr. Rahman", null);
  ```
- **Viva Takeaway:** Why separate DTOs & display projections? Keeps EF entities clean, formats nullable fields safely in C# without fragile XAML value converters, and protects entity persistence.

---

## 2. Shared Validation & Validation Exception
- **Exact File Paths:** [CampusMate/Services/AcademicValidators.cs](../CampusMate/Services/AcademicValidators.cs) · [CampusMate/Data/InputValidationException.cs](../CampusMate/Data/InputValidationException.cs)
- **Purpose:** UI ও Service লেয়ারের জন্য অভিন্ন validation ও normalization নিয়ম (single source of truth) এবং ফিল্ড-ভিত্তিক exception বহন।
- **Main Classes:** static `AcademicValidators`, sealed `InputValidationException`।
- **Important Methods:** `ValidateStudent`, `NormalizeStudent`, `ValidateCourseForm`, `ValidateCourse`, `NormalizeCourse`, `TryParseCreditHours`, `GetFieldError(fieldName)`।
- **Important Properties:** `InputValidationException.UserMessage`, `FieldErrors` (`IReadOnlyDictionary<string, string>`).
- **Dependencies:** `System.Net.Mail.MailAddress`, `System.Globalization.CultureInfo`, `CampusMate.Models`।
- **Interaction:** Called synchronously by `ProfileViewModel`/`CoursesViewModel` before setting `IsSaving`, AND re-checked inside `StudentService`/`CourseService` before writing to SQLite.
- **Code Example:**
  ```csharp
  var errors = AcademicValidators.ValidateCourseForm(
      CourseCodeInput, CourseNameInput, CreditHoursInput, InstructorNameInput, DescriptionInput, out var normalized);
  ```
- **Viva Takeaway:** Validation never belongs only in UI; sharing one pure validator guarantees identical rules across UI forms, service APIs, and automated tests.

---

## 3. Student Profile Service
- **Exact File Paths:** [CampusMate/Services/IStudentService.cs](../CampusMate/Services/IStudentService.cs) · [CampusMate/Services/StudentService.cs](../CampusMate/Services/StudentService.cs)
- **Purpose:** SQLite `Students` টেবিলে একটিমাত্র active student profile-এর CRUD, single-profile guard এবং case-insensitive unique (`StudentId`, `Email`) চেক।
- **Main Class:** `StudentService : IStudentService`।
- **Important Methods:** `GetActiveProfileAsync`, `CreateProfileAsync`, `UpdateProfileAsync`, `DeleteProfileAsync`, `EnsureUniqueIdentityAsync`।
- **Dependencies:** `IDbContextFactory<CampusMateDbContext>`, `AcademicValidators`, `DatabaseErrorTranslator`।
- **Interaction:** Registered as Singleton in [ServiceRegistration.cs](../CampusMate/Infrastructure/ServiceRegistration.cs) and injected into `ProfileViewModel`.
- **Code Example:**
  ```csharp
  var hasExistingProfile = await context.Students.AnyAsync(cancellationToken);
  if (hasExistingProfile)
      throw new InputValidationException("An active student profile already exists...");
  ```
- **Viva Takeaway:** Understand why `GetActiveProfileAsync` uses `AsNoTracking().OrderBy(s => s.Id).FirstOrDefaultAsync()` while `UpdateProfileAsync` uses a tracked query + `UpdatedAt = DateTime.UtcNow`.

---

## 4. Course Management Service
- **Exact File Paths:** [CampusMate/Services/ICourseService.cs](../CampusMate/Services/ICourseService.cs) · [CampusMate/Services/CourseService.cs](../CampusMate/Services/CourseService.cs)
- **Purpose:** SQLite `Courses` টেবিলের CRUD, case-insensitive `EF.Functions.Like` search, credit filter, 4-way sort এবং `DeleteBehavior.Restrict` সুরক্ষা।
- **Main Class:** `CourseService : ICourseService`।
- **Important Methods:** `GetCoursesAsync`, `GetCourseByIdAsync`, `GetCourseCountAsync`, `GetRestrictedRelatedRecordCountAsync`, `CreateCourseAsync`, `UpdateCourseAsync`, `DeleteCourseAsync`।
- **Dependencies:** `IDbContextFactory<CampusMateDbContext>`, `AcademicValidators`, `DatabaseErrorTranslator`।
- **Interaction:** Injected into `CoursesViewModel`; protects `ClassSchedules`, `Attendances`, `Assignments`, and `Exams` from cascading accidental deletion while allowing courses linked only to `Notes` (`SetNull`).
- **Code Example:**
  ```csharp
  query = query.Where(c =>
      EF.Functions.Like(c.CourseCode, pattern) ||
      EF.Functions.Like(c.CourseName, pattern) ||
      (c.InstructorName != null && EF.Functions.Like(c.InstructorName, pattern)));
  ```
- **Viva Takeaway:** Explain why case-insensitive `CourseCode` checks (`ToUpperInvariant()`) complement SQLite's default case-sensitive `UNIQUE` index, and why `Remove()` is guarded by related-record checks + FK constraints.

---

## 5. ViewModels (`ProfileViewModel` & `CoursesViewModel`)
- **Exact File Paths:** [CampusMate/ViewModels/ProfileViewModel.cs](../CampusMate/ViewModels/ProfileViewModel.cs) · [CampusMate/ViewModels/CoursesViewModel.cs](../CampusMate/ViewModels/CoursesViewModel.cs)
- **Purpose:** UI state (`IsLoading`, `IsSaving`, `IsFormOpen`, `IsDeleteConfirmVisible`), form fields + error messages, `ObservableCollection<CourseListItem>`, query cancellation (`_queryCts`), এবং `IRelayCommand`/`IAsyncRelayCommand` পরিচালনা।
- **Main Classes:** `ProfileViewModel : PageViewModelBase`, `CoursesViewModel : PageViewModelBase`।
- **Important Methods:** `LoadProfileAsync`, `SaveProfileAsync`, `DeleteProfileAsync`, `LoadCoursesAsync`, `SaveCourseAsync`, `RequestDeleteCourseAsync`, `ConfirmDeleteAsync`, `ClearFilters`।
- **Important Properties:** `ActiveStudent`, `ShowEmptyState`, `ShowProfileCard`, `FilteredCourses`, `TotalCourseCount`, `TotalCredits`, `SearchText`, `SelectedCreditFilter`, `SelectedSortOption`, `FeedbackMessage`, `FeedbackTone`।
- **Dependencies:** `IStudentService` / `ICourseService`, `CommunityToolkit.Mvvm.Input`, `BaseViewModel` (`SetProperty`)।
- **Interaction:** Resolved as `Transient` by `NavigationService`; `InitializationTask` loads initial SQLite rows cleanly when opening each page.
- **Viva Takeaway:** How double-submit prevention (`IsSaving` + `NotifyCanExecuteChanged()`), preserving user inputs when validation fails, and canceling overlapping search queries (`CancellationTokenSource`) work.

---

## 6. Views & Reusable Components
- **Exact File Paths:**
  - [ProfileView.axaml](../CampusMate/Views/Profile/ProfileView.axaml), [StudentProfileCard.axaml](../CampusMate/Views/Components/StudentProfileCard.axaml), [StudentProfileForm.axaml](../CampusMate/Views/Components/StudentProfileForm.axaml)
  - [CoursesView.axaml](../CampusMate/Views/Courses/CoursesView.axaml), [CourseCard.axaml](../CampusMate/Views/Components/CourseCard.axaml), [CourseForm.axaml](../CampusMate/Views/Components/CourseForm.axaml)
  - [FeedbackBanner.axaml](../CampusMate/Views/Components/FeedbackBanner.axaml) (+ `.cs`), [ConfirmationDialog.axaml](../CampusMate/Views/Components/ConfirmationDialog.axaml) (+ `.cs`), [AppStyles.axaml](../CampusMate/Styles/AppStyles.axaml), [Icons.axaml](../CampusMate/Styles/Icons.axaml)
- **Purpose:** Pure XAML UI binding to `ProfileViewModel`/`CoursesViewModel` with Light/Dark `{DynamicResource}` tokens, accessible `AutomationProperties.Name`, visible focus rings, and wrapped inline `FormField` error messages.
- **Fixes Applied During Visual Audit:**
  1. `ConfirmationDialog`: moved visibility binding onto inner `BackdropRoot` AND set `IsVisible = IsOpen; IsHitTestVisible = IsOpen;` in `ConfirmationDialog.axaml.cs` so closed dialogs never paint backdrops or swallow clicks.
  2. `AppStyles.axaml` (`FormField`): changed validation error row from horizontal `<StackPanel>` to `<Grid ColumnDefinitions="Auto,*">` so long field errors wrap cleanly instead of clipping in narrow columns.

---

## 7. Cross-Thread Theme Safety Fix ([ThemeService.cs](../CampusMate/Services/ThemeService.cs))
- **Purpose & Fix:** Ensures `Application.Current.RequestedThemeVariant` updates synchronously when on Avalonia's UI thread (`Dispatcher.UIThread.CheckAccess()`), or safely via `Dispatcher.UIThread.Post(...)` when constructed from background test threads.
