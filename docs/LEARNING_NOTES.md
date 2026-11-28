# Learning Notes — C#, Avalonia, Architecture & MVVM (Phases 01–02)

স্বাগতম **CampusMate** শেখার নোটে! এখানে **Phase 01 ও Phase 02**-এর প্রতিটি কনসেপ্ট, কোডের ব্যবহার, অনুশীলনী, সাধারণ ভুল এবং University Viva-র প্রস্তুতি সহজ **English + বাংলা**-তে সাজানো হয়েছে। *(Viva-র উত্তরগুলোতে **English Answer** ও তার নিচে **সহজ বাংলা ব্যাখ্যা** দুটোই দেওয়া আছে যাতে তুমি বুঝে নিয়ে ইংরেজিতেও সাবলীলভাবে বলতে পারো!)*

---

## Part 1: Phase 01 Foundations (মৌলিক ধারণা — সংক্ষেপে)

- **Desktop Application:** ওয়েব ব্রাউজারের ভেতর নয়, সরাসরি macOS/Windows/Linux-এ নিজের window নিয়ে চলা সফটওয়্যার।
- **C#:** Microsoft-এর strongly-typed, object-oriented ভাষা — `<Nullable>enable</Nullable>` থাকায় অনেক বাগ আগেই ধরে ফেলে।
- **.NET (`10.0.404` LTS):** Cross-platform runtime (`10.0.15`), `System.*` library এবং `dotnet` CLI।
- **Avalonia UI (`12.2.0`) & XAML (`.axaml`):** Cross-platform UI framework; XML-এর মতো declarative markup দিয়ে UI সাজানো হয়।
- **Compilation vs. Runtime:** Compilation মানে কোডকে `.dll`/executable-এ রূপান্তর করা (`dotnet build`), আর Runtime মানে মেমোরিতে অ্যাপটি চালানো (`dotnet run`)।
- **Build vs. Run:** `dotnet build` শুধু compile করে; `dotnet run` compile-এর পর অ্যাপটি স্ক্রিনে ওপেন করে।

---

## Part 2: Phase 02 Architecture Concepts (আর্কিটেকচার কনসেপ্টসমূহ)

### 1. Separation of Concerns (SoC)
প্রতিটি ফাইল বা লেয়ার যেন **একটিই স্পষ্ট দায়িত্ব** পালন করে:
- **Views (`.axaml`):** শুধু UI দেখাবে।
- **ViewModels:** ডাটা ও ইউজারের কমান্ড ম্যানেজ করবে।
- **Services:** Navigation বা AppInfo-র মতো shared কাজ করবে।
- **Models:** বিশুদ্ধ ডাটা স্ট্রাকচার (`AppSection`)।
- **Infrastructure:** DI ও ViewLocator-এর মতো plumbing কোড।

### 2. MVVM (`Model` – `View` – `ViewModel`)
- **Model (`AppSection`):** ডাটা কাঠামো; UI সম্পর্কে কিছু জানে না।
- **View (`MainWindow.axaml`, `CoursesView.axaml`):** XAML-এ ডিজাইন; code-behind-এ কেবল `InitializeComponent()`।
- **ViewModel (`MainViewModel`, `CoursesViewModel`):** View-এর জন্য প্রয়োজনীয় property ও `ICommand` রাখে; কখনোই সরাসরি `Button` বা `TextBlock` ছোঁয় না।

### 3. `INotifyPropertyChanged`
ViewModel-এর কোনো প্রোপার্টির মান বদলালে UI-কে জানানোর স্ট্যান্ডার্ড .NET ইভেন্ট। `BaseViewModel` (`ObservableObject`) থেকে পাওয়া `SetProperty(ref _field, value)` ব্যবহার করলে মান বদলানোর সাথে সাথে Avalonia স্ক্রিনের লেখা বা রঙ আপডেট করে।

### 4. `ICommand` & `RelayCommand<T>`
Code-behind-এ `Button_Click` লেখার বদলে বাটনকে একটি `ICommand` (`NavigateCommand`) দিয়ে bind করা হয়। এতে মাউস ক্লিক ছাড়াই unit test-এ বাটনের লজিক পরীক্ষা করা যায়।

### 5. Data Binding (`x:DataType`)
XAML-এ `Text="{Binding CurrentPageTitle}"` বা `Content="{Binding CurrentPage}"` লেখা। `x:DataType="vm:MainViewModel"` দিলে build-এর সময়ই বানান ভুল ধরা পড়ে।

