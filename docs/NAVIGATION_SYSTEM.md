# Navigation System Guide — CampusMate

এই গাইডে `INavigationService`, `NavigationService`, `MainViewModel`, `ViewLocator`, এবং sidebar-এর বাটনগুলো কীভাবে একসাথে কাজ করে পেজ বদলায় — এবং ভবিষ্যতে নতুন পেজ কীভাবে যোগ করতে হবে — তা **English + বাংলা**-তে বোঝানো হয়েছে।

---

## 1. Architecture of CampusMate Navigation (নেভিগেশন সিস্টেমের ৪টি স্তম্ভ)

CampusMate-এ কোনো পেজই সরাসরি `MainWindow`-কে চেনে না। পরিবর্তে ৪টি অংশ মিলে কাজ করে:

1. **`AppSection` (`Models/AppSection.cs`):** সব ১০টি পেজের নামের strongly-typed enum (`Dashboard`, `Profile`, `Courses`, `Routine`, `Attendance`, `Assignments`, `Exams`, `Notes`, `StudyPlanner`, `Settings`)।
2. **`INavigationService` & `NavigationService` (`Services/`):** বর্তমান `CurrentSection` ও `CurrentPage` ধরে রাখে এবং `NavigateTo(AppSection)` চালায়।
3. **`MainViewModel` (`ViewModels/MainViewModel.cs`):** `NavigationItems` ও `NavigateCommand` রাখে এবং `CurrentPageChanged` শুনে UI আপডেট করে।
4. **`ViewLocator` (`Infrastructure/ViewLocator.cs`):** `MainWindow`-র `<ContentControl Content="{Binding CurrentPage}" />`-এর ভেতর সঠিক `UserControl` (`DashboardView`, `CoursesView`, ইত্যাদি) বসিয়ে দেয়।

---

## 2. Why `NavigationService` Takes `Func<AppSection, BaseViewModel>`

`NavigationService`-এ সরাসরি `IServiceProvider` inject না করে (কারণ ওটা Service Locator anti-pattern হয়ে যায়) একটি simple factory delegate নেওয়া হয়েছে:

```csharp
public NavigationService(Func<AppSection, BaseViewModel> viewModelFactory)
```

`Infrastructure/ServiceRegistration.cs`-এ DI কন্টেইনার এই factory তৈরি করে দেয়:
```csharp
services.AddSingleton<Func<AppSection, BaseViewModel>>(provider => section => section switch
{
    AppSection.Dashboard => provider.GetRequiredService<DashboardViewModel>(),
    ...
    _ => throw new ArgumentOutOfRangeException(
        nameof(section), section, $"No ViewModel registration exists for navigation section '{section}'.")
});
```

**এর লাভ:**
- `NavigationService`-এর সাথে Microsoft DI বা Avalonia UI-এর কোনো সরাসরি dependency নেই।
- ভুল বা unregistered `AppSection` দিলে চুপচাপ না থেকে স্পষ্ট `ArgumentOutOfRangeException` দেয়।

---

## 3. How `ViewLocator` Maps ViewModels to Views

Phase 01-এ `ViewLocator` `FullName.Replace("ViewModel", "View")` ব্যবহার করত — কিন্তু আমাদের Views-গুলো `Views/Courses/CoursesView.axaml`-এর মতো ফোল্ডারে থাকায় Phase 02-তে explicit dictionary mapping ব্যবহার করা হয়েছে:

```csharp
[typeof(CoursesViewModel)] = (typeof(CoursesView), static () => new CoursesView()),
```

### উদাহরণ (Mapping Process)
1. `MainViewModel.CurrentPage`-এ `CoursesViewModel` আসে।
2. `MainWindow.axaml`-এর `<ContentControl Content="{Binding CurrentPage}" />` `App.axaml`-এর `<infra:ViewLocator />`-কে ডাকে।
3. `ViewLocator.Match(data)` দেখে `data is BaseViewModel` -> `true`।
4. `ViewLocator.Build(param)` `ViewMappings` থেকে `typeof(CoursesViewModel)` খুঁজে `new CoursesView()` তৈরি করে স্ক্রিনে দেখায়!

### Missing View Mapping Error Handling
যদি কখনো কোনো ViewModel-এর View রেজিস্টার করতে ভুলে যাওয়া হয়, `ViewLocator.Build()` `Trace.TraceWarning` লগ করে এবং লাল বর্ডারযুক্ত পরিষ্কার একটি এরর দেখায়:
> `Missing View Mapping: No View is registered in ViewLocator for 'CampusMate.ViewModels.SomeNewViewModel'.`

---

## 4. How Sidebar Buttons Work (একটা Template দিয়েই ১০টি বাটন)

`MainWindow.axaml`-এ ১০টি আলাদা `<Button>` copy-paste না করে `ItemsControl` দিয়ে `NavigationItems` লুপ করা হয়েছে:

```xml
<ItemsControl ItemsSource="{Binding NavigationItems}">
    <ItemsControl.ItemTemplate>
        <DataTemplate x:DataType="vm:NavigationItemViewModel">
            <Button Classes="nav-item"
                    Classes.active="{Binding IsSelected}"
                    Command="{Binding #ShellWindow.((vm:MainViewModel)DataContext).NavigateCommand}"
                    CommandParameter="{Binding Section}">
                ...
            </Button>
        </DataTemplate>
    </ItemsControl.ItemTemplate>
</ItemsControl>
```

---

## 5. ভবিষ্যতে নতুন পেজ যোগ করার ৭টি ধাপ (Step-by-Step Checklist)

ধরো ভবিষ্যতে একটি **GPA Calculator** পেজ যোগ করবে:

1. `Models/AppSection.cs`-এ `GpaCalculator` যোগ করো।
2. `ViewModels/GpaCalculatorViewModel.cs` বানাও (`BaseViewModel` বা `PageViewModelBase` inherit করে)।
3. `Views/GpaCalculator/GpaCalculatorView.axaml` (+ `.axaml.cs`) তৈরি করো (`x:DataType="vm:GpaCalculatorViewModel"`)।
4. `Infrastructure/ServiceRegistration.cs`-এ `AddTransient<GpaCalculatorViewModel>()` এবং `switch`-এ `AppSection.GpaCalculator` যোগ করো।
5. `Infrastructure/ViewLocator.cs`-এর `ViewMappings`-এ `[typeof(GpaCalculatorViewModel)] = (typeof(GpaCalculatorView), static () => new GpaCalculatorView())` যোগ করো।
6. `MainViewModel.cs`-এর `NavigationItems`-এ নতুন আইটেম যোগ করো।
7. `CampusMate.Tests`-এ নতুন section-টির test case যোগ করে `dotnet test` চালাও।
