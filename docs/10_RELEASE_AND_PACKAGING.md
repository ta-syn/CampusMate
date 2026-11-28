# 10 — Release & macOS Packaging Report (v1.0.0)

Documents how CampusMate `v1.0.0` is compiled, configured, packaged, signed locally, and verified for **macOS Apple Silicon (`osx-arm64`)**.

---

## 1. Deployment Mode Decision: Self-Contained Single-File (`osx-arm64`)

| Deployment Option | Pros | Cons | Chosen? |
|---|---|---|---|
| **Framework-Dependent** | Tiny output (~few MB) | Fails immediately if evaluator's Mac lacks `.NET 10.0 Desktop Runtime` | No |
| **Self-Contained Multi-File** | Bundles `.NET 10` runtime | Loose `.dll`s inside `Contents/MacOS/` fail strict Apple `codesign --verify --deep --strict` (`BUG-12`) | No |
| **Self-Contained Single-File** | Zero `.NET` prerequisite on target Mac + single native Mach-O binary inside `Contents/MacOS/` + passes `codesign --verify --deep --strict` cleanly | `115 MB` `.app` disk size (`44 MB` zipped, `50 MB` `.dmg`) | **Yes (Selected)** |

---

## 2. Verified Release Packaging Pipeline ([package-macos.sh](../scripts/package-macos.sh))

1. Executes `dotnet publish CampusMate/CampusMate.csproj -c Release -r osx-arm64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false -o releases/publish-osx-arm64`.
2. Strips any debug symbols or stray `.db` files defensively (`find ... -name "*.pdb" -o -name "*.db*" -delete`).
3. Assembles standard macOS bundle `releases/CampusMate.app`:
   - `Contents/MacOS/CampusMate` (`Mach-O 64-bit executable arm64`, `chmod +x`)
   - `Contents/Resources/CampusMate.icns` (branded Indigo graduation cap icon built via `sips` + `iconutil`)
   - `Contents/Info.plist` (`com.campusmate.desktop`, `v1.0.0`, `NSHighResolutionCapable = true`, `LSMinimumSystemVersion = 12.0`)
4. Applies local **ad-hoc** signature (`codesign --force --deep --sign -`), verified cleanly (`codesign --verify --deep --strict --verbose=2` -> **`valid on disk ; satisfies its Designated Requirement`**).
5. Produces portable deliverables inside `releases/` (excluded cleanly from Git via `.gitignore`):
   - `releases/CampusMate.app` (**115 MB** bundle on disk)
   - `releases/CampusMate-1.0.0-osx-arm64.zip` (**44 MB**, SHA-256 `0c3422b4bd0777bcbc2440df1da1029af0d1de9b6a611212790c62707fb19ba7`)
   - `releases/CampusMate-1.0.0-osx-arm64.dmg` (**50 MB**, verified via `hdiutil verify`, SHA-256 `dcc82cc9e8bc89690970ebd1b568f418659ac4e63122d7da7772dcce099621e1`)

---

## 3. Standalone Launch & Signing Limitations

- **Verified Standalone Execution (Isolated `$HOME` outside workspace):**
  - First launch: `0` stderr/stdout error bytes, created `campusmate.db` (`8` user tables + `2` migrations) cleanly.
  - Second launch (after seeding SQLite row): `0` error bytes, `0.76s` startup, all records preserved across restart.
- **Signing & Platform Boundaries (Honest Disclosure):**
  - **Not Apple Developer ID Signed / Not Notarized:** Signed with local ad-hoc identity (`-`) because no paid Apple Developer Program certificate exists. Distributing via AirDrop/internet triggers macOS Gatekeeper's unidentified developer prompt (`Right-click -> Open`).
  - **macOS Apple Silicon Only Verified:** Built and tested exclusively on macOS `27.2.1` (`arm64`). Windows `.exe` / Intel `osx-x64` packages were NOT built or verified on this host.
