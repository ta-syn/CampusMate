# Code Explanation — Phase 02 (Architecture & Navigation Shell)

এই ডকুমেন্টে **Phase 02**-তে তৈরি বা আপডেট করা প্রতিটি গুরুত্বপূর্ণ ফাইলের path, উদ্দেশ্য, গুরুত্বপূর্ণ কোড, line-by-line ব্যাখ্যা, classes/methods/properties/commands, পারস্পরিক সম্পর্ক এবং ব্যবহারিক উদাহরণ **English + বাংলা**-তে দেওয়া হলো। *(Phase 01-এর মূল ফাইল যেমন `Program.cs`, `CampusMate.csproj` জানতে [`01_PROJECT_SETUP_EXPLAINED.md`](01_PROJECT_SETUP_EXPLAINED.md) দেখো।)*

---

## 1. `CampusMate/Models/AppSection.cs`
- **File path:** `CampusMate/Models/AppSection.cs`
- **Purpose:** অ্যাপের সব ১০টি top-level পেজের নাম নিরাপদভাবে সংজ্ঞায়িত করে।

```csharp
namespace CampusMate.Models;

public enum AppSection
{
    Dashboard, Profile, Courses, Routine, Attendance,
    Assignments, Exams, Notes, StudyPlanner, Settings
}
```

- **Explanation:** Plain string ব্যবহার করলে `"Dashbord"`-এর মতো বানান ভুল compile time-এ ধরা পড়ে না; `enum` ব্যবহার করলে compiler ভুল ধরে ফেলে।
- **Relationships:** `INavigationService`, `NavigationService`, `MainViewModel`, `NavigationItemViewModel`, `PageViewModelBase`, এবং `ServiceRegistration`-এ ব্যবহৃত।
- **Practical example:** Sidebar-এ "Assignments" বাটন ক্লিক করলে `CommandParameter` হিসেবে `AppSection.Assignments` পাস হয়।

---

## 2. `CampusMate/ViewModels/BaseViewModel.cs`
- **File path:** `CampusMate/ViewModels/BaseViewModel.cs`
- **Purpose:** সব ViewModel-এর common parent class (Phase 01-এর `ViewModelBase.cs`-এর পরিবর্তে)।

```csharp
using CommunityToolkit.Mvvm.ComponentModel;

namespace CampusMate.ViewModels;

public abstract class BaseViewModel : ObservableObject
{
}
```

- **Classes & Methods:** `BaseViewModel` `ObservableObject` inherit করায় প্রতিটি subclass স্বয়ংক্রিয়ভাবে `INotifyPropertyChanged`, `SetProperty(...)`, এবং `OnPropertyChanged(...)` পায়। `abstract` হওয়ায় সরাসরি এর instance বানানো যায় না।
- **Relationships:** `MainViewModel`, `NavigationItemViewModel`, এবং `PageViewModelBase` একে inherit করে; `ViewLocator.Match` এটি চেক করে।
- **Practical example:** যেকোনো derived ViewModel প্রোপার্টি আপডেট করতে `SetProperty(ref _title, value)` ব্যবহার করতে পারে।

---

## 3. `CampusMate/ViewModels/PageViewModelBase.cs`
- **File path:** `CampusMate/ViewModels/PageViewModelBase.cs`
- **Purpose:** ১০টি initial shell ViewModel-এর common properties এক জায়গায় রাখা যাতে কোড duplicate না হয়।

```csharp
public abstract class PageViewModelBase : BaseViewModel
{
    protected PageViewModelBase(
        AppSection section, string title, string subtitle,
        string sectionTag, string description, string plannedPhase,
        IReadOnlyList<string> plannedCapabilities)
    {
        Section = section; Title = title; Subtitle = subtitle;
        SectionTag = sectionTag; Description = description;
        PlannedPhase = plannedPhase; PlannedCapabilities = plannedCapabilities;
    }

    public AppSection Section { get; }
    public string Title { get; }
    public string Subtitle { get; }
    public string SectionTag { get; }
    public string Description { get; }
    public string PlannedPhase { get; }
    public IReadOnlyList<string> PlannedCapabilities { get; }
}
```

