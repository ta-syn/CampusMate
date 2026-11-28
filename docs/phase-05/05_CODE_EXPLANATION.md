# 05 — Code Explanation (Every Key Implementation File — English + বাংলা)

> **Phase 05-এর প্রতিটি গুরুত্বপূর্ণ ফাইলের বিস্তারিত বাংলা ও ইংরেজি ব্যাখ্যা**  
> Documents exact file paths, purpose, main types, methods, dependencies, interaction flows, code examples, and Viva takeaways across **Student Profile** and **Courses Management**.

---

## 1. Input & Projection Models (ইনপুট এবং ডিসপ্লে মডেল)
- **Exact File Paths:** [CampusMate/Models/AcademicInputs.cs](../../CampusMate/Models/AcademicInputs.cs) · [CampusMate/Models/CourseListItem.cs](../../CampusMate/Models/CourseListItem.cs)
- **Purpose:** ViewModel থেকে সার্ভিসে নিরাপদ trimmed ইনপুট পাঠানো (`StudentInput`, `CourseInput`), ফিল্টার/সর্ট enum দেওয়া, এবং `Course` এনটিটিকে XAML-বান্ধব প্রজেকশনে (`CourseListItem`, `SelectionOption<T>`) রূপান্তর করা।
- **Main Types:** `StudentInput`, `CourseInput`, `CourseCreditFilter`, `CourseSortOption`, `CourseListItem`, `SelectionOption<T>`।
- **Important Properties:** `CourseListItem.CreditHoursLabel` (`"3 Credits"`), `InstructorDisplay`, `HasDescription`, `TimestampsSummary`।
- **Dependencies:** Pure .NET `record`/`enum` + [Course.cs](../../CampusMate/Models/Course.cs); UI বা EF Core-এর ওপর কোনো নির্ভরতা নেই।
- **Code Example:**
  ```csharp
  var input = new CourseInput("CSE 3101", "Software Engineering", 3.0, "Dr. Rahman", null);
  ```
- **Viva Takeaway:** Separating DTOs & projections protects raw SQLite entities cleanly while formatting optional fields (`InstructorDisplay`) in C# rather than complex XAML converters. *(বাংলা: মূল এন্টিটিকে সরাসরি UI-তে না দিয়ে আলাদা `record` ব্যবহার করায় ডেটা নিরাপদ থাকে এবং পর্দায় সুন্দরভাবে ফরম্যাট হয়।)*

---

## 2. Shared Validation & Field Exception (`AcademicValidators` ও `InputValidationException`)
- **Exact File Paths:** [AcademicValidators.Common.cs](../../CampusMate/Services/AcademicValidators.Common.cs) / [AuthAndProfile](../../CampusMate/Services/AcademicValidators.AuthAndProfile.cs) / [CoursesAndSchedule](../../CampusMate/Services/AcademicValidators.CoursesAndSchedule.cs) · [CampusMate/Data/InputValidationException.cs](../../CampusMate/Data/InputValidationException.cs)
- **Purpose:** UI ও Service লেয়ারের জন্য অভিন্ন validation ও normalization নিয়ম (Single Source of Truth) এবং ফিল্ড-ভিত্তিক এরর ডিকশনারি বহন।
- **Important Methods:** `ValidateStudent`, `NormalizeStudent`, `ValidateCourseForm`, `ValidateCourse`, `NormalizeCourse`, `TryParseCreditHours`, `GetFieldError(fieldName)`।
- **Dependencies:** `System.Net.Mail.MailAddress`, `System.Globalization.CultureInfo`, `CampusMate.Models`।
- **Code Example:**
  ```csharp
  var errors = AcademicValidators.ValidateCourseForm(
      CourseCodeInput, CourseNameInput, CreditHoursInput, InstructorNameInput, DescriptionInput, out var normalized);
  ```
- **Viva Takeaway:** Validation never belongs solely inside UI controls; sharing one pure validator guarantees identical limits across forms, backend services, and automated tests! *(বাংলা: ফর্ম ও ব্যাকএন্ড সার্ভিস—উভয় স্তরেই একই কড়া নিয়ম খাটে।)*

---

## 3. Student Profile Service ([IStudentService.cs](../../CampusMate/Services/IStudentService.cs) · [StudentService.cs](../../CampusMate/Services/StudentService.cs))
- **Purpose:** SQLite `Students` টেবিলে একটিমাত্র active student profile-এর CRUD, single-profile সীমাবদ্ধতা এবং case-insensitive unique (`StudentId`, `Email`) যাচাই।
- **Important Methods:** `GetActiveProfileAsync`, `CreateProfileAsync`, `UpdateProfileAsync`, `UpdateAvatarAsync`, `DeleteProfileAsync`, `EnsureUniqueIdentityAsync`।
- **Code Example:**
  ```csharp
  var hasExistingProfile = await context.Students.AnyAsync(cancellationToken);
  if (hasExistingProfile)
      throw new InputValidationException("An active student profile already exists...");
  ```
