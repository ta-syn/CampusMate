# 10 — Technology Stack & Rationale (CampusMate `1105976`)

> **English + বাংলা প্রযুক্তি নির্বাচন গাইড (`Phases I–XII` Verified)**
> Every framework and NuGet package inside **CampusMate** is verified for `.NET 10.0 LTS`, live **SQLCipher AES-256 encryption**, and **`0` known transitive vulnerabilities**.

| Layer | Technology & Verified Version | Why Selected |
|---|---|---|
| **Language & Analyzers** | C# (`net10.0`, `<Nullable>enable</Nullable>`, `latest-recommended`, `Deterministic`) | Compile-time nullability, strict code analysis & reproducible builds (**0 warnings**) |
| **Runtime / SDK** | `.NET 10.0` LTS (`Directory.Build.props`) | Long-Term Support through Nov 2028; native `osx-arm64` & `win-x64` speed |
| **Desktop UI & Graphics** | `Avalonia` `12.2.0` (`Desktop`, `Fluent2`, `Fonts.Inter`) + `SkiaSharp` `3.119.4` | Cross-platform desktop UI, **10 calibrated ShareBox Light/Dark themes** (`Obsidian` default), native vector charts & bounded `SKCodec` decoding |
| **MVVM & Shared Base** | `CommunityToolkit.Mvvm` `8.4.2` + `WorkspacePageViewModelBase` | Clean observable commands, shared paging (`PagerBar`), filter coordination & dirty-form guards |
| **DI Container** | `Microsoft.Extensions.DependencyInjection` `10.0.15` | Clean constructor injection & isolated test temp DB substitution |
| **ORM & SQL Paging** | `Microsoft.EntityFrameworkCore.Sqlite.Core` `10.0.15` + `EF.CompileAsyncQuery` | Parameterized LINQ, `9` additive migrations, compiled queries & `SqliteQueryExtensions` paging |
| **Encrypted Engine & Crypto** | `SQLitePCLRaw.bundle_e_sqlcipher` `2.1.11` + `FileSecurityHelper` | Live **SQLCipher AES-256** + `.dbkey`, `v2$` `600k` PBKDF2-SHA256 + lockouts, AES-256-GCM `.cmvault` sync (`SyncId` + `SyncTombstone`) & `0600` ACLs |
| **Automated Testing** | `xunit.v3` `3.2.2` + `Avalonia.Headless.XUnit` `12.2.0` + `coverlet.collector` `6.0.4` | **`183 / 183` passing tests** (`30` test suites / `32` `.cs` files) + 10-theme Skia pixel verification |
| **Multi-OS Packaging** | `osx-arm64` (`codesign`, `hdiutil`) & `win-x64` (`package-windows.ps1`, Inno Setup `ISCC.exe`) | Self-contained macOS `.app`/`.zip`/`.dmg` & Windows `-setup.exe`/`.zip` with zero `.NET` runtime required |

---

## Why Alternatives Were Excluded

1. **WPF / WinForms:** Windows-only Win32 APIs cannot run natively on macOS.
2. **EF Core `InMemoryDatabase` in tests:** Ignores SQLCipher encryption, `ForeignKeys=True` (`Restrict`/`SetNull`), `12` `CHECK` constraints, `COLLATE NOCASE` indexes, and SQL `LIKE` escaping — DB-backed tests in the `183`-test suite use real isolated SQLCipher temp DBs under `Path.GetTempPath()`.
3. **Forced Cloud DB:** External cloud DB servers violate privacy-first offline ownership; instead, P2P E2EE **`.cmvault` Merge Sync** provides user-controlled cross-device portability.
