# Contributing to CampusMate

Thank you for your interest in contributing to **CampusMate — Student Life Manager**!

## Development Prerequisites

- [.NET 10.0 SDK (LTS)](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- **macOS (`osx-arm64`)** for packaging `.app` / `.dmg` bundles via `./scripts/package-macos.sh`, or **Windows 10/11 (`win-x64`)** with PowerShell + Inno Setup 6 for `-setup.exe` / `.zip` via `./scripts/package-windows.ps1` (core builds & headless Skia tests run cross-platform across CI runners)

---

## Local Setup & Workflow

```bash
git clone https://github.com/ta-syn/CampusMate.git
cd CampusMate

dotnet restore CampusMate.sln
dotnet build CampusMate.sln --no-restore
dotnet test CampusMate.sln --no-build
```

Run the desktop application locally:

```bash
dotnet run --project CampusMate/CampusMate.csproj
```

---

## Engineering & Pull Request Standards

All pull requests and commits must keep the codebase clean and pass CI:

1. **Strict 4-Layer MVVM Separation:** Keep views (`.axaml` / `.axaml.cs`) free of SQLite queries or domain math; place business calculations inside `Services/` static helpers (`AttendanceCalculator`, `AcademicDeadlinesCalculator`, `ProductivityCalculator`).
2. **Code Formatting & Null Safety:** Preserve `<Nullable>enable</Nullable>` with **0 warnings** and run:
   ```bash
   dotnet format CampusMate.sln
   dotnet format CampusMate.sln --verify-no-changes
   ```
3. **Database Safety:**
   - Never call `EnsureDeleted()` in application code. Schema changes must use additive EF Core migrations inside `CampusMate/Data/Migrations/`.
   - Never hardcode paths to `~/Library/Application Support/CampusMate/campusmate.db` or `%LocalAppData%\CampusMate\campusmate.db` inside tests — use isolated temp GUID files inside `Path.GetTempPath()` and clean up in `Dispose()`.
4. **Accessibility:** Every `<Button>` in `.axaml` must expose readable text or `AutomationProperties.Name`, and color statuses should pair with icon/dot/text semantics across both Obsidian Light and Obsidian Dark themes.
5. **Testing:** Add focused unit, integration, or `Avalonia.Headless.XUnit` tests inside `CampusMate.Tests/` and verify `dotnet test CampusMate.sln --no-build` passes cleanly.
6. **Documentation Sync:** Update relevant guides under `docs/` if user-facing behavior or schemas change, and verify zero broken Markdown links.