- **Relationships:** সব ১০টি পেজ ViewModel (`DashboardViewModel`..`SettingsViewModel`) একে inherit করে, এবং `Views/Shared/PageShellControl.axaml` এই properties-এর সাথে bind হয়।
- **Practical example:** `CoursesViewModel` শুধু constructor থেকে `base(...)`-এ নিজের তথ্য পাঠায় — আলাদাভাবে ৭টি property বারবার লিখতে হয় না।

---

## 4. `CampusMate/ViewModels/NavigationItemViewModel.cs`
- **File path:** `CampusMate/ViewModels/NavigationItemViewModel.cs`
- **Purpose:** Sidebar-এ প্রতিটি clickable বাটনের ডাটা ও `IsSelected` অবস্থা ধরে রাখা।

```csharp
public sealed class NavigationItemViewModel : BaseViewModel
{
    private bool _isSelected;
    public NavigationItemViewModel(AppSection section, string title, string badgeCode, string subtitle)
    { ... }

    public AppSection Section { get; }
    public string Title { get; }
    public string BadgeCode { get; }
    public string Subtitle { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}
```

- **Relationships:** `MainViewModel.NavigationItems` এগুলো ধরে রাখে; `MainWindow.axaml`-এর `ItemsControl` প্রতিটির সাথে bind হয়।
- **Practical example:** অন্য পেজে ক্লিক করলেই `IsSelected` `SetProperty` দিয়ে বদলে `Classes.active="{Binding IsSelected}"`-এর মাধ্যমে sidebar highlight আপডেট করে।

---

## 5. `CampusMate/Services/INavigationService.cs` & `NavigationService.cs`
- **File paths:** `CampusMate/Services/INavigationService.cs`, `CampusMate/Services/NavigationService.cs`
- **Purpose:** `MainWindow`-র সাথে tight coupling ছাড়াই এক পেজ থেকে আরেক পেজে নেভিগেট করা।

```csharp
public sealed class NavigationService : INavigationService
{
    private readonly Func<AppSection, BaseViewModel> _viewModelFactory;

    public NavigationService(Func<AppSection, BaseViewModel> viewModelFactory)
    {
        ArgumentNullException.ThrowIfNull(viewModelFactory);
        _viewModelFactory = viewModelFactory;
    }

    public BaseViewModel? CurrentPage { get; private set; }
    public AppSection CurrentSection { get; private set; }
    public event Action<AppSection, BaseViewModel>? CurrentPageChanged;

    public void NavigateTo(AppSection section)
    {
        var nextPage = _viewModelFactory(section)
            ?? throw new InvalidOperationException(
                $"ViewModel factory returned null for section '{section}'.");

        CurrentSection = section;
        CurrentPage = nextPage;
        CurrentPageChanged?.Invoke(section, nextPage);
    }
}
```

- **Line-by-line & Methods:** Constructor `null` guard করে; `NavigateTo(section)` ফ্যাক্টরি ডেকে নতুন পেজ আনে, `CurrentSection` ও `CurrentPage` আপডেট করে, এবং `CurrentPageChanged` ইভেন্ট ছোড়ে।
- **Relationships:** `ServiceRegistration`-এ Singleton হিসেবে রেজিস্টার্ড; `MainViewModel`-এ injected।
- **Practical example:** `navigationService.NavigateTo(AppSection.Notes)` কল করলে নতুন `NotesViewModel` তৈরি হয়ে `MainViewModel`-এ পৌঁছে যায়।

---

## 6. `CampusMate/Services/IAppInfoService.cs` & `AppInfoService.cs`
- **File paths:** `CampusMate/Services/IAppInfoService.cs`, `CampusMate/Services/AppInfoService.cs`
- **Purpose:** অ্যাপের নাম, ভার্সন, `.NET 10 LTS`, Avalonia UI ভার্সন এবং OS platform সরবরাহ করা।

```csharp
public sealed class AppInfoService : IAppInfoService
{
    public string ApplicationName => "CampusMate";
    public string Subtitle => "Your Personal University Life Manager";
    public string TargetFramework => ".NET 10 LTS (net10.0)";
    public string UiFramework => "Avalonia UI 12.2.0 (MVVM)";
    public string PhaseStatus => "Phase 02 · Architecture & Navigation Shell";
    public string RuntimePlatform =>
        $"{RuntimeInformation.OSDescription.Trim()} ({RuntimeInformation.ProcessArchitecture})";
}
```