### 6. Navigation & ViewLocator
`MainViewModel` -> `INavigationService.NavigateTo(AppSection)` -> নতুন ViewModel তৈরি -> `CurrentPage` আপডেট -> `ViewLocator` দেখে সঠিক `UserControl` (`CoursesView`) দেখানো।

### 7. Interfaces & Dependency Injection (Constructor Injection)
- **Interface (`INavigationService`):** কী কী কাজ করা যাবে তার চুক্তি (contract), ভেতরের implementation লুকিয়ে রাখে।
- **Constructor Injection:** ক্লাস নিজে `new NavigationService()` না করে constructor-এ `INavigationService` চেয়ে নেয়, আর DI container (`ServiceRegistration.cs` + `App.axaml.cs`) তা সরবরাহ করে।

### 8. Basic SOLID Principles (CampusMate-এ প্রয়োগ)
- **S (Single Responsibility):** `NavigationService` শুধু নেভিগেট করে, `ViewLocator` শুধু View খুঁজে দেয়।
- **O (Open/Closed):** নতুন পেজ যোগ করতে `NavigationService`-এর কোড ভাঙতে হয় না — শুধু নতুন ViewModel/View রেজিস্টার করলেই হয়।
- **L (Liskov Substitution):** যেকোনো পেজ ViewModel (`DashboardViewModel`, `CoursesViewModel`) `BaseViewModel`-এর জায়গায় বসতে পারে।
- **I (Interface Segregation):** `IAppInfoService` ও `INavigationService` ছোট ও নির্দিষ্ট কাজের জন্য আলাদা।
- **D (Dependency Inversion):** `MainViewModel` concrete ক্লাসের বদলে `INavigationService` ও `IAppInfoService` interface-এর ওপর নির্ভর করে।

---

## Part 3: Application Startup Flow (শুরু থেকে স্ক্রিন আসা পর্যন্ত)

1. `Program.Main` → `BuildAvaloniaApp()` দিয়ে Avalonia সেটআপ করে এবং `StartWithClassicDesktopLifetime` চালায়।
2. `App.Initialize()` → `App.axaml` লোড করে (`ViewLocator`, `Fluent2Theme`, `AppStyles.axaml`)।
3. `App.OnFrameworkInitializationCompleted()` → DI `ServiceProvider` বানায় (`ServiceRegistration.ConfigureServices`)।
4. DI থেকে `MainViewModel` তৈরি হয় (`INavigationService` ও `IAppInfoService` inject হয়ে)।
5. `MainViewModel` শুরুতেই `NavigateTo(AppSection.Dashboard)` ডাকে → `DashboardViewModel` আসে এবং Sidebar-এ Dashboard সিলেক্ট হয়।
6. `MainWindow` খোলে (`DataContext = mainViewModel`), এবং `ContentControl` `ViewLocator`-এর মাধ্যমে `DashboardView` দেখায়।

---

## Part 4: 12 Beginner Questions & Answers (১২টি প্রশ্ন ও উত্তর)

1. **কেন `ViewModelBase`-এর নাম বদলে `BaseViewModel` রাখা হলো?**  
   আর্কিটেকচার ব্লুপ্রিন্ট ও `PageViewModelBase`-এর সাথে পরিষ্কার naming consistency রাখার জন্য।
2. **অ্যাপ বন্ধ হলে `App.axaml.cs`-এ `_serviceProvider.Dispose()` কেন কল করা হয়েছে?**  
   DI কন্টেইনারে থাকা কোনো Singleton রিসোর্স যেন অ্যাপ বন্ধের সময় মেমোরি থেকে পরিষ্কারভাবে মুক্ত হয়।
3. **`MainViewModel` Singleton কিন্তু `CoursesViewModel` Transient কেন?**  
   পুরো অ্যাপে shell window একটাই, কিন্তু কোনো পেজে প্রতিবার গেলে ফ্রেশ অবস্থায় ওপেন হওয়া ভালো যাতে পুরোনো অসম্পূর্ণ ইনপুট আটকে না থাকে।
4. **`NavigationService`-এ সরাসরি `IServiceProvider` inject না করে `Func<AppSection, BaseViewModel>` কেন নেওয়া হয়েছে?**  
   `IServiceProvider` inject করা Service Locator anti-pattern তৈরি করে; factory delegate নিলে dependency পরিষ্কার থাকে এবং unit testing সহজ হয়।
