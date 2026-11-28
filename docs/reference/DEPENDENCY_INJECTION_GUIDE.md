# Dependency Injection Guide — CampusMate

এই গাইডে **Dependency Injection (DI)** কী, `Microsoft.Extensions.DependencyInjection` (`10.0.15`) কীভাবে CampusMate-এ সেটআপ করা হয়েছে, এবং **Singleton** বনাম **Transient** lifetime-এর পার্থক্য **English + বাংলা**-তে বোঝানো হয়েছে।

---

## 1. What Is Dependency Injection? (DI কী ও কেন দরকার?)

ধরো ক্লাস `A`-এর কাজ করার জন্য হেল্পার `B` দরকার:
- **DI ছাড়া (Tight Coupling):** `A` নিজের ভেতরেই `new NavigationService(...)` লিখে ফেলে। এতে `A` ওই নির্দিষ্ট ক্লাসের সাথে আটকে যায় এবং unit test করা কঠিন হয়।
- **DI দিয়ে (Loose Coupling):** `A` নিজের constructor-এ শুধু বলে *"আমাকে একটি `INavigationService` দাও"* — আর বাইরে থেকে DI container সেটি সরবরাহ করে!

### Constructor Injection কী?
ক্লাসের constructor-এ parameter হিসেবে dependency চাওয়াকেই **Constructor Injection** বলে:

```csharp
// MainViewModel নিজে 'new NavigationService()' করে না; constructor দিয়ে চায়
public MainViewModel(INavigationService navigationService, IAppInfoService appInfoService)
{
    ArgumentNullException.ThrowIfNull(navigationService);
    ArgumentNullException.ThrowIfNull(appInfoService);
    ...
}

// SettingsViewModel-ও স্বয়ংক্রিয়ভাবে IAppInfoService পেয়ে যায়
public SettingsViewModel(IAppInfoService appInfoService) : base(...)
```

---

## 2. What Is a Service? (Service কী?)

**Service** হলো এমন একটি ক্লাস যা shared কোনো কাজ (যেমন Navigation বা App metadata পড়া, কিংবা ভবিষ্যতে SQLite ডাটাবেস এক্সেস করা) করে — কিন্তু সরাসরি UI বা XAML control-এর অংশ নয়। Service-গুলো `CampusMate/Services/` ফোল্ডারে থাকে এবং `Interface` + `Class` আকারে থাকে।

---

## 3. Service Lifetimes: Singleton vs. Transient

`CampusMate/Infrastructure/ServiceRegistration.cs`-এ আমরা প্রতিটি সার্ভিস বা ViewModel কতক্ষণ বেঁচে থাকবে (lifetime) তা নির্ধারণ করি:

| Lifetime | সহজ অর্থ | CampusMate-এ কী কী? | কেন এই Lifetime দেওয়া হলো? |
|---|---|---|---|
| **Singleton** (`AddSingleton`) | পুরো অ্যাপ চলাকালীন **একবারই** তৈরি হয় এবং সবাই সেই একই instance শেয়ার করে | `IAppInfoService`, `INavigationService`, `MainViewModel`, `Func<AppSection, BaseViewModel>` | অ্যাপে মূল window, navigation state আর version metadata একটাই থাকে — তাই shared instance সবচেয়ে সঠিক। |
| **Transient** (`AddTransient`) | যতবার চাওয়া হয়, ততবারই **একদম নতুন instance** তৈরি হয় | ১০টি Page ViewModels (`DashboardViewModel`, `CoursesViewModel`, ..., `SettingsViewModel`) | প্রতিবার নতুন কোনো পেজে গেলে আগের ভিজিটের পুরোনো ফর্ম বা ডাটা আটকে না থেকে পরিষ্কার নতুন state পাওয়া যায়। |

*(তৃতীয় আরেকটি lifetime হলো `Scoped`, যা সাধারণত ASP.NET Core web request-এ ব্যবহৃত হয় — CampusMate Phase 02-তে এটি দরকার নেই।)*

---

## 4. How CampusMate Resolves Dependencies (DI কীভাবে কাজ করে?)

1. **Registration (`Infrastructure/ServiceRegistration.cs`):** এক জায়গায় সব Service ও ViewModel রেজিস্টার থাকে।
2. **Composition Root (`App.axaml.cs`):** পুরো রানটাইমে **একমাত্র এই জায়গাতেই** `ServiceProvider` তৈরি হয়:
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
3. **Automatic Graph Wiring:** `_serviceProvider.GetRequiredService<MainViewModel>()` ডাকলে DI স্বয়ংক্রিয়ভাবে `AppInfoService`, `NavigationService`, `MainViewModel` এবং প্রথম পেজ `DashboardViewModel` একসাথে তৈরি করে দেয়!

---

## 5. Why This Approach Is Maintainable (সুবিধা)

- **কোনো static global Service Locator (`App.Services`) নেই:** প্রতিটি ক্লাসের dependency constructor-এই স্পষ্ট দেখা যায়।
- **সহজ Testing:** `CampusMate.Tests`-এ সরাসরি `ServiceRegistration.ConfigureServices(...)` কল করে আসল DI wiring পরীক্ষা করা যায় (এবং Phase 04 থেকে `customDatabaseFilePath` দিয়ে isolated temp SQLite ডাটাবেস পাস করা যায়)।
- **Final `v1.0.0` Service Graph (`Infrastructure/ServiceRegistration.cs`):** প্রজেক্টের চূড়ান্ত রিলিজে `IStudentService`, `IAuthService`, `ICourseService`, `IClassRoutineService`, `IAttendanceService`, `IAssignmentService`, `IExamService`, `INoteService`, `IStudyPlannerService`, `IDashboardService`, `IGlobalSearchService`, `IProfileImagePicker`, `IAppPreferencesService`, `IThemeService`, `AuthViewModel` এবং `MainViewModel` সবই পরিষ্কারভাবে DI কন্টেইনারে যুক্ত (এবং ড্যাশবোর্ডে আসল SQLite `IDashboardService` সক্রিয়)।
