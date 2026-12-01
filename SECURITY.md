# Security Policy

## Supported Versions

| Version | Supported Status | Platform Verified |
|---|---|---|
| `1.2.x` (`main` `1105976`) | Supported (Current — Phases I–XII Hardened) | macOS Apple Silicon (`osx-arm64`) & Windows (`win-x64`) |
| `1.1.x` | Legacy Release (Upgrade via Settings) | macOS Apple Silicon (`osx-arm64`) |
| `1.0.x` | Legacy Release (Upgrade via Settings) | macOS Apple Silicon (`osx-arm64`) |

---

## Security Architecture Overview

**CampusMate** is an offline-first desktop application designed with encryption at rest, zero forced cloud telemetry, and defensive input/storage boundaries:

- **Live SQLCipher Encryption at Rest (`SQLitePCLRaw.bundle_e_sqlcipher` `2.1.11`):** Every active `campusmate.db` workspace is encrypted transparently at the storage engine level via a per-workspace 256-bit keyfile (`<db>.dbkey`) provisioned and locked down with `FileSecurityHelper` (`0600` owner-only POSIX ACLs on macOS/Linux; per-user Windows file ACLs). Existing legacy plaintext `.db` databases are upgraded losslessly in place (`SqliteCipherHelper` + `DatabaseInitializer`), while `SqliteHardeningInterceptor` enforces `PRAGMA foreign_keys = ON`, `PRAGMA busy_timeout = 5000`, and `PRAGMA secure_delete = ON`.
- **OWASP-Strength Authentication & Brute-Force Lockout:** Local passwords are hashed with **`v2$` `600,000`-iteration `PBKDF2-SHA256`** (`16`-byte CSPRNG salt via `RandomNumberGenerator.GetBytes`) and verified with `CryptographicOperations.FixedTimeEquals`, with legacy `v1` hashes auto-upgraded on login. Both sign-in and 24-character offline **Recovery Key** resets enforce a **5-attempt / 30-second brute-force lockout**, and temporary KDF/encryption key buffers are zeroed via `CryptographicOperations.ZeroMemory`.
- **End-to-End Encrypted `.cmvault` Snapshots & Merge Sync:** Portable encrypted backups and cross-device **Merge Sync...** files use **AES-256-GCM** authenticated encryption derived from user passphrase + salt, enforce a `256 MB` payload size ceiling, apply `0600` ACLs on export, and propagate deletes/renames deterministically via `SyncId` and `SyncTombstone`.
- **Local-First Network & AI URI Guardrails:** Zero hidden analytics or telemetry exist. Optional GitHub Releases update checks issue read-only HTTPS `GET` requests strictly to `https://api.github.com/repos/ta-syn/CampusMate/releases/latest` (`8s` timeout, `512 KB` body cap), verify release assets against **`SHA256SUMS.txt`**, and validate URLs with `AppUpdateService.IsTrustedGitHubReleaseUri`. The opt-in **Academic AI Copilot** rejects non-HTTPS remote endpoints (permitting only `https://` or local loopback `http://127.0.0.1` / `localhost` for local Ollama).
- **SQL Injection & Media Upload Hardening:** All queries use parameterized EF Core LINQ (`0` `FromSqlRaw` calls) and wildcard-escaped `LIKE` (`\` -> `%` -> `_` via `AcademicValidators.BuildContainsLikePattern`). Profile portraits enforce an `8 MB` cap and Skia `SKCodec` pre-decode dimension bounds (`AvatarImageCodec`) to block decompression bombs before re-encoding to `<= 256px` PNGs.
- **Database Restore Verification & File ACLs:** Restores check `"SQLite format 3\0"` headers (for portable `.db` exports) or authenticated SQLCipher/snapshot structures, execute integrity checks before swapping atomically, preserve rollback snapshots, re-run EF Core migrations, and relock the workspace (`Logout()`). Sensitive local files (`.db`, `-wal`, `-shm`, `.dbkey`, `.secrets.json`, `.keystore`, `.prefs.json`, `profiles.json`, `.db` backups, `.cmvault`) inherit strict owner-only `0600` ACLs via `FileSecurityHelper`.
- **Dependency Hygiene:** Verified continuously with `dotnet list CampusMate.sln package --vulnerable --include-transitive` (**`0` vulnerable packages** in `CampusMate` and `CampusMate.Tests`).

---

## Non-Scope Boundaries

- **Unattended Workspace Key Model:** Active SQLCipher `.dbkey` and `.keystore` files rely on owner-only OS permissions (`0600` POSIX mode / Windows user ACLs) so the desktop workspace can open without requiring a second OS Keychain prompt on every startup. Portable raw `.db` backups exported intentionally for SQL tooling remain unencrypted SQLite by design—use **Encrypted Vault (`.cmvault`)** whenever storing snapshots outside trusted disks.
- **Unsigned Open-Source Binaries:** Release binaries do not carry paid Apple Developer ID notarization (`codesign --sign -` ad-hoc signature requires `Done -> Privacy & Security -> Open Anyway` once on macOS) or paid Windows Authenticode EV signing (prompts SmartScreen `More info -> Run anyway` once).

---

## Reporting a Vulnerability

If you discover a security flaw, cryptographic bug, or data-integrity issue:

1. **Do not** disclose exploit details publicly in an open issue before triage.
2. Open a **GitHub Security Advisory** (`Security -> Advisories -> Report a vulnerability`) or contact the repository owner privately (`ta-syn`).
3. Include affected files, reproduction steps, and potential impact. Verified issues are patched promptly alongside automated regression tests.
