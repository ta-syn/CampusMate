# 04 — SQLite Setup & Storage Strategy (CampusMate)

এই ডকুমেন্টে **SQLite** কেন বেছে নেওয়া হয়েছে, macOS Apple Silicon-এ ডাটাবেস ফাইল কোথায় এবং কেন সংরক্ষণ করা হয়েছে, WAL মোড কীভাবে কাজ করে, আর CLI দিয়ে ডাটাবেস কীভাবে inspect করা যায় তা **English + বাংলা**-তে বোঝানো হয়েছে।

---

## 1. Why SQLite for CampusMate? (কেন SQLite?)

CampusMate একটি সিঙ্গেল-ইউজার, অফলাইন-প্রস্তুত স্টুডেন্ট লাইফ ম্যানেজার ডেস্কটপ অ্যাপ। এর জন্য SQLite আদর্শ কারণ:
- **Zero Server Setup:** PostgreSQL বা SQL Server-এর মতো আলাদা কোনো ডাটাবেস সার্ভার ইনস্টল বা চালু রাখতে হয় না।
- **Single Portable File:** পুরো ডাটাবেস একটি `.db` ফাইলের মধ্যে থাকে, সাথে ACID transaction ও foreign key support-ও পাওয়া যায়।
- **Fast Local I/O:** macOS Apple Silicon (ARM64) ডিস্কের সাথে মিলিসেকেন্ডের মধ্যে পড়া/লেখা হয়।
- **First-class EF Core Support:** `Microsoft.EntityFrameworkCore.Sqlite` (`10.0.15`) দিয়ে সহজে Code-First migrations ও LINQ চালানো যায়।

---

## 2. Database File Path Strategy (`DatabasePathProvider.cs`)

### কোথায় ফাইলটি রাখা হয়েছে?
- **macOS:** `~/Library/Application Support/CampusMate/campusmate.db`
  (উদাহরণ: `/Users/nishan/Library/Application Support/CampusMate/campusmate.db`)
- **Windows / Linux fallback:** `Environment.SpecialFolder.LocalApplicationData/CampusMate/campusmate.db`
- **Automated Tests:** টেম্পোরারি ডিরেক্টরি (`Path.GetTempPath()/CampusMateTests/campusmate_test_<guid>.db`), `ServiceRegistration.ConfigureServices(services, customDatabaseFilePath)`-এর মাধ্যমে পাস করা হয় যাতে প্রোডাকশন/ইউজার ডাটাবেসে হাত না পড়ে।

