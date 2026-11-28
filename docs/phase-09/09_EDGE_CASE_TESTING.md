# 09 — Edge Case & Boundary Testing Report (English + বাংলা)

> **এজ-কেস, বাংলা/ইউনিকোড ও বাউন্ডারি টেস্টিং রিপোর্ট**  
> Documents negative testing, boundary values (`160` vs `161`, `0.5` vs `10.1`), Bengali UTF-8 queries, SQL wildcard literal searches, and concurrent deletion/edit race handling inside [QualityAssuranceTests.cs](../../CampusMate.Tests/QualityAssuranceTests.cs) & domain tests.

**বাংলা মূল কথা:**  
সাধারণ ইনপুট দিয়ে প্রায় সব কোডই চলে; আসল পরীক্ষা হয় অদ্ভুত, শূন্য, সর্বোচ্চ সীমার, কিংবা অন্য ভাষা (যেমন **বাংলা লেখা**) ও বিশেষ চিহ্ন (`100%`, `_`) দিলে অ্যাপ ক্র্যাশ না করে ঠিকমতো কাজ করে কি না তা দেখায়!

---

## 1. Edge Case & Boundary Verification Matrix

| Scenario Tested (পরীক্ষিত অবস্থা) | Verified Behavior (প্রত্যাশিত ও প্রমাণিত আচরণ) | Test Proof |
|---|---|---|
| Empty / whitespace inputs (`"   \n  "`) | Cleanly throws `InputValidationException`; inline form error shown & draft preserved | `AcademicValidators` + Domain Suites |
| Punctuation-only Note content (`"---..."`) | Blocked cleanly (`!content.Any(char.IsLetterOrDigit)`) preventing dummy divider notes | [NotesManagementTests.cs](../../CampusMate.Tests/NotesManagementTests.cs) |
| Boundary Note Title length (`160` vs `161` chars) | Exact max `160` chars saves; `161` throws exact field validation error cleanly | [QualityAssuranceTests.cs](../../CampusMate.Tests/QualityAssuranceTests.cs) |
| Course credit bounds (`0` vs `0.5` vs `10.0` vs `10.1`) | Rejects `<= 0` or `> 10` at both C# validator & SQLite CHECK level | `CourseManagementTests` & `DatabaseTests` |
| Bengali & Mixed Unicode (`"নিশান রহমান Nishan"`, `"অধ্যায় ৩ নরমালাইজেশন"`) | Stored losslessly in UTF-8 SQLite and retrieved cleanly via `LIKE` search | [QualityAssuranceTests.cs](../../CampusMate.Tests/QualityAssuranceTests.cs) |
| Literal SQL wildcards in Search (`"100%"`, `"CSE_3101"`, `"Part_A"`) | Escaped via `BuildContainsLikePattern` (`BUG-04`), never returning false `-` or extra matches | [QualityAssuranceTests.cs](../../CampusMate.Tests/QualityAssuranceTests.cs) |
| Zero database records (`0` classes / `0` study tasks) | Calculators return `null -> "N/A"`; zero divide-by-zero exceptions | [ThemeAndDashboardTests.cs](../../CampusMate.Tests/ThemeAndDashboardTests.cs) |
| Dec/Jan calendar transitions (`2026-12-28 .. 2027-01-03`) | `GetMondayOfWeek` stays accurately on Monday `2026-12-28` across month & year end | [StudyPlannerTests.cs](../../CampusMate.Tests/StudyPlannerTests.cs) |
| Rapid button clicks while async save executes (`IsSaving == true`) | `CanExecute` disables Save commands & early return `false` blocks duplicates | ViewModels |
| Editing an already-deleted record across ALL 8 services (ID `999`) | Clean `InputValidationException` (`"...could not be found"`); zero null crashes | [QualityAssuranceTests.cs](../../CampusMate.Tests/QualityAssuranceTests.cs) |
| Confirming delete on an already-deleted item (`BUG-03`) | Returns `false`, displays red `SemanticTone.Danger` banner & refreshes UI cleanly | [QualityAssuranceTests.cs](../../CampusMate.Tests/QualityAssuranceTests.cs) |
