# 04 — EF Core Migrations Guide (CampusMate)

এই ডকুমেন্টে **Code-First Migrations** কীভাবে কাজ করে, Phase 04-এ `InitialCreate` কীভাবে তৈরি ও প্রয়োগ করা হয়েছে, `MigrateAsync()` বনাম `EnsureCreated()` পার্থক্য, আর ভবিষ্যতে মডেল পরিবর্তন হলে নিরাপদ migration ধাপগুলো **English + বাংলা**-তে বর্ণনা করা হয়েছে।

---

## 1. What Are Migrations? (মাইগ্রেশন কী ও কেন প্রয়োজন?)

আপনি যখন C# Entity ক্লাস বা Fluent API কনফিগারেশনে কোনো পরিবর্তন আনেন, তখন সেই পরিবর্তনের সাথে SQLite টেবিলের কাঠামো (schema) সিঙ্ক রাখতে হয়।
**EF Core Migrations** আপনার Entity ও আগের **Snapshot**-এর তুলনা করে ধাপে ধাপে C# এবং SQL স্ক্রিপ্ট জেনারেট করে:
- **নতুন টেবিল যোগ করে (`CreateTable`)**, পুরোনো ডাটা না মুছে।
- ইতিমধ্যে Applied migration-গুলোর রেকর্ড রাখে SQLite-এর `__EFMigrationsHistory` টেবিলে।

---

## 2. Migration Artifacts in CampusMate (`9` Additive Migrations + Snapshot)

`CampusMate/Data/Migrations/` ফোল্ডারে সর্বমোট **৯টি Code-First additive migration** এবং `CampusMateDbContextModelSnapshot.cs` রয়েছে:

1. **`20261128153532_InitialCreate.cs`:** প্রাথমিক ৮টি টেবিল (`Courses`, `Students`, `StudyTasks`, `Assignments`, `Attendances`, `ClassSchedules`, `Exams`, `Notes`), foreign keys, check constraints ও unique indexes তৈরি করে।
2. **`20261128164359_AddNotePinning.cs` (Phase 08):** `Notes` টেবিলে `IsPinned` (`INTEGER NOT NULL DEFAULT 0`) ও `IX_Notes_IsPinned_UpdatedAt` index যোগ করে।
3. **`20261128185430_AddStudentAuthentication.cs`:** `Students` টেবিলে `PasswordHash` (`TEXT`, MaxLength `256`) ও `PasswordSalt` (`TEXT`, MaxLength `128`) যোগ করে যাতে পুরোনো প্রোফাইলও ডাটা না হারিয়ে পাসওয়ার্ড সেট করতে পারে।
4. **`20261128205739_AddStudentAvatar.cs`:** `Students` টেবিলে nullable `AvatarData` (`BLOB`) কলাম যোগ করে প্রোফাইল ছবি সংরক্ষণ করে।
5. **`20261201140837_AddPhaseTwoPerfAndSecurity.cs`:** Auth lockout / recovery metadata, `COLLATE NOCASE` ও পারফরম্যান্স ইনডেক্স যুক্ত করে।
6. **`20261201145439_AddPhaseThreeAcademicIntelligence.cs`:** **`Semesters`** টেবিল, কোর্স ও অ্যাকাডেমিক মডিউলের সেমিস্টার/গ্রেড/মাল্টি-সেশন অ্যাটেনডেন্স `(CourseId, ClassDate, SessionType)` এবং লিংকড `StudyTask` স্কিমা যোগ করে।
7. **`20261201152757_AddPhaseFourRichWorkspace.cs`:** Pomodoro সেশন লগ, Markdown নোট ট্যাগ/ফ্ল্যাশকার্ড এবং রিচ ওয়ার্কস্পেস কলাম/ইনডেক্স যুক্ত করে।
8. **`20261201173355_AddPhaseTenCheckConstraintsAndIndexes.cs`:** **১২টি DB-level `CHECK` constraint** এবং `IX_Notes_CourseId_UpdatedAt` কম্পোজিট ইনডেক্স যুক্ত করে।
9. **`20261201180314_AddPhaseTwelveSyncIdsAndTombstones.cs`:** সব **৮টি synced entity**-তে অপরিবর্তনীয় `Guid SyncId` কলাম (RFC-4122 ব্যাকফিল ও unique index-সহ) এবং **`SyncTombstones`** টেবিল যুক্ত করে।
10. **Designer files (`9`) & `CampusMateDbContextModelSnapshot.cs`:** সর্বশেষ সম্পূর্ণ ১০-টেবিল মডেলের snapshot ও প্রতিটি migration-এর মেটাডাটা।

