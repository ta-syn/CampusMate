# 04 — Data Persistence, Transactions & Backup Guide (CampusMate)

এই ডকুমেন্টে CampusMate কীভাবে অ্যাপ বন্ধ ও পুনরায় চালুর পরেও ডাটা নিরাপদে ধরে রাখে (**Persistence Lifecycle**), **Transactions** কীভাবে আংশিক (partial) সেভ ঠেকায়, আর macOS-এ নিরাপদ backup/reset কীভাবে করতে হয় তা **English + বাংলা**-তে বোঝানো হয়েছে।

---

## 1. How Data Persists Across Restarts (ডাটা কীভাবে টিকে থাকে)

1. ডাটাবেস ও অ্যাপ প্রেফারেন্স ফাইল তৈরি এবং সংরক্ষিত হয় প্রোজেক্ট ও বিল্ড ফোল্ডারের বাইরে:
   `~/Library/Application Support/CampusMate/campusmate.db` এবং `campusmate.db.prefs.json`
2. অ্যাপ চালুর সময় [App.axaml.cs](../../CampusMate/App.axaml.cs) অ্যাসিঙ্কভাবে (`InitializeDesktopShellAsync`, ন্যূনতম `2` সেকেন্ড স্প্ল্যাশসহ) ব্যাকগ্রাউন্ড থ্রেডে `IDatabaseInitializer.InitializeAsync()` কল করে, যা কেবল `MigrateAsync()` চালায় (`4` migrations: `InitialCreate`, `AddNotePinning`, `AddStudentAuthentication`, `AddStudentAvatar`) — তাই পুরোনো রেকর্ড মুছে যায় না। পাশাপাশি `AppPreferencesService` শেষ ব্যবহৃত `ThemeMode` (Light/Dark/System) ও `AutoCheckUpdates` (`true`/`false`) একই `.prefs.json` ফাইলে নিরাপদে ধরে রাখে।
3. যখন কোনো সার্ভিস `SaveChangesAsync()` বা `ExecuteInTransactionAsync(...)` চালায়, EF Core পরিবর্তনগুলো SQLite ফাইল + WAL জার্নালে ডিস্কে স্থায়ীভাবে লিখে দেয়।
4. নতুন `DbContext` খুলে কোয়েরি করলে (এমনকি অ্যাপ রিস্টার্ট করেও) আগের সব রেকর্ড পাওয়া যায় — এটি `DatabaseTests.AllEightEntities_PersistAcrossReopenedDbContext` ও `InitializeAsync_CreatesDatabaseAndAllEightTables_AndIsIdempotent` টেস্টে স্বয়ংক্রিয়ভাবে প্রমাণিত হয়েছে।

---

## 2. Timestamps Convention (`CreatedAt` & `UpdatedAt`)

সব মডেলে (`Student`, `Course`, `Assignment`, `Note`, `StudyTask`, ও creation timestamp-সহ `ClassSchedule`, `Attendance`, `Exam`) ডিফল্ট হিসেবে `DateTime.UtcNow` ব্যবহার করা হয়েছে:
- **কেন UTC?** শিক্ষার্থী ল্যাপটপের timezone পরিবর্তন করলেও বা ভ্রমণ করলেও কালানুক্রমিক (chronological) অর্ডার ঠিক থাকে; কেবল UI-তে দেখানোর সময় `.ToLocalTime()` ব্যবহার করা হয়।
- **Future CRUD Tip:** Phase 05+-এ কোনো রেকর্ড আপডেট করার সময় সংশ্লিষ্ট সার্ভিসে `entity.UpdatedAt = DateTime.UtcNow;` আপডেট করবেন।

---

## 3. Atomic Transactions & Rollback (`DatabaseService.ExecuteInTransactionAsync`)

