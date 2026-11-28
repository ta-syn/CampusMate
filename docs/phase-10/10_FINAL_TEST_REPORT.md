# 10 — Final Build, Testing & Verification Report (v1.0.0)

Records **actual observed results** across Debug, Release, Automated Testing, Database Verification, Headless UI Rendering, and Standalone Packaged `.app` Execution.

---

## 1. Automated Build, Format, Test & Dependency Audit Results

| Verification Check | Exact Command | Observed Result |
|---|---|---|
| **NuGet Restore** | `dotnet restore CampusMate.sln` | Clean (`All projects up-to-date`) |
| **Formatting Check** | `dotnet format CampusMate.sln --verify-no-changes` | **Exit `0` (`CLEAN`)** |
| **Debug Build** | `dotnet build CampusMate.sln --no-restore` | **Succeeded (`0 Warning(s), 0 Error(s)`)** |
| **Automated Suite (`xunit.v3` + Skia)** | `dotnet test CampusMate.sln --no-build` | **`Passed: 68, Failed: 0, Skipped: 0, Total: 68`** |
| **Release Build** | `dotnet build CampusMate.sln -c Release --no-restore --no-incremental` | **Succeeded (`0 Warning(s), 0 Error(s)`)** |
| **NuGet Vulnerability Scan** | `dotnet list CampusMate.sln package --vulnerable --include-transitive` | **`0` vulnerable packages** in both `CampusMate` & `CampusMate.Tests` |

---

## 2. Packaged `.app` Bundle & SQLite Restart Persistence Results

Executed against a copied `CampusMate.app` inside an isolated `/private/tmp/cm_release_verify2/` folder with sandboxed `HOME` (leaving real user AppData untouched at `0` rows):

- **Executable Architecture:** `Mach-O 64-bit executable arm64` (`115 MB` `.app` bundle, single-file binary inside `Contents/MacOS/CampusMate`).
- **Signature Verification (`codesign --verify --deep --strict --verbose=2`):** Exit `0` (`valid on disk ; satisfies its Designated Requirement` via local ad-hoc signature).
- **Bundle Cleanliness:** `LEAKED_DB_OR_PDB: []` (`0` `.db`/`.pdb` artifacts inside `CampusMate.app`).
- **Archives Verified:**
  - `CampusMate-1.0.0-osx-arm64.zip`: **`44 MB`**, `unzip -tqq` clean (`SHA-256: 0c3422b4bd0777bcbc2440df1da1029af0d1de9b6a611212790c62707fb19ba7`).
  - `CampusMate-1.0.0-osx-arm64.dmg`: **`50 MB`**, `hdiutil verify` VALID (`SHA-256: dcc82cc9e8bc89690970ebd1b568f418659ac4e63122d7da7772dcce099621e1`).
- **Launch 1 (First Startup — Empty AppData):** `LOG1_BYTES: 0`, `5.12 s`, created `campusmate.db`, initialized all `8` tables, and applied both migrations (`20261128153532_InitialCreate`, `20261128164359_AddNotePinning`).
- **Launch 2 (Reopen Populated Database):** `LOG2_BYTES: 0`, `0.76 s`, preserved inserted `Students` and `Courses` records across restart.

---

## 3. Honest Verification Separation Matrix

- **Implemented & Build Verified:** All 10 UI modules, SQLite schema (`8` tables, `2` migrations), Light/Dark dynamic theme engine, custom icons, `v1.0.0` metadata, `BUG-01`–`BUG-12` fixes.
- **Unit & Integration Verified:** All pure domain calculators, shared validators, SQLite constraints, FKs (`Restrict`/`SetNull`), rollback, ViewModel workflows, GC `WeakReference` memory cleanup, Bengali text & `1,095`-row performance (`68/68` green).
- **GUI Verified (Automated Skia + Binary Launch):** `25` freshly regenerated PNG screenshots (`11` routes/forms across Light & Dark themes), `920 × 600` minimum resize, `110 / 110` accessible AXAML buttons, and standalone `.app` Launch 1/Launch 2 with `LOG_BYTES=0`.
- **Not Verified (Manual Interactive):** Human mouse/keyboard click-through inside live macOS desktop window, live `Cmd+Q` -> relaunch walkthrough, macOS **VoiceOver** live narration, and Windows/Intel builds (untested on Apple Silicon host).
