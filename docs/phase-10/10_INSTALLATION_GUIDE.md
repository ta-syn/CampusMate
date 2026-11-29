# 10 — Beginner Installation Guide (macOS Apple Silicon — English + বাংলা)

> **সহজ বাংলা ও ইংরেজি ইনস্টলেশন গাইড (অধ্যাপক, পরীক্ষক ও নতুন ব্যবহারকারীর জন্য)**  
> Install and run **CampusMate v1.1.0** on any **Apple Silicon Mac (`M1 / M2 / M3 / M4`)** in under two minutes — **no Visual Studio, VS Code, or `.NET SDK` installation required!**  
> *(ইন্টারনেট বা কোনো কোডিং সফটওয়্যার ছাড়াই যেকোনো M1/M2/M3/M4 ম্যাক-এ ২ মিনিটের মধ্যে CampusMate ইনস্টল ও চালু করার সম্পূর্ণ নির্দেশনা।)*

---

## 1. System Requirements (ন্যূনতম সিস্টেম চাহিদা)

| Requirement | Minimum Supported Specification | বাংলা ব্যাখ্যা |
|---|---|---|
| **Processor** | Mac with Apple Silicon (`arm64` — `M1`, `M2`, `M3`, `M4`) | অ্যাপল সিলিকন (`M1–M4`) চিপযুক্ত Mac |
| **Operating System** | macOS `12.0` Monterey or newer *(verified on macOS `27.2.1`)* | macOS ১২.০ বা তার পরের যেকোনো সংস্করণ |
| **Disk Space** | ~`150 MB` free space (`CampusMate.app` is `123.1 MB` / `117.4 MiB`) | প্রায় ১৫০ মেগাবাইট খালি জায়গা |
| **.NET Runtime Needed?** | **No (`Self-Contained`)** — `.NET 10` runtime is bundled inside! | আলাদা করে `.NET SDK` ইনস্টল করতে হবে না |
| **Internet Needed?** | **No (`Offline-First`)** once you have the `.dmg` or `.zip` | অ্যাপের সব ডাটা অফলাইন থাকে (শুধু ঐচ্ছিক GitHub আপডেট চেক ছাড়া) |

---

## 2. Two Easy Installation Methods (ইনস্টল করার ২টি সহজ পদ্ধতি)

### Option A: Using the macOS Disk Image (`CampusMate-1.1.0-osx-arm64.dmg` — Recommended)
1. Double-click **`CampusMate-1.1.0-osx-arm64.dmg`** (`48.6 MB`) in Finder to mount the installer window.
2. Drag the **CampusMate** Obsidian titanium cap icon directly onto the **`Applications`** shortcut inside that window.
3. Click the Eject button next to `CampusMate 1.1.0` in the Finder sidebar.
   *(বাংলা: `.dmg` ফাইলে ডাবল-ক্লিক করে ভেতরের `CampusMate.app` আইকনটি টেনে `Applications` ফোল্ডারে ছেড়ে দিন এবং ডিস্ক ইজেক্ট করুন।)*

### Option B: Using the Portable ZIP Archive (`CampusMate-1.1.0-osx-arm64.zip`)
1. Double-click **`CampusMate-1.1.0-osx-arm64.zip`** (`48.3 MB`) in Finder to extract **`CampusMate.app`**.
2. Drag **`CampusMate.app`** into Finder's **`/Applications`** folder (or keep it on Desktop for quick demonstration).
   *(বাংলা: `.zip` ফাইলে ডাবল-ক্লিক করে আনজিপ করুন এবং `CampusMate.app`-টি `Applications` ফোল্ডারে সরিয়ে রাখুন।)*

---

## 3. First Launch — Safe Gatekeeper Handling (প্রথমবার চালু ও macOS নিরাপত্তা বার্তা)

Because **CampusMate v1.0.0** is an academic university deliverable signed locally with Apple's **ad-hoc** signature (`-`) rather than a paid \$99/year Apple Developer ID notarization certificate, macOS Gatekeeper shows **`"CampusMate" Not Opened`** (`Done` / `Move to Bin`) on the very first launch on a new Mac.

> [!IMPORTANT]
> **DO NOT click `Move to Bin` and DO NOT disable macOS Gatekeeper globally (`spctl --master-disable` চালাবেন না)!** Follow the official Apple per-app approval steps below instead.

