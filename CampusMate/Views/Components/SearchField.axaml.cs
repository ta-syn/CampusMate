using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Interactivity;

namespace CampusMate.Views.Components;

/// <summary>
/// Reusable search input control with clear button support and optional planned/disabled badge states.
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
        UpdateClearButtonVisibility();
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

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TextProperty || change.Property == IsSearchEnabledProperty)
        {
            UpdateClearButtonVisibility();
        }
    }

    private void UpdateClearButtonVisibility()
    {
        if (ClearSearchButton is not null)
        {
            ClearSearchButton.IsVisible = IsSearchEnabled && !string.IsNullOrEmpty(Text);
        }
    }

    private void OnClearClick(object? sender, RoutedEventArgs e)
    {
        SetCurrentValue(TextProperty, string.Empty);
        SearchTextBox.Focus();
    }

    /// <summary>
    /// Moves keyboard focus into the underlying text box and selects any existing query.
    /// </summary>
    public void FocusInput()
    {
        SearchTextBox.Focus();
        SearchTextBox.SelectAll();
    }
}
