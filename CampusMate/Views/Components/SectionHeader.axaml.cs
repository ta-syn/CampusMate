using Avalonia;
using Avalonia.Controls;
using CampusMate.Models;

namespace CampusMate.Views.Components;

/// <summary>
/// Consistent section header combining a title, optional subtitle, and optional StatusBadge.
/// </summary>
public partial class SectionHeader : UserControl
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<SectionHeader, string?>(nameof(Title));

    public static readonly StyledProperty<string?> SubtitleProperty =
        AvaloniaProperty.Register<SectionHeader, string?>(nameof(Subtitle));

    public static readonly StyledProperty<string?> BadgeTextProperty =
        AvaloniaProperty.Register<SectionHeader, string?>(nameof(BadgeText));

    public static readonly StyledProperty<SemanticTone> BadgeToneProperty =
        AvaloniaProperty.Register<SectionHeader, SemanticTone>(nameof(BadgeTone), SemanticTone.Neutral);

    public SectionHeader()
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

    public string? BadgeText
    {
        get => GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    public SemanticTone BadgeTone
    {
        get => GetValue(BadgeToneProperty);
        set => SetValue(BadgeToneProperty, value);
    }
}