- **Relationships:** Singleton সার্ভিস; `MainViewModel`, `DashboardViewModel` ও `SettingsViewModel`-এ constructor injection-এর মাধ্যমে আসে।
- **Practical example:** `SettingsView` পেজটি XAML থেকে OS API কল না করেই `SettingsViewModel` হয়ে `RuntimePlatform` দেখায়।

---

## 7. `CampusMate/ViewModels/MainViewModel.cs`
- **File path:** `CampusMate/ViewModels/MainViewModel.cs`
- **Purpose:** পুরো অ্যাপ shell-এর কেন্দ্রবিন্দু — `NavigationItems`, `CurrentPage`, `CurrentPageTitle`, `CurrentPageSubtitle`, `StatusMessage`, এবং `NavigateCommand` পরিচালনা করে।

```csharp
public MainViewModel(INavigationService navigationService, IAppInfoService appInfoService)
{
    ArgumentNullException.ThrowIfNull(navigationService);
    ArgumentNullException.ThrowIfNull(appInfoService);

    _navigationService = navigationService;
    _appInfoService = appInfoService;

    NavigationItems = new ObservableCollection<NavigationItemViewModel>([...]);
    NavigateCommand = new RelayCommand<AppSection>(Navigate);

    _navigationService.CurrentPageChanged += OnNavigationPageChanged;
    _navigationService.NavigateTo(AppSection.Dashboard);
}
```

- **Commands & Properties:** `NavigateCommand` (`IRelayCommand<AppSection>`) `Navigate(section)` চালায়; `OnNavigationPageChanged` `SetProperty` দিয়ে `CurrentPage`, `CurrentSection`, `CurrentPageTitle`, `CurrentPageSubtitle`, `StatusMessage` এবং প্রতিটি `NavigationItemViewModel.IsSelected` আপডেট করে।
- **Relationships:** `App.axaml.cs` একে `MainWindow.DataContext`-এ বসায়।
- **Practical example:** স্টার্টআপে `NavigateTo(AppSection.Dashboard)` ডাকায় উইন্ডো খোলার সাথে সাথেই Dashboard ও `"Welcome to CampusMate"` স্ক্রিনে আসে।

---

## 8. `CampusMate/Infrastructure/ViewLocator.cs`
- **File path:** `CampusMate/Infrastructure/ViewLocator.cs`
- **Purpose:** `BaseViewModel` পেলে explicit `ViewMappings` ডিকশনারি থেকে matching `UserControl` তৈরি করে এবং mapping না পেলে স্পষ্ট error UI দেখায়।

```csharp
public static Type? ResolveViewType(Type? viewModelType) =>
    viewModelType is not null && ViewMappings.TryGetValue(viewModelType, out var entry)
        ? entry.ViewType
        : null;

public Control? Build(object? param)
{
    if (param is null) return null;
    if (ViewMappings.TryGetValue(param.GetType(), out var entry)) return entry.Factory();
    var message = FormatMissingViewMessage(param.GetType());
    Trace.TraceWarning(message);
    return new Border { /* Error Border with TextBlock(Text = message) */ };
}
```

- **Relationships:** `App.axaml`-এ `<infra:ViewLocator />` হিসেবে যুক্ত; `<ContentControl Content="{Binding CurrentPage}" />` এটিকে স্বয়ংক্রিয়ভাবে ব্যবহার করে।
- **Practical example:** Unmapped `TestViewModel` পাঠালে লাল বর্ডারসহ `"Missing View Mapping: ..."` দেখায় (যার unit test `ViewLocatorAndDiTests`-এ আছে)।

---

## 9. `CampusMate/Infrastructure/ServiceRegistration.cs`
- **File path:** `CampusMate/Infrastructure/ServiceRegistration.cs`
- **Purpose:** DI container-এ সব সার্ভিস ও ViewModel-এর lifetime নির্ধারণ করে।

```csharp
services.AddSingleton<IAppInfoService, AppInfoService>();
services.AddSingleton<INavigationService, NavigationService>();
services.AddSingleton<MainViewModel>();
services.AddTransient<DashboardViewModel>();
// ... বাকি ৯টি পেজ ViewModel AddTransient হিসেবে রেজিস্টার্ড ...
services.AddSingleton<Func<AppSection, BaseViewModel>>(provider => section => section switch { ... });
```

