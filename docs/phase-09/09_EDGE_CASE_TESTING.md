# 09 — Edge Case & Boundary Testing Report

This report covers negative inputs, Unicode/Bengali localization, concurrent deletions, max string boundaries, and SQL wildcard edge cases tested in [QualityAssuranceTests.cs](../CampusMate.Tests/QualityAssuranceTests.cs) and domain test suites.

---

## 1. Edge Case Verification Matrix

| Scenario Tested | Expected & Verified Behavior | Verification Source |
|---|---|---|
| Empty / whitespace-only titles (`"   \n  "`) | Rejected cleanly with field-specific errors; draft input preserved | `AcademicValidators` + feature suites |
| Punctuation-only Note content (`"---..."`) | Rejected because `!content.Any(char.IsLetterOrDigit)` | [NotesManagementTests.cs](../CampusMate.Tests/NotesManagementTests.cs) |
| Boundary string length (`160`-char Note title vs `161`-char) | `160` succeeds & saves; `161` throws `InputValidationException` | [QualityAssuranceTests.cs](../CampusMate.Tests/QualityAssuranceTests.cs) |
| Bengali & Mixed Unicode (`"নিশান রহমান Nishan"`, `"অধ্যায় ৩ নরমালাইজেশন"`) | Stored losslessly in UTF-8 SQLite, searched case/script accurately via `LIKE` | [QualityAssuranceTests.cs](../CampusMate.Tests/QualityAssuranceTests.cs) |
| Literal SQL wildcards in search (`"100%"`, `"CSE_3101"`, `"Part_A"`) | Escaped via `BuildContainsLikePattern` (`BUG-04`), never matching `-` or arbitrary digits | [QualityAssuranceTests.cs](../CampusMate.Tests/QualityAssuranceTests.cs) |
| Negative credit hours / equal `EndTime == StartTime` / invalid Email | Rejected deterministically with field errors (`Course.CreditHours`, `EndTime`, `Email`) | [QualityAssuranceTests.cs](../CampusMate.Tests/QualityAssuranceTests.cs) |
| Zero database records (`0` courses, `0` classes, `0` study tasks) | Attendance & Study Progress return `null -> "N/A"`, empty states visible | [ThemeAndDashboardTests.cs](../CampusMate.Tests/ThemeAndDashboardTests.cs) |
| Double-submission during async save (`IsSaving == true`) | Commands disable via `CanExecute` and VM methods early-return `false` | ViewModels |
| Editing an already-deleted record across ALL 8 services (ID `999`) | Clean `InputValidationException` (`"...could not be found"`); no null crash | [QualityAssuranceTests.cs](../CampusMate.Tests/QualityAssuranceTests.cs) |
| Confirming deletion on an already-deleted Note in UI VM (`BUG-03`) | Returns `false`, shows `SemanticTone.Danger` notice & refreshes UI list cleanly | [QualityAssuranceTests.cs](../CampusMate.Tests/QualityAssuranceTests.cs) |
