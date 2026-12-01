# 10 — Beginner Installation Guide (macOS & Windows — English + বাংলা)

> **সহজ বাংলা ও ইংরেজি ইনস্টলেশন গাইড (macOS Apple Silicon ও Windows x64 ব্যবহারকারীদের জন্য)**
> Install and run **CampusMate** on **Apple Silicon Mac (`M1–M4`)** or **Windows 10/11 (`64-bit x64`)** in under two minutes — **no Visual Studio, VS Code, or `.NET SDK` installation required!**
> *(ইন্টারনেট বা কোনো কোডিং সফটওয়্যার ছাড়াই যেকোনো M1–M4 Mac অথবা Windows 10/11 পিসিতে ২ মিনিটের মধ্যে CampusMate ইনস্টল ও চালু করার সম্পূর্ণ নির্দেশনা।)*

---

## 1. System Requirements (ন্যূনতম সিস্টেম চাহিদা)

| Requirement | macOS Specification | Windows Specification | বাংলা ব্যাখ্যা |
|---|---|---|---|
| **Processor** | Apple Silicon (`arm64` — `M1`, `M2`, `M3`, `M4`) | `64-bit x64` CPU (Intel / AMD) | প্ল্যাটফর্ম অনুযায়ী নেটিভ সিঙ্গেল-ফাইল বিল্ড |
| **Operating System** | macOS `12.0` Monterey or newer | Windows `10` / Windows `11` (`64-bit`) | `macos-latest` ও `windows-latest` CI-তে পরীক্ষিত |
| **Disk Space** | ~`150 MB` free (`CampusMate.app` = `123.1 MB` / `117.4 MiB`) | ~`150 MB` free (`CampusMate.exe` = `114.3 MB` / `109.0 MiB`) | আলাদা `.NET SDK` ইনস্টল করতে হবে না |
| **.NET Runtime Needed?** | **No (`Self-Contained`)** | **No (`Self-Contained`)** | `.NET 10` ভেতরেই যুক্ত আছে |
| **Internet Needed?** | **No (`Offline-First`)** after download | **No (`Offline-First`)** after download | সব ডাটা অফলাইন (শুধু ঐচ্ছিক আপডেট চেক ছাড়া) |

---

## 2. Installation Methods (`macOS` & `Windows` — `v1.2.0`)

### A. macOS (`osx-arm64`) — `.dmg` *(Recommended)* or Portable `.zip`
1. **Option 1 (`.dmg`):** Double-click **`CampusMate-1.2.0-osx-arm64.dmg`** (`48.6 MB` / `46.4 MiB`), drag **CampusMate** onto the **`Applications`** shortcut, and eject the disk image.
2. **Option 2 (`.zip`):** Double-click **`CampusMate-1.2.0-osx-arm64.zip`** (`48.3 MB` / `46.0 MiB`) to extract **`CampusMate.app`** and move it into **`/Applications`**.
   *(বাংলা: `.dmg` খুলে `CampusMate.app` টেনে `Applications` ফোল্ডারে ছাড়ুন এবং ডিস্ক ইজেক্ট করুন।)*

