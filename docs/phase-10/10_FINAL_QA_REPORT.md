# 10 — Final Quality Assurance Report (`BUG-01`–`BUG-12` — English + বাংলা)

> **Phases 01–10 সম্পূর্ণ QA অডিট ও বাগ সমাধান সারসংক্ষেপ**  
> Consolidates every defect discovered across automated unit/integration checks, memory-leak GC audits, Skia pixel inspections, and macOS release verification along with root causes, minimal safe fixes, and direct test proof. **`0` Critical or High bugs remain open.**  
> *(প্রফেসর ও শিক্ষার্থীর জন্য বাংলা সারসংক্ষেপ: Phase 01 থেকে Phase 10 পর্যন্ত কোড, SQLite ডাটাবেস, মেমোরি লিক, UI স্ক্রিনশট ও macOS অ্যাপ প্যাকেজিং পরীক্ষা করে মোট ১২টি বাগ — `BUG-01` থেকে `BUG-12` — শনাক্ত ও সমাধান করা হয়েছে। বর্তমানে কোনো গুরুতর বাগ খোলা নেই।)*

---

## 1. QA Severity Summary (গুরুত্ব অনুযায়ী বাগের হিসাব)

| Severity | Count Resolved | Open Remaining | Key Examples Fixed |
|---|---|---|---|
| **Critical** | `0` | `0` | No unrecoverable crash or DB corruption present |
| **High** | **`3`** | **`0`** | `BUG-01` (`DbConnection` disposal), `BUG-02` (Event leak), `BUG-08` (Root-DI `IDisposable` GC retention) |
| **Medium** | **`5`** | **`0`** | `BUG-03` (Concurrent delete feedback), `BUG-04` (`LIKE` wildcard escape), `BUG-05` (Dead service), `BUG-06` (`dotnet format`), `BUG-12` (`PublishSingleFile` `codesign`) |
| **Low / Polish** | **`4`** | **`0`** | `BUG-07` (`6` QA regression tests), `BUG-09` (Stale caption), `BUG-10` (`8` modules copy & `1.0.0` version UI), `BUG-11` (Custom icons) |
| **Total Fixed** | **`12`** | **`0`** | **All 12 + Auth/Change-Password/Backup-Restore, Obsidian Hover Contrast, `Cmd+K`/`Ctrl+K`/Keyboard Nav, `2s` Async Splash, Tactile Refresh Spin, Platform-Aware GitHub Update Checker, Windows (`win-x64`) + macOS (`osx-arm64`) Support, Device Avatar Upload, 2s Success Auto-Dismiss & Live Global Search verified by `108` automated tests + packaging checks** |

---

## 2. Resolved Defects Ledger (`BUG-01` through `BUG-12`)

