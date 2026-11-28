# 02 — Project Architecture (CampusMate)

এই ডকুমেন্টে **Software Architecture** বলতে কী বোঝায়, **CampusMate** কেন **MVVM + Dependency Injection** ব্যবহার করে, অ্যাপের বিভিন্ন লেয়ার কীভাবে একে অপরের সাথে কথা বলে, এবং বর্তমানে কী কী implemented আর কী কী ভবিষ্যতের জন্য planned তা **English + বাংলা**-তে তুলে ধরা হয়েছে।

---

## 1. What Does Software Architecture Mean? (সফটওয়্যার আর্কিটেকচার কী?)

**Software Architecture** হলো একটি প্রোগ্রামের কোডগুলোকে পরিষ্কার, আলাদা আলাদা অংশে সাজানোর পরিকল্পনা — যাতে প্রতিটি অংশের একটি স্পষ্ট দায়িত্ব থাকে এবং তারা নির্দিষ্ট নিয়মে পরস্পরের সাথে যোগাযোগ করে।

কোনো আর্কিটেকচার ছাড়া কোড লিখলে বাটনের ক্লিক, ডাটাবেস কোয়েরি, আর পেজ পরিবর্তনের কোড সব একসাথে `MainWindow.axaml.cs`-এ জট পাকিয়ে যায়। তখন একটি ছোট পরিবর্তন করতে গেলে পুরো অ্যাপ ভেঙে যাওয়ার ভয় থাকে।

---

## 2. Why CampusMate Uses MVVM (কেন MVVM বেছে নেওয়া হয়েছে?)

1. **UI ও Logic আলাদা থাকে:** `MainWindow.axaml`-এ ডিজাইন বদলালে `MainViewModel.cs` বা `NavigationService.cs`-এ হাত দিতে হয় না।
2. **GUI ছাড়াই Unit Test করা যায়:** ডেস্কটপ উইন্ডো না খুলেই `CampusMate.Tests`-এ `27/27` টেস্ট মাত্র `~0.12s`-এ রান করে ViewModel, DI ও Navigation যাচাই করা যাচ্ছে।
3. **১০+ মডিউলে সহজে স্কেল করা যায়:** ভবিষ্যতে Dashboard, Courses, Attendance, Exams বা SQLite যোগ করলেও মূল shell অটুট থাকবে।

---

## 3. Application Layers & Implementation Status (অ্যাপের লেয়ারসমূহ)

| Layer | Folder(s) | কাজ / Responsibility | Phase 02 Status |
|---|---|---|---|
| **Presentation (Views)** | `Views/`, `Styles/` | XAML layout, sidebar, header bar এবং active page UI আঁকা | **Implemented** (Shell + ১০টি পেজ View) |
| **Presentation Logic (ViewModels)** | `ViewModels/` | UI state (`CurrentPage`, `IsSelected`), `INotifyPropertyChanged`, এবং `ICommand` পরিচালনা | **Implemented** (`BaseViewModel`, `MainViewModel`, ১০টি পেজ ViewModel) |
| **Shared Services** | `Services/` | UI-নিরপেক্ষ shared কাজ (`INavigationService`, `IAppInfoService`) | **Implemented** |
| **Infrastructure / Wiring** | `Infrastructure/`, `App.axaml.cs` | DI container registration (`ServiceRegistration`) ও View mapping (`ViewLocator`) | **Implemented** |
| **Domain Models** | `Models/` | বিশুদ্ধ ডাটা স্ট্রাকচার (`AppSection` enum এখন আছে; `Student`, `Course` পরে আসবে) | **Partially implemented** |
| **Data Access** | `Data/` *(ভবিষ্যতে)* | SQLite database context, EF Core 10 entity configuration ও migrations | **Planned** (ভবিষ্যতের Phase-এ) |

---

## 4. Architecture & Data-Flow Diagram

```mermaid
flowchart TD
    App["App.axaml.cs (Composition Root)"] -->|configures| DI["ServiceRegistration (DI Container)"]
    DI -->|creates singleton| MainVM["MainViewModel"]
    DI -->|injects| NavSvc["NavigationService (INavigationService)"]
    DI -->|injects| InfoSvc["AppInfoService (IAppInfoService)"]
    DI -->|resolves transient| PageVMs["Page ViewModels (Dashboard, Courses, etc.)"]

    MainWin["MainWindow.axaml (Shell View)"] -->|binds DataContext| MainVM
    MainWin -->|Button Click triggers NavigateCommand| MainVM
    MainVM -->|calls NavigateTo| NavSvc
    NavSvc -->|invokes typed factory| PageVMs
    NavSvc -->|raises CurrentPageChanged| MainVM
    MainVM -->|updates CurrentPage via SetProperty| ContentHost["ContentControl (CurrentPage)"]
    ContentHost -->|resolved by| ViewLoc["ViewLocator (Infrastructure)"]
    ViewLoc -->|instantiates matching View| PageViews["Views/*View.axaml"]
```

