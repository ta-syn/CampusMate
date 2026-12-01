using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;

namespace CampusMate.Views.Components;

/// <summary>
/// Reusable card displaying the active university student's saved SQLite profile and actions.
/// </summary>
public partial class StudentProfileCard : UserControl
{
    public static readonly StyledProperty<string?> FullNameProperty =
        AvaloniaProperty.Register<StudentProfileCard, string?>(nameof(FullName));

    public static readonly StyledProperty<string?> InitialsProperty =
        AvaloniaProperty.Register<StudentProfileCard, string?>(nameof(Initials), "ST");

    public static readonly StyledProperty<byte[]?> AvatarDataProperty =
        AvaloniaProperty.Register<StudentProfileCard, byte[]?>(nameof(AvatarData));

    public static readonly StyledProperty<string?> StudentIdProperty =
        AvaloniaProperty.Register<StudentProfileCard, string?>(nameof(StudentId));

    public static readonly StyledProperty<string?> EmailProperty =
        AvaloniaProperty.Register<StudentProfileCard, string?>(nameof(Email));

    public static readonly StyledProperty<string?> DepartmentProperty =
        AvaloniaProperty.Register<StudentProfileCard, string?>(nameof(Department));

    public static readonly StyledProperty<string?> UniversityProperty =
        AvaloniaProperty.Register<StudentProfileCard, string?>(nameof(University));

    public static readonly StyledProperty<string?> SemesterProperty =
        AvaloniaProperty.Register<StudentProfileCard, string?>(nameof(Semester));

    public static readonly StyledProperty<string?> TimestampsSummaryProperty =
        AvaloniaProperty.Register<StudentProfileCard, string?>(nameof(TimestampsSummary));

    public static readonly StyledProperty<ICommand?> EditCommandProperty =
        AvaloniaProperty.Register<StudentProfileCard, ICommand?>(nameof(EditCommand));

    public static readonly StyledProperty<ICommand?> DeleteCommandProperty =
        AvaloniaProperty.Register<StudentProfileCard, ICommand?>(nameof(DeleteCommand));

    public StudentProfileCard()
    {
        InitializeComponent();
    }

    public string? FullName { get => GetValue(FullNameProperty); set => SetValue(FullNameProperty, value); }
    public string? Initials { get => GetValue(InitialsProperty); set => SetValue(InitialsProperty, value); }
    public byte[]? AvatarData { get => GetValue(AvatarDataProperty); set => SetValue(AvatarDataProperty, value); }
    public string? StudentId { get => GetValue(StudentIdProperty); set => SetValue(StudentIdProperty, value); }
    public string? Email { get => GetValue(EmailProperty); set => SetValue(EmailProperty, value); }
    public string? Department { get => GetValue(DepartmentProperty); set => SetValue(DepartmentProperty, value); }
    public string? University { get => GetValue(UniversityProperty); set => SetValue(UniversityProperty, value); }
    public string? Semester { get => GetValue(SemesterProperty); set => SetValue(SemesterProperty, value); }
    public string? TimestampsSummary { get => GetValue(TimestampsSummaryProperty); set => SetValue(TimestampsSummaryProperty, value); }
    public ICommand? EditCommand { get => GetValue(EditCommandProperty); set => SetValue(EditCommandProperty, value); }
    public ICommand? DeleteCommand { get => GetValue(DeleteCommandProperty); set => SetValue(DeleteCommandProperty, value); }
}
