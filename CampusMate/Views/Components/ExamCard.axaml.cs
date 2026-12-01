using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using CampusMate.Models;

namespace CampusMate.Views.Components;

/// <summary>
/// Reusable card displaying a scheduled or past <see cref="Exam"/> with course linkage,
/// exam category badge, calendar countdown, location, and Details/Edit/Delete actions.
/// </summary>
public partial class ExamCard : UserControl
{
    public static readonly StyledProperty<string?> CourseCodeProperty =
        AvaloniaProperty.Register<ExamCard, string?>(nameof(CourseCode));

    public static readonly StyledProperty<string?> CourseNameProperty =
        AvaloniaProperty.Register<ExamCard, string?>(nameof(CourseName));

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<ExamCard, string?>(nameof(Title));

    public static readonly StyledProperty<string?> ExamTypeLabelProperty =
        AvaloniaProperty.Register<ExamCard, string?>(nameof(ExamTypeLabel));

    public static readonly StyledProperty<SemanticTone> ExamTypeToneProperty =
        AvaloniaProperty.Register<ExamCard, SemanticTone>(nameof(ExamTypeTone), SemanticTone.Accent);

    public static readonly StyledProperty<string?> ExamDateDisplayProperty =
        AvaloniaProperty.Register<ExamCard, string?>(nameof(ExamDateDisplay));

    public static readonly StyledProperty<string?> CountdownLabelProperty =
        AvaloniaProperty.Register<ExamCard, string?>(nameof(CountdownLabel));

    public static readonly StyledProperty<SemanticTone> CountdownToneProperty =
        AvaloniaProperty.Register<ExamCard, SemanticTone>(nameof(CountdownTone), SemanticTone.Primary);

    public static readonly StyledProperty<string?> LocationDisplayProperty =
        AvaloniaProperty.Register<ExamCard, string?>(nameof(LocationDisplay));

    public static readonly StyledProperty<string?> NotesProperty =
        AvaloniaProperty.Register<ExamCard, string?>(nameof(Notes));

    public static readonly StyledProperty<bool> HasNotesProperty =
        AvaloniaProperty.Register<ExamCard, bool>(nameof(HasNotes));

    public static readonly StyledProperty<string?> ScoreDisplayProperty =
        AvaloniaProperty.Register<ExamCard, string?>(nameof(ScoreDisplay));

    public static readonly StyledProperty<bool> HasScoreProperty =
        AvaloniaProperty.Register<ExamCard, bool>(nameof(HasScore));

    public static readonly StyledProperty<string?> WeightDisplayProperty =
        AvaloniaProperty.Register<ExamCard, string?>(nameof(WeightDisplay));

    public static readonly StyledProperty<bool> HasWeightProperty =
        AvaloniaProperty.Register<ExamCard, bool>(nameof(HasWeight));

    public static readonly StyledProperty<bool> ShowActionsProperty =
        AvaloniaProperty.Register<ExamCard, bool>(nameof(ShowActions), true);

    public static readonly StyledProperty<object?> CommandItemProperty =
        AvaloniaProperty.Register<ExamCard, object?>(nameof(CommandItem));

    public static readonly StyledProperty<ICommand?> ViewDetailsCommandProperty =
        AvaloniaProperty.Register<ExamCard, ICommand?>(nameof(ViewDetailsCommand));

    public static readonly StyledProperty<ICommand?> EditCommandProperty =
        AvaloniaProperty.Register<ExamCard, ICommand?>(nameof(EditCommand));

    public static readonly StyledProperty<ICommand?> DeleteCommandProperty =
        AvaloniaProperty.Register<ExamCard, ICommand?>(nameof(DeleteCommand));

    public ExamCard()
    {
        InitializeComponent();
    }

    public string? CourseCode { get => GetValue(CourseCodeProperty); set => SetValue(CourseCodeProperty, value); }
    public string? CourseName { get => GetValue(CourseNameProperty); set => SetValue(CourseNameProperty, value); }
    public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? ExamTypeLabel { get => GetValue(ExamTypeLabelProperty); set => SetValue(ExamTypeLabelProperty, value); }
    public SemanticTone ExamTypeTone { get => GetValue(ExamTypeToneProperty); set => SetValue(ExamTypeToneProperty, value); }
    public string? ExamDateDisplay { get => GetValue(ExamDateDisplayProperty); set => SetValue(ExamDateDisplayProperty, value); }
    public string? CountdownLabel { get => GetValue(CountdownLabelProperty); set => SetValue(CountdownLabelProperty, value); }
    public SemanticTone CountdownTone { get => GetValue(CountdownToneProperty); set => SetValue(CountdownToneProperty, value); }
    public string? LocationDisplay { get => GetValue(LocationDisplayProperty); set => SetValue(LocationDisplayProperty, value); }
    public string? Notes { get => GetValue(NotesProperty); set => SetValue(NotesProperty, value); }
    public bool HasNotes { get => GetValue(HasNotesProperty); set => SetValue(HasNotesProperty, value); }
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
