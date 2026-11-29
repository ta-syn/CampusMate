# 10 — Known Limitations & Scope Boundaries (`v1.0.0` — English + বাংলা)

> **সীমাবদ্ধতার সৎ তালিকা (Honest Disclosure)**  
> Good engineering never hides boundaries or pretends unexecuted checks happened. Below are all transparent constraints of **CampusMate v1.0.0**:

1. **Interactive Desktop Click-Through Still Pending User Run (`Not Manually Tested`):**
   - *English:* Automated Skia pixel captures (`28` PNGs), `106 / 106` tests, and standalone Launch 1/Launch 2 `.app` smoke tests succeeded, **but hands-on mouse clicking, scrolling, typing, and physical `Cmd + Q` walkthrough inside macOS desktop UI remain for your manual verification** via [09_MANUAL_TEST_CHECKLIST.md](../phase-09/09_MANUAL_TEST_CHECKLIST.md).
   - *বাংলা:* কোড ও হেডলেস Skia টেস্ট সব পাস করলেও লাইভ ম্যাক উইন্ডোতে মাউস-কীবোর্ড চালিয়ে ও `Cmd + Q` করে আপনার নিজ হাতে একবার ফাইনাল চেক করা বাকি আছে।
2. **Local Ad-Hoc macOS Code Signing Only (Not Apple Developer Notarized):**
   - *English:* `CampusMate.app` is signed locally with ad-hoc identity (`codesign --sign -`) because no paid Apple Developer Program account is attached. Opening a downloaded copy on another Mac triggers Gatekeeper (`Done` -> **System Settings -> Privacy & Security -> Open Anyway** resolves cleanly on macOS 15+; `Right-click -> Open` on macOS 12–14).
   - *বাংলা:* পেইড Apple Developer সার্টিফিকেট না থাকায় অন্য ম্যাক-এ প্রথমবার চালানোর সময় **`Done` -> `System Settings -> Privacy & Security -> Open Anyway`** ব্যবহার করতে হবে।
3. **macOS Apple Silicon (`osx-arm64`) Verified Only:**
   - *English:* Compiled and verified exclusively on macOS `27.2.1` (`arm64`). Windows `.exe` and Intel/Linux binaries were NOT compiled or tested on this host.
   - *বাংলা:* এটি কেবল Apple Silicon ম্যাক-এর জন্য বিল্ড ও টেস্ট করা; Windows `.exe` এখানে তৈরি বা টেস্ট করা হয়নি।
4. **Local Unencrypted Non-Password Tables (OS File ACL Protection):**
   - *English:* In-app WAL-safe `Export Backup...` and schema-validated `Restore Backup...` now protect local data cleanly ([10_BACKUP_AND_DATA_SAFETY.md](./10_BACKUP_AND_DATA_SAFETY.md)); student passwords are salted/hashed with `PBKDF2-SHA256` (`100,000` iterations), while non-password SQLite tables rely on macOS user directory permissions rather than full-file SQLCipher encryption. *(Note: Top Header `Global search...` (`Cmd+K`), inline Change Password inside Settings, and persistent Obsidian Light/Dark/System theme are all active and verified.)*
   - *বাংলা:* সেটিংস থেকেই WAL-নিরাপদ ব্যাকআপ/রিস্টোর, পাসওয়ার্ড পরিবর্তন ও `Cmd+K` গ্লোবাল সার্চ চালু আছে; পাসওয়ার্ড `PBKDF2-SHA256` হ্যাশকৃত হলেও বাকি টেবিলগুলোতে ফুল-ফাইল SQLCipher এনক্রিপশনের বদলে ম্যাক ইউজার পারমিশন ব্যবহৃত হয়।
5. **Single-Account Offline Design & Flat UI Lists:**
   - *English:* Supports one authenticated local student account per SQLite database (`PBKDF2-SHA256`, with in-UI **Change Password** in Settings) and zero cloud sync or remote "Forgot Password" email reset; flat unvirtualized lists (`1,095` DB rows verified `< 2 s`) handle university-scale semesters cleanly without virtualization. *(একক অফলাইন অ্যাকাউন্ট সমর্থিত; ক্লাউড সিঙ্ক বা ইমেইল পাসওয়ার্ড রিসেট ছাড়া সব অফলাইনে চলে এবং সেটিংস থেকেই পাসওয়ার্ড পরিবর্তন করা যায়।)*
6. **Live Screen-Reader Audio Verification Pending:**
   - *English:* Static XML AST scan proved `129 / 129` `<Button>` elements across `50` `.axaml` files expose text or `AutomationProperties.Name`, and keyboard shortcuts (`Cmd+K`/`Ctrl+K` Global Search + `Left`/`Right`/`Home`/`End` Study Planner week board) are automated-tested, while live **macOS VoiceOver** audio narration inside the desktop UI awaits manual human check. *(১২৯টি বাটনের প্রতিটির নাম ও কীবোর্ড নেভিগেশন অটো-টেস্টে প্রমাণিত; কেবল হাতে VoiceOver চালিয়ে শোনা বাকি।)*
7. **Browser-Assisted Updates Rather Than Silent Binary Replacement:**
   - *English:* When a newer GitHub Release exists, CampusMate notifies in-app (`AppHeader` + Settings) and opens the verified `ta-syn/CampusMate` release `.dmg` URL in your system browser instead of silently overwriting `/Applications/CampusMate.app` in the background (preserving `campusmate.db` safely on drag-replace; [10_APP_UPDATES_AND_STARTUP_GUIDE.md](./10_APP_UPDATES_AND_STARTUP_GUIDE.md)). *(নতুন ভার্সন এলে ব্রাউজার দিয়ে `.dmg` নামিয়ে রিপ্লেস করতে হয়; ব্যাকগ্রাউন্ডে জোর করে ফাইল বদলানো হয় না।)*
