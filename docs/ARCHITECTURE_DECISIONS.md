# Architecture Decisions (ADR Log) — CampusMate

**Phase 02**-তে নেওয়া প্রতিটি গুরুত্বপূর্ণ কারিগরি সিদ্ধান্ত, কেন নেওয়া হয়েছে, বিকল্প কী ছিল, এর সুবিধা (Benefits) এবং সীমাবদ্ধতা (Trade-offs) **English + বাংলা**-তে নিচে লিপিবদ্ধ করা হলো।

---

## ADR-01: Use `CommunityToolkit.Mvvm` (`ObservableObject` & `RelayCommand<T>`)
- **Decision (সিদ্ধান্ত):** `BaseViewModel`-এ `CommunityToolkit.Mvvm`-এর `ObservableObject` এবং কমান্ডের জন্য `RelayCommand<AppSection>` ব্যবহার, সাথে `MainViewModel`-এ স্পষ্ট `SetProperty` লেখা।
- **Reason (কারণ):** Phase 01 থেকেই `CommunityToolkit.Mvvm` (`8.4.2`) ইনস্টলড আছে এবং এটি Microsoft-এর অফিশিয়াল প্যাকেজ।
- **Alternatives Considered (বিকল্প):** শূন্য থেকে নিজস্ব `INotifyPropertyChanged` + `RelayCommand` লেখা, অথবা ReactiveUI ব্যবহার করা।
- **Benefits (সুবিধা):** কোনো ভারী তৃতীয় পক্ষের ফ্রেমওয়ার্ক ছাড়াই নির্ভরযোগ্য `INotifyPropertyChanged` ও `ICommand` পাওয়া যায়, আবার `SetProperty` স্পষ্ট থাকায় beginner-রাও কোড পড়ে সহজে বুঝতে পারে।
- **Trade-offs (সীমাবদ্ধতা):** `CommunityToolkit.Mvvm` প্যাকেজের ওপর নির্ভরতা থাকে (যা আগেই প্রজেক্টে আছে)।

---

## ADR-02: Use `Microsoft.Extensions.DependencyInjection` (`10.0.15`) + Single Composition Root
- **Decision:** `App.axaml.cs`-কে একমাত্র Composition Root বানিয়ে `Infrastructure/ServiceRegistration.cs`-এ সব সার্ভিস ও ViewModel রেজিস্টার করা।
- **Reason:** ViewModel বা View যেন সরাসরি `new NavigationService(...)` করে tight coupling তৈরি না করে এবং প্রতিটি ক্লাসের dependency পরিষ্কার থাকে।
- **Alternatives Considered:** Manual `new` চেইন তৈরি করা, অথবা static global `App.Services` ব্যবহার করা।
- **Benefits:** Constructor injection পরিষ্কার থাকে, `CampusMate.Tests`-এ আসল DI configuration সরাসরি test করা যায়, এবং ভবিষ্যতে SQLite সার্ভিস যোগ করা সহজ।
- **Trade-offs:** একটি অতিরিক্ত NuGet package (`Microsoft.Extensions.DependencyInjection` `10.0.15`) যোগ হয়।

---

## ADR-03: Typed Factory Delegate (`Func<AppSection, BaseViewModel>`) in `NavigationService`
- **Decision:** `NavigationService`-এ সরাসরি `IServiceProvider` না দিয়ে `Func<AppSection, BaseViewModel>` inject করা।
- **Reason:** `IServiceProvider` সরাসরি inject করলে সেটি Service Locator anti-pattern হয়ে যায় এবং unit testing জটিল করে।
- **Alternatives Considered:** `IServiceProvider` inject করা, অথবা ১০টি ViewModel-ই constructor-এ নেওয়া।
- **Benefits:** অচেনা সেকশনে স্পষ্ট `ArgumentOutOfRangeException` পাওয়া যায়, `NavigationService` DI কন্টেইনার থেকে মুক্ত থাকে, এবং test-এ mock/fake করা সহজ।
- **Trade-offs:** নতুন পেজ যোগ হলে `ServiceRegistration.cs`-এর `switch`-এ একটি লাইন যোগ করতে হয়।

---