---

## 5. Responsibilities of Every Major Component (প্রতিটি অংশের দায়িত্ব)

- **`App.axaml.cs` (Composition Root):** অ্যাপ স্টার্ট হলে DI `ServiceProvider` তৈরি করে, `MainViewModel` রিজলভ করে `MainWindow.DataContext`-এ বসায়, এবং অ্যাপ বন্ধ হলে (`desktop.Exit`) container dispose করে।
- **`ServiceRegistration` (`Infrastructure/ServiceRegistration.cs`):** সব Service (`Singleton`), `MainViewModel` (`Singleton`), ১০টি পেজ ViewModel (`Transient`), এবং `Func<AppSection, BaseViewModel>` ফ্যাক্টরি রেজিস্টার করে।
- **`ViewLocator` (`Infrastructure/ViewLocator.cs`):** কোন `BaseViewModel`-এর জন্য কোন `UserControl` View দেখাতে হবে তা Dictionary থেকে বের করে; mapping না থাকলে স্পষ্ট Error UI দেখায়।
- **`NavigationService` (`Services/NavigationService.cs`):** এক `AppSection` থেকে অন্য `AppSection`-এ যাওয়া এবং `CurrentPageChanged` ইভেন্ট ফায়ার করার কাজ করে।
- **`AppInfoService` (`Services/AppInfoService.cs`):** অ্যাপের নাম, ভার্সন, `.NET 10 LTS`, Avalonia ভার্সন ও OS platform-এর verified তথ্য দেয়।
- **`MainViewModel` (`ViewModels/MainViewModel.cs`):** সাইডবারের `NavigationItems`, `CurrentPage`, `CurrentPageTitle`, `StatusMessage` এবং `NavigateCommand` সমন্বয় করে।
- **১০টি Page ViewModels (`PageViewModelBase` + subclasses):** প্রতিটি মডিউলের প্রাথমিক শিরোনাম, বিবরণ এবং ভবিষ্যৎ পরিকল্পনা প্রদর্শন করে।

---

## 6. How Layers Communicate (লেয়ারগুলো কীভাবে যোগাযোগ করে?)

1. **উপর থেকে নিচে (Constructor & Binding):** View বাঁধা থাকে ViewModel-এর সাথে, আর ViewModel নির্ভর করে Service **Interface**-এর (`INavigationService`, `IAppInfoService`) ওপর — কোনো ViewModel কখনোই সরাসরি `MainWindow` বা `Button`-কে চেনে না।
2. **নিচ থেকে উপরে (Events & Notifications):** `NavigationService` `CurrentPageChanged` ইভেন্ট ছোড়ে → `MainViewModel` `SetProperty` দিয়ে প্রোপার্টি আপডেট করে → `INotifyPropertyChanged`-এর মাধ্যমে Avalonia স্বয়ংক্রিয়ভাবে স্ক্রিন রিফ্রেশ করে।

---

## 7. Benefits & Honest Limitations (সুবিধা ও সীমাবদ্ধতা)

### Benefits
- নতুন পেজ যোগ করা খুব সহজ ও পরিপাটি — `NavigationService`-এর মূল কোড বদলাতে হয় না।
- কোথাও static global Service Locator (`App.Services`) ব্যবহার করা হয়নি।
- Navigation, DI lifetime ও ViewLocator error handling সব automated unit test দিয়ে যাচাই করা।

### Limitations (Phase 02-তে ইচ্ছাকৃতভাবে সহজ রাখা হয়েছে)
- ১০টি পেজ এখনো navigation shell হিসেবে আছে — আসল Dashboard analytics, CRUD ফর্ম ও SQLite ডাটাবেস পরের Phase-গুলোতে যুক্ত হবে।
- Back/Forward navigation history stack এখনো রাখা হয়নি (শুধু top-level section switching থাকায় অপ্রয়োজনীয় জটিলতা এড়ানো হয়েছে)।
