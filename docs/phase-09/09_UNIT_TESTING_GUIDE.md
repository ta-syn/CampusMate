# 09 — Unit Testing Guide (Pure Calculators & Validators — English + বাংলা)

> **ইউনিট টেস্টিং গাইড**  
> Unit tests in `CampusMate.Tests` isolate business formulas and validation rules cleanly without touching disk, SQLite, or Avalonia UI threads, completing each test in `< 5 ms`.

**বাংলা মূল কথা:**  
ইউনিট টেস্ট হলো অ্যাপের ক্ষুদ্রতম অংশ (যেমন একটি গাণিতিক ফাংশন বা ভ্যালিডেশন মেথড) ডাটাবেস বা UI ছাড়াই আলাদা করে চালিয়ে দেখা। এতে সেকেন্ডের ভগ্নাংশের মধ্যে নিশ্চিত হওয়া যায় হিসাব-নিকাশে কোনো ভুল নেই।

---

## 1. Tested Pure Domain Modules (পরীক্ষিত পিউর ক্লাসসমূহ)

| Pure Class | Test Suite | Verified Rules (কী কী নিয়ম যাচাই করা হয়?) |
|---|---|---|
| [AttendanceCalculator.cs](../../CampusMate/Services/AttendanceCalculator.cs) | [AttendanceManagementTests.cs](../../CampusMate.Tests/AttendanceManagementTests.cs), [ClassRoutineTests.cs](../../CampusMate.Tests/ClassRoutineTests.cs) | `(Present / (Present + Absent + Late)) * 100`; zero-denominator `"N/A"`; weighted overall % across courses (unweighted averages rejected!); `newStart < existingEnd && newEnd > existingStart` back-to-back boundaries (`10:30 == 10:30` allowed). |
| [AcademicDeadlinesCalculator.cs](../../CampusMate/Services/AcademicDeadlinesCalculator.cs) | [AssignmentManagementTests.cs](../../CampusMate.Tests/AssignmentManagementTests.cs), [ExamManagementTests.cs](../../CampusMate.Tests/ExamManagementTests.cs) | `Submitted` never turns `Overdue`; `Overdue`, `Due Today`, `Due Tomorrow`, `Due Soon`; Exam calendar-day offsets `0`, `1`, `3`, `7`, `-2` unaffected by timezone/UTC midnight drift. |
| [ProductivityCalculator.cs](../../CampusMate/Services/ProductivityCalculator.cs) | [StudyPlannerTests.cs](../../CampusMate.Tests/StudyPlannerTests.cs) | `(Completed / Total) * 100` Examples A (`70%`), B (`N/A` on `0/0`), C (`100%`), D (`25%`); `GetMondayOfWeek` crossing Dec/Jan (`2027-01-02 -> 2026-12-28`). |
| [AcademicValidators.Common.cs](../../CampusMate/Services/AcademicValidators.Common.cs) (`AcademicValidators.*.cs`) | [QualityAssuranceTests.cs](../../CampusMate.Tests/QualityAssuranceTests.cs), Domain Suites | Empty/whitespace rejection, boundary string lengths (`160` valid vs `161` invalid), email rules, `EndTime > StartTime`, punctuation-only Note guard (`"---..."`), and `BuildContainsLikePattern` SQL wildcard escaping. |

---

## 2. Example Unit Test Code & Why Boundary Values Matter

In [StudyPlannerTests.cs](../../CampusMate.Tests/StudyPlannerTests.cs):
```csharp
var pctA = ProductivityCalculator.CalculateCompletionPercentage(7, 10);
Assert.Equal(70.0, pctA);
Assert.Equal("70%", ProductivityCalculator.FormatPercentage(pctA));

var pctB = ProductivityCalculator.CalculateCompletionPercentage(0, 0);
Assert.Null(pctB);
Assert.Equal("N/A", ProductivityCalculator.FormatPercentage(pctB));
```

**Why test `0 / 0` and `2 / 8` explicitly? (কেন শূন্য ও ভগ্নাংশ আলাদা করে টেস্ট করতে হয়?)**  
- **English:** In C#, integer division `7 / 10` silently produces `0` instead of `0.7` unless cast to `double`, and dividing by `0` either throws `DivideByZeroException` or prints `"NaN%"` in UI badges!
- **বাংলা:** C#-এ দুটি `int` ভাগ করলে (`2 / 8`) ফলাফল `0` হয়ে যায় (`0.25` হয় না!), আর `0` দিয়ে ভাগ করলে ক্র্যাশ বা `"NaN%"` দেখাতে পারে। ইউনিট টেস্ট এই ভুল সাথে সাথেই ধরে ফেলে।
