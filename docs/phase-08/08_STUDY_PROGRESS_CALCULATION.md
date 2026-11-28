# 08 — Study Progress Calculation & Zero-Safe Math (English + বাংলা)

> **পড়াশোনার অগ্রগতি শতাংশ ও শূন্য-নিরাপদ গণনা**  
> All Study Progress percentages across Dashboard and Study Planner come from one single static formula inside [ProductivityCalculator.cs](../../CampusMate/Services/ProductivityCalculator.cs).

**বাংলা মূল ধারণা:**  
C#-এ দুটি পূর্ণসংখ্যা (`2 / 8`) ভাগ করলে দশমিক কেটে `0` হয়ে যায়, আর কোনো টাস্ক না থাকলে (`0 / 0`) ভাগ করলে ক্র্যাশ বা `"NaN%"` দেখায়। এই দুটি বাগ আটকাতে নিচে `double` কাস্টিং ও `null -> "N/A"` সুরক্ষা দেওয়া হয়েছে।

---

## 1. Exact Formula & Code Implementation

$$\text{Completion Percentage} = \begin{cases} \text{N/A } (\text{null}) & \text{if } \text{TotalTasks} \le 0 \\ \text{round}\left(\dfrac{\text{CompletedTasks}}{\text{TotalTasks}} \times 100,\ 2\right)\% & \text{if } \text{TotalTasks} > 0 \end{cases}$$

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

## 2. Verified Examples ([StudyPlannerTests.cs](../../CampusMate.Tests/StudyPlannerTests.cs))

| Example | `Completed` | `Total` | Return Value | Badge Display | ProgressBar (`?? 0`) |
|---|---|---|---|---|---|
| **A** | `7` | `10` | `70.0` | **`70%`** | `70` |
| **B** | `0` | `0` | `null` | **`N/A`** | `0` |
| **C** | `5` | `5` | `100.0` | **`100%`** | `100` |
| **D** | `2` | `8` | `25.0` | **`25%`** | `25` |

---

## 3. Honest Boundaries (কোনো নকল পড়ার ঘণ্টা নেই)
Because `StudyTasks` tracks task completion rather than stopwatch hours, CampusMate **never invents fake *"Hours Studied Today"* KPIs** — percentages reflect 100% genuine task completion in SQLite! *(বাংলা: স্টপওয়াচ না থাকায় কাল্পনিক পড়ার ঘণ্টা না দেখিয়ে শুধু সম্পন্ন হওয়া টাস্ক থেকেই অগ্রগতি দেখানো হয়েছে।)*