5. **`MainWindow.axaml`-এ `x:DataType` না দিলে কী হতো?**  
   Compiled binding বন্ধ থাকত এবং `{Binding ...}`-এ বানান ভুল করলে build-এ না ধরে রানটাইমে চুপচাপ ফাঁকা দেখাত।
6. **Sidebar-এর বাটনে `#ShellWindow.((vm:MainViewModel)DataContext).NavigateCommand` কেন লেখা হয়েছে?**  
   `DataTemplate`-এর ভেতরে `DataContext` হলো `NavigationItemViewModel`, তাই কমান্ডটি খুঁজে পেতে মূল `ShellWindow`-র `MainViewModel`-এ পৌঁছাতে হয়।
7. **`PageShellControl.axaml` কেন বানানো হয়েছে?**  
   ১০টি initial shell পেজে একই XAML কার্ড ১০ বার copy-paste না করে এক জায়গায় reuse করার জন্য।
8. **`Classes.active="{Binding IsSelected}"` কীভাবে কাজ করে?**  
   `IsSelected` `true` হলে বাটনে `.active` ক্লাস যুক্ত হয়ে highlight রঙ দেখায়, `false` হলে রঙ সরে যায়।
9. **কেউ `ViewLocator`-এ View যোগ করতে ভুলে গেলে কী হবে?**  
   অ্যাপ ক্র্যাশ না করে `TraceWarning` লগ করবে এবং লাল বর্ডারে `"Missing View Mapping"` বার্তা দেখাবে।
10. **`AppSection` string না হয়ে `enum` কেন?**  
    Compile-time safety পাওয়া যায় এবং কোনো section বানান ভুল হওয়ার সুযোগ থাকে না।
11. **`CampusMate.Tests` কি macOS window ওপেন করে?**  
    না, সব ২৭টি xUnit test ~০.১২ সেকেন্ডে টার্মিনালেই ViewModel, DI ও Navigation লজিক যাচাই করে।
12. **ভবিষ্যতে SQLite ডাটাবেস কোড কোথায় বসবে?**  
    `CampusMate/Data/` (`DbContext`) এবং `CampusMate/Services/`-এ, তারপর `ServiceRegistration.cs`-এ রেজিস্টার হবে।

---

## Part 5: 8 Practical Exercises (৮টি হাতে-কলমে অনুশীলনী)

1. VS Code-এ `MainViewModel.Navigate` ও `NavigationService.NavigateTo`-তে breakpoint দিয়ে `"Exams"` ক্লিক করে স্টেপ-বাই-স্টেপ trace করো।
2. `MainViewModel.NavigationItems`-এ `"Study Planner"`-এর নাম সাময়িক বদলে দেখো Topbar ও Status Pill অটোমেটিক বদলায় কি না।
3. `IAppInfoService`-এ `string BuildConfiguration` (`Debug` vs `Release`) যোগ করে `SettingsView.axaml`-এ দেখাও।
4. `Infrastructure/ViewLocator.cs`-এ `NotesViewModel` লাইনটা সাময়িক comment করে অ্যাপ চালিয়ে `"Notes"`-এ ক্লিক করে দেখো স্পষ্ট `"Missing View Mapping"` error বক্স আসে কি না (তারপর comment খুলে দিও)।
5. `CoursesViewModel`-এ সাময়িক `public Guid Id { get; } = Guid.NewGuid();` দিয়ে পরীক্ষা করো প্রতিবার `Courses`-এ গেলে নতুন GUID তৈরি হচ্ছে কি না (`Transient`)।
6. টার্মিনালে `dotnet test --filter NavigationServiceTests` চালিয়ে নির্দিষ্ট টেস্ট ফিল্টার করে চালাও।
7. `NavigateCommand`-এ `CanExecute` যোগ করে (`section => section != CurrentSection`) দেখে নাও active বাটন কীভাবে disabled হয়।
8. অ্যাপ চলা অবস্থায় macOS System Appearance Light ↔ Dark বদলে দেখো `AppStyles.axaml` থিম রঙ বদলায় কি না।

---

## Part 6: Common Architectural Mistakes & Solutions (সাধারণ ভুল ও সমাধান)