### Exact Safe Launch Steps (নিরাপদ ধাপসমূহ):
1. Open **Finder -> `/Applications`** and double-click **`CampusMate.app`**.
2. When `"CampusMate" Not Opened` appears, click **`Done`**. *(Modern macOS 15 Sequoia & newer removed the `Open` button from `Right-click -> Open`!)*
3. Open Apple **System Settings (`⚙`) -> `Privacy & Security`**, scroll down to the **`Security`** section (`"CampusMate" was blocked to protect your Mac`), and click **`Open Anyway`**.
4. Click **`Open`** and authenticate with your Mac password or Touch ID. *(On older macOS `12–14`, `Right-click -> Open -> Open` also works directly.)*
5. After this single one-time approval, CampusMate launches normally via double-click, Dock, or Spotlight (`Cmd + Space`)!

*(বাংলা: প্রথমবার চালু করলে **`"CampusMate" Not Opened`** পপআপ এলে **`Done`** চাপুন — `Move to Bin` চাপবেন না! এরপর Mac-এর **`System Settings -> Privacy & Security`**-তে নিচে স্ক্রল করে **`Open Anyway`** চাপুন এবং **`Open`** কনফার্ম করে পাসওয়ার্ড/Touch ID দিন। এই ধাপটি শুধু প্রথমবার একবারই করতে হবে; এরপর থেকে সবসময় ডাবল-ক্লিকেই চালু হবে।)*

---

## 4. Upgrading Versions, Where Your Data Lives, Backups & Uninstallation (আপডেট, ডাটা অবস্থান ও আনইনস্টল)

- **Updating to a Newer Version (`v1 -> v2`) Without Losing Data:**  
  CampusMate checks GitHub Releases automatically on launch (toggleable in **Settings -> App Updates & Version**). When a newer version is available, click the header **`Update vX.Y.Z`** pill or **`Download ... (.dmg)`** in Settings, mount the new `.dmg`, and drag **CampusMate** into `/Applications` -> choose **Replace**. Because `campusmate.db` sits separately inside `~/Library/Application Support/CampusMate/`, all your courses, notes, attendance, and password remain 100% preserved! *(নতুন `.dmg` দিয়ে `Applications`-এ পুরোনো অ্যাপ রিপ্লেস করলেও আপনার কোনো কোর্স, নোট বা লগইন ডাটা মুছবে না; দেখুন [10_APP_UPDATES_AND_STARTUP_GUIDE.md](./10_APP_UPDATES_AND_STARTUP_GUIDE.md)।)*
- **Student SQLite Database Path (শিক্ষার্থীর সব ডাটার ঠিকানা):**  
  `~/Library/Application Support/CampusMate/campusmate.db`  
  Your profile, courses, timetable, attendance, assignments, exams, notes, and study goals stay safely outside `CampusMate.app` so updating the app never erases your data! *(অ্যাপ আপডেট বা মুছে ফেললেও আপনার ডাটা নিরাপদ থাকে।)*
- **Safe Backup Before Exams or Updates (ইন-অ্যাপ বা টার্মিনাল ব্যাকআপ):**  
  Click **Settings -> Export Backup...** right inside CampusMate for a live WAL-safe `.db` snapshot anytime (or quit CampusMate via `Cmd + Q` and run `sqlite3 ... ".backup ..."`; see [10_BACKUP_AND_DATA_SAFETY.md](./10_BACKUP_AND_DATA_SAFETY.md)). *(সেটিংসের `Export Backup...` বোতাম দিয়েই এখন সরাসরি নিরাপদ ব্যাকআপ ও `Restore Backup...` দিয়ে পুনরুদ্ধার করা যায়।)*
- **Clean Uninstallation (সম্পূর্ণ আনইনস্টল করার নিয়ম):**
  1. Drag `/Applications/CampusMate.app` to Trash (removes the executable only; keeps your saved SQLite records safe).
  2. Only move `~/Library/Application Support/CampusMate/` to Trash if you intentionally want to wipe all student records permanently.
  3. *(বাংলা: শুধু অ্যাপটি মুছতে চাইলে `Applications` থেকে ট্র্যাশে ফেলুন; আর সব কোর্স ও নোটসহ ডাটা চিরতরে মুছতে চাইলে ওপরের `Application Support/CampusMate` ফোল্ডারটিও ট্র্যাশে দিন।)*
