# 09 — Performance & Resource Review (English + বাংলা)

> **পারফরম্যান্স, ডাটাবেস স্কেল ও মেমোরি হাইজিন রিপোর্ট**
> Measures CampusMate query execution across a realistic `1,095+`-row SQLite workload and verifies zero memory leaks across repeated navigation transitions using `WeakReference` + .NET Garbage Collection tests.
> *(বাংলা সারসংক্ষেপ: ১০-২০টি ডেটায় যেকোনো অ্যাপ দ্রুত চলে—কিন্তু হাজারের বেশি রেকর্ড জমলে স্লো হয়ে যায় কি না এবং বারবার পেজ বদলালে RAM বাড়তেই থাকে কি না তা এই প্রজেক্টে সরাসরি কোড দিয়ে মেপে ও `BUG-01`/`BUG-02`/`BUG-08` সমাধান করে প্রমাণ করা হয়েছে।)*

---

## 1. Large-Dataset Latency Benchmark (`1,095` Rows Across `6` SQLite Tables)

In [QualityAssuranceTests.LargeDatasetPerformance_HandlesOverOneThousandRecordsPromptly](../../CampusMate.Tests/QualityAssuranceTests.cs):
- **Dataset Seeded into Isolated SQLite:** `15` courses, `250` attendance logs, `150` assignments, `80` exams, `300` notes (`10` pinned), and `300` study tasks (`1,095` total relational records).
- **Measured Execution:**
  - Filtering `300` notes via SQL `LIKE "Indexing"` (`NoteService.GetNotesAsync`) **AND** loading the 8-table Dashboard snapshot (`DashboardService.GetDashboardSnapshotAsync`) completed well inside the `2,000 ms` threshold (**the complete setup + seeding + search + aggregation + assertion run executed inside `~1 s` VSTest test duration**).
- **বাংলা ব্যাখ্যা:** `১,০৯৫`টি রো ডাটাবেসে ঢুকিয়ে সার্চ এবং ড্যাশবোর্ডের ৮-টেবিল সামারি একসাথে চালালেও পুরো কাজ `২ সেকেন্ড`-এর অনেক নিচে (`~১ সেকেন্ড` টেস্ট টাইম) সম্পন্ন হয়েছে।

---

## 2. Memory & Connection Improvements Verified in Code (মেমোরি ও কানেকশন সুরক্ষা)

1. **`BUG-02` & `BUG-08` Eliminated Transient Page Memory Leaks:**
   - Added `public virtual void OnNavigatedFrom()` on [BaseViewModel.cs](../../CampusMate/ViewModels/BaseViewModel.cs), invoked automatically by [NavigationService.cs](../../CampusMate/Services/NavigationService.cs) on route switches.
   - `SettingsViewModel` unsubscribes from singleton `IThemeService.ThemeChanged` immediately upon leaving, and all 6 search/filter ViewModels cancel and dispose `_queryCts` tokens.
   - Removed `IDisposable` from root-DI transient ViewModels so Microsoft DI's `_disposables` list never holds old visited pages alive until app quit (`Assert.False(settingsWeakRef.TryGetTarget(out _))` passes!).
   - *(বাংলা: পেজ ছেড়ে যাওয়ার পরও যেন `ThemeChanged` ইভেন্ট বা `IDisposable` রুট DI পুরোনো ভিউমডেল মেমোরিতে আটকে না রাখে, সেজন্য `OnNavigatedFrom()` হুক যোগ করে `WeakReference` দিয়ে GC প্রমাণ করা হয়েছে।)*
2. **`BUG-01` Fixed EF Core Connection Ownership:**
   - Removed premature `await using` around borrowed `context.Database.GetDbConnection()`, keeping `await using` strictly on `DbCommand`. *(কানেকশন আগেভাগে বন্ধ হওয়া থামানো হয়েছে।)*
3. **EF Core Query Hygiene Already Active:**
   - Read-only UI queries apply `.AsNoTracking()`, eager `.Include(...)`, and $O(N)$ `.GroupBy(...)` dictionary grouping rather than issuing per-row N+1 SQL loops. *(হালকা ট্র্যাকিং-মুক্ত কুয়েরি ও N+1 লুপমুক্ত এগ্রিগেশন।)*

---

## 3. Phases XI–XII Scalability Upgrades Completed (`1105976`)
Beyond the Phase 09 baseline (`1,095`-row benchmark `< 2s`), Phases XI–XII eliminated all single-query scaling bottlenecks:
- **True SQL Pagination:** `PagedResult<T>`, `SqliteQueryExtensions` (`ExecutePagedAsync` / `SlicePaged`), and `<components:PagerBar />` bound memory and rendering cleanly across **Assignments**, **Exams**, **Study Planner**, **Notes**, and **Attendance History**.
- **Compiled Queries, Virtualization & Compaction:** `CampusMateCompiledQueries` (`EF.CompileAsyncQuery`), concurrent Dashboard `Task.WhenAll` snapshots with lightweight SQL projections, cached `JsonSerializerOptions`, `VirtualizingStackPanel`, `COLLATE NOCASE` indexes, and `DatabaseService.CompactAndOptimizeAsync` (`wal_checkpoint(TRUNCATE)` + `optimize` + `VACUUM` + 90-day `SyncTombstone` pruning). *(বাংলা: হাজারের বেশি ডেটাতেও যেন ধীর না হয়, সেজন্য সত্যিকারের SQL পেজিনেশন ও কম্পাইল্ড কুয়েরি যুক্ত করা হয়েছে।)*