1. **Static Global Service Locator (`App.Services` সর্বত্র ব্যবহার):** → *সমাধান:* Constructor Injection ব্যবহার করো।
2. **Subfolder View-তে `Type.GetType(FullName.Replace("ViewModel", "View"))`:** → *সমাধান:* `ViewLocator`-এ explicit dictionary mapping ব্যবহার করো।
3. **`_field = value` সরাসরি বদলানো (`SetProperty` ছাড়া):** → *সমাধান:* সব UI-bound প্রোপার্টিতে `SetProperty` ব্যবহার করো।
4. **সব Page ViewModel-কে `Singleton` করা:** → *সমাধান:* Page ViewModel-গুলো `Transient` রাখো।
5. **`MainWindow.axaml.cs`-এ business/navigation কোড লেখা:** → *সমাধান:* কোড-বিহাইন্ডে শুধু `InitializeComponent()` রাখো এবং কমান্ড ব্যবহার করো।

---

## Part 7: 10 University Viva Questions & Answers (Viva প্রস্তুতি — English + বাংলা)

### 1. What is MVVM and why is it well-suited to Avalonia?
- **Viva Answer (English):** MVVM stands for Model–View–ViewModel. It separates domain data (Model), visual UI (View), and presentation logic/state (ViewModel). Avalonia supports compiled XAML data binding, `ICommand`, and `ViewLocator` (`IDataTemplate`), making MVVM clean and unit-testable.
- **সহজ বাংলা ব্যাখ্যা:** MVVM মানে UI ডিজাইন (`Views`), ডাটা (`Models`), আর বাটন/স্টেট লজিক (`ViewModels`) আলাদা রাখা — Avalonia-তে XAML বাইন্ডিং ও কমান্ড বিল্ট-ইন থাকায় এটি দারুণভাবে কাজ করে।

### 2. What is `INotifyPropertyChanged` and how does it update the UI?
- **Viva Answer (English):** `INotifyPropertyChanged` is a .NET interface containing the `PropertyChanged` event. When a ViewModel property changes via `SetProperty`, it raises `PropertyChanged`, and Avalonia automatically refreshes only the bound UI controls.
- **সহজ বাংলা ব্যাখ্যা:** ViewModel-এর কোনো ডাটা বদলালে UI-কে জানানোর সংকেত হলো `INotifyPropertyChanged`; এর মাধ্যমেই `CurrentPageTitle` বদলালে স্ক্রিনের হেডার লেখা সাথে সাথে বদলে যায়।

### 3. What is `ICommand` and why use `RelayCommand` instead of button `Click` events?
- **Viva Answer (English):** `ICommand` encapsulates an action (`Execute`) and availability rule (`CanExecute`) inside the ViewModel. Unlike code-behind click handlers, commands keep Views decoupled from logic and allow unit testing without a GUI.
- **সহজ বাংলা ব্যাখ্যা:** বাটনের ক্লিক কোড-বিহাইন্ডে না লিখে `ICommand` অবজেক্টে রাখলে UI ও লজিক আলাদা থাকে এবং xUnit দিয়ে সরাসরি বাটনের কাজ test করা যায়।

### 4. How does `NavigationService` switch pages without coupling pages to `MainWindow`?
- **Viva Answer (English):** `MainViewModel` calls `INavigationService.NavigateTo(AppSection)`. `NavigationService` uses an injected `Func<AppSection, BaseViewModel>` factory to create the target ViewModel and raises `CurrentPageChanged`, without referencing `MainWindow` or any Avalonia control.
- **সহজ বাংলা ব্যাখ্যা:** `NavigationService` `MainWindow`-কে চিনেই না — এটি শুধু factory থেকে পরের ViewModel তৈরি করে ইভেন্ট ছোড়ে, আর `MainViewModel` তা স্ক্রিনে বসায়।

### 5. What is the role of `ViewLocator` in CampusMate?
- **Viva Answer (English):** Registered in `App.axaml`, `ViewLocator` implements `IDataTemplate`. When `ContentControl.Content` holds a `BaseViewModel`, `ViewLocator` maps it to the matching `UserControl` (`CoursesViewModel` to `CoursesView`) or renders a clear error border if unmapped.
- **সহজ বাংলা ব্যাখ্যা:** `ViewLocator` হলো একটি ম্যাপিং সিস্টেম — যা `CurrentPage`-এ থাকা ViewModel দেখে তার জোড়া XAML পেজটি স্ক্রিনে এনে দেয়।

