# 08 — Study Progress Calculation & Zero-Safe Math

All study completion metrics across the Study Planner and Dashboard come from a single deterministic formula inside [ProductivityCalculator.cs](../CampusMate/Services/ProductivityCalculator.cs).

---

## 1. Completion Rate Formula

$$\text{Completion Percentage} = \begin{cases} \text{N/A } (\text{null}) & \text{if } \text{TotalTasks} \le 0 \\ \text{round}\left(\dfrac{\text{CompletedTasks}}{\text{TotalTasks}} \times 100,\ 2\right)\% & \text{if } \text{TotalTasks} > 0 \end{cases}$$

### C# Implementation

```csharp
public static double? CalculateCompletionPercentage(int completedCount, int totalCount)
{
    if (totalCount <= 0)
    {
        return null;
    }

    return Math.Round((double)completedCount / totalCount * 100.0, 2);
}

public static string FormatPercentage(double? percentage) =>
    percentage.HasValue
        ? $"{percentage.Value.ToString("0.##", CultureInfo.InvariantCulture)}%"
        : "N/A";
```

---

## 2. Verified Calculation Examples

Every example below is asserted in automated unit tests ([StudyPlannerTests.cs](../CampusMate.Tests/StudyPlannerTests.cs)):

| Example | `CompletedTasks` | `TotalTasks` | `CalculateCompletionPercentage` | Displayed Badge | Progress Bar Value (`?? 0.0`) |
|---|---|---|---|---|---|
| **Example A** | `7` | `10` | `70.0` | **`70%`** | `70` |
| **Example B** | `0` | `0` | `null` | **`N/A`** | `0` |
| **Example C** | `5` | `5` | `100.0` | **`100%`** | `100` |
| **Example D** | `2` | `8` | `25.0` | **`25%`** | `25` |

---

## 3. Semantic Tone Thresholds

`SummarizeStudyTasks` selects a visual `SemanticTone` based on the computed completion rate:

| Completion Rate | `SemanticTone` | Meaning |
|---|---|---|
| `null` (0 tasks) | `Neutral` | Empty planner — no tasks tracked yet |
| `>= 80%` | `Success` | Strong completion momentum |
| `>= 40%` and `< 80%` | `Primary` | Active study progress |
| `< 40%` | `Warning` | Early stage / remaining backlog needs attention |

---

## 4. Honest Metric Boundaries (No Speculative Study Hours)

The `StudyTasks` database schema stores task title, optional description, optional due date, priority, and `IsCompleted`. It does **not** record stopwatch timers, actual hours studied, or session durations.

Therefore, CampusMate **does not** invent a fake *"Hours Studied Today"* KPI or synthetic streak number. Both the Dashboard KPI (`Study Progress`) and the Study Planner header (`Completion` + progress bar) calculate progress exclusively from verified SQLite task completion rows.
