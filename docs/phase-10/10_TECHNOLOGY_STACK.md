# 10 — Technology Stack & Rationale (CampusMate v1.0.0)

> **English + বাংলা প্রযুক্তি নির্বাচন গাইড**  
> Every framework and NuGet package inside **CampusMate `v1.0.0`** was verified cleanly for `.NET 10.0 LTS` compatibility, offline execution, and `0` known vulnerabilities.

| Layer | Technology & Verified Version | Why Selected (ইংরেজি ও বাংলা কারণ) |
|---|---|---|
| **Language** | C# (`net10.0`, `<Nullable>enable</Nullable>`) | Compile-time type & null safety catch null bugs before runtime; clean async syntax (কম্পাইলের সময়ই নাল বাগ ধরে ফেলে) |
| **Runtime / SDK** | `.NET 10.0` LTS (SDK `10.0.404`, Runtime `10.0.15`) | Long-Term Support through Nov 2028 (unlike `.NET 8` reaching EOL Nov 2026); native Apple Silicon `arm64` speed |
| **Desktop UI** | Avalonia UI `12.2.0` (`Desktop`, `Fluent2`, `Fonts.Inter`) | Cross-platform desktop UI running natively on macOS where WPF/WinForms only work on Windows; styled via Obsidian `ThemeDictionaries` (`ObsidianLight` / `ObsidianDark`) & `Fluent2` overrides |
| **UI Markup** | Avalonia XAML (`.axaml`, `x:DataType` bindings) | Declarative layout + compiled bindings catch broken ViewModel property names at build time |
| **MVVM Toolkit** | `CommunityToolkit.Mvvm` `8.4.2` | Official lightweight Microsoft toolkit (`ObservableObject`, `RelayCommand`, `AsyncRelayCommand`) without ReactiveUI learning curve |
| **DI Container** | `Microsoft.Extensions.DependencyInjection` `10.0.15` | Clean constructor injection matching ASP.NET/.NET industry norms and allowing instant DB path swapping in tests |
| **ORM & Migrations** | EF Core `10.0.15` (`Sqlite` + `Design`) | Strongly-typed LINQ queries + non-destructive Code-First migrations (`InitialCreate`, `AddNotePinning`, `AddStudentAuthentication`, `AddStudentAvatar`) |
| **Local Database & Prefs** | SQLite (`WAL` + `ForeignKeys=True`) + JSON prefs | Serverless single `.db` + salted `PBKDF2-SHA256` local auth + offline `AvatarData BLOB` + `.prefs.json` theme persistence |
| **Automated Testing** | `xunit.v3` `3.2.2` + `Avalonia.Headless.XUnit` `12.2.0` + `coverlet.collector` `6.0.4` | Isolates auth/Change-Password/Backup-Restore/prefs, platform-aware GitHub release update checking (`StubHttpMessageHandler`) + DI resolution, device avatar upload, `Cmd+K`/`Ctrl+K` Global Search, Study Planner keyboard strip, calculators, temp SQLite DBs, E2E container restarts, GC `WeakReference` checks, hover contrast, `FeedbackBanner` auto-dismiss & `28` Skia PNG captures (`108` passing tests) |
| **Multi-OS Packaging** | `dotnet publish -r osx-arm64` (`codesign`, `hdiutil`) + `dotnet publish -r win-x64` (Inno Setup `ISCC.exe`) | Compiles standalone single-file macOS (`.app`/`.zip`/`.dmg`) & Windows (`CampusMate.exe`/`.zip`/`-setup.exe`) installers requiring zero `.NET` setup |

---

## Why These Rejected Alternatives Were Not Used (বিকল্প বাদ দেওয়ার কারণ)

1. **Why NOT WPF or WinForms?**  
   - *English:* WPF and Windows Forms rely on Windows-only Win32/DirectX APIs and cannot build natively for Apple Silicon Macs.  
   - *বাংলা:* WPF বা WinForms কেবল Windows-এ চলে; macOS-এ নেটিভভাবে চলে না বলে Avalonia বেছে নেওয়া হয়েছে।
2. **Why NOT EF Core `InMemoryDatabase` for integration tests?**  
   - *English:* In-memory EF fakes ignore SQLite `ForeignKeys=True` (`Restrict`/`SetNull`), `CHECK` constraints, `UNIQUE` indexes, and `LIKE` wildcards.  
   - *বাংলা:* `InMemory` ডাটাবেস SQLite-এর আসল Foreign Key বা Constraint এরর ধরতে পারে না, তাই টেস্টের জন্য আলাদা টেম্পোরারি আসল SQLite ফাইল ব্যবহার করা হয়েছে।
3. **Why NOT SQL Server / MySQL / Cloud DB?**  
   - *English:* Installing external database servers violates CampusMate's offline-first zero-setup goal for single students.  
   - *বাংলা:* প্রতিটি শিক্ষার্থীর ল্যাপটপে আলাদা সার্ভার ইনস্টল না করে একটি হালকা SQLite ফাইল দিয়েই সব অফলাইনে চালানো সম্ভব।
