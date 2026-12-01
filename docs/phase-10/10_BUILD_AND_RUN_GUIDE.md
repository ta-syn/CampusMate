# 10 — Build, Test & Run Guide (`1105976` — English + বাংলা)

> **English + বাংলা টার্মিনাল কমান্ড গাইড**
> All commands below were executed and verified directly on `main` (`1105976`) using **.NET 10 LTS** (`latest-recommended` analyzers active via `Directory.Build.props`).

---

## 1. Daily Development & Verification Commands (প্রতিদিনের বিল্ড ও টেস্ট কমান্ড)

```bash
cd /Users/nishan/CampusMate

# 1. NuGet প্যাকেজ রিস্টোর
dotnet restore CampusMate.sln

# 2. কোড ফরম্যাটিং যাচাই (0 style diffs expected)
dotnet format CampusMate.sln --verify-no-changes

# 3. পরিষ্কার Debug ও Release বিল্ড (0 warnings, 0 errors with latest-recommended analyzers)
dotnet build CampusMate.sln -c Debug --no-restore --no-incremental
dotnet build CampusMate.sln -c Release --no-restore --no-incremental

# 4. সব 176টি অটোমেটেড টেস্ট চালানো (SQLCipher + .cmvault Sync + Paging + Skia UI + GC)
dotnet test CampusMate.sln -c Debug --no-build

# 5. NuGet প্যাকেজে কোনো পরিচিত সিকিউরিটি দুর্বলতা আছে কি না দেখা (0 expected)
dotnet list CampusMate.sln package --vulnerable --include-transitive

# 6. সরাসরি সোর্স কোড থেকে ডেস্কটপ অ্যাপ চালু করা
dotnet run --project CampusMate/CampusMate.csproj
```

---

## 2. Database & Migration Commands (SQLCipher ও মাইগ্রেশন)

```bash
# Applied এবং Pending সব 9টি EF Core migration দেখা
dotnet ef migrations list --project CampusMate/CampusMate.csproj --startup-project CampusMate/CampusMate.csproj

# macOS AppData ফোল্ডার নিরাপদে দেখা (SQLCipher .db, .dbkey, .prefs.json, profiles.json — 0600 ACLs)
ls -la "$HOME/Library/Application Support/CampusMate/"
```

*(সতর্কতা: লাইভ `campusmate.db` এখন SQLCipher AES-256 দ্বারা এনক্রিপ্টেড, তাই সাধারণ `sqlite3` কমান্ড কী ছাড়া খুলবে না — ইন-অ্যাপ তথ্য দেখতে **Settings -> Diagnostics** বা **Export Backup...** ব্যবহার করুন। এছাড়া `--no-build` ডিফল্টভাবে `bin/Debug/` চালায়, তাই সোর্স বদলালে আগে Debug বিল্ড আপডেট করে `dotnet test -c Debug --no-build` চালাবেন।)*

---

## 3. Production Packaging Commands (macOS & Windows)

```bash
# macOS Self-contained osx-arm64 (.app, .zip, .dmg) -> git-ignored releases/
bash -n scripts/package-macos.sh && ./scripts/package-macos.sh
```

```powershell
# Windows Self-contained win-x64 (.zip + Inno Setup -setup.exe) -> git-ignored releases/
./scripts/package-windows.ps1
```