### B. Windows 10/11 (`win-x64`) — Setup Wizard (`-setup.exe`) or Portable `.zip`
1. **Option 1 (`-setup.exe` — Recommended):** Double-click **`CampusMate-1.2.0-win-x64-setup.exe`** (`37.0 MB` / `35.3 MiB`), accept the MIT license, optionally add a Desktop icon, and click **Install**. Installs per-user cleanly (`%LocalAppData%\Programs\CampusMate\`) without requiring Administrator permissions and includes an **Apps & Features** uninstaller.
2. **Option 2 (Portable `.zip`):** Extract **`CampusMate-1.2.0-win-x64.zip`** (`49.7 MB` / `47.4 MiB`) into any folder and double-click **`CampusMate.exe`** (`114.3 MB` / `109.0 MiB`).
   *(বাংলা: Windows-এ `-setup.exe` ডাবল-ক্লিক করে ইনস্টলার উইজার্ড দিয়ে ইনস্টল করুন অথবা পোর্টেবল `.zip` এক্সট্র্যাক্ট করে `CampusMate.exe` চালান।)*

---

## 3. First Launch — Gatekeeper (`macOS`) & SmartScreen (`Windows`)

> [!IMPORTANT]
> Because **CampusMate** is an academic open-source build without a paid Apple Developer ID (\$99/yr) or paid Windows Authenticode EV code-signing certificate, both operating systems show a one-time security prompt on first launch of a freshly downloaded binary.

### Exact Safe Launch Steps (`macOS 15+` Sequoia & `12–14`):
1. Open **Finder -> `/Applications`** and double-click **`CampusMate.app`**.
2. When `"CampusMate" Not Opened` appears, click **`Done`**. **Do NOT click `Move to Bin` and do not disable Gatekeeper globally.**
3. Open **System Settings (`⚙`) -> `Privacy & Security`** -> scroll to **`Security`** (`"CampusMate" was blocked...`) -> click **`Open Anyway`** -> **`Open`** -> authenticate with password or Touch ID. *(On macOS `12–14`, `Right-click -> Open -> Open` works directly.)*
4. *(বাংলা: প্রথমবার চালু করলে **`"CampusMate" Not Opened`** এলে **`Done`** চাপুন -> **`System Settings -> Privacy & Security -> Open Anyway`** -> **`Open`** দিয়ে চালু করুন।)*

### Exact Safe Launch Steps (`Windows 10 / 11`):
1. Double-click **`CampusMate-<ver>-win-x64-setup.exe`** (or **`CampusMate.exe`** from portable `.zip`).
2. If Windows shows **`Windows protected your PC`**, click **`More info`** -> **`Run anyway`**.
3. After this one-time approval, launch CampusMate normally anytime from the **Start Menu** or **Desktop** shortcut.
4. *(বাংলা: Windows-এ প্রথমবার চালু করলে SmartScreen পপআপে **`Windows protected your PC`** দেখালে **`More info`** চাপুন ও এরপর **`Run anyway`** বাটনে ক্লিক করুন।)*

---

## 4. Upgrading Versions, Where Your Data Lives, Backups & Uninstallation (আপডেট, ডাটা অবস্থান ও আনইনস্টল)

- **Updating Without Losing Data:**
  CampusMate checks GitHub Releases automatically on launch (toggleable in **Settings -> App Updates & Version**). Clicking the header **`Update vX.Y.Z`** pill or **`Download ...`** opens the matching installer for your OS (`.dmg` on macOS, `-setup.exe`/`.zip` on Windows). Upgrading executables preserves `campusmate.db` 100% safely ([10_APP_UPDATES_AND_STARTUP_GUIDE.md](./10_APP_UPDATES_AND_STARTUP_GUIDE.md)).
- **Student Encrypted SQLCipher Path (শিক্ষার্থীর সব ডাটার ঠিকানা):**
  - **macOS:** `~/Library/Application Support/CampusMate/` (`campusmate.db`, `<db>.dbkey`, `.prefs.json`, `profiles.json`)
  - **Windows:** `%LocalAppData%\CampusMate\` (`campusmate.db`, `.dbkey`, `.prefs.json`, `profiles.json`)
  All live databases use **SQLCipher AES-256 encryption** with owner-only `0600` ACLs (legacy plaintext DBs upgrade losslessly on launch), and stay completely separate from app binaries!
- **Safe Backup & Cross-Device E2EE Sync Before Updates:**
  Click **Settings -> Export Backup...** for a portable `.db` snapshot or **Export Vault... (`.cmvault`) / Merge Sync...** for encrypted cross-device syncing ([10_BACKUP_AND_DATA_SAFETY.md](./10_BACKUP_AND_DATA_SAFETY.md)).
- **Clean Uninstallation:**
  - **macOS:** Trash `/Applications/CampusMate.app`; only remove `~/Library/Application Support/CampusMate/` if wiping local student records permanently.
  - **Windows:** Uninstall **CampusMate** from **Windows Settings -> Apps -> Installed apps** (or run the uninstaller in the Start Menu); only delete `%LocalAppData%\CampusMate\` if wiping saved student records permanently.
