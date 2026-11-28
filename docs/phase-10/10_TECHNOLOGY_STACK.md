# 10 — Technology Stack & Rationale (CampusMate v1.0.0)

Every technology choice in CampusMate balances industry relevance, macOS Apple Silicon compatibility, long-term support, and beginner clarity.

| Layer | Technology & Verified Version | Why Chosen for CampusMate |
|---|---|---|
| **Language** | C# (`net10.0`, `<Nullable>enable</Nullable>`) | Strong compile-time null-safety, clean OOP & async/await syntax, seamless EF Core integration |
| **Runtime / SDK** | `.NET 10.0` LTS (SDK `10.0.404`, Runtime `10.0.15`) | Active Long-Term Support through November 2028; native Apple Silicon (`osx-arm64`) compilation & runtime |
| **Desktop UI** | Avalonia UI `12.2.0` (`Desktop`, `Fluent2`, `Fonts.Inter`) | Cross-platform desktop rendering (runs natively on macOS where WPF/WinForms cannot) with live Light/Dark theming |
| **UI Markup** | Avalonia XAML (`.axaml`, `x:DataType` compiled bindings) | Clean declarative layout + compile-time binding checks catching property typos at build time |
| **MVVM Toolkit** | `CommunityToolkit.Mvvm` `8.4.2` | Lightweight `ObservableObject` & `RelayCommand`/`AsyncRelayCommand` without heavy framework lock-in |
| **DI Container** | `Microsoft.Extensions.DependencyInjection` `10.0.15` | Official .NET standard constructor injection across production startup and isolated test fixtures |
| **ORM & Schema** | Entity Framework Core `10.0.15` + `Microsoft.EntityFrameworkCore.Sqlite` | Code-First Fluent API configurations, additive migrations (`InitialCreate`, `AddNotePinning`), typed LINQ queries |
| **Local Database** | SQLite (macOS system/embedded `e_sqlite3`, `WAL` mode, `ForeignKeys=True`) | Serverless zero-config single-file relational DB ideal for offline personal student data |
| **Automated Tests** | `xunit.v3` `3.2.2`, `xunit.runner.visualstudio` `3.1.4`, `Avalonia.Headless.XUnit` `12.2.0` | Unit calculators, real temporary SQLite integration, E2E restart, memory/GC `WeakReference`, and Skia PNG visual captures |
| **macOS Packaging** | `dotnet publish -r osx-arm64 --self-contained true`, `sips`, `iconutil`, `codesign`, `ditto`, `hdiutil` | Produces standalone `.app` bundle + `.zip` + `.dmg` requiring zero pre-installed `.NET` runtime on user Macs |
