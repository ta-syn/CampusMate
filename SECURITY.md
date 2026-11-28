# Security Policy

## Supported Versions

| Version | Supported Status | Platform Verified |
|---|---|---|
| `1.0.x` | Supported | macOS Apple Silicon (`osx-arm64`) |

---

## Security Architecture Overview

**CampusMate** is an offline-first desktop application designed with privacy and defensive data handling built in:

- **Zero Network Exposure:** CampusMate opens zero external HTTP connections, background telemetry sockets, or third-party cloud sync APIs. All data remains local inside `~/Library/Application Support/CampusMate/campusmate.db`.
- **Password Storage:** Student passwords are hashed locally using `PBKDF2-SHA256` (`100,000` iterations, `16`-byte CSPRNG salt via `RandomNumberGenerator.GetBytes`) and verified in constant time using `CryptographicOperations.FixedTimeEquals`.
- **SQL Injection & Wildcard Safety:** All EF Core queries are parameterized, `FromSqlRaw` is avoided completely, and user search queries escape `\`, `%`, and `_` via `AcademicValidators.BuildContainsLikePattern`.
- **Media Upload Hardening:** Avatar image uploads enforce an `8 MB` file limit, decode and normalize via Skia, and persist downscaled (`<= 256px`) PNG bytes (`AvatarImageCodec`).
- **Backup & Restore Integrity Verification:** SQLite restores verify `"SQLite format 3\0"` header bytes, execute `PRAGMA quick_check` + table checks on an isolated copy, snapshot a rollback backup before replacing the active DB, re-run EF Core migrations, and lock the active workspace (`Logout()`).
- **Dependency Hygiene:** Regularly checked with `dotnet list CampusMate.sln package --vulnerable --include-transitive` (`0` known vulnerable packages in `v1.0.0`).

---

## Non-Scope Boundaries

- Student passwords are cryptographically hashed, while non-password academic tables inside `campusmate.db` rely on macOS per-user directory file permissions rather than full-disk SQLCipher encryption.
- macOS release builds currently use local ad-hoc code signing (`codesign --sign -`).

---

## Reporting a Vulnerability

If you discover a security flaw or data-integrity issue:

1. **Do not** disclose exploit details publicly in an open issue before triage.
2. Open a **GitHub Security Advisory** (`Security -> Advisories -> Report a vulnerability`) or contact the repository owner privately (`ta-syn`).
3. Include affected files, reproduction steps, and potential impact. Valid reports are reviewed promptly and patched cleanly with regression tests.
