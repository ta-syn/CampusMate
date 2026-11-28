# 10 — Backup, Recovery & Production Data Safety (English + বাংলা)

> **ডাটাবেস নিরাপত্তা ও ব্যাকআপ গাইড**  
> Explains how **CampusMate v1.0.0** safeguards student SQLite records across software updates, test runs, and crashes — plus step-by-step manual backup commands.

---

## 1. Production Safety Guarantees Verified in Code (কোডে যাচাইকৃত ডাটা নিরাপত্তা)

1. **External Storage Outside Repository & `.app` Bundle:**
   - **English:** Resolves `~/Library/Application Support/CampusMate/campusmate.db` via [DatabasePathProvider.cs](../../CampusMate/Data/DatabasePathProvider.cs) (and saves Light/Dark theme preference alongside it in `campusmate.db.prefs.json`). Replacing `/Applications/CampusMate.app` or running `dotnet clean` never deletes user data or preferences.
   - **বাংলা:** ডাটাবেস ও থিম প্রেফারেন্স ফাইলগুলো সোর্স কোড বা অ্যাপ বান্ডলের বাইরে macOS `Application Support` ফোল্ডারে থাকে, তাই অ্যাপ আপডেট বা রি-বিল্ড করলেও আপনার ডাটা হারিয়ে যায় না।
2. **Non-Destructive Startup ([DatabaseInitializer.cs](../../CampusMate/Services/DatabaseInitializer.cs)):**
   - **English:** Runs strictly `MigrateAsync()` + `PRAGMA journal_mode=WAL;`. `EnsureDeleted()` is banned and confirmed absent (`0` calls).
   - **বাংলা:** অ্যাপ চালুর সময় কেবল নতুন মাইগ্রেশন থাকলে যোগ হয় — পুরোনো টেবিল বা রেকর্ড কখনোই মুছে ফেলা হয় না।
3. **Clean Release Packaging ([package-macos.sh](../../scripts/package-macos.sh)):**
   - **English:** Strips any accidental `*.db*` / `*.pdb` files before bundling `CampusMate.app`, proving `LEAKED_DB_OR_PDB: []`.
4. **Isolated Test Execution:**
   - **English:** All `74` automated tests point DI to unique temp GUID `.db` files (with matching `.prefs.json` temp files) inside `Path.GetTempPath()/CampusMateTests/` and clean up in `Dispose()`, keeping `~/Library/Application Support/CampusMate/` untouched (`0` test rows).

---

## 2. Manual Backup & Restore Procedure (নিরাপদ ম্যানুয়াল ব্যাকআপ ও পুনরুদ্ধার)

CampusMate `v1.0.0` does **not** include an in-app Export button ([10_KNOWN_LIMITATIONS.md](./10_KNOWN_LIMITATIONS.md)). Follow these safe CLI steps after quitting the app cleanly (`Cmd + Q`):

```bash
# 1. CampusMate বন্ধ (Cmd+Q) করে WAL-নিরাপদ এক-ফাইলের ব্যাকআপ নিন
mkdir -p "$HOME/Desktop/CampusMate-Backups"
sqlite3 "$HOME/Library/Application Support/CampusMate/campusmate.db" ".backup '$HOME/Desktop/CampusMate-Backups/campusmate-backup-$(date +%Y%m%d).db'"
```

### Restore Steps (পুরোনো ব্যাকআপ ফেরত আনার নিয়ম)
1. Quit **CampusMate** cleanly (`Cmd + Q`). *(খোলা অবস্থায় ফাইল রিপ্লেস করবেন না!)*
2. Move any damaged `campusmate.db`, `campusmate.db-wal`, and `campusmate.db-shm` out of `~/Library/Application Support/CampusMate/`.
3. Copy your backup `.db` file back cleanly as `campusmate.db`.
4. Launch **CampusMate** — every restored student profile, course, note, attendance log, and exam reappears seamlessly.
