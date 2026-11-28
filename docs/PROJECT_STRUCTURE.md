# Project Structure — CampusMate

এই ডকুমেন্টে **Phase 02 (Architecture & Navigation Shell)** পর্যন্ত `/Users/nishan/CampusMate`-এর প্রতিটি ফোল্ডার ও ফাইলের অবস্থান, কাজ, dependency এবং বর্তমান status **English + বাংলা**-তে দেওয়া হয়েছে।

---

## Directory Tree (Phase 02)

```text
CampusMate/                                 # Workspace & Git Root (/Users/nishan/CampusMate)
├── .gitignore                              # bin/, obj/, ও IDE/OS অপ্রয়োজনীয় ফাইল Git থেকে বাদ রাখে
├── CampusMate.sln                          # Solution file (CampusMate + CampusMate.Tests লিংক করে)
├── README.md                               # প্রজেক্টের মূল পরিচিতি ও build/test/run নির্দেশনা
├── docs/                                   # English + বাংলায় সম্পূর্ণ ডকুমেন্টেশন ও শেখার গাইড
│   ├── 01_ENVIRONMENT_SETUP.md
│   ├── 01_PROJECT_SETUP_EXPLAINED.md
│   ├── 02_PROJECT_ARCHITECTURE.md
│   ├── 02_MVVM_EXPLAINED.md
│   ├── ARCHITECTURE_DECISIONS.md
│   ├── CODE_EXPLANATION.md
│   ├── COMMAND_REFERENCE.md
│   ├── DEPENDENCY_INJECTION_GUIDE.md
│   ├── LEARNING_NOTES.md
│   ├── NAVIGATION_SYSTEM.md
│   ├── PROJECT_STRUCTURE.md
│   └── TECHNOLOGY_STACK.md
├── CampusMate/                             # মূল Avalonia C# ডেস্কটপ অ্যাপ প্রজেক্ট (.NET 10 LTS)
│   ├── CampusMate.csproj                   # TargetFramework (net10.0) ও NuGet packages
│   ├── Program.cs                          # Entry point (Main) ও AppBuilder সেটআপ
│   ├── App.axaml                           # Global XAML, Fluent2Theme, ViewLocator, AppStyles
│   ├── App.axaml.cs                        # Composition Root (DI setup ও MainWindow চালু)
│   ├── app.manifest                        # Windows compatibility manifest
│   ├── Assets/
│   │   └── avalonia-logo.ico               # অ্যাপ্লিকেশনের আইকন
│   ├── Infrastructure/
│   │   ├── ServiceRegistration.cs          # DI container registration & page factory
│   │   └── ViewLocator.cs                  # Explicit ViewModel -> View resolver + error UI
│   ├── Models/
│   │   └── AppSection.cs                   # ১০টি নেভিগেশন সেকশনের enum
│   ├── Services/
│   │   ├── IAppInfoService.cs              # অ্যাপ মেটাডাটা সার্ভিস ইন্টারফেস
│   │   ├── AppInfoService.cs               # অ্যাপ ও সিস্টেম ইনফো ইমপ্লিমেন্টেশন
│   │   ├── INavigationService.cs           # নেভিগেশন সার্ভিস ইন্টারফেস
│   │   └── NavigationService.cs            # পেজ সুইচিং ও CurrentPageChanged ইভেন্ট
│   ├── Styles/
│   │   └── AppStyles.axaml                 # Light/Dark থিম, sidebar, topbar ও card স্টাইল
│   ├── ViewModels/
│   │   ├── BaseViewModel.cs                # ObservableObject ভিত্তিক বেস ক্লাস
│   │   ├── PageViewModelBase.cs            # ১০টি shell পেজের common প্রোপার্টি বেস
│   │   ├── NavigationItemViewModel.cs      # Sidebar আইটেম ও IsSelected প্রোপার্টি
│   │   ├── MainViewModel.cs                # Shell state, NavigationItems ও NavigateCommand
│   │   └── (Dashboard..Settings)ViewModel.cs # ১০টি initial destination ViewModel
│   └── Views/
│       ├── MainWindow.axaml(.cs)           # Sidebar + Topbar + ContentControl shell window
│       ├── Shared/PageShellControl.axaml(.cs) # ১০টি পেজে পুনঃব্যবহৃত shared UI কার্ড
│       └── (Dashboard..Settings)/*View.axaml(.cs) # ১০টি feature ফোল্ডারের View
└── CampusMate.Tests/                       # xUnit Automated Test Project (২৭টি unit test)
    ├── CampusMate.Tests.csproj
    ├── BaseViewModelTests.cs
    ├── NavigationServiceTests.cs
    ├── MainViewModelTests.cs
    └── ViewLocatorAndDiTests.cs
```

---

## Key Structural Changes (Phase 01 -> Phase 02)

| পরিবর্তন | কারণ (Why) |
|---|---|
| `ViewModelBase.cs` -> `BaseViewModel.cs` | Architecture blueprint-এর সাথে সামঞ্জস্যপূর্ণ পরিষ্কার নামকরণ। |
| `ViewLocator.cs` -> `Infrastructure/ViewLocator.cs` | Framework wiring আলাদা করা এবং subfolder View-র জন্য explicit dictionary mapping ব্যবহার। |
| নতুন `Infrastructure/ServiceRegistration.cs` | `Microsoft.Extensions.DependencyInjection` `10.0.15` দিয়ে DI সেটআপ করা। |
| নতুন `Services/` ফোল্ডার | Navigation ও AppInfo-কে View থেকে আলাদা রাখা। |
| নতুন `Models/AppSection.cs` | String-এর বদলে safe enum দিয়ে ১০টি destination চিহ্নিত করা। |
| `Views/Shared/PageShellControl.axaml` + ১০টি `Views/<Section>/` ফোল্ডার | XAML duplicate না করে ১০টি আসল destination পেজ তৈরি করা। |
| নতুন `CampusMate.Tests/` | Navigation, DI, `BaseViewModel` ও `ViewLocator` যাচাইয়ের জন্য ২৭টি unit test। |

---

## Reserved Folder (এখনো তৈরি করা হয়নি)

- **`CampusMate/Data/`:** ভবিষ্যতের SQLite + EF Core `DbContext` ও migrations-এর জন্য সংরক্ষিত। Phase 02-তে ডাটাবেস কোড নিষিদ্ধ থাকায় খালি ফোল্ডার বা ডামি ক্লাস তৈরি করা হয়নি।
