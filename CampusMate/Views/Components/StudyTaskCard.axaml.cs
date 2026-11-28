using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using CampusMate.Models;

namespace CampusMate.Views.Components;

/// <summary>
/// Reusable card rendering a single <see cref="StudyTask"/> with priority badge, calculated Pending/Overdue/Completed
/// indicator, optional due date, timestamps, completion toggle, Edit, and Delete actions.
/// </summary>
public partial class StudyTaskCard : UserControl
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<StudyTaskCard, string?>(nameof(Title));

    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<StudyTaskCard, string?>(nameof(Description));

    public static readonly StyledProperty<bool> HasDescriptionProperty =
        AvaloniaProperty.Register<StudyTaskCard, bool>(nameof(HasDescription));

    public static readonly StyledProperty<string?> DueDateDisplayProperty =
        AvaloniaProperty.Register<StudyTaskCard, string?>(nameof(DueDateDisplay));

    public static readonly StyledProperty<string?> PriorityLabelProperty =
        AvaloniaProperty.Register<StudyTaskCard, string?>(nameof(PriorityLabel));

    public static readonly StyledProperty<SemanticTone> PriorityToneProperty =
        AvaloniaProperty.Register<StudyTaskCard, SemanticTone>(nameof(PriorityTone), SemanticTone.Neutral);

    public static readonly StyledProperty<string?> StatusLabelProperty =
        AvaloniaProperty.Register<StudyTaskCard, string?>(nameof(StatusLabel));

    public static readonly StyledProperty<SemanticTone> StatusToneProperty =
        AvaloniaProperty.Register<StudyTaskCard, SemanticTone>(nameof(StatusTone), SemanticTone.Primary);

    public static readonly StyledProperty<string?> CompletionActionLabelProperty =
        AvaloniaProperty.Register<StudyTaskCard, string?>(nameof(CompletionActionLabel), "Complete");

    public static readonly StyledProperty<string?> TimestampsSummaryProperty =
        AvaloniaProperty.Register<StudyTaskCard, string?>(nameof(TimestampsSummary));

    public static readonly StyledProperty<object?> CommandItemProperty =
        AvaloniaProperty.Register<StudyTaskCard, object?>(nameof(CommandItem));

    public static readonly StyledProperty<ICommand?> ToggleCompletionCommandProperty =
        AvaloniaProperty.Register<StudyTaskCard, ICommand?>(nameof(ToggleCompletionCommand));

    public static readonly StyledProperty<ICommand?> EditCommandProperty =
        AvaloniaProperty.Register<StudyTaskCard, ICommand?>(nameof(EditCommand));

    public static readonly StyledProperty<ICommand?> DeleteCommandProperty =
        AvaloniaProperty.Register<StudyTaskCard, ICommand?>(nameof(DeleteCommand));

    public StudyTaskCard()
    {
        InitializeComponent();
    }

    public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Description { get => GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }
    public bool HasDescription { get => GetValue(HasDescriptionProperty); set => SetValue(HasDescriptionProperty, value); }
    public string? DueDateDisplay { get => GetValue(DueDateDisplayProperty); set => SetValue(DueDateDisplayProperty, value); }
    public string? PriorityLabel { get => GetValue(PriorityLabelProperty); set => SetValue(PriorityLabelProperty, value); }
    public SemanticTone PriorityTone { get => GetValue(PriorityToneProperty); set => SetValue(PriorityToneProperty, value); }
    public string? StatusLabel { get => GetValue(StatusLabelProperty); set => SetValue(StatusLabelProperty, value); }
    public SemanticTone StatusTone { get => GetValue(StatusToneProperty); set => SetValue(StatusToneProperty, value); }
    public string? CompletionActionLabel { get => GetValue(CompletionActionLabelProperty); set => SetValue(CompletionActionLabelProperty, value); }
    public string? TimestampsSummary { get => GetValue(TimestampsSummaryProperty); set => SetValue(TimestampsSummaryProperty, value); }
    public object? CommandItem { get => GetValue(CommandItemProperty); set => SetValue(CommandItemProperty, value); }
    public ICommand? ToggleCompletionCommand { get => GetValue(ToggleCompletionCommandProperty); set => SetValue(ToggleCompletionCommandProperty, value); }
    public ICommand? EditCommand { get => GetValue(EditCommandProperty); set => SetValue(EditCommandProperty, value); }
    public ICommand? DeleteCommand { get => GetValue(DeleteCommandProperty); set => SetValue(DeleteCommandProperty, value); }
}
