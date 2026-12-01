# 10 — Known Limitations & Honest Scope Boundaries (`1105976` — English + বাংলা)

> **সীমাবদ্ধতার সৎ তালিকা (Honest Disclosure)**
> Good engineering separates verified local guarantees from external hardware, paid signing, or intentional architectural boundaries:

1. **Paid OS Code Signing & Notarization:**
   - *English:* Open-source releases do not include paid Apple Developer ID notarization (\$99/yr) or Windows Authenticode EV signing certificates. macOS first launch uses **`Done` -> System Settings -> Privacy & Security -> Open Anyway`** once; Windows SmartScreen uses **`More info -> Run anyway`** once.
   - *বাংলা:* পেইড Apple/Windows সার্টিফিকেট না থাকায় প্রথমবার চালানোর সময় Mac-এ **`Open Anyway`** এবং Windows-এ **`More info -> Run anyway`** চাপতে হবে।
2. **Physical Windows Hardware & Live Screen-Reader Audio Pending:**
   - *English:* All **`176 / 176` tests** (including Skia pixel captures, PowerShell toast escaping, and CI builds across `macos-latest` and `windows-latest`) pass cleanly, and static scans verify **`220 / 220` `<Button>` elements across `54` `.axaml` files**. Interactive mouse/toast walkthrough on physical Windows 10/11 hardware and live **macOS VoiceOver** / **Windows Narrator** audio traversal await manual testing ([09_MANUAL_TEST_CHECKLIST.md](../phase-09/09_MANUAL_TEST_CHECKLIST.md)).
   - *বাংলা:* উইন্ডোজ CI এবং ১৭৬টি অটোমেটেড টেস্ট পাস করলেও আসল Windows পিসিতে লাইভ টোস্ট/মাউস চেক ও VoiceOver/Narrator অডিও চেক বাকি আছে।
3. **Unattended Workspace `.dbkey` Model vs Keychain Prompt:**
   - *English:* Active `campusmate.db` workspaces use live **SQLCipher AES-256** encrypted with a per-workspace `.dbkey` protected by POSIX `0600` / Windows per-user ACLs (`FileSecurityHelper`) so desktop workspaces launch seamlessly without prompting an extra OS Keychain password each time. Portable raw `.db` backups remain unencrypted SQLite by design—use **Encrypted Vault (`.cmvault`)** for encrypted snapshots.
   - *বাংলা:* লাইভ ডাটাবেস SQLCipher দিয়ে এনক্রিপ্টেড এবং `.dbkey` OS ইউজার পারমিশনে (`0600`) সুরক্ষিত; তবে পোর্টেবল এনক্রিপ্টেড ব্যাকআপ/সিঙ্কের জন্য `.cmvault` ব্যবহার করাই নিরাপদ।
4. **Offline-First P2P Sync Scope (No Cloud Server / No Mobile Apps / No Background Tray Daemon):**
   - *English:* Cross-device sync is designed intentionally as privacy-first P2P `.cmvault` merge snapshots (`SyncId` + `SyncTombstone`) via user-chosen storage rather than a hosted cloud relay server, mobile companion apps, or a persistent background tray daemon.
   - *বাংলা:* ক্লাউড সার্ভার ছাড়াই প্রাইভেসি-নিরাপদ `.cmvault` ফাইল মার্জ সিঙ্ক ব্যবহার করা হয়েছে; মোবাইল অ্যাপ বা ব্যাকগ্রাউন্ড ট্রে ড্যামন এই সংস্করণের আওতার বাইরে।
5. **Browser-Assisted Release Updates:**
   - *English:* Verified against `SHA256SUMS.txt` and `ta-syn/CampusMate` allow-lists ([10_APP_UPDATES_AND_STARTUP_GUIDE.md](./10_APP_UPDATES_AND_STARTUP_GUIDE.md)); downloads open via browser/installer rather than silently replacing running OS executables without user consent.
