# 09 — Complete Testing Strategy (CampusMate QA — English + বাংলা)

> **পাঁচ-স্তরের সফটওয়্যার টেস্টিং পিরামিড (Five-Tier Testing Pyramid)**  
> CampusMate combines fast pure Unit Tests, genuine isolated SQLite Integration Tests, Headless Skia UI Verification, Automated Regressions, and Reproducible Manual Checklists rather than relying on fragile UI hacks or fake EF `InMemoryDatabase` providers.

**বাংলা মূল ধারণা:**  
একটি ডেস্কটপ অ্যাপ কেবল এক ধরনের টেস্ট দিয়ে পুরোপুরি নিরাপদ হয় না। যেমন: গণিতের সূত্র দ্রুত টেস্ট করতে হয় **Unit Test**-এ, ডাটাবেসের Foreign Key বা SQL `LIKE` যাচাই করতে হয় আসল **SQLite Integration Test**-এ, আর বাটন কেটে যাচ্ছে কি না তা দেখতে হয় **UI Visual Test**-এ।

---

## 1. Testing Pyramid Overview

```mermaid
flowchart TB
    MAN["Manual E2E Checklist (Physical mouse/keyboard click-through, VoiceOver & Cmd+Q)"]
    E2E["Automated End-to-End Restart Simulation (Session 1 ServiceProvider -> SQLite -> Session 2)"]
    UI["Headless Skia UI & Accessibility Tests (10 Routes + Auth + Search, Light/Dark, 920x600 Resize, 28 PNGs)"]
    INT["SQLite Integration Tests (ViewModel -> Service -> EF Core -> Temp SQLite File)"]
    UNIT["Pure Unit Tests (Calculators, AcademicValidators, Conflict Overlap, Week Math)"]
    UNIT --> INT --> UI --> E2E --> MAN
```

---

## 2. Five Testing Tiers & Exact CampusMate Coverage

### A. Unit Testing (দ্রুত ও ডাটাবেস-মুক্ত একক লজিক পরীক্ষা)
- **Target Classes:** Zero-dependency static engines inside `CampusMate/Services/`:
  - [AttendanceCalculator.cs](../../CampusMate/Services/AttendanceCalculator.cs): `Present / (Present + Absent + Late) * 100`, `"N/A"` on `0`, overlap check `newStart < existingEnd && newEnd > existingStart`.
  - [AcademicDeadlinesCalculator.cs](../../CampusMate/Services/AcademicDeadlinesCalculator.cs): Local `DateOnly` normalization, `Submitted` vs `Overdue`, Exam day countdowns.
  - [ProductivityCalculator.cs](../../CampusMate/Services/ProductivityCalculator.cs): `(Completed / Total) * 100`, Dec/Jan boundary `GetMondayOfWeek`.
  - [AcademicValidators.Common.cs](../../CampusMate/Services/AcademicValidators.Common.cs) (`AcademicValidators.*.cs`): Validation errors dictionary + `BuildContainsLikePattern` SQL wildcard escaping.

### B. Integration Testing With Real Temp SQLite (আসল SQLite ফাইলের ওপর ইন্টিগ্রেশন পরীক্ষা)
- **Target Flow:** `ViewModel -> Service -> IDbContextFactory<CampusMateDbContext> -> SQLite`.
- **Golden Rule:** Uses unique temporary GUID files (`Path.GetTempPath()/CampusMateTests/*.db`) cleaned in `Dispose()`. Never uses `EF.InMemory` because InMemory ignores foreign-key `Restrict`/`SetNull`, `CHECK` constraints, `UNIQUE` indexes, and SQLite `LIKE` wildcards (`BUG-04`).

### C. Headless UI & Visual Pixel Testing (Skia হেডলেস UI ও স্ক্রিনশট পরীক্ষা)
- [HeadlessUiRenderTests.cs](../../CampusMate.Tests/HeadlessUiRenderTests.cs) opens genuine `MainWindow` XAML under Skia rendering (`UseHeadlessDrawing = false`), exercises all 10 routes across Light & Dark themes, toggles forms/dialogs, tests minimum `920 × 600` sizing, and exports `25` Phase-09 (`28` final `v1.0.0`) genuine PNG screenshots into [docs/screenshots/](../screenshots).

### D. Regression & Lifecycle Testing (রিগ্রেশন ও মেমোরি লিক পরীক্ষা)
- [QualityAssuranceTests.cs](../../CampusMate.Tests/QualityAssuranceTests.cs) codifies deterministic automated assertions for `BUG-01`–`BUG-08` (including `WeakReference` garbage-collection proofs, Bengali UTF-8 queries, and `1,095`-row query timing) executed on every `dotnet test`.

### E. Reproducible Manual End-to-End Testing (মানুষের দ্বারা লাইভ উইন্ডো যাচাই)
- Interactive desktop responsiveness, Retina crispness, VoiceOver screen reader narration, and manual OS restarts are documented transparently in [09_MANUAL_TEST_CHECKLIST.md](./09_MANUAL_TEST_CHECKLIST.md) — cleanly separated from automated tests without fake claims.