### ⚠️ একটি গুরুত্বপূর্ণ macOS `.NET` সতর্কতা!
macOS-এ `.NET`-এর `Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)` রিটার্ন করে `~/.config` — Apple-এর স্ট্যান্ডার্ড `~/Library/Application Support` নয়!
তাই [DatabasePathProvider.cs](../../CampusMate/Data/DatabasePathProvider.cs#L54-L68)-এ `OperatingSystem.IsMacOS()` চেক করে সরাসরি `Path.Combine(userHome, "Library", "Application Support", "CampusMate", "campusmate.db")` তৈরি করা হয়েছে।

### কেন প্রজেক্ট বা `bin/` ফোল্ডারে রাখা হয়নি?
- **Git Cleanliness:** প্রজেক্ট ফোল্ডারে `.db` রাখলে পার্সোনাল স্টুডেন্ট ডাটা Git-এ কমিট হয়ে যাওয়ার ঝুঁকি থাকে।
- **Rebuild Safety:** `bin/` বা `obj/`-এ রাখলে `dotnet clean` বা পুনরায় বিল্ড করার সময় শিক্ষার্থীর সব ডাটা মুছে যেত!

---

## 3. Connection String Configuration (`SqliteConnectionStringBuilder`)

`DatabasePathProvider.GetConnectionString()` হার্ডকোড করা string জোড়া না লাগিয়ে `SqliteConnectionStringBuilder` ব্যবহার করে:

| Setting | Value | Purpose (কাজ) |
|---|---|---|
| `DataSource` | Resolved `DatabaseFilePath` | সঠিক `.db` ফাইলের পুরো পাথ |
| `Mode` | `SqliteOpenMode.ReadWriteCreate` | ফাইল থাকলে পড়বে/লিখবে, না থাকলে তৈরি করবে |
| `ForeignKeys` | `true` | প্রতিটি connection-এ `PRAGMA foreign_keys = ON` নিশ্চিত করে (SQLite-এ ডিফল্ট বন্ধ থাকে!) |
| `DefaultTimeout` | `5` seconds | সাময়িক lock থাকলে ৫ সেকেন্ড অপেক্ষা করবে |

---

## 4. Write-Ahead Logging (WAL) Mode

[DatabaseInitializer.cs](../../CampusMate/Services/DatabaseInitializer.cs#L47)-এ প্রতি startup-এ চালানো হয়:
```sql
PRAGMA journal_mode=WAL;
```
**WAL কী এবং কেন দরকার?**
- সাধারণ rollback journal মোডে লেখার সময় পড়ার কাজ ব্লক হয়ে যায়।
- **WAL (Write-Ahead Logging)** মোডে পরিবর্তনগুলো আগে পাশের `campusmate.db-wal` ফাইলে লেখা হয় ও মূল `.db` থেকে একই সাথে read করা যায় — ফলে UI দ্রুত থাকে এবং হঠাৎ crash হলেও ডাটা নষ্ট হওয়ার সম্ভাবনা কমে।
- *লক্ষ্য করবেন:* `campusmate.db` ফোল্ডারে মাঝে মাঝে `campusmate.db-wal` ও `campusmate.db-shm` ফাইল দেখা যায়; ডাটাবেস কপি/ব্যাকআপ নেওয়ার সময় অ্যাপ বন্ধ করে বা এই ৩টি ফাইল একসাথে রাখা নিরাপদ।

---

## 5. Inspecting SQLite with macOS `sqlite3` CLI

macOS-এ ইতিমধ্যেই `sqlite3` (`/usr/bin/sqlite3`, বর্তমান সিস্টেমে `3.54.0`) ইনস্টল থাকে। নিচের কমান্ডগুলো দিয়ে সরাসরি টেবিল, ফরেন কি ও ইনডেক্স যাচাই করা যায়:

```bash
# ডাটাবেসের সব টেবিল দেখতে
sqlite3 "$HOME/Library/Application Support/CampusMate/campusmate.db" ".tables"

# Journal mode যাচাই করতে (wal দেখানোর কথা)
sqlite3 "$HOME/Library/Application Support/CampusMate/campusmate.db" "PRAGMA journal_mode;"

# যেকোনো টেবিলের কলাম ও schema দেখতে
sqlite3 "$HOME/Library/Application Support/CampusMate/campusmate.db" ".schema Courses"

# Foreign key নিয়ম যাচাই করতে
sqlite3 "$HOME/Library/Application Support/CampusMate/campusmate.db" "PRAGMA foreign_key_list(Assignments);"

# Applied migrations দেখতে
sqlite3 "$HOME/Library/Application Support/CampusMate/campusmate.db" "SELECT * FROM __EFMigrationsHistory;"
```

---

## 6. Installed Packages & Tooling Versions

| Package / Tool | Verified Version | Where Configured |
|---|---|---|
| `Microsoft.EntityFrameworkCore.Sqlite` | `10.0.15` | [CampusMate.csproj](../../CampusMate/CampusMate.csproj) |
| `Microsoft.EntityFrameworkCore.Design` | `10.0.15` | [CampusMate.csproj](../../CampusMate/CampusMate.csproj) |
| `dotnet-ef` global CLI tool | `10.0.15` | Global `.NET` tool (`dotnet tool list -g`) |
| `sqlite3` CLI (macOS) | `3.54.0` | `/usr/bin/sqlite3` |
