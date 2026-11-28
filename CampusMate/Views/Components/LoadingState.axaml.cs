using Avalonia;
using Avalonia.Controls;

namespace CampusMate.Views.Components;

/// <summary>
/// Reusable loading indicator component shown during asynchronous SQLite operations.
/// </summary>
public partial class LoadingState : UserControl
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<LoadingState, string?>(nameof(Title), "Loading data...");

    public static readonly StyledProperty<string?> SubtitleProperty =
        AvaloniaProperty.Register<LoadingState, string?>(nameof(Subtitle));

    public LoadingState()
    {
        InitializeComponent();
    }

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Subtitle
    {
        get => GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }
}
