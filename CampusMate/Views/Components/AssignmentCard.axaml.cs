using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using CampusMate.Models;

namespace CampusMate.Views.Components;

/// <summary>
/// Reusable card displaying a single persisted Assignment with course linkage, priority,
/// workflow status, dynamic overdue/deadline indicator, and Details/Edit/Delete actions.
/// </summary>
public partial class AssignmentCard : UserControl
{
    public static readonly StyledProperty<string?> CourseCodeProperty =
        AvaloniaProperty.Register<AssignmentCard, string?>(nameof(CourseCode));

    public static readonly StyledProperty<string?> CourseNameProperty =
        AvaloniaProperty.Register<AssignmentCard, string?>(nameof(CourseName));

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<AssignmentCard, string?>(nameof(Title));

    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<AssignmentCard, string?>(nameof(Description));

    public static readonly StyledProperty<bool> HasDescriptionProperty =
        AvaloniaProperty.Register<AssignmentCard, bool>(nameof(HasDescription));

    public static readonly StyledProperty<string?> DueDateDisplayProperty =
        AvaloniaProperty.Register<AssignmentCard, string?>(nameof(DueDateDisplay));

    public static readonly StyledProperty<string?> PriorityLabelProperty =
        AvaloniaProperty.Register<AssignmentCard, string?>(nameof(PriorityLabel));

    public static readonly StyledProperty<SemanticTone> PriorityToneProperty =
        AvaloniaProperty.Register<AssignmentCard, SemanticTone>(nameof(PriorityTone), SemanticTone.Neutral);

    public static readonly StyledProperty<string?> StoredStatusLabelProperty =
        AvaloniaProperty.Register<AssignmentCard, string?>(nameof(StoredStatusLabel));

    public static readonly StyledProperty<SemanticTone> StoredStatusToneProperty =
        AvaloniaProperty.Register<AssignmentCard, SemanticTone>(nameof(StoredStatusTone), SemanticTone.Neutral);

    public static readonly StyledProperty<string?> DeadlineLabelProperty =
        AvaloniaProperty.Register<AssignmentCard, string?>(nameof(DeadlineLabel));

    public static readonly StyledProperty<SemanticTone> DeadlineToneProperty =
        AvaloniaProperty.Register<AssignmentCard, SemanticTone>(nameof(DeadlineTone), SemanticTone.Primary);

    public static readonly StyledProperty<string?> TimestampsSummaryProperty =
        AvaloniaProperty.Register<AssignmentCard, string?>(nameof(TimestampsSummary));

    public static readonly StyledProperty<string?> ScoreDisplayProperty =
        AvaloniaProperty.Register<AssignmentCard, string?>(nameof(ScoreDisplay));

    public static readonly StyledProperty<bool> HasScoreProperty =
        AvaloniaProperty.Register<AssignmentCard, bool>(nameof(HasScore));

    public static readonly StyledProperty<string?> WeightDisplayProperty =
        AvaloniaProperty.Register<AssignmentCard, string?>(nameof(WeightDisplay));

    public static readonly StyledProperty<bool> HasWeightProperty =
        AvaloniaProperty.Register<AssignmentCard, bool>(nameof(HasWeight));

    public static readonly StyledProperty<bool> ShowActionsProperty =
        AvaloniaProperty.Register<AssignmentCard, bool>(nameof(ShowActions), true);

    public static readonly StyledProperty<object?> CommandItemProperty =
        AvaloniaProperty.Register<AssignmentCard, object?>(nameof(CommandItem));

    public static readonly StyledProperty<ICommand?> ViewDetailsCommandProperty =
        AvaloniaProperty.Register<AssignmentCard, ICommand?>(nameof(ViewDetailsCommand));

    public static readonly StyledProperty<ICommand?> EditCommandProperty =
        AvaloniaProperty.Register<AssignmentCard, ICommand?>(nameof(EditCommand));

    public static readonly StyledProperty<ICommand?> DeleteCommandProperty =
        AvaloniaProperty.Register<AssignmentCard, ICommand?>(nameof(DeleteCommand));

    public AssignmentCard()
    {
        InitializeComponent();
    }

    public string? CourseCode { get => GetValue(CourseCodeProperty); set => SetValue(CourseCodeProperty, value); }
    public string? CourseName { get => GetValue(CourseNameProperty); set => SetValue(CourseNameProperty, value); }
    public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Description { get => GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }
    public bool HasDescription { get => GetValue(HasDescriptionProperty); set => SetValue(HasDescriptionProperty, value); }
    public string? DueDateDisplay { get => GetValue(DueDateDisplayProperty); set => SetValue(DueDateDisplayProperty, value); }
    public string? PriorityLabel { get => GetValue(PriorityLabelProperty); set => SetValue(PriorityLabelProperty, value); }
    public SemanticTone PriorityTone { get => GetValue(PriorityToneProperty); set => SetValue(PriorityToneProperty, value); }
    public string? StoredStatusLabel { get => GetValue(StoredStatusLabelProperty); set => SetValue(StoredStatusLabelProperty, value); }
    public SemanticTone StoredStatusTone { get => GetValue(StoredStatusToneProperty); set => SetValue(StoredStatusToneProperty, value); }
    public string? DeadlineLabel { get => GetValue(DeadlineLabelProperty); set => SetValue(DeadlineLabelProperty, value); }
    public SemanticTone DeadlineTone { get => GetValue(DeadlineToneProperty); set => SetValue(DeadlineToneProperty, value); }
    public string? TimestampsSummary { get => GetValue(TimestampsSummaryProperty); set => SetValue(TimestampsSummaryProperty, value); }
    public string? ScoreDisplay { get => GetValue(ScoreDisplayProperty); set => SetValue(ScoreDisplayProperty, value); }
    public bool HasScore { get => GetValue(HasScoreProperty); set => SetValue(HasScoreProperty, value); }
    public string? WeightDisplay { get => GetValue(WeightDisplayProperty); set => SetValue(WeightDisplayProperty, value); }
    public bool HasWeight { get => GetValue(HasWeightProperty); set => SetValue(HasWeightProperty, value); }
    public bool ShowActions { get => GetValue(ShowActionsProperty); set => SetValue(ShowActionsProperty, value); }
    public object? CommandItem { get => GetValue(CommandItemProperty); set => SetValue(CommandItemProperty, value); }
    public ICommand? ViewDetailsCommand { get => GetValue(ViewDetailsCommandProperty); set => SetValue(ViewDetailsCommandProperty, value); }
    public ICommand? EditCommand { get => GetValue(EditCommandProperty); set => SetValue(EditCommandProperty, value); }
    public ICommand? DeleteCommand { get => GetValue(DeleteCommandProperty); set => SetValue(DeleteCommandProperty, value); }
}