| ID | Severity | Affected Files | Root Cause (মূল কারণ — EN + বাংলা) | Fix Applied & Verification Proof (সমাধান ও প্রমাণ) |
|---|---|---|---|---|
| **BUG-01** | High | [DatabaseInitializer.cs](../../CampusMate/Services/DatabaseInitializer.cs), [DatabaseService.cs](../../CampusMate/Services/DatabaseService.cs) | Wrapping EF's borrowed `GetDbConnection()` in `await using` risked disposing the connection owned by `DbContext`. *(EF Core-এর নিজস্ব কানেকশন ভুলবশত আগেভাগে ডিস্পোজ হয়ে যাচ্ছিল।)* | Keep `await using` strictly on `DbCommand` only -> **Proof:** `QualityAssuranceTests` + `DatabaseTests` pass with follow-up reads intact. |
| **BUG-02** | High | [SettingsViewModel.cs](../../CampusMate/ViewModels/SettingsViewModel.cs), Filter VMs | Transient `SettingsViewModel` stayed subscribed to Singleton `ThemeService.ThemeChanged`, and debounced `_queryCts` tokens lingered. *(পেজ ছাড়ার পরও ইভেন্ট ও টোকেন থেকে যাচ্ছিল।)* | Unsubscribe & cancel CTS inside `BaseViewModel.OnNavigatedFrom()` -> **Proof:** `QualityAssuranceTests` confirms `0` leaked theme callbacks. |
| **BUG-08** | High | [BaseViewModel.cs](../../CampusMate/ViewModels/BaseViewModel.cs), Transient VMs | Implementing `IDisposable` caused Microsoft DI root container `_disposables` to retain navigated-away Transient VMs until app exit! *(Root DI মেমোরি ধরে রাখায় GC পেজগুলো ফ্রি করতে পারছিল না।)* | Removed `IDisposable` from Transient ViewModels and standardized on `OnNavigatedFrom()` -> **Proof:** `Assert.False(weakRef.TryGetTarget(out _))` passes! |
| **BUG-03** | Medium | All 8 CRUD ViewModels | Ignored `bool` returned by `Delete*Async`, showing misleading green *"Deleted"* banners on already-missing rows. *(আগে ডিলিট হয়ে যাওয়া রেকর্ডেও সবুজ সফল বার্তা দেখাত।)* | Check `if (deleted)` before choosing `ShowSuccess` vs `ShowError` + list reload -> **Proof:** `Bug03_And_Bug04_ConcurrentDeletesAndLiteralWildcardSearch_AreHandledAccurately`. |
| **BUG-04** | Medium | [AcademicValidators.Common.cs](../../CampusMate/Services/AcademicValidators.Common.cs) + 6 services | Passing raw `%`, `_`, `\` into SQLite `LIKE` matched wildcards (`"100%"` matched `"100 Points"`, `"CSE_3101"` matched `"CSE-3101"`). *(`LIKE` কোয়েরিতে ওয়াইল্ডকার্ড লিক হচ্ছিল।)* | Added `BuildContainsLikePattern` (`\` escaped **first**, then `%`, `_`) + `EF.Functions.Like(..., "\\")` -> **Proof:** Literal `"100%"` & `"CSE_3101"` search assertions pass. |
| **BUG-05** | Medium | [ServiceRegistration.cs](../../CampusMate/Infrastructure/ServiceRegistration.cs), [AppInfoService.cs](../../CampusMate/Services/AppInfoService.cs) | Legacy unused Phase 03 `DashboardPreviewService` remained wired alongside stale placeholder copy. *(পুরোনো অব্যবহৃত সার্ভিস ও ভুল কপি ছিল।)* | Deleted dead preview service files cleanly (retaining `DashboardMetric`) and updated copy -> **Proof:** Clean 0-warning build + `108/108` tests (plus post-audit cleanup removing unused `IconBrandCap` & `PageViewModelBase` prototyping properties and extracting `TopLevelResolver`). |
| **BUG-06** | Medium | Repository C# files | `dotnet format --verify-no-changes` flagged 5 whitespace/switch alignment drifts. *(কোড ফরম্যাটিং অসামঞ্জস্য ছিল।)* | Executed `dotnet format CampusMate.sln` cleanly -> **Proof:** `dotnet format CampusMate.sln --verify-no-changes` exits `0`. |
| **BUG-07** | Low | [QualityAssuranceTests.cs](../../CampusMate.Tests/QualityAssuranceTests.cs) | Missing unified regression coverage for all 8 missing-ID edits, Bengali UTF-8 round-trip, session restart, & `1,095`-row load speed. *(পুনরাবৃত্তি ও লোড টেস্ট দরকার ছিল।)* | Added `6` comprehensive end-to-end & stress tests -> **Proof:** All `6` QA tests pass deterministically (`< 2 s`). |
| **BUG-09** | Low | [SettingsView.axaml](../../CampusMate/Views/Settings/SettingsView.axaml) | Visual PNG audit (`settings-patterns-dark.png`) caught stale *"future CRUD modules (no persistence yet)"* text. *(স্ক্রিনশটে পুরোনো ভুল লেখা ধরা পড়েছিল।)* | Updated showcase subtitle to match live SQLite app -> **Proof:** Re-rendered PNG matches reality cleanly. |
| **BUG-10** | Low | [DashboardView.axaml](../../CampusMate/Views/Dashboard/DashboardView.axaml), [SettingsView.axaml](../../CampusMate/Views/Settings/SettingsView.axaml), [AppInfoService.cs](../../CampusMate/Services/AppInfoService.cs) | Final Phase 10 audit spotted `"All 6 Core Modules Active"` above 8 modules, old Phase labels, and hidden `Version` value in Settings UI. *(ড্যাশবোর্ডে ৮ মডিউলের জায়গায় ৬ লেখা ছিল এবং ভার্সন দেখাত না।)* | Updated copy to `"All 8 Core Modules Connected"` & displayed `Version 1.0.0` row -> **Proof:** Verified visually & via assertions. |
| **BUG-11** | Low | [Assets](../../CampusMate/Assets), [CampusMate.csproj](../../CampusMate/CampusMate.csproj) | Used default Avalonia template icon & omitted assembly version metadata (`1.0.0`). *(অ্যাপের নিজস্ব আইকন ও ভার্সন মেটাডেটা ছিল না।)* | Created branded `CampusMate.icns` + `campusmate.ico` & added `1.0.0` MSBuild metadata -> **Proof:** Custom icon visible in `.app` & window metadata. |
| **BUG-12** | Medium | [package-macos.sh](../../scripts/package-macos.sh) | Multi-file `.dll` output in `Contents/MacOS/` failed strict Apple `codesign --verify --deep --strict`. *(একাধিক `.dll` থাকায় macOS কোড-সাইনিং পাস করেনি।)* | Switched to `-p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true` -> **Proof:** `codesign --verify --deep --strict` exits `0` (`valid on disk`). |

---

## 3. Why These Fixes Matter in University Viva (ভাইভার জন্য মূল শিক্ষা — বাংলায়)

1. **`BUG-01` & `BUG-08` (রিসোর্স ও মেমোরি লাইফটাইম):** শুধু কোড চললেই হয় না — ডাটাবেস কানেকশন (`DbContext` বনাম `DbCommand`) এবং DI কন্টেইনারে `Transient` পেজের মেমোরি লিক (`IDisposable` বনাম `OnNavigatedFrom`) কীভাবে `WeakReference` দিয়ে প্রমাণ করতে হয় তা এই প্রজেক্টে হাতে-কলমে দেখানো হয়েছে।
2. **`BUG-03` & `BUG-04` (ডেটা ইন্টিগ্রিটি ও সার্চ সেফটি):** ডিলিট সফল না হলে মিথ্যা সবুজ মেসেজ না দেখানো এবং SQLite `LIKE`-এ `%`, `_` এস্কেপ করে ইউনিকোড বাংলা সহ সঠিক সার্চ নিশ্চিত করা হয়েছে।
3. **`BUG-09`, `BUG-10`, `BUG-12` (ভিজ্যুয়াল QA ও রিয়েল রিলিজ ইঞ্জিনিয়ারিং):** কেবল কম্পাইল হওয়াই যথেষ্ট নয়; Skia PNG ছবি চোখে দেখে UI লেখা ঠিক করা এবং `codesign --verify --strict` পাস করে সত্যিকারের ইনস্টলযোগ্য `CampusMate.app` বানানোই চূড়ান্ত প্রোডাকশন QA-র প্রমাণ।
