# 05 — MVVM Data Flow (CampusMate)

এই ডকুমেন্টে CampusMate-এর **View → ViewModel → Service → EF Core (`DbContext`) → SQLite** সম্পূর্ণ যাত্রাপথ এবং একটি বাটনে ক্লিক করার পর পর্দায় ফলাফল ফুটে ওঠা পর্যন্ত প্রতিটি ধাপ **English + বাংলা**-তে বোঝানো হয়েছে।

---

## 1. End-to-End Execution Flow (উদাহরণ: "Add Course")

```mermaid
sequenceDiagram
    participant User as University Student
    participant View as CoursesView / CourseForm (XAML)
    participant VM as CoursesViewModel
    participant Val as AcademicValidators
    participant Svc as CourseService
    participant DB as CampusMateDbContext + SQLite

    User->>View: Clicks "Add Course" -> fills fields -> clicks "Add Course"
    View->>VM: Triggers SaveCourseCommand (IAsyncRelayCommand)
    VM->>Val: ValidateCourseForm(...)
    alt Validation fails
        Val-->>VM: Field error dictionary
        VM-->>View: Sets CourseCodeError / CreditHoursError + preserves inputs
    else Validation passes
        VM->>VM: Sets IsSaving = true (disables Save button)
        VM->>Svc: await CreateCourseAsync(courseInput)
        Svc->>DB: EnsureUnique + Courses.Add + SaveChangesAsync()
        DB-->>Svc: Saved Course entity with generated Id
        Svc-->>VM: Returns Course
        VM->>Svc: RefreshCourseCollectionAsync()
        VM-->>View: Updates ObservableCollection & sets Success FeedbackBanner
        VM->>VM: Sets IsSaving = false, closes form
    end
```

---

## 2. Responsibilities Across Layers

1. **Views ([CoursesView.axaml](../../CampusMate/Views/Courses/CoursesView.axaml), [ProfileView.axaml](../../CampusMate/Views/Profile/ProfileView.axaml)):** কোনো SQL বা ডাটাবেস কোড থাকে না; কেবল `{Binding ...}` ও `Command` ব্যবহার করে।
2. **ViewModels ([CoursesViewModel.cs](../../CampusMate/ViewModels/CoursesViewModel.cs), [ProfileViewModel.cs](../../CampusMate/ViewModels/ProfileViewModel.cs)):** `PageViewModelBase` (যা `BaseViewModel : ObservableObject` থেকে এসেছে) ব্যবহার করে `SetProperty` দিয়ে `INotifyPropertyChanged` নোটিফিকেশন পাঠায়, আর `RelayCommand` / `AsyncRelayCommand` দিয়ে ইউজার অ্যাকশন চালায়।
3. **Services ([StudentService.cs](../../CampusMate/Services/StudentService.cs), [CourseService.cs](../../CampusMate/Services/CourseService.cs)):** Async business logic, validation, ও EF Core অ্যাক্সেস পরিচালনা করে।
4. **Models ([Student.cs](../../CampusMate/Models/Student.cs), [Course.cs](../../CampusMate/Models/Course.cs), [CourseListItem.cs](../../CampusMate/Models/CourseListItem.cs)):** প্রকৃত ডাটা ও UI display প্রজেকশন ধারণ করে।

---

## 3. Navigation & Dependency Injection Connection

- [ServiceRegistration.cs](../../CampusMate/Infrastructure/ServiceRegistration.cs)-এ `IStudentService` এবং `ICourseService` **Singleton** হিসেবে এবং `ProfileViewModel` ও `CoursesViewModel` **Transient** হিসেবে রেজিস্টার রয়েছে।
- ফলে প্রতিবার সাইডবার থেকে `Student Profile` বা `Courses` ওপেন করলে একটি ফ্রেশ ViewModel তৈরি হয়ে `InitializationTask` (`LoadProfileAsync` / `LoadCoursesAsync`) চালিয়ে SQLite থেকে সর্বশেষ ডাটা লোড করে।
