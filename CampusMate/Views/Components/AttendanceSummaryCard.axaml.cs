using Avalonia;
using Avalonia.Controls;
using CampusMate.Models;

namespace CampusMate.Views.Components;

/// <summary>
/// Reusable per-course attendance breakdown card displaying Present/Absent/Late/Total counts,
/// percentage badge, and progress bar indicator.
/// </summary>
public partial class AttendanceSummaryCard : UserControl
{
    public static readonly StyledProperty<string?> CourseCodeProperty =
        AvaloniaProperty.Register<AttendanceSummaryCard, string?>(nameof(CourseCode));

    public static readonly StyledProperty<string?> CourseNameProperty =
        AvaloniaProperty.Register<AttendanceSummaryCard, string?>(nameof(CourseName));

    public static readonly StyledProperty<string?> PercentageDisplayProperty =
        AvaloniaProperty.Register<AttendanceSummaryCard, string?>(nameof(PercentageDisplay), "N/A");

    public static readonly StyledProperty<double> ProgressValueProperty =
        AvaloniaProperty.Register<AttendanceSummaryCard, double>(nameof(ProgressValue));

    public static readonly StyledProperty<string?> StatusLabelProperty =
        AvaloniaProperty.Register<AttendanceSummaryCard, string?>(nameof(StatusLabel), "No Data");

    public static readonly StyledProperty<SemanticTone> StatusToneProperty =
        AvaloniaProperty.Register<AttendanceSummaryCard, SemanticTone>(nameof(StatusTone), SemanticTone.Neutral);

    public static readonly StyledProperty<string?> CountsSummaryProperty =
        AvaloniaProperty.Register<AttendanceSummaryCard, string?>(nameof(CountsSummary));

    public static readonly StyledProperty<string?> MarginAdviceProperty =
        AvaloniaProperty.Register<AttendanceSummaryCard, string?>(nameof(MarginAdvice));

    public static readonly StyledProperty<SemanticTone> MarginToneProperty =
        AvaloniaProperty.Register<AttendanceSummaryCard, SemanticTone>(nameof(MarginTone), SemanticTone.Neutral);

    public AttendanceSummaryCard()
    {
        InitializeComponent();
        ApplyProgressTone();
    }

    public string? CourseCode { get => GetValue(CourseCodeProperty); set => SetValue(CourseCodeProperty, value); }
    public string? CourseName { get => GetValue(CourseNameProperty); set => SetValue(CourseNameProperty, value); }
    public string? PercentageDisplay { get => GetValue(PercentageDisplayProperty); set => SetValue(PercentageDisplayProperty, value); }
    public double ProgressValue { get => GetValue(ProgressValueProperty); set => SetValue(ProgressValueProperty, value); }
    public string? StatusLabel { get => GetValue(StatusLabelProperty); set => SetValue(StatusLabelProperty, value); }
    public SemanticTone StatusTone { get => GetValue(StatusToneProperty); set => SetValue(StatusToneProperty, value); }
    public string? CountsSummary { get => GetValue(CountsSummaryProperty); set => SetValue(CountsSummaryProperty, value); }
    public string? MarginAdvice { get => GetValue(MarginAdviceProperty); set => SetValue(MarginAdviceProperty, value); }
    public SemanticTone MarginTone { get => GetValue(MarginToneProperty); set => SetValue(MarginToneProperty, value); }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == StatusToneProperty)
        {
            ApplyProgressTone();
        }
    }

    private void ApplyProgressTone()
    {
        AttendanceBar.Classes.Set("tone-success", StatusTone == SemanticTone.Success);
        AttendanceBar.Classes.Set("tone-warning", StatusTone == SemanticTone.Warning);
        AttendanceBar.Classes.Set("tone-danger", StatusTone == SemanticTone.Danger);
    }
}
