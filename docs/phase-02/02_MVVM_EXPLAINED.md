# 02 — MVVM Explained in CampusMate

এই গাইডে **Model–View–ViewModel (MVVM)** কীভাবে কাজ করে, `INotifyPropertyChanged` ও `ICommand` কী, এবং **CampusMate Phase 02**-এর কোডে Data Binding কীভাবে ব্যবহার করা হয়েছে তা **English + বাংলা**-তে সহজ উদাহরণসহ বোঝানো হয়েছে।

---

## 1. The Three Roles in MVVM (MVVM-এর তিনটি অংশ)

| অংশ | সহজ ভাষায় মানে | CampusMate-এ উদাহরণ | মূল নিয়ম |
|---|---|---|---|
| **Model** | প্রোগ্রামের ডাটা কাঠামো ও নিয়ম | `CampusMate/Models/AppSection.cs` | UI বা Avalonia সম্পর্কে কিছুই জানবে না |
| **View** | স্ক্রিনে যা দেখা যায় (XAML layout ও styles) | `Views/MainWindow.axaml`, `Views/Dashboard/DashboardView.axaml` | কোড-বিহাইন্ডে কোনো business logic থাকবে না |
| **ViewModel** | View-এর জন্য ডাটা প্রস্তুত করা ও ইউজারের action (Command) চালানো | `MainViewModel.cs`, `DashboardViewModel.cs`, `NavigationItemViewModel.cs` | কখনোই সরাসরি `Button` বা `TextBlock` ছোঁবে না |

---

## 2. Property Change Notifications (`INotifyPropertyChanged`)

### `INotifyPropertyChanged` কী?
এটি .NET-এর একটি স্ট্যান্ডার্ড interface, যাতে মাত্র একটি event থাকে:
```csharp
public event PropertyChangedEventHandler? PropertyChanged;
```

### UI-তে এই Notification কেন দরকার?
ধরো `MainViewModel`-এ `CurrentPageTitle` বদলে `"Dashboard"` থেকে `"Courses"` হলো। C# প্রোপার্টির মান বদলালেও Avalonia জানবে না যে স্ক্রিনের লেখা বদলাতে হবে — যতক্ষণ না ViewModel ঘোষণা করে, *"হেই UI, `CurrentPageTitle`-এর মান বদলেছে!"*

### `BaseViewModel` কীভাবে এটা করে?
`CampusMate/ViewModels/BaseViewModel.cs` `CommunityToolkit.Mvvm`-এর `ObservableObject` inherit করে। ফলে `MainViewModel`-এ আমরা লিখতে পারি:
```csharp
public string CurrentPageTitle
{
    get => _currentPageTitle;
    private set => SetProperty(ref _currentPageTitle, value);
}
```
**মান বদলালে ভেতরে যা ঘটে (Step by Step):**
1. `SetProperty` দেখে নেয় নতুন `value` আর পুরোনো `_currentPageTitle` এক কি না; এক হলে কিছু না করে ফিরে আসে।
2. আলাদা হলে `_currentPageTitle`-এ নতুন মান বসায়।
3. `PropertyChanged` event ফায়ার করে (`nameof(CurrentPageTitle)`)।
4. `MainWindow.axaml`-এ `<TextBlock Text="{Binding CurrentPageTitle}" />` সাথে সাথে নতুন নাম `"Courses"` স্ক্রিনে দেখায়!

---

## 3. Data Binding in XAML (ডাটা বাইন্ডিং)

Data Binding মানে C# কোডে `MyTextBlock.Text = ...` না লিখে XAML-এই বলে দেওয়া কোন property-র সাথে কী যুক্ত থাকবে।

### Compiled Bindings (`x:DataType`)
`MainWindow.axaml`-এর শুরুতে লেখা আছে:
```xml
x:DataType="vm:MainViewModel"
```
এতে XAML compiler build করার সময়ই চেক করে নেয় `MainViewModel`-এ আসলেই ওই নামে property আছে কি না। বানান ভুল করলে (`{Binding CurrentPageTitl}`) সাথে সাথে compile error ধরা পড়ে!

### CampusMate-এ ৪টি বাস্তব Data Binding উদাহরণ

1. **ViewModel Property -> `TextBlock`:**
   ```xml
   <TextBlock Classes="topbar-title" Text="{Binding CurrentPageTitle}" />
   ```
2. **Active ViewModel -> `ContentControl`:**
   ```xml
   <ContentControl Content="{Binding CurrentPage}" />
   ```
   `CurrentPage`-এ যখন `CoursesViewModel` আসে, `ViewLocator` স্বয়ংক্রিয়ভাবে `CoursesView` রেন্ডার করে।
3. **`Button` -> `ICommand` + `IsSelected` দিয়ে active highlight:**
   ```xml
   <Button Classes="nav-item"
           Classes.active="{Binding IsSelected}"
           Command="{Binding #ShellWindow.((vm:MainViewModel)DataContext).NavigateCommand}"
           CommandParameter="{Binding Section}">
   ```
   - `Classes.active="{Binding IsSelected}"`: `IsSelected` `true` হলে `.active` স্টাইল যোগ হয়, `false` হলে সরে যায়!
   - `CommandParameter="{Binding Section}"`: কোন বাটনে ক্লিক হয়েছে (`AppSection.Courses`, `AppSection.Exams` ইত্যাদি) তা কমান্ডে পাঠায়।
