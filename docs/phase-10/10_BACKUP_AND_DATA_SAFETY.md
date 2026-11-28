# 10 — Backup, Recovery & Production Data Safety

CampusMate protects student data cleanly across upgrades, source builds, and accidental deletes.

---

## 1. Production Safety Guarantees Verified in Code

1. **External Storage Outside Source & Build Trees:** Always resolves `~/Library/Application Support/CampusMate/campusmate.db` via [DatabasePathProvider.cs](../CampusMate/Data/DatabasePathProvider.cs) (`GetDefaultDatabaseFilePath`). Neither `dotnet publish` nor replacing `/Applications/CampusMate.app` ever touches `campusmate.db`.
2. **Non-Destructive Startup ([DatabaseInitializer.cs](../CampusMate/Services/DatabaseInitializer.cs)):** Executes strictly `MigrateAsync()` + `PRAGMA journal_mode=WAL;`. `EnsureDeleted()` does not exist anywhere in CampusMate.
3. **Packaging Hygiene ([package-macos.sh](../scripts/package-macos.sh)):** Strips any stray `*.db`, `*.db-wal`, `*.db-shm`, or `*.pdb` files before assembling `CampusMate.app`, ensuring a developer's personal DB is never bundled inside releases.
4. **Test Isolation:** All `68` automated tests point DI (`ServiceRegistration.ConfigureServices`) at isolated temporary GUID paths inside `Path.GetTempPath()/CampusMateTests/` and clean up in `Dispose()`. Production AppData verified `0` test rows.

---

## 2. Manual Backup & Restore Procedure

Because CampusMate `v1.0.0` does **not** include an in-app backup/export button (honestly documented in Settings and [10_KNOWN_LIMITATIONS.md](./10_KNOWN_LIMITATIONS.md)), follow this safe `WAL`-mode backup command while CampusMate is closed (`Cmd + Q`):

```bash
# 1. Checkpoint WAL safely and copy a consistent single-file backup (Quit CampusMate first!)
mkdir -p "$HOME/Desktop/CampusMate-Backups"
sqlite3 "$HOME/Library/Application Support/CampusMate/campusmate.db" ".backup '$HOME/Desktop/CampusMate-Backups/campusmate-backup-$(date +%Y%m%d).db'"
```

### Restore Procedure (If Recovering From a Backup)
1. Quit **CampusMate** (`Cmd + Q`).
2. Move any corrupted `campusmate.db`, `campusmate.db-wal`, and `campusmate.db-shm` aside.
3. Copy your verified backup file back to `~/Library/Application Support/CampusMate/campusmate.db`.
4. Launch **CampusMate** normally — EF Core opens and preserves every restored record seamlessly.
