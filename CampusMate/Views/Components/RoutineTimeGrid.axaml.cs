using System.Collections.Generic;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using CampusMate.Models;

namespace CampusMate.Views.Components;

public partial class RoutineTimeGrid : UserControl
{
    public static readonly StyledProperty<IEnumerable<WeekdayScheduleGroup>?> WeeklyGroupsProperty =
        AvaloniaProperty.Register<RoutineTimeGrid, IEnumerable<WeekdayScheduleGroup>?>(nameof(WeeklyGroups));

    public static readonly StyledProperty<ICommand?> EditCommandProperty =
        AvaloniaProperty.Register<RoutineTimeGrid, ICommand?>(nameof(EditCommand));

    public RoutineTimeGrid()
    {
        InitializeComponent();
    }

    public IEnumerable<WeekdayScheduleGroup>? WeeklyGroups
    {
        get => GetValue(WeeklyGroupsProperty);
        set => SetValue(WeeklyGroupsProperty, value);
    }

    public ICommand? EditCommand
    {
        get => GetValue(EditCommandProperty);
        set => SetValue(EditCommandProperty, value);
    }
}