ধরুন একটি অ্যাকশনে দুটি কাজ একসাথে করতে হবে — যেমন একটি `Course` ও তার প্রথম `ClassSchedule` সেভ করা। যদি ১ম টি সেভ হয়ে ২য় টিতে error আসে, তাহলে আংশিক ডাটা থেকে গেলে ডাটাবেস নষ্ট হয়ে যাবে!
[DatabaseService.cs](../../CampusMate/Services/DatabaseService.cs#L75-L101) এই সমস্যার সমাধান দেয়:

```csharp
await dbService.ExecuteInTransactionAsync(async ctx =>
{
    ctx.StudyTasks.Add(new StudyTask { Title = "Prepare Lab Report" });
    await ctx.SaveChangesAsync(ct);

    // নিচের ধাপে যদি কোনো error আসে, তাহলে ওপরের StudyTask-ও Rollback হবে!
    ctx.Exams.Add(new Exam { ... });
}, ct);
```

### কীভাবে কাজ করে?
- `BeginTransactionAsync()` দিয়ে SQLite transaction শুরু হয়।
- ভেতরের `operation(context)` ও `SaveChangesAsync()` সফল হলে `CommitAsync()` হয়।
- যেকোনো exception এলে `catch` ব্লক `RollbackAsync(CancellationToken.None)` চালিয়ে আগের অবস্থায় ফিরিয়ে দেয় এবং `DatabaseErrorTranslator.Translate(...)` দিয়ে নিরাপদ `DatabaseOperationException` ছোঁড়ে।

---

## 4. Test Database Isolation

অটোমেটেড টেস্ট চালানোর সময় আমরা কখনোই আসল ইউজার ডাটাবেস (`~/Library/Application Support/CampusMate/campusmate.db`) ব্যবহার করি না।
`ServiceRegistration.ConfigureServices(services, customDatabaseFilePath)`-এ `customDatabaseFilePath` প্যারামিটার দিয়ে [DatabaseTests.cs](../../CampusMate.Tests/DatabaseTests.cs) প্রতিটি টেস্টের জন্য `Path.GetTempPath()/CampusMateTests/`-এ আলাদা ইউনিক `.db` ফাইল বানায় এবং টেস্ট শেষে ডিলিট করে।

---

## 5. In-App WAL Backup, Restore & Manual Terminal Backup on macOS

### ইন-অ্যাপ ব্যাকআপ ও পুনরুদ্ধার (সবচেয়ে সহজ ও নিরাপদ):
**Settings -> Data Storage, Backup & Restore**-এ থাকা **`Export Backup...`** বোতামে চাপলে চলমান অ্যাপ থেকেই `SqliteConnection.BackupDatabase` দিয়ে WAL-নিরাপদ `.db` ফাইল সেভ হয়; আর **`Restore Backup...`** আগে SQLite হেডার, `PRAGMA quick_check` ও স্কিমা যাচাই করে নিরাপদে রিস্টোর করে অ্যাপ লক (`Logout()`) করে।

### ঐচ্ছিক ম্যানুয়াল টার্মিনাল ব্যাকআপ নিতে চাইলে:
১. CampusMate অ্যাপটি বন্ধ করুন (যাতে WAL ডাটা প্রধান ফাইলে ফ্লাশ হয়ে যায়)।
২. ফাইন্ডার বা টার্মিনালে কপি করুন:
```bash
mkdir -p ~/Desktop/CampusMate_Backup
cp "$HOME/Library/Application Support/CampusMate/campusmate.db"* ~/Desktop/CampusMate_Backup/
```

### একদম নতুন (Fresh Empty) ডাটাবেস চাইলে (Dev Reset):
১. অ্যাপ বন্ধ করুন।
২. `.db`, `.db-wal`, `.db-shm` ফাইল মুছে ফেলুন ও migration পুনরায় চালান:
```bash
rm -f "$HOME/Library/Application Support/CampusMate/campusmate.db"*
dotnet ef database update --project CampusMate/CampusMate.csproj --startup-project CampusMate/CampusMate.csproj
```
*(সতর্কতা: এতে লোকাল সব ডাটা মুছে যাবে; শুধু ডেভেলপমেন্ট পরীক্ষার সময়ই ব্যবহার করবেন।)*
