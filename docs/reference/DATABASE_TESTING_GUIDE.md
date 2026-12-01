# 04 — Database Testing Guide (CampusMate)

এই ডকুমেন্টে CampusMate-এর ডাটাবেস টেস্ট স্যুট ([DatabaseTests.cs](../../CampusMate.Tests/DatabaseTests.cs)), টেম্পোরারি ডাটাবেস আইসোলেশন কৌশল এবং `.NET` / `xunit.v3` টেস্ট চালানোর নিয়ম **English + বাংলা**-তে বর্ণনা করা হয়েছে।

---

## 1. Golden Rule of Database Testing: Never Touch Real User Data

ডাটাবেস টেস্ট চালানোর সময় কখনোই ব্যবহারকারীর আসল `~/Library/Application Support/CampusMate/campusmate.db` ফাইলে ডাটা লেখা বা মোছা উচিত নয়!
CampusMate-এ [ServiceRegistration.ConfigureServices](../../CampusMate/Infrastructure/ServiceRegistration.cs#L16-L18) অপশনাল প্যারামিটার `string? customDatabaseFilePath = null` গ্রহণ করে।

`DatabaseTests` কনস্ট্রাক্টর প্রতিটি টেস্ট রানারের জন্য ইউনিক টেম্পোরারি ফাইল তৈরি করে:
```csharp
_tempDbPath = Path.Combine(
    Path.GetTempPath(),
    "CampusMateTests",
    $"campusmate_test_{Guid.NewGuid():N}.db");

var services = new ServiceCollection();
ServiceRegistration.ConfigureServices(services, _tempDbPath);
_provider = services.BuildServiceProvider();
```
এবং `Dispose()` মেথডে `_provider.Dispose()` শেষে `${_tempDbPath}*` (`.db`, `.db-wal`, `.db-shm`) পরিষ্কার করে।

---

## 2. Verified Database & SQLCipher Test Suites (`176` Total Tests)

Phase 04-এর `6`টি প্রাথমিক `DatabaseTests` বেসলাইন থেকে শুরু করে এখন **`DatabaseTests.cs`**, **`PhaseNineSyncTransactionsAndStressTests.cs`**, **`PhaseTenDatabaseAndSecurityTests.cs`**, **`PhaseElevenPagingAndPerformanceTests.cs`**, এবং **`PhaseTwelveSyncIdsUxAndReadinessTests.cs`**-সহ **`29`টি টেস্ট স্যুইটে মোট `176 / 176` টেস্ট** পাস করে (SQLCipher keyfile/upgrade, `0600` ACLs, `12` CHECK constraints, atomic batch transactions, SQL `PagerBar` paging, `SyncId` + `SyncTombstone` `.cmvault` merge, WAL backup/restore, ও Skia rendering)। বিস্তারিত দেখুন [`09_DATABASE_TESTING.md`](../phase-09/09_DATABASE_TESTING.md), [`10_BACKUP_AND_DATA_SAFETY.md`](../phase-10/10_BACKUP_AND_DATA_SAFETY.md), এবং [`10_FINAL_TEST_REPORT.md`](../phase-10/10_FINAL_TEST_REPORT.md)-এ:

| Test Method | What It Verifies (কী যাচাই করে?) |
|---|---|
| `DefaultDatabasePath_PointsToApplicationDataOutsideSourceAndBuildFolders` | Default DB path `campusmate.db` দিয়ে শেষ হয়, `/bin/` বা `/obj/`-এ নয়, এবং macOS-এ `Library/Application Support/CampusMate`-এ থাকে (`%LocalAppData%\CampusMate` Windows-এ) |
| `InitializeAsync_CreatesDatabaseAndAllTables_AndIsIdempotent` *(initial `8` -> expanded to `10` tables + `9` migrations)* | `InitializeAsync()` সব user table + `__EFMigrationsHistory` বানায়, ডাটা ইনসার্টের পর দ্বিতীয়বার `InitializeAsync()` চালালেও ডাটা অক্ষত থাকে (**idempotent & non-destructive**) |
| `AllEntities_PersistAcrossReopenedDbContext` | এনটিটিসমূহ লিখে `DbContext` বন্ধ করে নতুন SQLCipher-এনক্রিপ্টেড `DbContext` খুলে `.Include(...)` সহ সব ডাটা পড়া যায় |
| `UniqueAndCheckConstraints_RejectInvalidOrDuplicateDataWithFriendlyExceptions` | ডুপ্লিকেট `StudentId`, ডুপ্লিকেট `(CourseId, ClassDate, SessionType)` অ্যাটেনডেন্স -> `DuplicateRecord`; `CHECK` লঙ্ঘনে -> `ConstraintViolation` |
| `DeleteBehaviorsAndTransactions_EnforceReferentialIntegrityAndRollback` | `DeleteBehavior.Restrict` অ্যাসাইনমেন্ট থাকা কোর্স ডিলিট আটকায় (`ForeignKeyConstraint`); `DeleteBehavior.SetNull` কোর্স ডিলিট করে `Note`-কে `CourseId = null` রেখে বাঁচিয়ে দেয়; `ExecuteInTransactionAsync` ব্যর্থ হলে আগের সেভও **Rollback** করে |
| `InvalidDatabasePath_ThrowsUserFriendlyDatabaseOperationException` | অসম্ভব ফাইল পাথে `InitializeAsync()` চালালে raw exception না দিয়ে নিরাপদ `DatabaseOperationException` দেয় ও `LastErrorMessage` সেট করে |

---

## 3. Running & Inspecting Tests (`xunit.v3` Notes)

```bash
cd /Users/nishan/CampusMate

# পুরো সল্যুশন বিল্ড (0 warnings প্রত্যাশিত)
dotnet build CampusMate.sln

# সব অটোমেটেড টেস্ট চালানো (UI + DB + CRUD)
dotnet test CampusMate.sln --verbosity normal

# শুধু DatabaseTests ফিল্টার করে চালানো
dotnet test CampusMate.sln --filter "FullyQualifiedName~DatabaseTests"
```

### ⚠️ `xunit.v3` (`3.2.2`) ও `CampusMate.Tests.csproj` টিপস:
1. **`xUnit1051` Analyzer:** `xunit.v3` সব async EF Core ও সার্ভিস কলে `TestContext.Current.CancellationToken` পাস করার পরামর্শ দেয় যাতে টেস্ট টাইমআউট হলে ক্যান্সেলেশন ঠিকমতো কাজ করে।
2. **`MSB3277` Version Conflict Prevention:** [CampusMate.Tests.csproj](../../CampusMate.Tests/CampusMate.Tests.csproj#L13)-এ `Microsoft.Extensions.Logging.Abstractions` (`10.0.15`) পিন করা আছে যাতে EF Core 10 ও `xunit.v3`-এর ট্রানজিটিভ `8.0.0` ভার্সনের মধ্যে কোনো assembly conflict না হয়।