### 6. What is Dependency Injection and what problem does it solve?
- **Viva Answer (English):** Dependency Injection supplies a class's dependencies from the outside (via constructor injection) rather than creating them with `new` inside the class. It eliminates tight coupling, centralizes object creation, and simplifies unit testing.
- **সহজ বাংলা ব্যাখ্যা:** কোনো ক্লাস নিজে `new Service()` তৈরি না করে বাইরে থেকে চাওয়াকে DI বলে — এতে কোড পরস্পরের সাথে আটকে থাকে না এবং সহজে টেস্ট করা যায়।

### 7. Explain the difference between `Singleton` and `Transient` lifetimes.
- **Viva Answer (English):** A `Singleton` service (`NavigationService`, `MainViewModel`) is created once and shared across the entire application lifetime. A `Transient` service (all 10 page ViewModels) creates a fresh instance every time it is requested.
- **সহজ বাংলা ব্যাখ্যা:** `Singleton` মানে পুরো অ্যাপে মাত্র ১টি কপি; আর `Transient` মানে যতবার চাইবে ততবার একদম নতুন কপি।

### 8. Why is `App.axaml.cs` called the Composition Root?
- **Viva Answer (English):** Because it is the single startup location where the DI container is configured (`ServiceRegistration.ConfigureServices`) and the root `MainViewModel` dependency graph is resolved.
- **সহজ বাংলা ব্যাখ্যা:** পুরো প্রজেক্টের একদম শুরুতে শুধু এই একটি ফাইল থেকেই DI কন্টেইনার তৈরি ও মূল `MainViewModel` রিজলভ করা হয়।

### 9. What is the benefit of using interfaces like `INavigationService` and `IAppInfoService`?
- **Viva Answer (English):** Interfaces follow the Dependency Inversion Principle by decoupling ViewModels from concrete implementations, making code easier to test, replace, and maintain.
- **সহজ বাংলা ব্যাখ্যা:** ইন্টারফেস থাকলে ViewModel জানে *কী কাজ হবে*, কিন্তু ভেতরের কোড কীভাবে লেখা তা নিয়ে মাথা ঘামাতে হয় না — ফলে ভবিষ্যতে ইমপ্লিমেন্টেশন বদলানো সহজ হয়।

### 10. How will future modules (like Courses CRUD with SQLite) plug into this architecture?
- **Viva Answer (English):** We will add entity classes in `Models/`, an EF Core `DbContext` in `Data/`, a service such as `ICourseService` in `Services/`, register them in `ServiceRegistration.cs`, inject `ICourseService` into `CoursesViewModel`, and replace `<shared:PageShellControl />` in `CoursesView.axaml` with the feature UI.
- **সহজ বাংলা ব্যাখ্যা:** শুধু `Models/`, `Data/`, `Services/`-এ নতুন ডাটাবেস ও সার্ভিস ক্লাস বানিয়ে `ServiceRegistration.cs`-এ রেজিস্টার করলেই `CoursesViewModel` constructor-এর মাধ্যমে অটোমেটিক পেয়ে যাবে!

---

## Part 8: Short C# & Architecture Glossary (গুরুত্বপূর্ণ পরিভাষা)

- **Assembly (`.dll`):** `dotnet build` দিয়ে তৈরি compiled .NET কোড।
- **Code-Behind (`.axaml.cs`):** `.axaml` ফাইলের জোড়া C# ফাইল (যেমন `MainWindow.axaml.cs`)।
- **Compiled Binding:** `x:DataType` দিয়ে তৈরি ডেটা বাইন্ডিং, যা compile-এ বানান ভুল ধরে ফেলে।
- **Composition Root:** অ্যাপ স্টার্টের সেই জায়গা (`App.axaml.cs`) যেখানে DI container তৈরি হয়।
- **`DataContext`:** যে ViewModel অবজেক্ট থেকে View তার `{Binding ...}` প্রোপার্টি পড়ে।
- **Interface:** মেথড ও প্রোপার্টির চুক্তি (`INavigationService`), implementation লুকিয়ে রাখে।
- **LTS (Long-Term Support):** ৩ বছর অফিশিয়াল সাপোর্ট পাওয়া `.NET` রিলিজ (যেমন `.NET 10 LTS`)।
- **Singleton vs. Transient:** `Singleton` = পুরো অ্যাপে ১টি কপি; `Transient` = প্রতিবার নতুন কপি।
