# Security Policy

## Supported Versions

| Version | Supported Status | Platform Verified |
|---|---|---|
| `1.2.x` | Supported (Current) | macOS Apple Silicon (`osx-arm64`) & Windows (`win-x64`) |
| `1.1.x` | Previous Release (Upgrade via Settings) | macOS Apple Silicon (`osx-arm64`) |
| `1.0.x` | Legacy Release (Upgrade via Settings) | macOS Apple Silicon (`osx-arm64`) |

---

## Security Architecture Overview

**CampusMate** is an offline-first desktop application designed with privacy and defensive data handling built in:

- **Local-First Data & Strictly Scoped Release Check:** Student records never leave the user's device (`~/Library/Application Support/CampusMate/campusmate.db` on macOS; `%LocalAppData%\CampusMate\campusmate.db` on Windows) — zero telemetry, analytics, or cloud accounts exist. The only optional network request is an anonymous read-only HTTPS `GET` to `https://api.github.com/repos/ta-syn/CampusMate/releases/latest` (`8s` timeout, `512 KB` response cap, toggleable via `AutoCheckUpdates` in Settings). `AppUpdateService.IsTrustedGitHubReleaseUri` and `ExternalLauncherService` restrict clickable release/download URLs strictly to HTTPS endpoints under `github.com/ta-syn/CampusMate/releases`, and `AppUpdateService` automatically picks the matching installer for the user's OS (`.dmg` on macOS; `-setup.exe`/`.exe`/`.zip` on Windows).
- **Password Storage:** Student passwords are hashed locally using `PBKDF2-SHA256` (`100,000` iterations, `16`-byte CSPRNG salt via `RandomNumberGenerator.GetBytes`) and verified in constant time using `CryptographicOperations.FixedTimeEquals`.
- **SQL Injection & Wildcard Safety:** All EF Core queries are parameterized, `FromSqlRaw` is avoided completely, and user search queries escape `\`, `%`, and `_` via `AcademicValidators.BuildContainsLikePattern`.
- **Media Upload Hardening:** Avatar image uploads enforce an `8 MB` file limit, decode and normalize via Skia, and persist downscaled (`<= 256px`) PNG bytes (`AvatarImageCodec`).
- **Backup & Restore Integrity Verification:** SQLite restores verify `"SQLite format 3\0"` header bytes, execute `PRAGMA quick_check` + table checks on an isolated copy, snapshot a rollback backup before replacing the active DB, re-run EF Core migrations, and lock the active workspace (`Logout()`).
- **Dependency Hygiene:** Regularly checked with `dotnet list CampusMate.sln package --vulnerable --include-transitive` (`0` known vulnerable packages in `v1.2.0`).

---

## Non-Scope Boundaries

- Student passwords are cryptographically hashed, while non-password academic tables inside `campusmate.db` rely on operating-system per-user directory file permissions (macOS Application Support / Windows `%LocalAppData%`) rather than full-disk SQLCipher encryption.
- Open-source release binaries use unsigned/ad-hoc distribution: macOS `.app` builds use local ad-hoc signing (`codesign --sign -`), and Windows `.exe` binaries/installers do not carry a paid Authenticode EV certificate (so first launch prompts SmartScreen **More info -> Run anyway**).

---

## Reporting a Vulnerability

If you discover a security flaw or data-integrity issue:

1. **Do not** disclose exploit details publicly in an open issue before triage.
2. Open a **GitHub Security Advisory** (`Security -> Advisories -> Report a vulnerability`) or contact the repository owner privately (`ta-syn`).
3. Include affected files, reproduction steps, and potential impact. Valid reports are reviewed promptly and patched cleanly with regression tests.
