# 10 — Release & Multi-Platform Packaging Guide (`macOS` & `Windows` — English + বাংলা)

> **English + বাংলা রিলিজ ইঞ্জিনিয়ারিং এবং macOS + Windows অ্যাপ প্যাকেজিং রিপোর্ট**  
> Explains how **CampusMate** is compiled, branded with custom Apple/Windows icons (`CampusMate.icns` + `campusmate.ico`), packaged into self-contained **macOS Apple Silicon (`.app`, `.zip`, `.dmg`)** and **Windows (`win-x64` single-file `.zip` + Inno Setup `-setup.exe`)** installers, and verified across GitHub Actions `macos-latest` and `windows-latest`.  
> *(বাংলা সারসংক্ষেপ: macOS এবং Windows ব্যবহারকারীরা যাতে কোনো কোডিং বা .NET SDK ছাড়াই ডাবল-ক্লিক করে অ্যাপ চালাতে পারেন, সেজন্য কীভাবে সিঙ্গেল-ফাইল `CampusMate.app` / `.dmg` এবং `CampusMate.exe` / `-setup.exe` তৈরি এবং যাচাই করা হয় তার পূর্ণ বিবরণ।)*

---

## 1. Deployment Mode Selection: Self-Contained Single-File (`osx-arm64` & `win-x64`)

| Deployment Mode | Output Size & Dependency | Critical Engineering Finding (`BUG-12`) & Verdict |
|---|---|---|
| **Framework-Dependent** | Tiny (~few MB), **requires `.NET 10` pre-installed** | Rejected — fails immediately if the user's Mac or PC lacks `.NET 10` Runtime. |
| **Self-Contained Multi-File** | ~`116 MB`, scatters `100+` loose `.dll`/`.dylib` files | Rejected (`BUG-12`) — loose binaries inside `Contents/MacOS/` fail Apple `codesign --verify --strict` and clutter portable folders. |
| **Self-Contained Single-File** | macOS `123.1 MB` (`117.4 MiB`) `.app` (`48.6 MB` `.dmg` / `48.3 MB` `.zip`) · Windows `114.3 MB` `CampusMate.exe` (`37.0 MB` `-setup.exe` / `49.7 MB` `.zip` CI) | **Selected (`v1.2.0` across `osx-arm64` & `win-x64`)** — merges managed `.NET` assemblies & native libs into one executable (`PublishSingleFile=true`, `IncludeNativeLibrariesForSelfExtract=true`) with zero `.NET` runtime prerequisites! |

---

## 2. Step-by-Step Packaging Pipelines (`v1.2.0` Measured Outputs)

### A. macOS Pipeline ([package-macos.sh](../../scripts/package-macos.sh))
1. **Self-Contained Release Publish:** Extracts `<Version>` from `CampusMate.csproj` (`1.2.0`, or explicit CI tag), runs `dotnet publish -c Release -r osx-arm64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false`.
2. **Release Hygiene Guard:** Strips any accidental `*.pdb`, `*.db`, `*.db-wal`, `*.db-shm`.
3. **Standard macOS Bundle + Signing + `.zip`/`.dmg`:** Builds `CampusMate.app` (`Contents/MacOS/CampusMate`, `Contents/Resources/CampusMate.icns`, `Contents/Info.plist`), applies `codesign --force --deep --sign -`, and outputs `.zip` + `.dmg`:
   - **`releases/CampusMate.app`** (`123.1 MB` Finder / `117.4 MiB`, `123,129,643` bytes, `codesign --verify --deep --strict` `Exit 0`)
   - **`releases/CampusMate-1.2.0-osx-arm64.zip`** (`48.3 MB` Finder / `46.0 MiB`, `48,260,165` bytes, `unzip -tqq` clean, local `SHA-256: aa6ff2123d919c91a7d640a2ab5316d25a3ee2ca8e473fe34579fe976b5ba588`)
   - **`releases/CampusMate-1.2.0-osx-arm64.dmg`** (`48.6 MB` Finder / `46.4 MiB`, `48,620,544` bytes, `hdiutil verify` `VALID`, local `SHA-256: 78c996fa9d309be65d0f5d5daaa6167d44a9742a83eec21d74eaedc89a2c76ff`)

### B. Windows Pipeline ([package-windows.ps1](../../scripts/package-windows.ps1) & [installer-windows.iss](../../scripts/installer-windows.iss))
1. **Self-Contained `win-x64` Publish:** Runs `dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false` (`CampusMate.exe` = **`114.3 MB` / `109.0 MiB`**, `114,290,108` bytes, `Assets\campusmate.ico` & `app.manifest` PerMonitorV2 DPI; strips `libSkiaSharp.pdb`/`libHarfBuzzSharp.pdb` & any `.db*`).
2. **Portable ZIP:** Compresses `CampusMate.exe` into **`CampusMate-1.2.0-win-x64.zip`** (`49.7 MB` / `47.4 MiB`, `49,656,385` bytes published by Windows CI).
3. **Inno Setup 6 Wizard (`-setup.exe`):** Compiles `installer-windows.iss` via `ISCC.exe` into **`CampusMate-1.2.0-win-x64-setup.exe`** (**`37.0 MB` / `35.3 MiB`**, `36,986,071` bytes published by Windows CI; `PrivilegesRequired=lowest`, installs cleanly into `%LocalAppData%\Programs\CampusMate\`, Start Menu + optional Desktop icon, MIT license screen, Add/Remove Programs uninstaller, completely separate from `%LocalAppData%\CampusMate\campusmate.db`).
4. **Unified Multi-Platform GitHub Release (`.github/workflows/release.yml`):** Builds macOS (`build-macos` on `macos-latest`) and Windows (`build-windows` on `windows-latest`) in parallel, then publishes all 4 assets + combined `SHA256SUMS.txt` on every `v*` release tag.

---

## 3. Standalone Verification & Honest Signing Disclosure (নিরাপদ যাচাই ও সীমাবদ্ধতা)

- **macOS Clean Outside-Repo Verification (Launch 1 & Launch 2 on `v1.2.0`):** Verified `v1.2.0` `CampusMate.app` inside isolated `/private/tmp/cm_v120_verify_*/` (`LAUNCH1_RUNNING=1`, `LAUNCH1_LOG_BYTES=0`, `LAUNCH2_RUNNING=1`, `LAUNCH2_LOG_BYTES=0`, `ISO_MIGRATIONS=4`, `ISO_TABLES=11`, zero real DB leakage).
- **Windows Verification Status:** Compiled and packaged `v1.2.0` on GitHub Actions `windows-latest` (`build-test-windows` + `release.yml`), producing **`CampusMate-1.2.0-win-x64-setup.exe`** (`37.0 MB`) and **`CampusMate-1.2.0-win-x64.zip`** (`49.7 MB`, containing `114.3 MB` `CampusMate.exe`); interactive live mouse click-through on a physical Windows desktop relies on running these published artifacts on Windows.
- **Honest Signing Disclosure:**
  - **macOS:** Local ad-hoc signature (`codesign --sign -`), requiring **`Done` -> System Settings -> Privacy & Security -> `Open Anyway`** once on macOS 15+.
  - **Windows:** Unsigned open-source `.exe`/installer (no paid Authenticode certificate), requiring SmartScreen **`More info -> Run anyway`** once on first launch.
