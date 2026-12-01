using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using CampusMate.Models;

namespace CampusMate.Views.Components;

/// <summary>
/// Reusable card displaying a single class routine slot with timing, room, status badge, and Edit/Delete actions.
/// </summary>
public partial class ScheduleCard : UserControl
{
    public static readonly StyledProperty<string?> CourseCodeProperty =
        AvaloniaProperty.Register<ScheduleCard, string?>(nameof(CourseCode));

    public static readonly StyledProperty<string?> CourseNameProperty =
        AvaloniaProperty.Register<ScheduleCard, string?>(nameof(CourseName));

    public static readonly StyledProperty<string?> MetaSummaryProperty =
        AvaloniaProperty.Register<ScheduleCard, string?>(nameof(MetaSummary));

    public static readonly StyledProperty<string?> TimeRangeDisplayProperty =
        AvaloniaProperty.Register<ScheduleCard, string?>(nameof(TimeRangeDisplay));

    public static readonly StyledProperty<string?> StatusBadgeTextProperty =
        AvaloniaProperty.Register<ScheduleCard, string?>(nameof(StatusBadgeText));

    public static readonly StyledProperty<SemanticTone> StatusToneProperty =
        AvaloniaProperty.Register<ScheduleCard, SemanticTone>(nameof(StatusTone), SemanticTone.Neutral);

    public static readonly StyledProperty<bool> ShowStatusBadgeProperty =
        AvaloniaProperty.Register<ScheduleCard, bool>(nameof(ShowStatusBadge), true);

    public static readonly StyledProperty<object?> CommandItemProperty =
        AvaloniaProperty.Register<ScheduleCard, object?>(nameof(CommandItem));

    public static readonly StyledProperty<ICommand?> EditCommandProperty =
        AvaloniaProperty.Register<ScheduleCard, ICommand?>(nameof(EditCommand));

    public static readonly StyledProperty<ICommand?> DeleteCommandProperty =
        AvaloniaProperty.Register<ScheduleCard, ICommand?>(nameof(DeleteCommand));

    public ScheduleCard()
    {
        InitializeComponent();
    }

    public string? CourseCode { get => GetValue(CourseCodeProperty); set => SetValue(CourseCodeProperty, value); }
    public string? CourseName { get => GetValue(CourseNameProperty); set => SetValue(CourseNameProperty, value); }
    public string? MetaSummary { get => GetValue(MetaSummaryProperty); set => SetValue(MetaSummaryProperty, value); }
    public string? TimeRangeDisplay { get => GetValue(TimeRangeDisplayProperty); set => SetValue(TimeRangeDisplayProperty, value); }
    public string? StatusBadgeText { get => GetValue(StatusBadgeTextProperty); set => SetValue(StatusBadgeTextProperty, value); }
    public SemanticTone StatusTone { get => GetValue(StatusToneProperty); set => SetValue(StatusToneProperty, value); }
    public bool ShowStatusBadge { get => GetValue(ShowStatusBadgeProperty); set => SetValue(ShowStatusBadgeProperty, value); }
    public object? CommandItem { get => GetValue(CommandItemProperty); set => SetValue(CommandItemProperty, value); }
    public ICommand? EditCommand { get => GetValue(EditCommandProperty); set => SetValue(EditCommandProperty, value); }
    public ICommand? DeleteCommand { get => GetValue(DeleteCommandProperty); set => SetValue(DeleteCommandProperty, value); }
}