4. **List -> `ItemsControl` (`MainWindow.axaml` ও প্রতিটি মডিউল View-তে যেমন `CoursesView.axaml`):**
   ```xml
   <ItemsControl ItemsSource="{Binding NavigationItems}">
   ```
   *(Phase 02–09-এর প্রোটোটাইপ `PageShellControl` ও `PageViewModelBase.PlannedCapabilities` সব ১০টি আসল মডিউল তৈরি ও চূড়ান্ত অডিটের পর নিরাপদে সরিয়ে নেওয়া হয়েছে।)*

---

## 4. Commands (`ICommand` & `RelayCommand`)

### Command কী এবং কেন `Button_Click` ব্যবহার করা হয় না?
সাধারণ পদ্ধতিতে আমরা `MainWindow.axaml.cs`-এ `Button_Click` event handler লিখতাম, এতে UI ও logic মিলে যেত। MVVM-এ বাটনকে একটি **`ICommand`** অবজেক্টের সাথে bind করা হয়। `ICommand`-এ দুটি জিনিস থাকে:
- `CanExecute(parameter)`: বাটনটি এখন ক্লিক করা যাবে কি না (`true`/`false`)।
- `Execute(parameter)`: ক্লিক করলে কী কাজ হবে।

`MainViewModel.cs`-এ:
```csharp
public IRelayCommand<AppSection> NavigateCommand { get; }
...
NavigateCommand = new RelayCommand<AppSection>(Navigate);
```
**সুবিধা:** আমরা `CampusMate.Tests`-এ মাউস ক্লিক ছাড়াই সরাসরি `mainVm.NavigateCommand.Execute(AppSection.Courses)` চালিয়ে পুরো নেভিগেশন test করতে পারি!

---

## 5. Complete Navigation Flow (একটি বাটন ক্লিক থেকে পেজ দেখানো পর্যন্ত)

```text
১. ইউজার sidebar-এ "Courses" বাটনে ক্লিক করলো
২. Button -> MainViewModel.NavigateCommand.Execute(AppSection.Courses) চালাল
৩. MainViewModel.Navigate -> _navigationService.NavigateTo(AppSection.Courses) কল করলো
৪. NavigationService -> DI থেকে নতুন CoursesViewModel তৈরি করে CurrentPageChanged ফায়ার করলো
৫. MainViewModel.OnNavigationPageChanged আপডেট করলো:
   - CurrentPage = coursesVm           -> ViewLocator দেখে CoursesView রেন্ডার করলো
   - CurrentPageTitle = "Courses"      -> Top header-এর লেখা বদলে গেল
   - StatusMessage = "Active Section: Courses"
   - শুধু Courses আইটেমের `IsSelected = true` হলো -> Sidebar-এ "Courses" হাইলাইট হলো
```

---

## 6. Phase 05 Real-World Update (`StudentService` & `CourseService`)
Phase 05 থেকে `ProfileViewModel` ও `CoursesViewModel` কেবল নেভিগেশন শেল নয়; প্রতিটি ViewModel এখন `AsyncRelayCommand` এবং `ObservableCollection<CourseListItem>` ব্যবহার করে SQLite-এ সম্পূর্ণ CRUD, লাইভ Search/Sort এবং ইনলাইন ফর্ম ভ্যালিডেশন পরিচালনা করে। বিস্তারিত দেখুন: [`docs/phase-05/05_MVVM_DATA_FLOW.md`](../phase-05/05_MVVM_DATA_FLOW.md)।

## 7. Phase 06 Academic Management Update (`ClassRoutineService`, `AttendanceService` & `DashboardService`)
Phase 06 থেকে `RoutineViewModel`, `AttendanceViewModel` ও `DashboardViewModel`-ও একই MVVM + DI প্যাটার্নে SQLite-এর সাথে যুক্ত হয়েছে। রুটিন সংঘর্ষ (conflict) যাচাই, ৭-দিনের সাপ্তাহিক গ্রুপ, অ্যাটেনডেন্সের ওয়েটেড শতকরা হিসাব (`AttendanceCalculator`) এবং লাইভ ড্যাশবোর্ড ডেটা ফ্লো বিস্তারিত দেখুন: [`docs/phase-06/06_MVVM_DATA_FLOW.md`](../phase-06/06_MVVM_DATA_FLOW.md)।

## 8. Phase 07 Assignments & Exams Update (`AssignmentService`, `ExamService` & `AcademicDeadlinesCalculator`)
Phase 07 থেকে `AssignmentsViewModel`, `ExamsViewModel` ও ৬-KPI `DashboardViewModel` একক-উৎস `AcademicDeadlinesCalculator` ব্যবহার করে live Overdue স্ট্যাটাস, ক্যালেন্ডার-দিন Exam countdown এবং ইন-অ্যাপ রিমাইন্ডার পরিচালনা করে। বিস্তারিত দেখুন: [`docs/phase-07/07_MVVM_DATA_FLOW.md`](../phase-07/07_MVVM_DATA_FLOW.md)।

## 9. Phase 08 Notes & Study Planner Update (`NoteService`, `StudyPlannerService` & `ProductivityCalculator`)
Phase 08 থেকে `NotesViewModel`, `StudyPlannerViewModel` ও ৮-KPI `DashboardViewModel` SQLite-এ Notes ও StudyTasks CRUD, পিনিং, Mon–Sun ক্যালেন্ডার পরিকল্পনা, এবং `ProductivityCalculator` দিয়ে zero-safe completion progress (`N/A` on `0`) পরিচালনা করে। বিস্তারিত দেখুন: [`docs/phase-08/08_MVVM_DATA_FLOW.md`](../phase-08/08_MVVM_DATA_FLOW.md)।
