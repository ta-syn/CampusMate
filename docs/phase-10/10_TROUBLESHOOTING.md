# 10 — Troubleshooting Guide (বিস্তারিত সমস্যা ও সমাধান গাইড — English + বাংলা)

> **Practical Bilingual Troubleshooting Guide for CampusMate v1.0.0**  
> ব্যবহারকারী, শিক্ষার্থী ও মূল্যায়নকারী (Professor / Evaluator)-দের জন্য macOS নিরাপত্তা, ডাটাবেস কনস্ট্রেইন্ট, বিল্ড/টেস্ট কমান্ড, UI এবং প্যাকেজিং-সংক্রান্ত সাধারণ সমস্যা ও প্রমাণিত সমাধান এখানে বাংলা ও ইংরেজিতে বিস্তারিত দেওয়া হলো।

---

## 1. Quick Reference Table (সমস্যা ও সমাধানের সংক্ষিপ্ত তালিকা)

| Symptom / Error Message (সমস্যা) | Root Cause (কেন হচ্ছে?) | Exact Verified Fix (সঠিক সমাধান) |
|---|---|---|
| **macOS shows *`"CampusMate" Not Opened`* (`Done` / `Move to Bin`)** | `CampusMate.app` carries a local ad-hoc signature (`-`), not paid Apple Developer notarization; modern macOS Sequoia+ omits `Open` from the first prompt. *(পেড Apple Developer ID নেই, তাই macOS প্রথমবার এই বার্তা দেয়।)* | Click **`Done`** -> open **System Settings -> Privacy & Security** -> click **`Open Anyway`** -> confirm (`Open` / Touch ID). *(ভুলেও Gatekeeper বন্ধ বা `Move to Bin` করবেন না।)* |
| **Course deletion blocked (`Foreign key constraint`)** | Course still owns Schedules, Attendance, Assignments, or Exams (`DeleteBehavior.Restrict`). *(কোর্সটির অধীনে রুটিন/অ্যাটেনডেন্স/অ্যাসাইনমেন্ট/পরীক্ষা আছে।)* | Delete child records first so coursework is never wiped silently (`Notes` survive automatically via `SetNull`). *(আগে চাইল্ড রেকর্ড মুছুন বা রাখুন; নোটস হারাবে না।)* |
| **Save keeps form open with red text** | `InputValidationException` caught invalid email, `CreditHours` out of `0.5–10`, `EndTime <= StartTime`, or blank text. *(ইনপুট যাচাই ব্যর্থ হয়েছে।)* | Read the inline red field error and fix only that field — your other typed inputs remain preserved! *(লাল বার্তা দেখে শুধু ঐ ঘরটি ঠিক করুন।)* |
| **Delete shows red *"no longer found"* (`BUG-03`)** | Record was already removed from SQLite before delete confirmation completed. *(নিশ্চিত করার আগেই রেকর্ডটি ডাটাবেস থেকে মুছে গেছে।)* | Normal protective behavior — CampusMate refuses to show a fake green toast and refreshes the list cleanly. *(অটোমেটিক তালিকা রিফ্রেশ হয়ে যাবে।)* |
| **`dotnet test --no-build` fails after `-c Release`** | `--no-build` reads `-c Debug` by default, so Debug DLLs were older than Release! *(ডিবাগ বিল্ড পুরোনো থাকায় এই সমস্যা হয়।)* | Always run `dotnet build CampusMate.sln` before `dotnet test CampusMate.sln --no-build`. *(আগে ডিবাগ বিল্ড করে তারপর টেস্ট চালান।)* |
| **`dotnet format --verify-no-changes` exits non-zero** | Minor indentation or switch-arm whitespace drift (`BUG-06`). *(কোডের ফরম্যাটিং বা ফাঁকা জায়গা সামান্য এলোমেলো হয়েছে।)* | Run `dotnet format CampusMate.sln`, check the diff, and re-verify `Exit 0`. *(ফরম্যাট কমান্ড চালিয়ে ঠিক করুন।)* |
| **Settings shows *"Database unavailable / locked"*** | Folder write permissions denied or another process holds an exclusive SQLite lock. *(ফোল্ডারে রাইট পারমিশন নেই বা অন্য প্রসেস লক ধরে আছে।)* | Close duplicate app instances and verify write permission on `~/Library/Application Support/CampusMate/`. *(অতিরিক্ত উইন্ডো বন্ধ করে পারমিশন দেখুন।)* |
| **Theme resets to Auto (`System`) or stops syncing** | Normally `campusmate.db.prefs.json` persists `Light`, `Dark`, or `System` (`Auto`). If the JSON file is invalid/corrupt or read-only, `AppPreferencesService` safely falls back to `AppThemeMode.System` without crashing. *(ফাইল নষ্ট বা রাইট পারমিশন না থাকলে নিরাপদ থাকতে System-এ ফিরে আসে।)* | Verify `~/Library/Application Support/CampusMate/` is writable and click `Light`, `Dark`, or `Auto` inside Header/`Settings`; valid JSON updates cleanly. *(ফোল্ডার পারমিশন ঠিক রেখে আবার থিম সুইচ করুন।)* |
| **Changing or recovering a local password** | CampusMate hashes passwords one-way offline via `PBKDF2-SHA256` (`100,000` iterations) with zero cloud email reset. *(অফলাইনে ওয়ান-ওয়ে হ্যাশ থাকায় ভুল পাসওয়ার্ডে ঢুকতে দেয় না।)* | When signed in, open **Settings -> Account Security & Password -> Change Password** to update securely in-UI. If locked out, double-check Student ID/Email (`23-53919-3` or email, case-insensitive) or restore an earlier DB snapshot ([10_BACKUP_AND_DATA_SAFETY.md](./10_BACKUP_AND_DATA_SAFETY.md)). *(সাইন-ইন করা থাকলে সেটিংস থেকেই পাসওয়ার্ড পরিবর্তন করা যাবে।)* |
| **Registration / Profile rejects short or repeated dummy text (`"11"`, `"111111"`, `"---"`) or weak password** | Strict `AcademicValidators` rules enforce meaningful text (`2+` / `3+` letters), structured/distinct Student IDs (`>= 5` chars or `>= 8` pure digits without repeated digits like `111111`), valid email TLDs (`>= 2` letters), and `6+` char passwords combining **letters and numbers**. *(ভুল বা ডামি তথ্য যেমন `11`, `111111` বা শুধু সংখ্যায় পাসওয়ার্ড দিলে নিরাপত্তা নিয়মে আটকে দেয়।)* | Enter real academic text (e.g. `23-53919-3`, `Computer Science & Engineering`), a valid email (`name@student.aiub.edu`), and a `6+` character password containing both letters and digits (e.g. `Campus2026`). *(সঠিক আইডি/বিভাগ এবং অক্ষর+সংখ্যাসহ পাসওয়ার্ড দিন।)* |
| **Using Header `Global search...` (`Cmd+K` / `Ctrl+K`) across modules** | Queries SQLite live across `Courses`, `Class Routine`, `Attendance`, `Assignments`, `Exams`, `Notes`, and `Study Planner`, and clears automatically when clicking **`Sign Out / Lock`**. *(হেডার গ্লোবাল সার্চ সব ৭টি মডিউলে রিয়েল-টাইম সার্চ করে।)* | Press **`Cmd+K`** (macOS) / **`Ctrl+K`** or click the search bar -> type any course code (`CSE 3205`), room, exam, assignment, or note keyword -> click a match row to jump straight there, or press `Esc` / `Clear` / click outside to close. *(শর্টকাট `Cmd+K` চেপে বা ক্লিক করে খুঁজে সরাসরি সেই পেজে যাওয়া যায়।)* |