- **Relationships:** `App.axaml.cs` (runtime) এবং `CampusMate.Tests` (testing) উভয়ই `ConfigureServices` ব্যবহার করে।
- **Practical example:** ভবিষ্যতে `ICourseService` যোগ করতে হলে এখানে ১ লাইন `AddSingleton` বা `AddTransient` যোগ করলেই চলবে।

---

## 10. `CampusMate/App.axaml` & `CampusMate/App.axaml.cs`
- **File paths:** `CampusMate/App.axaml`, `CampusMate/App.axaml.cs`
- **Purpose:** `App.axaml` `<infra:ViewLocator />` ও `AppStyles.axaml` লোড করে; `App.axaml.cs` Composition Root হিসেবে `_serviceProvider` তৈরি করে, `MainViewModel` রিজলভ করে `MainWindow.DataContext`-এ দেয়, এবং `desktop.Exit`-এ `_serviceProvider.Dispose()` চালায়।

```csharp
var services = new ServiceCollection();
ServiceRegistration.ConfigureServices(services);
_serviceProvider = services.BuildServiceProvider();

if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
{
    var mainViewModel = _serviceProvider.GetRequiredService<MainViewModel>();
    desktop.MainWindow = new MainWindow { DataContext = mainViewModel };
    desktop.Exit += (_, _) => _serviceProvider.Dispose();
}
```

- **Practical example:** পুরো অ্যাপে কেবল এখানেই `_serviceProvider.GetRequiredService<MainViewModel>()` ডাকা হয় — অন্য কোথাও static service locator নেই।

---

## 11. `CampusMate/Views/MainWindow.axaml`, `PageShellControl.axaml` & `SettingsView.axaml`
- **File paths:** `CampusMate/Views/MainWindow.axaml`, `CampusMate/Views/Shared/PageShellControl.axaml`, `CampusMate/Views/Settings/SettingsView.axaml`, ও বাকি ৯টি feature View
- **Explanation:**
  - `MainWindow.axaml` বামে `248px` sidebar (`ItemsControl` + `NavigateCommand`) এবং ডানে top header (`CurrentPageTitle`, `CurrentPageSubtitle`, `StatusMessage`) + `<ContentControl Content="{Binding CurrentPage}" />` রাখে।
  - `PageShellControl.axaml` shared কার্ডটি তৈরি করে যাতে ১০টি initial পেজে একই XAML বারবার লিখতে না হয়।
  - `SettingsView.axaml` `<shared:PageShellControl />`-এর নিচে `SettingsViewModel`-এর মাধ্যমে `IAppInfoService`-এর লাইভ এনভায়রনমেন্ট ডাটা প্রদর্শন করে।
- **Practical example:** `MainWindow`-তে কোনো feature View-র নাম হার্ডকোড করা নেই — শুধু `CurrentPage` বদলালেই ViewLocator পুরো পেজ পাল্টে দেয়।

---

## 12. C# Concepts Used Across Major Components (ব্যবহৃত C# কনসেপ্টসমূহ)

| Component | Key C# Concepts Used | Why Used Here |
|---|---|---|
| `AppSection` | `enum` | Compile-time safe navigation keys |
| `BaseViewModel` & `PageViewModelBase` | `abstract class`, inheritance, `protected` constructor, `IReadOnlyList<string>` | Shared base behavior & encapsulation |
| `NavigationItemViewModel` & `MainViewModel` | `sealed class`, backing fields, property setters (`SetProperty`), `ObservableCollection<T>`, `IRelayCommand<T>` | UI state updates & command execution |
| `INavigationService` & `NavigationService` | `interface`, `event Action<...>`, `Func<AppSection, BaseViewModel>` delegate, `ArgumentNullException.ThrowIfNull`, `?? throw` | Loose coupling & fail-fast error handling |
| `IAppInfoService` & `AppInfoService` | `interface`, expression-bodied properties (`=>`), `RuntimeInformation`, `AssemblyInformationalVersionAttribute` | Read-only shared runtime metadata |
| `ViewLocator` | `IDataTemplate` implementation, `IReadOnlyDictionary<Type, ...>`, tuple `(Type, Func<Control>)`, nullable `Type?` | Explicit AOT-friendly View mapping |
| `ServiceRegistration` & `App.axaml.cs` | `static` helper method, extension methods (`AddSingleton`, `AddTransient`), `switch` expression, lambda `(_, _)` | Central DI setup & Composition Root |
