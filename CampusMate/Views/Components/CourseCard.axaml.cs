using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using CampusMate.Models;

namespace CampusMate.Views.Components;

/// <summary>
/// Reusable card presenting a saved course record along with semester, projected grade, and actions.
/// </summary>
public partial class CourseCard : UserControl
{
    public static readonly StyledProperty<string?> CourseCodeProperty =
        AvaloniaProperty.Register<CourseCard, string?>(nameof(CourseCode));

    public static readonly StyledProperty<string?> CourseNameProperty =
        AvaloniaProperty.Register<CourseCard, string?>(nameof(CourseName));

    public static readonly StyledProperty<string?> CreditHoursLabelProperty =
        AvaloniaProperty.Register<CourseCard, string?>(nameof(CreditHoursLabel));

    public static readonly StyledProperty<string?> SemesterNameProperty =
        AvaloniaProperty.Register<CourseCard, string?>(nameof(SemesterName));

    public static readonly StyledProperty<bool> HasSemesterProperty =
        AvaloniaProperty.Register<CourseCard, bool>(nameof(HasSemester));

    public static readonly StyledProperty<string?> GradeBadgeTextProperty =
        AvaloniaProperty.Register<CourseCard, string?>(nameof(GradeBadgeText));

    public static readonly StyledProperty<SemanticTone> GradeBadgeToneProperty =
        AvaloniaProperty.Register<CourseCard, SemanticTone>(nameof(GradeBadgeTone), SemanticTone.Neutral);

    public static readonly StyledProperty<string?> GradeAdviceProperty =
        AvaloniaProperty.Register<CourseCard, string?>(nameof(GradeAdvice));

    public static readonly StyledProperty<string?> InstructorDisplayProperty =
        AvaloniaProperty.Register<CourseCard, string?>(nameof(InstructorDisplay));

    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<CourseCard, string?>(nameof(Description));

    public static readonly StyledProperty<bool> HasDescriptionProperty =
        AvaloniaProperty.Register<CourseCard, bool>(nameof(HasDescription));

    public static readonly StyledProperty<string?> TimestampsSummaryProperty =
        AvaloniaProperty.Register<CourseCard, string?>(nameof(TimestampsSummary));

    public static readonly StyledProperty<object?> CommandItemProperty =
        AvaloniaProperty.Register<CourseCard, object?>(nameof(CommandItem));

    public static readonly StyledProperty<ICommand?> EditCommandProperty =
        AvaloniaProperty.Register<CourseCard, ICommand?>(nameof(EditCommand));

    public static readonly StyledProperty<ICommand?> DeleteCommandProperty =
        AvaloniaProperty.Register<CourseCard, ICommand?>(nameof(DeleteCommand));

    public CourseCard()
    {
        InitializeComponent();
    }

    public string? CourseCode { get => GetValue(CourseCodeProperty); set => SetValue(CourseCodeProperty, value); }
    public string? CourseName { get => GetValue(CourseNameProperty); set => SetValue(CourseNameProperty, value); }
    public string? CreditHoursLabel { get => GetValue(CreditHoursLabelProperty); set => SetValue(CreditHoursLabelProperty, value); }
    public string? SemesterName { get => GetValue(SemesterNameProperty); set => SetValue(SemesterNameProperty, value); }
    public bool HasSemester { get => GetValue(HasSemesterProperty); set => SetValue(HasSemesterProperty, value); }
    public string? GradeBadgeText { get => GetValue(GradeBadgeTextProperty); set => SetValue(GradeBadgeTextProperty, value); }
    public SemanticTone GradeBadgeTone { get => GetValue(GradeBadgeToneProperty); set => SetValue(GradeBadgeToneProperty, value); }
    public string? GradeAdvice { get => GetValue(GradeAdviceProperty); set => SetValue(GradeAdviceProperty, value); }
    public string? InstructorDisplay { get => GetValue(InstructorDisplayProperty); set => SetValue(InstructorDisplayProperty, value); }
    public string? Description { get => GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }
    public bool HasDescription { get => GetValue(HasDescriptionProperty); set => SetValue(HasDescriptionProperty, value); }
    public string? TimestampsSummary { get => GetValue(TimestampsSummaryProperty); set => SetValue(TimestampsSummaryProperty, value); }
    public object? CommandItem { get => GetValue(CommandItemProperty); set => SetValue(CommandItemProperty, value); }
    public ICommand? EditCommand { get => GetValue(EditCommandProperty); set => SetValue(EditCommandProperty, value); }
    public ICommand? DeleteCommand { get => GetValue(DeleteCommandProperty); set => SetValue(DeleteCommandProperty, value); }
}
