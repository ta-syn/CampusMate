# Technology Stack — CampusMate

এই গাইডে **CampusMate** প্রজেক্টে ব্যবহৃত প্রতিটি প্রযুক্তি কী, কেন সেটি বেছে নেওয়া হয়েছে, এবং আমাদের অ্যাপে সেটির ভূমিকা কী তা সহজ **English + বাংলা**-তে বোঝানো হয়েছে।

---

## Stack Summary (Final `v1.0.0` Release Verified)

| Layer | Technology | Verified Version | Status |
|---|---|---|---|
| Programming Language | C# (`Nullable` enabled) | .NET 10 SDK (`10.0.404`) | Active |
| Application Platform | .NET 10 LTS | SDK `10.0.404` / Runtime `10.0.15` | Active (`v1.0.0`) |
| Desktop UI Framework | Avalonia UI (`Desktop`, `Fluent2`, `Fonts.Inter`) | `12.2.0` | Active |
| UI Markup Language | Avalonia XAML (`.axaml`) | `12.2.0` | Active |
| Architecture Pattern | MVVM (`CommunityToolkit.Mvvm`) | `8.4.2` | Active |
| Dependency Injection | `Microsoft.Extensions.DependencyInjection` | `10.0.15` | Active |
| ORM & Migrations | EF Core (`Sqlite`, `Design`, `dotnet-ef`) | `10.0.15` | Active (`4` migrations) |
| Local Database | SQLite (macOS system `sqlite3` `3.54.0`, WAL mode) + `PBKDF2-SHA256` Auth | `3.54.0` | Active |
| Testing | `xunit.v3` + `Avalonia.Headless.XUnit` | `3.2.2` / `12.2.0` | Active (`108` tests across `19` suites) |
| Packaging & Signing | macOS (`osx-arm64` `.app`/`.dmg`, `codesign`) & Windows (`win-x64` `.zip` + Inno Setup `-setup.exe`) | Dual-OS CI (`macos-latest` + `windows-latest`) | Active |
| Package Manager | NuGet (integrated into `dotnet`) | Built-in | Active |
| Version Control | Git | `2.56.0` | Active |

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
- **ভূমিকা:** `MainWindow.axaml`, ১০টি পেজ ভিউ (`DashboardView.axaml`–`SettingsView.axaml`), এবং `AppStyles.axaml`-এ UI ডিজাইন করা।

## 5. MVVM (`CommunityToolkit.Mvvm` `8.4.2`)
- **কী:** Microsoft-এর অফিশিয়াল lightweight MVVM library (`ObservableObject`, `RelayCommand`)।
- **কেন বেছে নেওয়া হয়েছে:** ReactiveUI-এর মতো ভারী না হয়ে একদম সহজ C#-এ `INotifyPropertyChanged` ও `ICommand` শেখা ও ব্যবহার করা যায়।

## 6. Dependency Injection (`Microsoft.Extensions.DependencyInjection` `10.0.15`)
- **কী:** Official .NET DI container।
- **ভূমিকা:** `ServiceRegistration.cs`-এ `Singleton` সার্ভিস (`INavigationService`, `IAppInfoService`, `MainViewModel`) এবং `Transient` পেজ ViewModels রেজিস্টার ও ইনজেক্ট করা।

## 7. xUnit v3 (`3.2.2`) & Avalonia Headless Testing (`12.2.0`)
- **কী:** আধুনিক .NET unit testing, Skia headless UI rendering এবং SQLite persistence testing framework।
- **ভূমিকা:** `CampusMate.Tests`-এ মোট **১০৮টি টেস্ট**-এর মাধ্যমে Offline PBKDF2 Auth & Change Password, WAL-safe SQLite Backup & Verified Restore (`DatabaseBackupService`), Hardened Anti-Dummy Validation, Platform-Aware In-App GitHub Release Update Checker & DI resolution (`AppUpdateTests`), Cross-Module `Cmd+K`/`Ctrl+K` Global Search (`GlobalSearchTests`), Study Planner Keyboard Strip & `2s` Async Splash Startup (`HeadlessUiRenderTests`), Persistent Theme & Update Preferences, Navigation, DI lifetimes, `ViewLocator`, UI screenshots, isolated SQLite persistence, CRUD, E2E restart, Unicode/Bengali, memory/GC cleanup, এবং 1,095-row performance যাচাই করা (প্যাকেজ vulnerability scan: `0` vulnerable packages)।

## 8. NuGet & Git (`2.56.0`)
- **NuGet:** `Avalonia`, `CommunityToolkit.Mvvm`, `Microsoft.EntityFrameworkCore.Sqlite` (`10.0.15`) ও DI packages ডাউনলোড করে `~/.nuget/packages`-এ রাখে।
- **Git:** প্রতিটি Phase-এর কাজ checkpoint হিসেবে commit করে রাখে (`bin/`, `obj/` ও লোকাল `.db` ফাইল আলাদা রেখে)।

## 9. SQLite + EF Core 10 Integration (Phase 04 Active)
- **কী:** Serverless এক-ফাইলের লোকাল রিলেশনাল ডাটাবেস (**SQLite**, WAL মোড ও `ForeignKeys=True`) + C# ORM (`Microsoft.EntityFrameworkCore.Sqlite` `10.0.15`)।
- **ভূমিকা:** Phase 04-এ ৮টি টেবিল, Fluent API configurations, `InitialCreate` migration, `DatabaseInitializer`, `DatabaseService`, ও `DatabaseErrorTranslator` যুক্ত করা হয়েছে (`~/Library/Application Support/CampusMate/campusmate.db`)। পরের Phase 05+-এ এই ভিত্তির ওপর মডিউলগুলোর পূর্ণ CRUD UI যুক্ত হবে।