- **Viva Takeaway:** Reads use `.AsNoTracking().OrderBy(s => s.Id).FirstOrDefaultAsync()`, while updates load a tracked instance and stamp `UpdatedAt = DateTime.UtcNow`. *(বাংলা: শুধু দেখার সময় হালকা `.AsNoTracking()` এবং এডিটের সময় ট্র্যাকিং ব্যবহার করা হয়।)*

---

## 4. Course Management Service ([ICourseService.cs](../../CampusMate/Services/ICourseService.cs) · [CourseService.cs](../../CampusMate/Services/CourseService.cs))
- **Purpose:** SQLite `Courses` টেবিলের CRUD, case-insensitive `EF.Functions.Like` সার্চ, ক্রেডিট ফিল্টার, ৪ ধরনের সর্টিং এবং `DeleteBehavior.Restrict` সুরক্ষা।
- **Important Methods:** `GetCoursesAsync`, `GetCourseByIdAsync`, `GetCourseCountAsync`, `GetRestrictedRelatedRecordCountAsync`, `CreateCourseAsync`, `UpdateCourseAsync`, `DeleteCourseAsync`।
- **Code Example:**
  ```csharp
  query = query.Where(c =>
      EF.Functions.Like(c.CourseCode, pattern, esc) ||
      EF.Functions.Like(c.CourseName, pattern, esc) ||
      (c.InstructorName != null && EF.Functions.Like(c.InstructorName, pattern, esc)));
  ```
- **Viva Takeaway:** Blocks accidental course deletion if `ClassSchedules`, `Attendances`, `Assignments`, or `Exams` exist (`Restrict`), while letting empty courses with `Notes` detach safely (`SetNull`)! *(বাংলা: রুটিন বা অ্যাসাইনমেন্ট থাকলে কোর্স মোছা আটকায়, কিন্তু শুধু নোট থাকলে তা আলাদা নোট হিসেবে বেঁচে থাকে।)*

---

## 5. ViewModels (`ProfileViewModel` & `CoursesViewModel`)
- **Exact File Paths:** [ProfileViewModel.cs](../../CampusMate/ViewModels/ProfileViewModel.cs) · [CoursesViewModel.cs](../../CampusMate/ViewModels/CoursesViewModel.cs)
- **Purpose:** UI স্টেট (`IsLoading`, `IsSaving`, `IsFormOpen`, `IsDeleteConfirmVisible`), ফর্ম ফিল্ড, `ObservableCollection<CourseListItem>`, সার্চ ক্যান্সেলেশন (`_queryCts`), এবং `AsyncRelayCommand` পরিচালনা।
- **Viva Takeaway:** Uses `IsSaving` + `NotifyCanExecuteChanged()` to block duplicate writes, preserves user drafts when inputs fail validation, and cancels older rapid searches via `CancellationTokenSource`! *(বাংলা: সেভ চলাকালীন ডাবল-ক্লিক রোধ ও ভুল ফর্মে লেখা ধরে রাখা নিশ্চিত করে।)*

---

## 6. Views, Components & Thread-Safe Theme Fix
- **Exact File Paths:** [ProfileView.axaml](../../CampusMate/Views/Profile/ProfileView.axaml), [StudentProfileCard.axaml](../../CampusMate/Views/Components/StudentProfileCard.axaml), [StudentProfileForm.axaml](../../CampusMate/Views/Components/StudentProfileForm.axaml), [CoursesView.axaml](../../CampusMate/Views/Courses/CoursesView.axaml), [CourseCard.axaml](../../CampusMate/Views/Components/CourseCard.axaml), [CourseForm.axaml](../../CampusMate/Views/Components/CourseForm.axaml), [ConfirmationDialog.axaml](../../CampusMate/Views/Components/ConfirmationDialog.axaml), [AppStyles.axaml](../../CampusMate/Styles/AppStyles.axaml).
- **Fixes Applied During Phase 05 Visual Audit:**
  1. `ConfirmationDialog`: Moved visibility onto inner `BackdropRoot` AND synced `IsVisible = IsOpen; IsHitTestVisible = IsOpen;` in `.axaml.cs` so closed dialogs never intercept clicks! *(বাংলা: বন্ধ থাকা ডায়ালগ যাতে মাউস ক্লিক আটকে না দেয় তা ঠিক করা হয়েছে।)*
  2. `AppStyles.axaml` (`FormField`): Switched error rows from `<StackPanel>` to `<Grid ColumnDefinitions="Auto,*">` so long error text wraps cleanly instead of clipping in narrow forms! *(বাংলা: বড় লাল এরর মেসেজ কেটে না গিয়ে পরের লাইনে সুন্দরভাবে র‍্যাপ হয়।)*
  3. **Cross-Thread Theme Fix ([ThemeService.cs](../../CampusMate/Services/ThemeService.cs)):** Checks `Dispatcher.UIThread.CheckAccess()`, posting safely when triggered off the UI thread.
