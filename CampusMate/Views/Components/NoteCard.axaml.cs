using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using CampusMate.Models;

namespace CampusMate.Views.Components;

/// <summary>
/// Reusable card rendering a persisted <see cref="Note"/> with course link, pin status pill,
/// readable content preview, timestamps, and Read/Pin/Edit/Delete actions.
/// </summary>
public partial class NoteCard : UserControl
{
    public static readonly StyledProperty<string?> CourseCodeProperty =
        AvaloniaProperty.Register<NoteCard, string?>(nameof(CourseCode));

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<NoteCard, string?>(nameof(Title));

    public static readonly StyledProperty<string?> ContentPreviewProperty =
        AvaloniaProperty.Register<NoteCard, string?>(nameof(ContentPreview));

    public static readonly StyledProperty<string?> TimestampsSummaryProperty =
        AvaloniaProperty.Register<NoteCard, string?>(nameof(TimestampsSummary));

    public static readonly StyledProperty<string?> TagsDisplayProperty =
        AvaloniaProperty.Register<NoteCard, string?>(nameof(TagsDisplay));

    public static readonly StyledProperty<bool> HasTagsProperty =
        AvaloniaProperty.Register<NoteCard, bool>(nameof(HasTags));

    public static readonly StyledProperty<bool> IsPinnedProperty =
        AvaloniaProperty.Register<NoteCard, bool>(nameof(IsPinned));

    public static readonly StyledProperty<string?> PinActionLabelProperty =
        AvaloniaProperty.Register<NoteCard, string?>(nameof(PinActionLabel), "Pin");

    public static readonly StyledProperty<bool> HasCourseProperty =
        AvaloniaProperty.Register<NoteCard, bool>(nameof(HasCourse));

    public static readonly StyledProperty<object?> CommandItemProperty =
        AvaloniaProperty.Register<NoteCard, object?>(nameof(CommandItem));

    public static readonly StyledProperty<ICommand?> ReadCommandProperty =
        AvaloniaProperty.Register<NoteCard, ICommand?>(nameof(ReadCommand));

    public static readonly StyledProperty<ICommand?> TogglePinCommandProperty =
        AvaloniaProperty.Register<NoteCard, ICommand?>(nameof(TogglePinCommand));

    public static readonly StyledProperty<ICommand?> EditCommandProperty =
        AvaloniaProperty.Register<NoteCard, ICommand?>(nameof(EditCommand));

    public static readonly StyledProperty<ICommand?> DeleteCommandProperty =
        AvaloniaProperty.Register<NoteCard, ICommand?>(nameof(DeleteCommand));

    public static readonly DirectProperty<NoteCard, SemanticTone> CourseBadgeToneProperty =
        AvaloniaProperty.RegisterDirect<NoteCard, SemanticTone>(
            nameof(CourseBadgeTone),
            owner => owner.CourseBadgeTone);

    public NoteCard()
    {
        InitializeComponent();
    }

    public string? CourseCode { get => GetValue(CourseCodeProperty); set => SetValue(CourseCodeProperty, value); }
    public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? ContentPreview { get => GetValue(ContentPreviewProperty); set => SetValue(ContentPreviewProperty, value); }
    public string? TimestampsSummary { get => GetValue(TimestampsSummaryProperty); set => SetValue(TimestampsSummaryProperty, value); }
    public string? TagsDisplay { get => GetValue(TagsDisplayProperty); set => SetValue(TagsDisplayProperty, value); }
    public bool HasTags { get => GetValue(HasTagsProperty); set => SetValue(HasTagsProperty, value); }
    public bool IsPinned { get => GetValue(IsPinnedProperty); set => SetValue(IsPinnedProperty, value); }
    public string? PinActionLabel { get => GetValue(PinActionLabelProperty); set => SetValue(PinActionLabelProperty, value); }
    public bool HasCourse { get => GetValue(HasCourseProperty); set => SetValue(HasCourseProperty, value); }
    public object? CommandItem { get => GetValue(CommandItemProperty); set => SetValue(CommandItemProperty, value); }
    public ICommand? ReadCommand { get => GetValue(ReadCommandProperty); set => SetValue(ReadCommandProperty, value); }
    public ICommand? TogglePinCommand { get => GetValue(TogglePinCommandProperty); set => SetValue(TogglePinCommandProperty, value); }
    public ICommand? EditCommand { get => GetValue(EditCommandProperty); set => SetValue(EditCommandProperty, value); }
    public ICommand? DeleteCommand { get => GetValue(DeleteCommandProperty); set => SetValue(DeleteCommandProperty, value); }

    public SemanticTone CourseBadgeTone => HasCourse ? SemanticTone.Primary : SemanticTone.Neutral;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == HasCourseProperty)
        {
            var oldTone = change.GetOldValue<bool>() ? SemanticTone.Primary : SemanticTone.Neutral;
            var newTone = change.GetNewValue<bool>() ? SemanticTone.Primary : SemanticTone.Neutral;
            RaisePropertyChanged(CourseBadgeToneProperty, oldTone, newTone);
        }
    }
}
