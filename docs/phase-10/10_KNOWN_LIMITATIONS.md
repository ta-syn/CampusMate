# 10 — Known Limitations & Scope Boundaries (`v1.0.0` — English + বাংলা)

> **সীমাবদ্ধতার সৎ তালিকা (Honest Disclosure)**  
> Good engineering never hides boundaries or pretends unexecuted checks happened. Below are all transparent constraints of **CampusMate v1.0.0**:

1. **Interactive Desktop Click-Through Still Pending User Run (`Not Manually Tested`):**
   - *English:* Automated Skia pixel captures (`27` PNGs), `74 / 74` tests, and standalone Launch 1/Launch 2 `.app` smoke tests succeeded, **but hands-on mouse clicking, scrolling, typing, and physical `Cmd + Q` walkthrough inside macOS desktop UI remain for your manual verification** via [09_MANUAL_TEST_CHECKLIST.md](../phase-09/09_MANUAL_TEST_CHECKLIST.md).
   - *বাংলা:* কোড ও হেডলেস Skia টেস্ট সব পাস করলেও লাইভ ম্যাক উইন্ডোতে মাউস-কীবোর্ড চালিয়ে ও `Cmd + Q` করে আপনার নিজ হাতে একবার ফাইনাল চেক করা বাকি আছে।
2. **Local Ad-Hoc macOS Code Signing Only (Not Apple Developer Notarized):**
   - *English:* `CampusMate.app` is signed locally with ad-hoc identity (`codesign --sign -`) because no paid Apple Developer Program account is attached. Distributing to another Mac prompts Gatekeeper (`Right-click -> Open -> Open` resolves safely).
   - *বাংলা:* পেইড Apple Developer সার্টিফিকেট না থাকায় অন্য ম্যাক-এ প্রথমবার চালানোর সময় **Right-click -> Open** ব্যবহার করতে হবে।
3. **macOS Apple Silicon (`osx-arm64`) Verified Only:**
   - *English:* Compiled and verified exclusively on macOS `27.2.1` (`arm64`). Windows `.exe` and Intel/Linux binaries were NOT compiled or tested on this host.
   - *বাংলা:* এটি কেবল Apple Silicon ম্যাক-এর জন্য বিল্ড ও টেস্ট করা; Windows `.exe` এখানে তৈরি বা টেস্ট করা হয়নি।
4. **Top Header `Global search...` Remains Planned Placeholder:**
   - *English:* Displays a visual `Planned` badge (`IsSearchEnabled="False"`). Full real-time SQLite `LIKE` search works cleanly inside individual modules (`Courses`, `Attendance`, `Assignments`, `Exams`, `Notes`, `Study Planner`). *(Note: Light/Dark theme preference now persists across restarts via `campusmate.db.prefs.json`.)*
   - *বাংলা:* হেডারের গ্লোবাল সার্চ বারটি আপাতত `Planned`; প্রতিটি মডিউলের ভেতরের নিজস্ব সার্চ বক্স দিয়ে রিয়েল SQLite সার্চ হয়। *(থিম পছন্দ এখন রিস্টার্টের পরও স্থায়ীভাবে সেভ থাকে।)*
5. **Manual Backups & Unencrypted Disk File:**
   - *English:* Uses manual `sqlite3 .backup` copies ([10_BACKUP_AND_DATA_SAFETY.md](./10_BACKUP_AND_DATA_SAFETY.md)); student passwords are salted/hashed with `PBKDF2-SHA256` (`100,000` iterations), while the rest of `campusmate.db` relies on macOS user file permissions rather than full-disk SQLCipher encryption.
6. **Single-Account Offline Design, Password UI & Flat Lists:**
   - *English:* Supports one authenticated local student account per SQLite database (`PBKDF2-SHA256`), with zero cloud sync or remote "Forgot Password" email reset, and flat lists (`1,095` rows already verified `< 2 s`). While `AuthService.ChangePasswordAsync` is implemented and automated-tested cleanly at the service layer, an in-UI password-change dialog inside Profile/Settings remains planned. *(একক অফলাইন অ্যাকাউন্ট সমর্থিত; ক্লাউড সিঙ্ক, ইমেইল পাসওয়ার্ড রিসেট ও UI-তে পাসওয়ার্ড বদলের ডায়ালগ এখনো যোগ হয়নি, যদিও সার্ভিস স্তরে `ChangePasswordAsync` পরীক্ষিত।)*
7. **Accessibility Traversal Limits:**
   - *English:* Static scan proved `115 / 115` `<Button>` elements across `42` `.axaml` files expose text or `AutomationProperties.Name`, while live **macOS VoiceOver** audio narration and `Arrow`-key grid shortcuts inside the Weekly Study board were not manually tested. *(Legacy placeholder `PageShellControl` files from Phase 02 were removed cleanly during final cleanup.)*
