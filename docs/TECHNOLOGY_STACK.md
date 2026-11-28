# Technology Stack — CampusMate

এই গাইডে **CampusMate** প্রজেক্টে ব্যবহৃত প্রতিটি প্রযুক্তি কী, কেন সেটি বেছে নেওয়া হয়েছে, এবং আমাদের অ্যাপে সেটির ভূমিকা কী তা সহজ **English + বাংলা**-তে বোঝানো হয়েছে।

---

## Stack Summary (Phase 02 Verified)

| Layer | Technology | Verified Version | Status |
|---|---|---|---|
| Programming Language | C# (`Nullable` enabled) | .NET 10 SDK (`10.0.404`) | Active |
| Application Platform | .NET 10 LTS | SDK `10.0.404` / Runtime `10.0.15` | Active |
| Desktop UI Framework | Avalonia UI | `12.2.0` | Active |
| UI Markup Language | Avalonia XAML (`.axaml`) | `12.2.0` | Active |
| Architecture Pattern | MVVM (`CommunityToolkit.Mvvm`) | `8.4.2` | Active |
| Dependency Injection | `Microsoft.Extensions.DependencyInjection` | `10.0.15` | Active |
| Unit Testing | xUnit (`CampusMate.Tests`) | `2.9.3` | Active |
| Package Manager | NuGet (integrated into `dotnet`) | Built-in | Active |
| Version Control | Git | `2.56.0` | Active |
| Local Database (Planned) | SQLite + Entity Framework Core 10 | Reserved for future phase | Planned |

---

## 1. C#
- **কী:** Microsoft-এর তৈরি modern, strongly-typed, object-oriented programming language।
- **কেন বেছে নেওয়া হয়েছে:** Compile time-এই type ও nullability (`<Nullable>enable</Nullable>`) বাগ ধরে ফেলে, syntax পরিষ্কার, এবং desktop apps ও EF Core ডাটাবেসের জন্য অসাধারণ।
- **ভূমিকা:** Startup (`Program.cs`, `App.axaml.cs`), ViewModels, Services (`NavigationService`, `AppInfoService`), Models (`AppSection`), এবং unit tests চালানো।

## 2. .NET (`10.0` LTS)
- **কী:** Cross-platform runtime (CLR), base class libraries (`System.*`), এবং `dotnet` CLI।
- **কেন বেছে নেওয়া হয়েছে:** Apple Silicon (`osx-arm64`), Windows ও Linux-এ natively চলে; **November 14, 2028** পর্যন্ত official Long-Term Support পায় (যেখানে `.NET 8` support Nov 10, 2026-এ শেষ হয়ে গেছে)।

## 3. Avalonia UI (`12.2.0`)
- **কী:** Open-source, cross-platform .NET desktop UI framework।
- **কেন বেছে নেওয়া হয়েছে:** Windows Forms বা WPF কেবল Windows-এ চলে, কিন্তু Avalonia macOS-এ natively কাজ করে, Fluent 2 থিম দেয়, এবং macOS Light/Dark Mode স্বয়ংক্রিয়ভাবে অনুসরণ করে।

## 4. XAML (`.axaml`)
- **কী:** XML-ভিত্তিক declarative markup language যা দিয়ে UI layout ও styles লেখা হয়।
- **ভূমিকা:** `MainWindow.axaml`, `PageShellControl.axaml`, এবং `AppStyles.axaml`-এ UI ডিজাইন করা।

## 5. MVVM (`CommunityToolkit.Mvvm` `8.4.2`)
- **কী:** Microsoft-এর অফিশিয়াল lightweight MVVM library (`ObservableObject`, `RelayCommand`)।
- **কেন বেছে নেওয়া হয়েছে:** ReactiveUI-এর মতো ভারী না হয়ে একদম সহজ C#-এ `INotifyPropertyChanged` ও `ICommand` শেখা ও ব্যবহার করা যায়।

## 6. Dependency Injection (`Microsoft.Extensions.DependencyInjection` `10.0.15`)
- **কী:** Official .NET DI container।
- **ভূমিকা:** `ServiceRegistration.cs`-এ `Singleton` সার্ভিস (`INavigationService`, `IAppInfoService`, `MainViewModel`) এবং `Transient` পেজ ViewModels রেজিস্টার ও ইনজেক্ট করা।

## 7. xUnit (`2.9.3`)
- **কী:** .NET-এর জনপ্রিয় ও হালকা unit testing framework।
- **ভূমিকা:** `CampusMate.Tests`-এ ২৭টি test-এর মাধ্যমে Navigation, DI lifetimes, ViewLocator এবং `BaseViewModel` যাচাই করা।

## 8. NuGet & Git (`2.56.0`)
- **NuGet:** `Avalonia`, `CommunityToolkit.Mvvm` এবং DI packages ডাউনলোড করে `~/.nuget/packages`-এ রাখে।
- **Git:** প্রতিটি Phase-এর কাজ checkpoint হিসেবে commit করে রাখে (`bin/` ও `obj/` `.gitignore` দিয়ে বাদ রেখে)।

## 9. Future SQLite + EF Core 10 Integration (Planned)
- **কী:** Serverless এক-ফাইলের লোকাল রিলেশনাল ডাটাবেস (**SQLite**) + C# ORM (**Entity Framework Core 10**)।
- **ভূমিকা:** **Phase 01 ও Phase 02-তে এখনো যুক্ত করা হয়নি।** পরবর্তী ডাটাবেস Phase-এ `Data/` ও `Services/`-এর মাধ্যমে যুক্ত হবে।
