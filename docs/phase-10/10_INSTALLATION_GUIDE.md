# 10 — Beginner Installation Guide (macOS Apple Silicon)

Follow these simple steps to install and run **CampusMate v1.0.0** on any **Apple Silicon Mac (M1 / M2 / M3 / M4)** — no IDE or `.NET SDK` installation required!

---

## 1. System Requirements
- **Mac Hardware:** Apple Silicon (`arm64` — M1, M2, M3, M4 series)
- **Operating System:** macOS `12.0` Monterey or newer (verified on macOS `27.2.1`)
- **Free Disk Space:** ~`150 MB` for `.app` extraction + tiny KB/MB SQLite storage
- **Internet Required?** **No** — works 100% offline once downloaded! *(Only building from C# source requires NuGet restore if dependencies aren't cached.)*

---

## 2. Installing From Packaged Release

### Option A: Using `CampusMate-1.0.0-osx-arm64.dmg`
1. Double-click `CampusMate-1.0.0-osx-arm64.dmg` to mount the virtual disk.
2. Drag **`CampusMate.app`** onto the **`Applications`** shortcut inside the DMG window.
3. Eject the disk image cleanly.

### Option B: Using `CampusMate-1.0.0-osx-arm64.zip`
1. Double-click `CampusMate-1.0.0-osx-arm64.zip` in Finder to extract **`CampusMate.app`**.
2. Drag **`CampusMate.app`** into `/Applications`.

---

## 3. First Launch & Gatekeeper Notice (Safe Method)

CampusMate is an academic project bundle signed **ad-hoc locally** rather than notarized by a paid Apple Developer account. If macOS displays *"CampusMate cannot be verified"*:
- **Never disable System Integrity Protection or Gatekeeper globally (`spctl --master-disable` is NOT needed!).**
- Instead: **Control-click (Right-click)** `CampusMate.app` in Finder -> choose **Open** -> click **Open** in the confirmation dialog (one-time per Mac, or go to **System Settings -> Privacy & Security -> Open Anyway**).

---

## 4. Database Location, Backups & Clean Uninstallation
- **Where Your Data Lives:** `~/Library/Application Support/CampusMate/campusmate.db`
- **Backup:** Quit CampusMate (`Cmd + Q`), then copy `campusmate.db` (plus `-wal`/`-shm` if present) to an external folder/USB. See [10_BACKUP_AND_DATA_SAFETY.md](./10_BACKUP_AND_DATA_SAFETY.md).
- **Uninstall Safely:**
  1. Delete `/Applications/CampusMate.app` (moves app binaries cleanly to Trash).
  2. *(Optional)* Only delete `~/Library/Application Support/CampusMate/` if you intentionally want to erase your saved courses, notes, and schedules permanently!
