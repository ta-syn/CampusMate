# 08 — Weekly Planning & Calendar Navigation Explained

The Weekly Study Planner renders a consistent **Monday through Sunday (7-day)** board capable of navigating smoothly backward and forward across week, month, and year boundaries.

---

## 1. Computing Monday of Any Week (`GetMondayOfWeek`)

In `.NET`, `DayOfWeek` starts on `Sunday = 0, Monday = 1, ..., Saturday = 6`. Simply subtracting `(int)dayOfWeek` would anchor weeks to Sunday rather than Monday, and handling Sunday `(0)` naively without wrapping causes off-by-one bugs.

[ProductivityCalculator.GetMondayOfWeek](../CampusMate/Services/ProductivityCalculator.cs#L85-L89) resolves Monday uniformly for all 7 weekdays with modulo arithmetic:

```csharp
public static DateOnly GetMondayOfWeek(DateOnly referenceDate)
{
    var daysSinceMonday = ((int)referenceDate.DayOfWeek + 6) % 7;
    return referenceDate.AddDays(-daysSinceMonday);
}
```

### Verification Table

| `referenceDate` (`DayOfWeek`) | `(int)DayOfWeek` | `(+6) % 7` | Subtracted Days | Result (`Monday`) |
|---|---|---|---|---|
| Monday (`2026-11-30`) | `1` | `0` | `0` | Monday `2026-11-30` |
| Thursday (`2026-12-03`) | `4` | `3` | `-3` | Monday `2026-11-30` (Nov/Dec crossing!) |
| Saturday (`2027-01-02`) | `6` | `5` | `-5` | Monday `2026-12-28` (Dec/Jan year crossing!) |
| Sunday (`2027-01-03`) | `0` | `6` | `-6` | Monday `2026-12-28` (Sunday stays at end of Monday-start week!) |

---

## 2. Crossing Month & Year Boundaries Safely

Using `DateOnly.AddDays(-daysSinceMonday)` and `weekStartMonday.AddDays(i)` (`i = 0..6`) delegates calendar length rules (28/29/30/31-day months and leap years) to `.NET`'s `DateOnly` calendar engine:
- `PreviousWeekCommand`: `_currentWeekStartMonday = _currentWeekStartMonday.AddDays(-7);`
- `NextWeekCommand`: `_currentWeekStartMonday = _currentWeekStartMonday.AddDays(7);`
- `CurrentWeekCommand`: jumps `_currentWeekStartMonday` back to `GetMondayOfWeek(today)` and resets `_selectedDayDate = today`.

When navigating weeks, `WeekRangeDisplay` formats intelligently across boundary cases:
- Same year & month: `"Nov 23 – 29, 2026 (Mon–Sun)"`
- Same year, different month: `"Nov 30 – Dec 6, 2026 (Mon–Sun)"`
- Different year: `"Dec 28, 2026 – Jan 3, 2027 (Mon–Sun)"`

---

## 3. Weekly Grid Columns & Interactive Day Selection

`BuildWeeklyPlannerDays` builds 7 `StudyPlannerDayColumn` records (`Mon`..`Sun`):
- Groups `allTasks` by `t.DueDate!.Value`.
- Computes `TotalCount`, `CompletedCount`, and `CountSummary` (`"0 tasks"` or `"{completed}/{total} done"`).
- Marks `IsToday` on today's column (`TODAY` green pill) and `IsSelected` on `_selectedDayDate` (highlighted purple border on the button card).
- Clicking any day button invokes `SelectPlannerDayCommand`, updating `SelectedDayTasks`, `SelectedDayLabel`, and pre-filling `DueDateInput` when `+ Add Study Task` is clicked!
- Weekly completion summary displays honestly in the card footer (`This week: {WeeklyCompletedCount} of {WeeklyTotalCount} completed ({WeeklyPercentageDisplay})`, or `"No tasks due in this Mon–Sun week"`).
