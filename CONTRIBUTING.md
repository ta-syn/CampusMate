# Contributing to CampusMate

Thank you for contributing to **CampusMate — Student Life Manager**!

## Development Prerequisites

- [.NET 10.0 SDK (LTS)](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- **macOS (`osx-arm64`)** for `.app` / `.dmg` / `.zip` packaging via `./scripts/package-macos.sh`, or **Windows 10/11 (`win-x64`)** with PowerShell + Inno Setup 6 (`ISCC.exe`) for `-setup.exe` / `.zip` via `./scripts/package-windows.ps1` (core compilation & headless Skia UI tests run cross-platform in CI).

---

## Local Setup & Verification Workflow

```bash
git clone https://github.com/ta-syn/CampusMate.git
cd CampusMate

dotnet restore CampusMate.sln
dotnet format CampusMate.sln --verify-no-changes
dotnet build CampusMate.sln -c Debug --no-restore
dotnet build CampusMate.sln -c Release --no-restore --no-incremental
dotnet test CampusMate.sln -c Debug --no-build
dotnet list CampusMate.sln package --vulnerable --include-transitive
```

Launch the desktop application locally:

```bash
dotnet run --project CampusMate/CampusMate.csproj
```

---

## Engineering & Pull Request Standards

All commits and pull requests must keep the codebase clean and pass CI:

1. **Strict 4-Layer MVVM Separation & Shared Base Classes:** Keep `.axaml` / `.axaml.cs` free of SQLite queries or business logic. Reuse `WorkspacePageViewModelBase`, `FilterableQueryCoordinator`, `TryLeavePage` dirty-form navigation guards, and static domain calculators under `CampusMate/Services/`.
2. **Code Formatting, Nullability & Analyzers:** [Directory.Build.props](Directory.Build.props) enforces `<EnableNETAnalyzers>true</EnableNETAnalyzers>`, `<AnalysisLevel>latest-recommended</AnalysisLevel>`, and `<Deterministic>true</Deterministic>` alongside `<Nullable>enable</Nullable>`. Both `Debug` and `Release` builds must stay at **`0` warnings / `0` errors** and pass:
   ```bash
   dotnet format CampusMate.sln
   dotnet format CampusMate.sln --verify-no-changes
   ```
3. **Database, SQLCipher & Sync Integrity:**
   - Never call `EnsureDeleted()` in runtime code; all schema changes must use additive EF Core migrations in `CampusMate/Data/Migrations/` paired with `EntityTypeConfiguration<T>` classes.
   - Wrap DB access through `DatabaseErrorTranslator.ExecuteAsync`, support cooperative `CancellationToken`, use `SqliteQueryExtensions` (`ExecutePagedAsync` / `SlicePaged`) + `<components:PagerBar />` for list pagination, preserve `Guid SyncId` + `SyncTombstoneHelper` hooks on synced entities, and apply `FileSecurityHelper` (`0600`) to any sensitive file written on disk.
   - Never touch real user AppData databases (`~/Library/Application Support/CampusMate/` or `%LocalAppData%\CampusMate\`) in tests — use isolated GUID temp paths inside `Path.GetTempPath()` and dispose cleanly.
4. **Accessibility & Multi-Theme Contrast:** Every `<Button>` across `CampusMate/` must expose visible text or `AutomationProperties.Name`, preserve logical `TabIndex` / `Escape` modal semantics, use semantic `{DynamicResource}` tokens cleanly, and pass contrast verification across **all `10` ShareBox color themes** (`Royal Indigo`, `Emerald Luxe`, `Ocean Blue`, `Rose Quartz`, `Midnight Purple`, `Obsidian` default, `Sunset Glow`, `Arctic Teal`, `Champagne`, `Midnight Ocean`) in Light, Dark, and **Glassmorphism** modes (`ModalSurfaceBrush` readability floor included).
5. **Testing:** Add isolated unit, SQLCipher, sync, Glassmorphism, or `Avalonia.Headless.XUnit` tests in `CampusMate.Tests/` and confirm all **`198 / 198`** tests pass (`0` failed, `0` skipped).
6. **Documentation Sync:** Keep `README.md`, `SECURITY.md`, and relevant guides in `docs/` (`135` `.md` files repo-wide) updated with zero broken relative Markdown links or unclosed code fences.
