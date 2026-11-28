# 09 — Database & SQLite Testing Audit (English + বাংলা)

> **ডাটাবেস ও SQLite ইন্টিগ্রেশন টেস্টিং অডিট রিপোর্ট**  
> All database verification executes directly against real **SQLite (`Microsoft.EntityFrameworkCore.Sqlite 10.0.15`, `WAL` mode, `ForeignKeys=True`)** on isolated temporary files — never mocked `EF.InMemoryDatabase`.  
> *(বাংলা সারসংক্ষেপ: `InMemory` ডাটাবেস ব্যবহার না করে আসল SQLite ফাইলের ওপর সব টেস্ট চালানো হয়েছে—যাতে ফরেন-কি `Restrict`/`SetNull`, ইউনিক ইনডেক্স, `CHECK` সীমা এবং রি-স্টার্ট পারসিস্টেন্স শতভাগ বাস্তব অ্যাপের মতোই প্রমাণিত হয়।)*

---

## 1. Verified Database Test Matrix (পরীক্ষিত ডাটাবেস নিয়মাবলি)

| Area Tested (পরীক্ষিত ক্ষেত্র) | Test Suite | Observed Result & Explanation (EN + বাংলা) |
|---|---|---|
| **AppData Path Isolation** (`~/Library/Application Support/CampusMate/campusmate.db`) | [DatabaseTests.cs](../../CampusMate.Tests/DatabaseTests.cs) | Passed — guarantees DB never spawns inside `/bin/`, `/obj/`, or Git folders. *(কোড রিবিল্ড করলেও আসল ডাটা মুছে যায় না।)* |
| **Schema Creation (`8` Tables, `2` Phase-09 Migrations -> `4` Final)** | [DatabaseTests.cs](../../CampusMate.Tests/DatabaseTests.cs), [QualityAssuranceTests.cs](../../CampusMate.Tests/QualityAssuranceTests.cs) | Passed — calling `InitializeAsync()` repeatedly on populated DB applies `0` destructive edits & preserves rows (`InitialCreate`, `AddNotePinning`, `AddStudentAuthentication`, `AddStudentAvatar`). *(একাধিকবার চালু হলেও ডাটা অক্ষত থাকে।)* |
| **Connection Ownership Safety (`BUG-01`)** | [QualityAssuranceTests.cs](../../CampusMate.Tests/QualityAssuranceTests.cs) | Passed — borrowed `DbContext.Database.GetDbConnection()` is never disposed prematurely via `await using`. *(পরবর্তী কোয়েরিতে `ObjectDisposedException` আসে না।)* |
| **Unique Indexes** (`StudentId`, `Email`, `CourseCode`, `(CourseId, ClassDate)`) | [DatabaseTests.cs](../../CampusMate.Tests/DatabaseTests.cs) | Passed — SQLite error `19` maps accurately to `DatabaseErrorKind.DuplicateRecord`. *(একই আইডি বা কোডে ডুপ্লিকেট ঢুকতে পারে না।)* |
| **SQLite `CHECK` Constraints** (`CreditHours > 0 && <= 10`, `EndTime > StartTime`) | [DatabaseTests.cs](../../CampusMate.Tests/DatabaseTests.cs) | Passed — direct `DbContext` inserts violating bounds throw `DatabaseErrorKind.ConstraintViolation` even outside UI validators. *(ডাটাবেস লেভেলেও ভুল ডাটা আটকায়।)* |
| **`DeleteBehavior.Restrict` vs `DeleteBehavior.SetNull`** | [DatabaseTests.cs](../../CampusMate.Tests/DatabaseTests.cs), [NotesManagementTests.cs](../../CampusMate.Tests/NotesManagementTests.cs) | Passed — blocks deleting Courses owning coursework (`Restrict`), while setting `Note.CourseId = null` safely (`SetNull`). *(অ্যাটেনডেন্স থাকে, নোট আলাদা টিকে থাকে।)* |
| **Explicit Transaction Rollback** (`ExecuteInTransactionAsync`) | [DatabaseTests.cs](../../CampusMate.Tests/DatabaseTests.cs) | Passed — mid-transaction exceptions roll back all inserts cleanly (`0` partial rows saved). *(অর্ধেক সেভ হয়ে ডাটাবেস নষ্ট হয় না।)* |
| **Cold Restart Persistence** | [QualityAssuranceTests.cs](../../CampusMate.Tests/QualityAssuranceTests.cs) | Passed — Session 1 writes -> container disposes -> fresh Session 2 loads identical Dashboard & entity counts cleanly. *(অ্যাপ বন্ধ করে খুললেও সব তথ্য ফিরে আসে।)* |

---

## 2. EF Core Anti-Patterns Explicitly Audited & Eliminated (এড়িয়ে চলা ভুলসমূহ)

- **Long-lived Singleton `DbContext`:** Avoided via short-lived `IDbContextFactory<CampusMateDbContext>` instances created and disposed per service method. *(দীর্ঘস্থায়ী কন্টেক্সটের বদলে প্রতিবার ছোট কন্টেক্সট খোলা হয়।)*
- **N+1 SQL Loops:** Prevented cleanly with eager `.Include(x => x.Course)` joins and single-pass `.GroupBy(...)` dictionary grouping. *(লুপের ভেতরে আলাদা কুয়েরি চালানো হয়নি।)*
- **SQLite `LIKE` Wildcard Injection (`BUG-04`):** Escaped via `AcademicValidators.BuildContainsLikePattern` (`\` first, then `%` and `_`) + `ESCAPE '\'`. *(বিশেষ চিহ্ন ওয়াইল্ডকার্ড হিসেবে কাজ করে না।)*
- **Destructive `EnsureDeleted()` Calls:** Confirmed `0` calls in runtime code — additive migrations preserve student rows cleanly. *(কখনোই ইউজারের ডাটাবেস মুছে ফেলা হয় না।)*