## ADR-04: Explicit Dictionary Mapping in `Infrastructure/ViewLocator.cs`
- **Decision:** String-replace reflection (`FullName.Replace("ViewModel", "View")`) বাদ দিয়ে explicit dictionary (`ViewMappings`) ব্যবহার করা।
- **Reason:** আমাদের Views আলাদা feature ফোল্ডারে (`Views/Courses/CoursesView.axaml`) থাকে, যেখানে simple string replace ভেঙে যেত।
- **Alternatives Considered:** Assembly-wide reflection দিয়ে নাম মিলিয়ে View খোঁজা।
- **Benefits:** Compile-time View reference পাওয়া যায়, reflection-এর জটিলতা থাকে না, AOT/trimming-বান্ধব, এবং missing View হলে লাল-বর্ডার যুক্ত স্পষ্ট error UI দেখানো ও test করা সহজ।
- **Trade-offs:** নতুন View/ViewModel যোগ করলে `ViewMappings`-এ ১ লাইন লিখতে হয়।

---

## ADR-05: Shared `PageViewModelBase` & `PageShellControl` for Initial 10 Pages
- **Decision:** কমন কার্ড UI-এর জন্য `Views/Shared/PageShellControl.axaml` ও `PageViewModelBase` ব্যবহার, তবে ১০টি মডিউলের প্রতিটির জন্য আলাদা concrete View এবং ViewModel রাখা।
- **Reason:** ১০ জায়গায় একই ৪৫ লাইনের XAML copy-paste না করেও সব ১০টি destination আসল `ViewLocator` mapping এবং DI ব্যবহার করছে।
- **Alternatives Considered:** সব ১০টি View-তে একই XAML copy-paste করা, অথবা সব ১০ পেজের জন্য মাত্র ১টি generic ViewModel বানানো।
- **Benefits:** XAML কোডের কোনো পুনরাবৃত্তি (duplication) নেই, এবং Phase 03+ থেকে প্রতিটি পেজ স্বাধীনভাবে নিজস্ব UI গড়ে নিতে পারবে।
- **Trade-offs:** `Views/Shared/`-এ একটি ছোট shared `UserControl` (`PageShellControl`) যোগ হয়েছে।

---

## ADR-06: Singleton Shell & Services vs. Transient Page ViewModels
- **Decision:** `MainViewModel`, `INavigationService`, `IAppInfoService` → **Singleton**; ১০টি Page ViewModel → **Transient**।
- **Reason:** অ্যাপ shell ও navigation state পুরো সেশন জুড়ে একটাই থাকে, কিন্তু প্রতিবার নতুন কোনো পেজে গেলে ফ্রেশ ViewModel তৈরি হওয়া নিরাপদ।
- **Alternatives Considered:** সব Page ViewModel-কেই Singleton হিসেবে রাখা।
- **Benefits:** এক পেজ থেকে আরেক পেজে গিয়ে ফিরে এলে পুরোনো অসম্পূর্ণ ফর্ম ডাটা আটকে থাকে না এবং পরের Phase-এ ফ্রেশ SQLite কুয়েরি লোড করা সহজ হবে।
- **Trade-offs:** পেজের সাময়িক UI state পেজ বদলালে reset হয়ে যায় (যা future DB persistence দিয়ে সংরক্ষণ করাই সঠিক নিয়ম)।

---

## ADR-07: Lightweight xUnit Test Project (`CampusMate.Tests`)
- **Decision:** `Avalonia.Headless`-এর ভারী সেটআপ ছাড়াই হালকা `xunit` প্রজেক্টে ২৭টি unit test লেখা।
- **Reason:** Phase 02-তে Navigation, DI lifetime, `BaseViewModel`, এবং `ViewLocator` fallback দ্রুত ও নির্ভরযোগ্যভাবে যাচাই করা প্রয়োজন ছিল।
- **Alternatives Considered:** কোনো automated test না রাখা, অথবা ভারী headless UI test harness বসানো।
- **Benefits:** মাত্র `~0.12s`-এ ২৭টি test পাস হয়, কোনো বাড়তি UI test dependency লাগে না, এবং প্রতিটি commit-এর আগে regression ধরা পড়ে।
- **Trade-offs:** UI-র আসল visual rendering ও mouse click যাচাই করতে `dotnet run` দিয়ে ডেস্কটপ অ্যাপ চালিয়ে দেখতে হয়।