---

## 2. Detailed Explanations & Terminal Checks (বিস্তারিত ব্যাখ্যা ও যাচাই)

### A. Apple Silicon (`arm64`) Gatekeeper Warning (নিরাপদভাবে অ্যাপ খোলা)
- **English:** Academic university releases use Apple's local ad-hoc signature (`codesign --sign -`). On macOS Sequoia (`15+`) & newer, opening an un-notarized downloaded app displays `"CampusMate" Not Opened` (`Done` / `Move to Bin`) even after Right-click -> Open. Simply click **`Done`**, open **System Settings -> Privacy & Security**, and click **`Open Anyway`** (and authenticate once) without weakening system-wide Gatekeeper (`spctl`). *(On macOS 12–14, Right-click -> Open -> Open also works.)*
- **বাংলা:** এটি পেইড Apple স্টোরের সার্টিফিকেট ছাড়া তৈরি একাডেমিক প্রজেক্ট। নতুন macOS-এ প্রথমবার ডাবল-ক্লিক বা Right-click করলে **`Done`** ও **`Move to Bin`** দেখায় — **`Done`** চেপে **System Settings -> Privacy & Security -> `Open Anyway`** দিয়ে একবার চালু করে নিলেই পরের সব বার সাধারণভাবে খুলবে। কখনোই `spctl --master-disable` দিয়ে ম্যাকের নিরাপত্তা বন্ধ করবেন না।

