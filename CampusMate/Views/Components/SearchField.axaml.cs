using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;

namespace CampusMate.Views.Components;

/// <summary>
/// Reusable search input control with explicit support for planned/disabled header states.
/// </summary>
public partial class SearchField : UserControl
{
    public static readonly StyledProperty<string?> PlaceholderProperty =
        AvaloniaProperty.Register<SearchField, string?>(nameof(Placeholder), "Search...");

    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<SearchField, string?>(
            nameof(Text),
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<bool> IsSearchEnabledProperty =
        AvaloniaProperty.Register<SearchField, bool>(nameof(IsSearchEnabled), true);

    public static readonly StyledProperty<string?> PlannedBadgeProperty =
        AvaloniaProperty.Register<SearchField, string?>(nameof(PlannedBadge));

    public SearchField()
    {
        InitializeComponent();
    }

    public string? Placeholder
    {
        get => GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public bool IsSearchEnabled
    {
        get => GetValue(IsSearchEnabledProperty);
        set => SetValue(IsSearchEnabledProperty, value);
    }

    public string? PlannedBadge
    {
        get => GetValue(PlannedBadgeProperty);
        set => SetValue(PlannedBadgeProperty, value);
    }
}
