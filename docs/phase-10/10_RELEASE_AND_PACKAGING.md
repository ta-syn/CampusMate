# 10 — Release & macOS Packaging Guide (v1.0.0 — English + বাংলা)

> **English + বাংলা রিলিজ ইঞ্জিনিয়ারিং এবং macOS অ্যাপ প্যাকেজিং রিপোর্ট**  
> Explains how **CampusMate v1.0.0** is compiled, branded with custom Apple/Avalonia icons, packaged into a self-contained Apple Silicon `.app` bundle, locally signed without breaking Apple's strict verifier (`BUG-12`), compressed into `.zip` & `.dmg` deliverables, and verified independently outside the repository.  
> *(বাংলা সারসংক্ষেপ: প্রফেসর বা অন্য কোনো ব্যবহারকারী যাতে কোড কম্পাইল বা .NET SDK ছাড়াই নিজের Apple Silicon Mac-এ ডাবল-ক্লিক করে অ্যাপ চালাতে পারেন, সেজন্য কীভাবে সিঙ্গেল-ফাইল `CampusMate.app`, `.zip` ও `.dmg` তৈরি এবং যাচাই করা হয়েছে তার পূর্ণ বিবরণ।)*

---

## 1. Deployment Mode Selection: Self-Contained Single-File (`osx-arm64`)

| Deployment Mode | Output Size & Dependency | Critical Engineering Finding (`BUG-12`) & Verdict |
|---|---|---|
| **Framework-Dependent** | Tiny (~few MB), **requires `.NET 10` pre-installed** | Rejected — fails immediately if the evaluator's Mac does not have `.NET 10` SDK/Runtime installed. *(অধ্যাপকের ম্যাক-এ .NET না থাকলে চলবে না।)* |
| **Self-Contained Multi-File** | ~`116 MB`, scatters `100+` loose `.dll`/`.dylib` inside `Contents/MacOS/` | Rejected (`BUG-12`) — loose `.dll` binaries in `Contents/MacOS/` fail Apple `codesign --verify --deep --strict` bundle validation! *(মাল্টি-ফাইল কোড-সাইনিং ফেইল করে।)* |
| **Self-Contained Single-File** | **`117 MB` `.app` (`46 MB` `.zip` / `46 MB` `.dmg`)**, zero runtime needed | **Selected** — merges managed `.NET` assemblies into **one** native `Mach-O arm64` binary passing `codesign --verify --strict` cleanly (`Exit 0`)! *(একক ফাইল হওয়ায় সরাসরি চলে এবং সাইনিং বৈধ।)* |

**সহজ বাংলা ব্যাখ্যা (কেন `PublishSingleFile=true` ব্যবহার করা হয়েছে?):**  
macOS-এর `.app` কাঠামোয় `Contents/MacOS/` ফোল্ডারের ভেতরে সাধারণত অসংখ্য `.dll` বা ডেটা ফাইল ছড়ানো থাকা অ্যাপলের কঠোর `codesign --verify --strict` নিয়ম ভঙ্গ করে (`BUG-12`)। তাই `-p:PublishSingleFile=true` এবং `-p:IncludeNativeLibrariesForSelfExtract=true` ফ্ল্যাগ দিয়ে পুরো অ্যাপ ও .NET রানটাইমকে একটিমাত্র নেটিভ বাইনারি (`CampusMate`) বানানো হয়েছে। এর ফলে `.NET SDK` ছাড়াও অন্য Mac-এ অ্যাপটি এক ক্লিকেই চলে।

---

## 2. Step-by-Step Packaging Pipeline ([package-macos.sh](../../scripts/package-macos.sh))

1. **Self-Contained Release Publish:**  
   Executes `dotnet publish CampusMate/CampusMate.csproj -c Release -r osx-arm64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false -o releases/publish-osx-arm64`. *(ডিবাগ সিম্বল বাদ দিয়ে পরিষ্কার সিঙ্গেল-ফাইল রিলিজ তৈরি করে।)*
