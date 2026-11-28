# 09 — Unit Testing Guide (Pure Calculators & Validators)

Unit tests in `CampusMate.Tests` isolate business formulas and validation logic cleanly without touching disk, SQLite, or XAML UI threads, running in `< 5 ms`.

---

## 1. Tested Pure Modules

| Pure Class | Test Suite | Verified Rules |
|---|---|---|
| [AttendanceCalculator.cs](../CampusMate/Services/AttendanceCalculator.cs) | [AttendanceManagementTests.cs](../CampusMate.Tests/AttendanceManagementTests.cs), [ClassRoutineTests.cs](../CampusMate.Tests/ClassRoutineTests.cs) | `(Present / (Present + Absent + Late)) * 100`; zero-denominator `"N/A"`; weighted overall % across courses; `newStart < existingEnd && newEnd > existingStart` back-to-back boundaries |
| [AcademicDeadlinesCalculator.cs](../CampusMate/Services/AcademicDeadlinesCalculator.cs) | [AssignmentManagementTests.cs](../CampusMate.Tests/AssignmentManagementTests.cs), [ExamManagementTests.cs](../CampusMate.Tests/ExamManagementTests.cs) | `Submitted` never `Overdue`; `Overdue`, `Due Today`, `Due Tomorrow`, `Due Soon`; Exam `0`, `1`, `3`, `7`, `-2` calendar-day countdowns |
| [ProductivityCalculator.cs](../CampusMate/Services/ProductivityCalculator.cs) | [StudyPlannerTests.cs](../CampusMate.Tests/StudyPlannerTests.cs) | `(Completed / Total) * 100` Examples A (`70%`), B (`N/A`), C (`100%`), D (`25%`); Monday start across Dec/Jan boundary (`2027-01-02 -> 2026-12-28`) |
| [AcademicValidators.cs](../CampusMate/Services/AcademicValidators.cs) | [QualityAssuranceTests.cs](../CampusMate.Tests/QualityAssuranceTests.cs), feature suites | Empty/whitespace rejection, length caps, email syntax, time ordering (`EndTime > StartTime`), punctuation-only note guard, `BuildContainsLikePattern` SQL wildcard escaping |

---

## 2. Example Unit Test Anatomy (`Assert` + `[Theory]`)

In [StudyPlannerTests.cs](../CampusMate.Tests/StudyPlannerTests.cs):
```csharp
var pctA = ProductivityCalculator.CalculateCompletionPercentage(7, 10);
Assert.Equal(70.0, pctA);
Assert.Equal("70%", ProductivityCalculator.FormatPercentage(pctA));

var pctB = ProductivityCalculator.CalculateCompletionPercentage(0, 0);
Assert.Null(pctB);
Assert.Equal("N/A", ProductivityCalculator.FormatPercentage(pctB));
```

Why does testing edge values (`0 / 0`) alongside normal values (`7 / 10`) catch real bugs? Integer division (`7 / 10`) silently evaluates `0` unless cast to `double`, and dividing by `0` throws `DivideByZeroException` or produces `"NaN%"` if unguarded.