### EF Core 10 System Tables inside `campusmate.db`
- `__EFMigrationsHistory`: রান হওয়া ৯টি migration-এর রেকর্ড সংরক্ষণ করে।
- `__EFMigrationsLock`: EF Core 10 concurrency lock টেবিল। user table গণনায় `name NOT LIKE '__EFMigrations%'` ফিল্টার ব্যবহৃত হয়।

---

## 3. Why `MigrateAsync()` Instead of `EnsureCreated()` or `EnsureDeleted()`?

| Method | Behaviour (আচরণ) | Verdict in CampusMate |
|---|---|---|
| **`context.Database.MigrateAsync()`** | ডাটাবেস না থাকলে বানায়, আর থাকলে শুধু নতুন pending migration চালায় — পুরোনো ডাটা অক্ষত থাকে | ✅ **ব্যবহৃত** ([DatabaseInitializer.cs](../../CampusMate/Services/DatabaseInitializer.cs#L44)) |
| `EnsureCreated()` | ফাঁকা ডাটাবেসে একবার টেবিল বানায়, কিন্তু `__EFMigrationsHistory` লেখে না; ভবিষ্যতে নতুন কলাম যোগ করতে গেলে ভেঙে যায় | ❌ ব্যবহার করা হয়নি |
| `EnsureDeleted()` | পুরো `.db` ফাইল ডিলিট করে সব ডাটা মুছে দেয়! | ⛔ অ্যাপ startup-এ **কঠোরভাবে নিষিদ্ধ** |

---

## 4. Generating & Applying Migrations (কমান্ড রেফারেন্স)

সব `dotnet ef` কমান্ড সল্যুশন রুট (`/Users/nishan/CampusMate`) থেকে চালাবেন:

```bash
# ১. টুল ভার্সন যাচাই (EF Core package 10.0.15-এর সাথে মিল থাকতে হবে)
dotnet ef --version

# ২. প্রথম বা নতুন Migration তৈরি (উদাহরণ)
dotnet ef migrations add InitialCreate \
  --project CampusMate/CampusMate.csproj \
  --startup-project CampusMate/CampusMate.csproj \
  --output-dir Data/Migrations

# ৩. ডাটাবেসে Migration প্রয়োগ
dotnet ef database update \
  --project CampusMate/CampusMate.csproj \
  --startup-project CampusMate/CampusMate.csproj

# ৪. Migration স্ট্যাটাস দেখা (Applied / Pending)
dotnet ef migrations list \
  --project CampusMate/CampusMate.csproj \
  --startup-project CampusMate/CampusMate.csproj
```

---

## 5. How to Add a Schema Change Safely in Phase 05+

ধরুন ভবিষ্যতে `Course` টেবিলে `ColorHex` কলাম যোগ করতে চান:
1. `Course.cs`-এ `public string? ColorHex { get; set; }` যোগ করুন।
2. `CourseConfiguration.cs`-এ `builder.Property(c => c.ColorHex).HasMaxLength(16);` দিন।
3. `dotnet ef migrations add AddCourseColorHex --project CampusMate/CampusMate.csproj --startup-project CampusMate/CampusMate.csproj --output-dir Data/Migrations` চালান।
4. তৈরি হওয়া migration ফাইলটি রিভিউ করে `dotnet ef database update ...` চালান (অথবা অ্যাপ চালু করলেই `MigrateAsync()` আপনা-আপনি আপডেট করে নেবে)।
5. কখনোই আগের applied migration ফাইল এডিট বা মুছে দেবেন না — সবসময় নতুন migration যোগ করবেন।
