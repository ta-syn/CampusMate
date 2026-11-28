using Avalonia;
using Avalonia.Controls;

namespace CampusMate.Views.Components;

/// <summary>
/// Reusable empty-state feedback component for pages or lists with no data yet.
/// </summary>
public partial class EmptyState : UserControl
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<EmptyState, string?>(nameof(Title));

    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<EmptyState, string?>(nameof(Description));

    public static readonly StyledProperty<string?> IconKeyProperty =
        AvaloniaProperty.Register<EmptyState, string?>(nameof(IconKey), "IconInfo");

    public static readonly StyledProperty<string?> BadgeTextProperty =
        AvaloniaProperty.Register<EmptyState, string?>(nameof(BadgeText));

    public EmptyState()
    {
        InitializeComponent();
    }

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public string? IconKey
    {
        get => GetValue(IconKeyProperty);
        set => SetValue(IconKeyProperty, value);
    }

    public string? BadgeText
    {
        get => GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }
}