### B. SQLite Foreign Key Protection & Orphan Prevention (রিলেশনাল সেফটি)
- **English:** CampusMate opens every connection with `ForeignKeys = true` ([DatabasePathProvider.cs](../../CampusMate/Data/DatabasePathProvider.cs)). Attempting to delete a `Course` that still owns `ClassSchedules`, `Attendances`, `Assignments`, or `Exams` triggers SQLite Error `19` (`FOREIGN KEY constraint failed`), translated by [DatabaseErrorTranslator.cs](../../CampusMate/Data/DatabaseErrorTranslator.cs) into a friendly banner instead of crashing or deleting history silently. By contrast, deleting an empty course safely detaches linked `Notes` (`CourseId = null`) because `Note.CourseId` uses `DeleteBehavior.SetNull`.
- **বাংলা:** কোর্স ডিলিট করলে যেন আপনার পুরোনো অ্যাটেনডেন্স, পরীক্ষার রুটিন বা অ্যাসাইনমেন্ট হারিয়ে না যায়, সেজন্য সেগুলোতে `Restrict` নিয়ম বসানো হয়েছে। আগে চাইল্ড রেকর্ডগুলো মুছে ফেললে তবেই কোর্স মোছা যাবে। তবে নোটস (`Notes`) কোর্স মুছলেও টিকে থাকে (`SetNull`), শুধু `Independent Note` হিসেবে আলাদা হয়ে যায়।

### C. Overlapping Routine Times & Duplicate Daily Attendance (রুটিন ও উপস্থিতি নিয়ম)
- **English:** If **Class Routine** rejects your slot, check whether `EndTime` is strictly after `StartTime` and verify no existing slot on the same `DayOfWeek` satisfies `newStart < existingEnd && newEnd > existingStart`. Touching back-to-back slots like `09:00–10:30` followed by `10:30–12:00` **are allowed** cleanly. Inside **Attendance**, selecting a `(Course, Date)` already recorded automatically switches the form into **Update Mode** rather than creating duplicate daily rows (`IX_Attendances_CourseId_ClassDate`).
- **বাংলা:** একই দিনে ও একই সময়ে দুটি ক্লাস পড়ে গেলে `Class Routine` লাল সতর্কতা দেখাবে (`9:00–10:30` এবং `10:00–11:00` সংঘর্ষ হবে; কিন্তু `9:00–10:30` ও `10:30–12:00` পরপর ক্লাস হিসেবে সেভ হবে)। আর `Attendance`-এ একই কোর্সের একই তারিখে আগে থেকেই উপস্থিতি থাকলে নতুন ডুপ্লিকেট তৈরি না করে ফর্মটি নিজেই আপডেট মোডে চলে যায়।

### D. Literal Wildcard Search & Dirty Note Edit Guard (`BUG-04` এবং `HasUnsavedChanges`)
- **English:** Searching `"100%"`, `"CSE_3101"`, or `"অধ্যায় ৩ নরমালাইজেশন"` works literally because [AcademicValidators.Common.cs](../../CampusMate/Services/AcademicValidators.Common.cs) escapes `\`, `%`, and `_` (`ESCAPE '\'`). Inside **Notes**, closing the editor with unsaved typing displays an inline confirmation dialog so accidental clicks never wipe lecture notes.
- **বাংলা:** সার্চ বক্সে `%` বা `_` লিখলেও ভুলবশত সব রেকর্ড দেখাবে না (`BUG-04` ফিক্সড), এবং বাংলা ইউনিকোড লেখাও সরাসরি ম্যাচ করবে। আর `Notes`-এ কিছু লিখে সেভ না করে বের হতে গেলে সাবধানবার্তা দিয়ে নোট হারানো ঠেকায়।

### E. Developer Build, Test & Database Health Commands (ডেভেলপার কমান্ডসমূহ)
```bash
# 1. Verify code formatting matches editorconfig cleanly
dotnet format CampusMate.sln --verify-no-changes

# 2. Rebuild Debug binaries cleanly before running --no-build tests
dotnet build CampusMate.sln --no-restore && dotnet test CampusMate.sln --no-build

# 3. Inspect production database folder safely (read-only table row check)
ls -lh "$HOME/Library/Application Support/CampusMate/"
```
*(বাংলা নোট: মনে রাখবেন, `-c Release` বিল্ড বা প্যাকেজিং চালানোর পর আবার `--no-build` টেস্ট চালাতে হলে আগে `dotnet build CampusMate.sln` চালিয়ে ডিবাগ বাইনারি আপডেট করে নেওয়া ভালো।)*
