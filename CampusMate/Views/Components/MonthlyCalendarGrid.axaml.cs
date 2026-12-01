using System.Collections.Generic;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using CampusMate.Models;

namespace CampusMate.Views.Components;

/// <summary>
/// Unified 6x7 monthly academic calendar component displaying recurring lectures, assignments, exams, and study tasks.
/// </summary>
public partial class MonthlyCalendarGrid : UserControl
{
    public static readonly StyledProperty<string> MonthTitleProperty =
        AvaloniaProperty.Register<MonthlyCalendarGrid, string>(nameof(MonthTitle), string.Empty);

    public static readonly StyledProperty<IEnumerable<MonthlyCalendarDayCell>?> CalendarDaysProperty =
        AvaloniaProperty.Register<MonthlyCalendarGrid, IEnumerable<MonthlyCalendarDayCell>?>(nameof(CalendarDays));

    public static readonly StyledProperty<MonthlyCalendarDayCell?> SelectedDayProperty =
        AvaloniaProperty.Register<MonthlyCalendarGrid, MonthlyCalendarDayCell?>(nameof(SelectedDay));

    public static readonly StyledProperty<ICommand?> PreviousMonthCommandProperty =
        AvaloniaProperty.Register<MonthlyCalendarGrid, ICommand?>(nameof(PreviousMonthCommand));

    public static readonly StyledProperty<ICommand?> CurrentMonthCommandProperty =
        AvaloniaProperty.Register<MonthlyCalendarGrid, ICommand?>(nameof(CurrentMonthCommand));

    public static readonly StyledProperty<ICommand?> NextMonthCommandProperty =
        AvaloniaProperty.Register<MonthlyCalendarGrid, ICommand?>(nameof(NextMonthCommand));

    public static readonly StyledProperty<ICommand?> SelectDayCommandProperty =
        AvaloniaProperty.Register<MonthlyCalendarGrid, ICommand?>(nameof(SelectDayCommand));

    public MonthlyCalendarGrid()
    {
        InitializeComponent();
    }

    public string MonthTitle { get => GetValue(MonthTitleProperty); set => SetValue(MonthTitleProperty, value); }
    public IEnumerable<MonthlyCalendarDayCell>? CalendarDays { get => GetValue(CalendarDaysProperty); set => SetValue(CalendarDaysProperty, value); }
    public MonthlyCalendarDayCell? SelectedDay { get => GetValue(SelectedDayProperty); set => SetValue(SelectedDayProperty, value); }
    public ICommand? PreviousMonthCommand { get => GetValue(PreviousMonthCommandProperty); set => SetValue(PreviousMonthCommandProperty, value); }
    public ICommand? CurrentMonthCommand { get => GetValue(CurrentMonthCommandProperty); set => SetValue(CurrentMonthCommandProperty, value); }
    public ICommand? NextMonthCommand { get => GetValue(NextMonthCommandProperty); set => SetValue(NextMonthCommandProperty, value); }
    public ICommand? SelectDayCommand { get => GetValue(SelectDayCommandProperty); set => SetValue(SelectDayCommandProperty, value); }
}