2. **Release Hygiene Guard (ডেটা লিক সুরক্ষা):**  
   Deletes any accidental `*.pdb`, `*.db`, `*.db-wal`, `*.db-shm` files immediately so personal databases or debugging symbols never bundle inside student distributions!
3. **Standard macOS Bundle Assembly (`releases/CampusMate.app`):**  
   - `Contents/MacOS/CampusMate` (`Mach-O 64-bit executable arm64`, executable bit set cleanly via `chmod +x`).
   - `Contents/Resources/CampusMate.icns` (custom **Titanium Obsidian Cap** macOS squircle icon rendered across all `10` Retina/standard sizes via `iconutil`, excluded from `.dll` resource embedding to avoid duplicate bytes).
   - `Contents/Info.plist` (`CFBundleIdentifier = com.campusmate.desktop`, `CFBundleShortVersionString = 1.0.0`, `LSMinimumSystemVersion = 12.0`, `NSHighResolutionCapable = true`).
4. **Local Code Signing, Cleanup & Portable Installers:**  
   Applies local ad-hoc signature (`codesign --force --deep --sign -`), builds ZIP + DMG (using `diskutil image create from` on modern macOS with sized `hdiutil` HFS+ fallback), deletes temporary staging folders cleanly to avoid duplicate disk bloat, and outputs verified installers inside `releases/` (git-ignored):
   - **`releases/CampusMate.app`** (`117 MB`) -> `codesign --verify --deep --strict`: **`valid on disk ; satisfies its Designated Requirement`** (`Exit 0`)
   - **`releases/CampusMate-1.0.0-osx-arm64.zip`** (`46 MB`, `48,238,687` bytes) -> `unzip -tqq` passes (`SHA-256: 6a7f2043cd8b46e7ed20296c162127cdb7309c2bf050b0abfc4eec171109105a`)
   - **`releases/CampusMate-1.0.0-osx-arm64.dmg`** (`46 MB`, `48,611,840` bytes) -> `hdiutil verify` returns **`VALID`** (`SHA-256: abe6f68e5c9b3abf9e9230214b75a50baf7b57fe31d0817a8c4b5189210275be`)

---

## 3. Standalone Launch Test & Honest Signing Disclosure (নিরাপদ যাচাই ও সীমাবদ্ধতা)

- **Clean Outside-Repo Verification (Launch 1 & Launch 2):**  
  Copied `CampusMate.app` completely outside `/Users/nishan/CampusMate` into an isolated temp folder (`/private/tmp/cm_final_verify_*/`) with an isolated `HOME` path:
  - **Launch 1:** Initialized isolated temp SQLite environment (`InitialCreate`, `AddNotePinning`, `AddStudentAuthentication`, `AddStudentAvatar` + `Students.AvatarData BLOB`), confirmed running (`LAUNCH1_RUNNING=1`), and exited cleanly (`LAUNCH1_LOG_BYTES=0`).
  - **Launch 2:** Relaunched cleanly (`LAUNCH2_RUNNING=1`) on existing temp data with **`LAUNCH2_LOG_BYTES=0`**, while leaving real `~/Library/Application Support/CampusMate/campusmate.db` untouched (`0` test rows).
- **Honest Signing & Platform Disclosure (সৎ সীমাবদ্ধতা):**  
  - Signed with a local **ad-hoc** certificate (`-`), **NOT** paid Apple Developer ID notarization. Opening on another Mac uses **`Done` -> System Settings -> Privacy & Security -> `Open Anyway`** once on macOS 15+ (or `Right-click -> Open -> Open` on macOS 12–14; [10_INSTALLATION_GUIDE.md](./10_INSTALLATION_GUIDE.md)).
  - Compiled & verified strictly for **Apple Silicon (`osx-arm64`)**. Windows `.exe` or Intel `osx-x64` packages require targeting those RIDs cleanly and testing directly on those architectures.
