# 10 — Build, Test & Run Guide (CampusMate v1.0.0 — English + বাংলা)

> **English + বাংলা টার্মিনাল কমান্ড গাইড**  
> All commands below were executed and verified directly on **macOS Apple Silicon (`osx-arm64`)** using **.NET SDK `10.0.404`**. Run them from the repository root `/Users/nishan/CampusMate`.

---

## 1. Daily Development & Verification Commands (প্রতিদিনের বিল্ড ও টেস্ট কমান্ড)

```bash
cd /Users/nishan/CampusMate

# 1. NuGet প্যাকেজ রিস্টোর (প্রজেক্টের সব লাইব্রেরি যাচাই)
dotnet restore CampusMate.sln

# 2. কোড ফরম্যাটিং যাচাই (এক লাইনও এলোমেলো থাকলে error দেখাবে)
dotnet format CampusMate.sln --verify-no-changes

# 3. Debug বিল্ড তৈরি (0 warnings, 0 errors প্রত্যাশিত)
dotnet build CampusMate.sln --no-restore

# 4. সব ৮৮টি অটোমেটেড টেস্ট চালানো (Isolated Temp SQLite + Auth + Password/Backup + Cmd+K Search + Skia PNG + GC Leak + E2E)
dotnet test CampusMate.sln --no-build

# 5. সম্পূর্ণ পরিষ্কার Release বিল্ড যাচাই
dotnet build CampusMate.sln -c Release --no-restore --no-incremental

# 6. NuGet প্যাকেজে কোনো পরিচিত সিকিউরিটি দুর্বলতা আছে কি না দেখা
dotnet list CampusMate.sln package --vulnerable --include-transitive

# 7. সরাসরি সোর্স কোড থেকে ডেস্কটপ অ্যাপ চালু করা
dotnet run --project CampusMate/CampusMate.csproj
```

---

## 2. Database & EF Core Inspection Commands (ডাটাবেস ও মাইগ্রেশন দেখা)

```bash
# Applied এবং Pending সব EF Core migration দেখা
dotnet ef migrations list --project CampusMate/CampusMate.csproj --startup-project CampusMate/CampusMate.csproj

# macOS AppData-তে থাকা আসল SQLite ফাইল নিরাপদে Read-Only দেখা
sqlite3 "$HOME/Library/Application Support/CampusMate/campusmate.db" ".tables"
sqlite3 "$HOME/Library/Application Support/CampusMate/campusmate.db" "SELECT MigrationId FROM __EFMigrationsHistory;"
```

*(সতর্কতা: টেস্ট রানারের `dotnet test --no-build` ডিফল্টভাবে `bin/Debug/` থেকে রান করে — তাই সোর্স এডিট করে কেবল `-c Release` বিল্ড করলে পুরোনো Debug DLL রান হতে পারে! সবসময় `dotnet build` দিয়ে Debug আপডেট রেখে তারপর `dotnet test --no-build` চালান।)*

---

## 3. Production Packaging Command (macOS `.app`, `.zip`, `.dmg` তৈরি)

```bash
# Self-contained single-file osx-arm64 release + CampusMate.app + ZIP + DMG তৈরি
./scripts/package-macos.sh
```
Output lands safely inside `/Users/nishan/CampusMate/releases/` (excluded cleanly from Git via `.gitignore`).
