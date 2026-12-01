using System;
using System.Collections.Generic;

namespace CampusMate.Models;

/// <summary>
/// Source module for a unified monthly calendar agenda item.
/// </summary>
public enum CalendarEventKind
{
    Class = 0,
    Assignment = 1,
    Exam = 2,
    StudyTask = 3
}

/// <summary>
/// Single unified event item displayed inside a day cell or selected-day agenda on the Monthly Calendar Grid.
/// </summary>
public sealed record MonthlyCalendarEventItem(
    CalendarEventKind Kind,
    string CategoryLabel,
    string Title,
    string TimeOrMetaLabel,
    SemanticTone Tone,
    string AccentHex,
    bool IsCompletedOrSubmitted = false)
{
    public string CompactDotLabel => CategoryLabel;
}

/// <summary>
/// One day tile inside the 6x7 (42-day Monday–Sunday) unified monthly calendar grid.
/// </summary>
public sealed record MonthlyCalendarDayCell(
    DateOnly Date,
    int DayNumber,
    bool IsCurrentMonth,
    bool IsToday,
    bool IsSelected,
    IReadOnlyList<MonthlyCalendarEventItem> Events)
{
    public bool HasEvents => Events.Count > 0;
    public int EventCount => Events.Count;
    public bool HasExamOrAssignment => System.Linq.Enumerable.Any(
        Events,
        e => e.Kind is CalendarEventKind.Exam or CalendarEventKind.Assignment);

    public string DayNumberDisplay => DayNumber.ToString(System.Globalization.CultureInfo.InvariantCulture);

    public double CellOpacity => IsCurrentMonth ? 1.0 : 0.48;

    public string SelectedDateHeading => Date.ToString("dddd, MMMM d, yyyy", System.Globalization.CultureInfo.InvariantCulture);

    public string CompactBadgeText => Events.Count == 1 ? "1 item" : $"{Events.Count} items";
}
