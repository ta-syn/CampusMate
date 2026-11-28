# 10 — Build, Test & Run Guide (CampusMate v1.0.0)

Exact commands verified on macOS Apple Silicon (`osx-arm64`) with `.NET 10.0.404` SDK.

---

## 1. Development Commands (Source Repository)

```bash
cd /Users/nishan/CampusMate

# 1. Restore NuGet packages
dotnet restore CampusMate.sln

# 2. Verify code formatting (must exit 0 cleanly)
dotnet format CampusMate.sln --verify-no-changes

# 3. Build Debug solution
dotnet build CampusMate.sln --no-restore

# 4. Run full automated & headless Skia test suite (68 passing tests)
dotnet test CampusMate.sln --no-build

# 5. Build Release binaries
dotnet build CampusMate.sln -c Release --no-restore --no-incremental

# 6. Check package security advisories
dotnet list CampusMate.sln package --vulnerable --include-transitive

# 7. Launch CampusMate desktop app directly from source
dotnet run --project CampusMate/CampusMate.csproj
```

---

## 2. Database & Migration Inspection Commands

```bash
# List applied & pending EF Core migrations
dotnet ef migrations list --project CampusMate/CampusMate.csproj --startup-project CampusMate/CampusMate.csproj

# Inspect real macOS SQLite schema & row counts safely (read-only)
sqlite3 "$HOME/Library/Application Support/CampusMate/campusmate.db" ".tables"
sqlite3 "$HOME/Library/Application Support/CampusMate/campusmate.db" "SELECT * FROM __EFMigrationsHistory;"
```

---

## 3. Standalone macOS Release Packaging Command

```bash
# Builds self-contained osx-arm64 release + CampusMate.app + ZIP + DMG into releases/
./scripts/package-macos.sh
```
