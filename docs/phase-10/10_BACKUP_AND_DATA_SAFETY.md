# 10 — Backup, Recovery & Production Data Safety (English + বাংলা)

> **ডাটাবেস নিরাপত্তা, ইন-অ্যাপ ব্যাকআপ ও পুনরুদ্ধার গাইড**  
> Explains how **CampusMate v1.0.0** protects student SQLite records across software updates, test runs, and crashes — plus **one-click in-app WAL Backup & Verified Restore** inside **Settings** and optional CLI backup commands.

---

## 1. Production Safety Guarantees Verified in Code (কোডে যাচাইকৃত ডাটা নিরাপত্তা)

1. **External Storage Outside Repository & Installers:**
   - **English:** Resolves `~/Library/Application Support/CampusMate/campusmate.db` (macOS) or `%LocalAppData%\CampusMate\campusmate.db` (Windows) via [DatabasePathProvider.cs](../../CampusMate/Data/DatabasePathProvider.cs), saving Obsidian Light/Dark/System theme & update preferences alongside it in `campusmate.db.prefs.json`. Replacing `/Applications/CampusMate.app`, reinstalling via Windows `-setup.exe`, or running `dotnet clean` never deletes user data or preferences.
   - **বাংলা:** ডাটাবেস ও থিম প্রেফারেন্স ফাইলগুলো সোর্স কোড বা অ্যাপ বাইনারির বাইরে macOS `Application Support` অথবা Windows `AppData\Local\CampusMate` ফোল্ডারে থাকে, তাই অ্যাপ আপডেট বা রি-বিল্ড করলেও আপনার ডাটা হারিয়ে যায় না।
2. **Non-Destructive Startup ([DatabaseInitializer.cs](../../CampusMate/Services/DatabaseInitializer.cs)):**
   - **English:** Runs strictly `MigrateAsync()` + `PRAGMA journal_mode=WAL;`. `EnsureDeleted()` is banned and confirmed absent (`0` calls).
   - **বাংলা:** অ্যাপ চালুর সময় কেবল নতুন মাইগ্রেশন থাকলে যোগ হয় — পুরোনো টেবিল বা রেকর্ড কখনোই মুছে ফেলা হয় না।
3. **Clean Release Packaging ([package-macos.sh](../../scripts/package-macos.sh) & [package-windows.ps1](../../scripts/package-windows.ps1)):**
   - **English:** Both release scripts strip any accidental `*.db*` / `*.pdb` files before bundling `CampusMate.app` or archiving `CampusMate.exe`.
4. **Isolated Test Execution:**
   - **English:** All `108` automated tests point DI to unique temp GUID `.db` files (with matching `.prefs.json` temp files) inside `Path.GetTempPath()/CampusMateTests/` and clean up in `Dispose()`, keeping real user AppData untouched (`0` test rows).

---

## 2. In-App SQLite Backup & Validated Restore (`SettingsView` — Recommended)

CampusMate `v1.0.0` includes built-in online **Backup & Restore** inside **Settings -> Data Storage, Backup & Restore** ([DatabaseBackupService.cs](../../CampusMate/Services/DatabaseBackupService.cs)):

1. **One-Click WAL-Safe Export (`Export Backup...`):**
   - Uses `Microsoft.Data.Sqlite`'s online `SqliteConnection.BackupDatabase(...)` pager API directly while the app is open, copying all committed WAL frames safely into a portable single `.db` snapshot via macOS Save panel (`IDatabaseFilePicker`).
2. **Multi-Stage Verified Restore (`Restore Backup...` + Confirmation Modal):**
   - Verifies `"SQLite format 3\0"` magic header bytes -> clones to an isolated temp verification copy -> runs `PRAGMA quick_check` -> verifies required CampusMate schema tables (`Students`, `Courses`, `__EFMigrationsHistory`) -> creates an automatic rollback snapshot -> restores live via `BackupDatabase(...)` -> runs `IDatabaseInitializer.InitializeAsync()` -> calls `_authService.Logout()` so your restored workspace unlocks cleanly on re-authentication.
   - Corrupt, empty, or foreign SQLite files are rejected cleanly without touching your active database!

---

## 3. Optional Manual CLI Backup & Restore Procedure (ঐচ্ছিক টার্মিনাল পদ্ধতি)

Prefer backing up from Terminal? Always quit CampusMate cleanly (`Cmd + Q`) first so pending WAL frames flush:

```bash
# 1. CampusMate বন্ধ (Cmd+Q) করে WAL-নিরাপদ এক-ফাইলের ব্যাকআপ নিন
mkdir -p "$HOME/Desktop/CampusMate-Backups"
sqlite3 "$HOME/Library/Application Support/CampusMate/campusmate.db" ".backup '$HOME/Desktop/CampusMate-Backups/campusmate-backup-$(date +%Y%m%d).db'"
```

### Restore Steps (টার্মিনাল থেকে ব্যাকআপ ফেরত আনার নিয়ম)
1. Quit **CampusMate** cleanly (`Cmd + Q`). *(খোলা অবস্থায় ম্যানুয়ালি ফাইল রিপ্লেস করবেন না!)*
2. Move any damaged `campusmate.db`, `campusmate.db-wal`, and `campusmate.db-shm` out of `~/Library/Application Support/CampusMate/`.
3. Copy your backup `.db` file back cleanly as `campusmate.db`.
4. Launch **CampusMate** — every restored student profile, course, note, attendance log, and exam reappears seamlessly.
