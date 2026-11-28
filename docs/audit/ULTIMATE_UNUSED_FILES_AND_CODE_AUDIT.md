# ULTIMATE UNUSED FILES & DEAD CODE AUDIT (Phase 8)

> **Audit Scope:** Full static + usage verification across all `160` `.cs` (`CampusMate/`), `50` `.axaml`, `3` graphic assets, `20` test `.cs` files, and `123` pre-existing Markdown guides (`CampusMate.sln`).

---

## 1. Dead / Unused Code & Assets Found & Removed

| Artifact / Identifier | Location | Evidence It Was Unused | Action Taken |
|---|---|---|---|
| `<StreamGeometry x:Key="IconBrandCap">` | [CampusMate/Styles/Icons.axaml](../../CampusMate/Styles/Icons.axaml) | `0` XAML `{StaticResource IconBrandCap}` or C# `IconResourceConverter` references remained after switching Auth/Sidebar branding to [brand-mark.png](../../CampusMate/Assets/brand-mark.png). | **Deleted** unused geometry resource cleanly. |
| `PageViewModelBase.SectionTag`, `PlannedPhase`, `PlannedCapabilities` (+ unused constructor params) | [PageViewModelBase.cs](../../CampusMate/ViewModels/PageViewModelBase.cs) & all `10` page ViewModel subclasses | Phase 02 prototyping fields left over after retiring `PageShellControl.axaml`; cross-codebase grep confirmed `0` UI/XAML bindings and `0` active C#/test consumers (only `Title`, `Subtitle`, `Description`, `Section` are bound in views & tests). | **Deleted** properties and simplified all `10` subclass `: base(...)` constructor chains. |
| `CoursesViewModel.ApplyFiltersAndSortAsync` | [CoursesViewModel.cs](../../CampusMate/ViewModels/CoursesViewModel.cs) | Duplicate helper wrapper with `0` callers (live UI uses `LoadCoursesAsync` / `TriggerFilterReload`). | **Removed** dead helper cleanly. |
| `CourseListItem.cs` self `using` directive | [CourseListItem.cs](../../CampusMate/Models/CourseListItem.cs) | `using CampusMate.Models;` inside `namespace CampusMate.Models;` was redundant. | **Removed** redundant `using`. |
| Obsolete `"future"` comments | [LoadingState.axaml.cs](../../CampusMate/Views/Components/LoadingState.axaml.cs), [SummaryCard.axaml.cs](../../CampusMate/Views/Components/SummaryCard.axaml.cs) | Comments referenced pre-Phase-04 `"future SQLite"` loading. | **Updated** comments to match current production roles. |

---

## 2. Suspected Candidates Audited & Proven Actively Used (Retained)

Several helpers initially appeared lightly referenced in `Views` because they serve services, EF tooling, or unit tests directly — each was verified active before retaining:

| Candidate | Why Retained (Exact Verified Callers / Role) |
|---|---|
| `IDashboardPreviewService` / `PageShellControl.axaml` | Verified **already removed** in Phases 09–10 (`0` residual files exist); `DashboardMetric` record inside [DashboardPreviewModels.cs](../../CampusMate/Models/DashboardPreviewModels.cs) is actively used by `DashboardService` & `DashboardViewModel`. |
| [CampusMateDbContextFactory.cs](../../CampusMate/Data/CampusMateDbContextFactory.cs) | Invoked reflectively by `dotnet ef migrations` & `dotnet ef database update` (`IDesignTimeDbContextFactory<CampusMateDbContext>`). |
| `AcademicValidators.TryParseCreditHours` & `AvatarImageCodec.TryValidateImageBytes` | Actively called internally by `AcademicValidators.ValidateCourseForm` and `AvatarImageCodec.TryDecodeAndNormalizePng`. |
| [AppStyles.axaml](../../CampusMate/Styles/AppStyles.axaml) (`10`L) + `Styles/Sections/*.axaml` (`4` modular style files) | Automated cross-check across all `50` `.axaml` files & `*.cs` (`Classes.Set`) confirmed **`0` unused style classes**, plus duplicate `ResolveTopLevel()` extracted into [TopLevelResolver.cs](../../CampusMate/Infrastructure/TopLevelResolver.cs). |
| `ObsidianLight.axaml` & `ObsidianDark.axaml` (`163` keys each) | Key-set comparison confirmed **`163 / 163` exact parity** consumed by `AppStyles.axaml` and Avalonia `Fluent2` control theme lookups. |
| `Assets/` (`CampusMate.icns`, `campusmate.ico`, `brand-mark.png`) | `.icns` bundled by [package-macos.sh](../../scripts/package-macos.sh) into Finder bundle; `.ico` loaded by `Window.Icon`; `brand-mark.png` rendered in `MainWindow.axaml` & `AuthView.axaml` and checked in `HeadlessUiRenderTests`. |
| Legacy enum values `AssignmentStatus.Completed` (`3`) & `ExamType.LabTest` | Retained intentionally in [DatabaseEnums.cs](../../CampusMate/Models/DatabaseEnums.cs) so Phase 04 serialized SQLite rows & `DatabaseTests` stay 100% compatible without data corruption. |

---

## 3. Clean-State Check

- Zero leftover temporary backup files (`.orig`, `.bak`, `*~`), `0` orphaned Views/ViewModels, `0` untracked generated assets inside `CampusMate/`, and `0` NuGet unused heavy dependencies detected (`AvaloniaUI.DiagnosticsSupport` cleanly guarded under `Condition="'$(Configuration)' == 'Debug'"`).
