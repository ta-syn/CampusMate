# ULTIMATE UNUSED FILES & DEAD CODE AUDIT (`1105976`)

> **Audit Scope:** Static + runtime usage verification across all **`234` `.cs` app files**, **`54` `.axaml` files**, **`3` graphic assets**, **`31` test `.cs` files**, and **`135` repository `.md` docs**.

---

## 1. Dead Code, Duplication & Artifact Cleanup Completed Across Phases I–XII

| Artifact / Pattern | Location | Resolution Applied |
|---|---|---|
| Duplicated page boilerplate across `8` ViewModels (`620–892`L) | `CampusMate/ViewModels/` | Extracted shared `WorkspacePageViewModelBase` & `FilterableQueryCoordinator`, removing per-VM duplication. |
| Repeated DB exception translation boilerplate | `CampusMate/Services/*` | Consolidated into `DatabaseErrorTranslator.ExecuteAsync` and added cooperative `OperationCanceledException` guards. |
| Repeated `JsonSerializerOptions` allocations & hot LINQ overhead | `CampusMate/Data/`, `Services/` | Centralized cached `JsonSerializerOptions` instances and added `CampusMateCompiledQueries` (`EF.CompileAsyncQuery`). |
| Unused legacy resources (`IconBrandCap`, `PlannedCapabilities`, `SectionTag`, `ApplyFiltersAndSortAsync`, redundant `using`) | `Icons.axaml`, `PageViewModelBase.cs`, `CoursesViewModel.cs`, `CourseListItem.cs` | Removed cleanly with `0` remaining callers (`dotnet build` **`0` warnings** under `latest-recommended` analyzers). |
| Broken relative database path reference in testing docs | `docs/reference/DATABASE_TESTING_GUIDE.md` | Replaced with accurate runtime AppData path explanation (tests never use a relative repo database file). |

---

## 2. Retained Intentional Infrastructure

- `CampusMateDbContextFactory`: Design-time factory used by `dotnet ef migrations`.
- Legacy enum members in `DatabaseEnums.cs` (`AssignmentStatus.Completed`, `ExamType.LabTest`): Preserved intentionally for backward SQLite row compatibility across `9` additive migrations.
- `AvaloniaUI.DiagnosticsSupport`: Conditionally included exclusively in `Debug` builds inside `CampusMate.csproj`.
- Zero leftover `.orig`/`.bak` files, zero orphaned Views/ViewModels, and **`0` vulnerable NuGet packages** (`dotnet list package --vulnerable --include-transitive`).
