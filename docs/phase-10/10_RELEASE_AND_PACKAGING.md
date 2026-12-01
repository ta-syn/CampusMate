# 10 — Release & Multi-Platform Packaging Guide (`macOS` & `Windows` — English + বাংলা)

> **English + বাংলা রিলিজ ইঞ্জিনিয়ারিং এবং macOS + Windows অ্যাপ প্যাকেজিং গাইড**
> Explains how **CampusMate** compiles into self-contained single-file bundles (**macOS Apple Silicon `osx-arm64` `.app`/`.zip`/`.dmg`** and **Windows `win-x64` `.zip` + Inno Setup `-setup.exe`**) with custom icons (`CampusMate.icns` + `campusmate.ico`) and unified `SHA256SUMS.txt` verification across GitHub Actions ([ci.yml](../../.github/workflows/ci.yml) & [release.yml](../../.github/workflows/release.yml)).

---

## 1. Deployment Mode: Self-Contained Single-File (`osx-arm64` & `win-x64`)

| Deployment Mode | Dependency & Result | Engineering Verdict |
|---|---|---|
| **Framework-Dependent** | Requires pre-installed `.NET 10` Runtime on user PC/Mac | Rejected — end users should double-click and run immediately |
| **Self-Contained Multi-File** | Scatters loose `.dll`/`.dylib` files inside `Contents/MacOS/` | Rejected (`BUG-12`) — breaks Apple strict `codesign` & clutters folders |
| **Self-Contained Single-File** | macOS `v1.2.0`: `123.1 MB` `.app` (`48.6 MB` `.dmg` / `48.3 MB` `.zip`); Windows `v1.2.0`: `114.3 MB` `CampusMate.exe` (`37.0 MB` `-setup.exe` / `49.7 MB` `.zip`) | **Selected (`osx-arm64` & `win-x64`)** — zero runtime prerequisites, `PublishSingleFile=true`, `IncludeNativeLibrariesForSelfExtract=true`, clean strict `codesign` |

---

## 2. Hardened Packaging Pipelines (`scripts/` — Verified on `1105976`)

1. **macOS Pipeline ([package-macos.sh](../../scripts/package-macos.sh)):**
   - Syntax verified cleanly (`bash -n scripts/package-macos.sh` -> exit `0`).
   - Publishes `Release` for `osx-arm64`, strips accidental debug symbols/DB artifacts, bundles `CampusMate.app` with `CampusMate.icns`, runs ad-hoc `codesign --force --deep --sign -`, validates `codesign --verify --deep --strict`, and creates versioned `.zip` + `.dmg`.
2. **Windows Pipeline ([package-windows.ps1](../../scripts/package-windows.ps1) & [installer-windows.iss](../../scripts/installer-windows.iss)):**
   - Publishes single-file `win-x64` `CampusMate.exe`, packages portable `.zip`, and compiles per-user Inno Setup 6 wizard (`-setup.exe` with `AppMutex`, `PrivilegesRequired=lowest`, MIT license screen, and clean `%LocalAppData%\Programs\CampusMate\` install path leaving `%LocalAppData%\CampusMate\` SQLCipher data untouched).
3. **GitHub Actions CI & Tag Release:**
   - Runs parallel `macos-latest` and `windows-latest` jobs (`176 / 176` tests on `main`), generates combined `SHA256SUMS.txt` verified in-app by `AppUpdateService`, and publishes all assets cleanly on tagged `v*` releases.

---

## 3. Honest Signing & Hardware Disclosure

- **macOS Gatekeeper:** Uses local ad-hoc signature (`codesign --sign -`); open-source users approve once via **`Done` -> System Settings -> Privacy & Security -> `Open Anyway`**.
- **Windows SmartScreen:** Unsigned open-source `.exe`/installer prompts SmartScreen **`More info -> Run anyway`** once on first launch; interactive mouse/toast verification on physical Windows 10/11 hardware remains a manual post-release check (Windows builds/tests pass on `windows-latest` CI).
