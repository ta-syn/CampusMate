# 10 — Known Limitations & Scope Boundaries (`v1.0.0` — English + বাংলা)

> **সীমাবদ্ধতার সৎ তালিকা (Honest Disclosure)**  
> Good engineering never hides boundaries or pretends unexecuted checks happened. Below are all transparent constraints of **CampusMate v1.0.0**:

1. **Interactive Desktop Walkthrough Pending on Windows & Final Release Checks:**
   - *English:* Automated Skia pixel captures (`28` PNGs), `108 / 108` tests, cross-compiled `win-x64` single-file publish, and standalone macOS Launch 1/Launch 2 `.app` smoke tests succeeded, **but interactive clicking on a physical Windows desktop and final human walkthrough remain for verification** via [09_MANUAL_TEST_CHECKLIST.md](../phase-09/09_MANUAL_TEST_CHECKLIST.md).
   - *বাংলা:* কোড, `108`টি অটো-টেস্ট ও `win-x64` সিঙ্গেল-ফাইল পাবলিশ পাস করলেও আসল Windows পিসিতে হাতে মাউস-কীবোর্ড দিয়ে ফাইনাল চেক করা বাকি আছে।
2. **Unsigned / Ad-Hoc Open-Source Distribution Only:**
   - *English:* Release binaries do not carry a paid Apple Developer ID notarization (\$99/yr) or paid Windows Authenticode EV certificate. macOS first launch uses **`Done` -> System Settings -> Privacy & Security -> Open Anyway** once; Windows first launch uses SmartScreen **`More info -> Run anyway`** once.
   - *বাংলা:* পেইড Apple/Windows সার্টিফিকেট না থাকায় প্রথমবার চালানোর সময় Mac-এ **`Open Anyway`** এবং Windows-এ **`More info -> Run anyway`** ব্যবহার করতে হবে।
3. **Target Architectures (`osx-arm64` & `win-x64`):**
   - *English:* First-class automated packaging targets **Apple Silicon (`osx-arm64`)** and **Windows 64-bit (`win-x64`)** via `macos-latest` and `windows-latest` CI runners (`win-arm64` RID is configured in `.csproj` and `package-windows.ps1`, though `ci.yml`/`release.yml` publish `win-x64`).
   - *বাংলা:* বর্তমানে Apple Silicon (`osx-arm64`) ও Windows 64-bit (`win-x64`) রিলিজ অটোমেটেড; পুরোনো Intel Mac-এর জন্য `.dmg` বিল্ড যোগ করা হয়নি।
4. **Local Unencrypted Non-Password Tables (OS File ACL Protection):**
   - *English:* In-app WAL-safe `Export Backup...` and schema-validated `Restore Backup...` protect local data cleanly ([10_BACKUP_AND_DATA_SAFETY.md](./10_BACKUP_AND_DATA_SAFETY.md)); student passwords are salted/hashed with `PBKDF2-SHA256` (`100,000` iterations), while non-password SQLite tables rely on OS per-user directory ACLs (macOS Application Support / Windows `%LocalAppData%`) rather than full-file SQLCipher encryption.
   - *বাংলা:* সেটিংস থেকেই WAL-নিরাপদ ব্যাকআপ/রিস্টোর, পাসওয়ার্ড পরিবর্তন ও `Cmd+K`/`Ctrl+K` গ্লোবাল সার্চ চালু আছে; পাসওয়ার্ড `PBKDF2-SHA256` হ্যাশকৃত হলেও বাকি টেবিলগুলোতে ফুল-ফাইল SQLCipher এনক্রিপশনের বদলে OS ইউজার পারমিশন ব্যবহৃত হয়।
5. **Single-Account Offline Design & Flat UI Lists:**
   - *English:* Supports one authenticated local student account per SQLite database (`PBKDF2-SHA256`, with in-UI **Change Password** in Settings) and zero cloud sync or remote "Forgot Password" email reset; flat unvirtualized lists (`1,095` DB rows verified `< 2 s`) handle university-scale semesters cleanly without virtualization.
6. **Live Screen-Reader Audio Verification Pending:**
   - *English:* Static XML AST scan proved `129 / 129` `<Button>` elements across `50` `.axaml` files expose text or `AutomationProperties.Name`, and keyboard shortcuts (`Cmd+K`/`Ctrl+K` Global Search + `Left`/`Right`/`Home`/`End` Study Planner week board) are automated-tested, while live **macOS VoiceOver** / **Windows Narrator** audio narration awaits manual human check.
7. **Browser-Assisted Updates Rather Than Silent Binary Replacement:**
   - *English:* When a newer GitHub Release exists, CampusMate notifies in-app (`AppHeader` + Settings) and opens the verified OS-matched `ta-syn/CampusMate` release asset URL (`.dmg` on macOS, `-setup.exe`/`.zip` on Windows) in your default browser instead of silently overwriting running binaries in the background (preserving `campusmate.db` cleanly; [10_APP_UPDATES_AND_STARTUP_GUIDE.md](./10_APP_UPDATES_AND_STARTUP_GUIDE.md)).
