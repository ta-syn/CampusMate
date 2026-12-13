# Technology Stack — CampusMate (`v1.5.0`)

এই গাইডে **CampusMate** প্রজেক্টে ব্যবহৃত প্রতিটি প্রযুক্তি কী, কেন সেটি বেছে নেওয়া হয়েছে, এবং আমাদের অ্যাপে সেটির ভূমিকা কী তা সহজ **English + বাংলা**-তে বোঝানো হয়েছে।

---

## Stack Summary (Verified on `main` — `v1.5.0`)

| Layer | Technology | Verified Version | Status |
|---|---|---|---|
| Programming Language | C# (`Nullable` enabled, `latest-recommended` analyzers) | .NET 10 LTS (`Directory.Build.props`) | Active (`0` warnings) |
| Application Platform | .NET 10 LTS (`<Deterministic>true</Deterministic>`) | `net10.0` | Active (`v1.5.0`) |
| Desktop UI Framework | Avalonia UI (`Desktop`, `Fluent2`, `Fonts.Inter`) + `SkiaSharp` | `12.2.0` / `3.119.4` | Active |
| UI Markup Language | Avalonia XAML (`.axaml`) + compiled `x:DataType` | `55` `.axaml` files | Active |
| Architecture Pattern | MVVM (`CommunityToolkit.Mvvm`) + `WorkspacePageViewModelBase` | `8.4.2` | Active |
| Dependency Injection | `Microsoft.Extensions.DependencyInjection` | `10.0.15` | Active |
| ORM & Migrations | EF Core (`Sqlite.Core`, `Design`) + `CampusMateCompiledQueries` | `10.0.15` | Active (`10` additive migrations + snapshot) |
| Encrypted Database | **SQLCipher AES-256** (`SQLitePCLRaw.bundle_e_sqlcipher`) + WAL + `.dbkey` | `2.1.11` | Active (`10` relational tables) |
| Security & Sync | `PBKDF2-SHA256` (`v2$` `600k` iter), `AES-256-GCM` `.cmvault` sync + `SyncTombstone`, `0600` ACLs | Native `.NET 10` Crypto | Active |
| Testing | `xunit.v3` + `Avalonia.Headless.XUnit` | `3.2.2` / `12.2.0` | Active (**`198 / 198` passing tests** across `31` suites) |
| Packaging & CI | macOS (`osx-arm64` `.app`/`.dmg`/`.zip`, `codesign`) & Windows (`win-x64` `.zip` + Inno Setup `-setup.exe`) | Dual-OS GitHub Actions | Active |
| Dependency Security | NuGet Transitive Vulnerability Audit | `0` vulnerable packages | Verified |

---

## 1. C# & Static Analyzers
- **কী:** Microsoft-এর modern strongly-typed language, সাথে [Directory.Build.props](../../Directory.Build.props)-এ `<EnableNETAnalyzers>true</EnableNETAnalyzers>`, `<AnalysisLevel>latest-recommended</AnalysisLevel>`, `<Deterministic>true</Deterministic>` এবং `<Nullable>enable</Nullable>`।
- **কেন ও ভূমিকা:** Compile time-এই nullability, dead code এবং resource leak ধরে ফেলা হয় (`Debug` ও `Release` দুই বিল্ডেই `0` warnings)।

## 2. .NET (`10.0` LTS) & Avalonia UI (`12.2.0`) + `SkiaSharp` (`3.119.4`)
- Cross-platform native Apple Silicon (`osx-arm64`) এবং Windows (`win-x64`) ডেস্কটপ UI, কাস্টম ভেক্টর চার্ট, Monthly Calendar Grid, এবং `SKCodec` decompression-bomb guard-সহ প্রোফাইল ছবি ডিকোডিং।

## 3. MVVM (`CommunityToolkit.Mvvm` `8.4.2`) & Shared Base Layers
- `WorkspacePageViewModelBase`, `FilterableQueryCoordinator`, `TryLeavePage` dirty-edit guards, এবং Singleton/Transient DI lifetimes (`Microsoft.Extensions.DependencyInjection` `10.0.15`)।

## 4. EF Core 10 + Live SQLCipher (`SQLitePCLRaw.bundle_e_sqlcipher` `2.1.11`)
- Serverless এনক্রিপ্টেড রিলেশনাল ডাটাবেস: `Microsoft.EntityFrameworkCore.Sqlite.Core` (`10.0.15`) + `Microsoft.Data.Sqlite.Core` (`10.0.15`) + **SQLCipher (`2.1.11`)**, `SqliteHardeningInterceptor` (`foreign_keys`, `busy_timeout`, `synchronous`, `temp_store`, `secure_delete`), **১০টি টেবিল**, **১০টি মাইগ্রেশন**, `১২টি` `CHECK` constraint, `EF.CompileAsyncQuery`, ও `<components:PagerBar />` SQL paging।

## 5. xUnit v3 (`3.2.2`) & Avalonia Headless Testing (`12.2.0`)
- **`CampusMate.Tests/`** (`33` `.cs` ফাইল, `31` টেস্ট স্যুইট, **`198 / 198` পাসিং টেস্ট**): **10-Theme CampusMate System** (`Royal Indigo`–`Midnight Ocean`, `Obsidian` default, Light & Dark Skia pixel checks) + **Glassmorphism Studio Suite** (`GlassThemeSystemTests`: translucent alphas, `ModalSurfaceBrush` floor, custom photo codec guard, `PaletteSignature`, Skia pixel diffs), `KeepMeSignedIn`, `v2$` `600k` PBKDF2 + Recovery Key lockout, live SQLCipher + lossless upgrade, `.cmvault` AES-256-GCM bi-directional merge sync (`SyncId` + `SyncTombstone`), SQL `PagerBar` paging, Semester/GPA/Skip-math/Pomodoro/Risk Radar/Copilot, Global Search/Command Palette (`Cmd+K` / `>`), Skia headless UI rendering (`38` PNGs), GC leak proof, এবং zero-PII diagnostics।
