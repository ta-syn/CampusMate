# 09 — Database & SQLite Testing Guide (Audit Results)

All database tests execute against genuine **SQLite (`Microsoft.EntityFrameworkCore.Sqlite 10.0.15`, WAL mode, `ForeignKeys=True`)** rather than in-memory mock providers.

---

## 1. Database Verification Matrix

| Area Verified | Test Class | Result |
|---|---|---|
| macOS AppData Path (`~/Library/Application Support/CampusMate/campusmate.db`) | [DatabaseTests.cs](../CampusMate.Tests/DatabaseTests.cs) | Passed (outside `/bin/` & `/obj/`) |
| Schema Creation (`8` tables, `2` migrations) & Idempotent Re-Init | [DatabaseTests.cs](../CampusMate.Tests/DatabaseTests.cs), [QualityAssuranceTests.cs](../CampusMate.Tests/QualityAssuranceTests.cs) | Passed |
| `DbConnection` Ownership After `InitializeAsync` & `CheckConnectionAsync` (`BUG-01`) | [QualityAssuranceTests.cs](../CampusMate.Tests/QualityAssuranceTests.cs) | Passed |
| Unique Constraints (`Students.StudentId/Email`, `Courses.CourseCode`, `Attendances.(CourseId, ClassDate)`) | [DatabaseTests.cs](../CampusMate.Tests/DatabaseTests.cs) | Passed (`DatabaseErrorKind.DuplicateRecord`) |
| Check Constraints (`CreditHours > 0 && <= 10`, `EndTime > StartTime`) | [DatabaseTests.cs](../CampusMate.Tests/DatabaseTests.cs) | Passed (`DatabaseErrorKind.ConstraintViolation`) |
| `DeleteBehavior.Restrict` vs `DeleteBehavior.SetNull` (`Notes`) | [DatabaseTests.cs](../CampusMate.Tests/DatabaseTests.cs), [NotesManagementTests.cs](../CampusMate.Tests/NotesManagementTests.cs) | Passed |
| Explicit Transaction Rollback (`ExecuteInTransactionAsync`) | [DatabaseTests.cs](../CampusMate.Tests/DatabaseTests.cs) | Passed |
| Reopened `DbContext` & Brand-New `ServiceProvider` Restart Persistence | All feature suites + [QualityAssuranceTests.cs](../CampusMate.Tests/QualityAssuranceTests.cs) | Passed |

---

## 2. EF Core Pitfalls Audited Clean
- **Long-lived `DbContext`:** Avoided; every service resolves short-lived instances via `IDbContextFactory<CampusMateDbContext>`.
- **Premature Connection Disposal (`BUG-01`):** Fixed by removing `await using` around `context.Database.GetDbConnection()` in `DatabaseInitializer` & `DatabaseService`.
- **N+1 Queries:** Prevented using eager `.Include(x => x.Course)` and single-pass `.GroupBy(...)` in `AttendanceService` & `DashboardService`.
- **SQL `LIKE` Wildcard Leakage (`BUG-04`):** Fixed across all 6 search services via `AcademicValidators.BuildContainsLikePattern`.
