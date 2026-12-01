# 10 — SQLCipher Encryption, `.cmvault` Sync, Backup & Data Safety (English + বাংলা)

> **ডাটাবেস এনক্রিপশন, E2EE `.cmvault` সিঙ্ক, ইন-অ্যাপ ব্যাকআপ ও পুনরুদ্ধার গাইড (`1105976`)**

---

## 1. Live SQLCipher Encryption & Per-Workspace ACL Guarantees

1. **SQLCipher AES-256 at Rest ([SqliteCipherHelper.cs](../../CampusMate/Data/SqliteCipherHelper.cs)):**
   - Uses `SQLitePCLRaw.bundle_e_sqlcipher` (`2.1.11`) + `Microsoft.EntityFrameworkCore.Sqlite.Core` (`10.0.15`) + `[ModuleInitializer]` `Batteries_V2.Init()`.
   - Generates a per-workspace 256-bit `<db>.dbkey` locked down via [FileSecurityHelper.cs](../../CampusMate/Infrastructure/FileSecurityHelper.cs) (`0600` owner-only POSIX ACLs on macOS/Linux; per-user Windows ACLs across `.db`, `-wal`, `-shm`, `.dbkey`, `.secrets.json`, `.keystore`, `.prefs.json`, `profiles.json`, backups, and `.cmvault` files).
   - Existing legacy plaintext `campusmate.db` files auto-upgrade losslessly in place on launch without losing data.
2. **SQLite Engine Hardening ([SqliteHardeningInterceptor.cs](../../CampusMate/Data/SqliteHardeningInterceptor.cs)):**
   - Enforces `PRAGMA foreign_keys = ON`, `PRAGMA busy_timeout = 5000`, `PRAGMA synchronous = NORMAL`, `PRAGMA temp_store = MEMORY`, and `PRAGMA secure_delete = ON`.
3. **Non-Destructive Startup & Isolated Tests:**
   - Strictly uses `MigrateAsync()` across **`9` additive migrations** (`EnsureDeleted()` is banned). All **`176 / 176` tests** run strictly on temp GUID paths under `Path.GetTempPath()`.

---

## 2. Bi-Directional `.cmvault` AES-256-GCM Snapshot & Merge Sync (`EncryptedVaultService`)

- **Export Encrypted Vault (`.cmvault`):** Authenticated AES-256-GCM encryption derived from passphrase + salt (`256 MB` payload cap, `CryptographicOperations.ZeroMemory` buffer cleanup, `0600` file permissions).
- **Merge Sync (`MergeEncryptedVaultAsync`):** Merges changes safely across macOS & Windows using immutable `Guid SyncId` identities, Last-Write-Wins timestamps, and **`SyncTombstones`** so deletions and renames propagate cleanly across devices without silent resurrection.

---

## 3. In-App Backup, Validated Restore & Maintenance (`SettingsView`)

1. **Export Backup (`Export Backup...`):** Writes atomically via temp-swap (`<dest>.tmp` -> swap) so interrupting an export never corrupts an existing backup file. *(Note: portable `.db` backups are standard unencrypted SQLite for interoperability; use `.cmvault` whenever encrypted portability is required.)*
2. **Verified Restore (`Restore Backup...` + Modal Confirmation):** Validates headers, runs integrity/schema verification on a staging copy, preserves a rollback snapshot before swapping atomically, re-runs migrations, relocks the session (`Logout()`), and carries the confirmation banner cleanly onto the Lock screen.
3. **Compact & Optimize (`DatabaseService.CompactAndOptimizeAsync`):** Runs `PRAGMA wal_checkpoint(TRUNCATE)`, `PRAGMA optimize`, `VACUUM`, and prunes `SyncTombstones` older than 90 days.
