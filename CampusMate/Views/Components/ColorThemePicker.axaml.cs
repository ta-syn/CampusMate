using System.Collections.Generic;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using CampusMate.ViewModels;

namespace CampusMate.Views.Components;

/// <summary>
/// Compact header palette picker displaying all 10 ShareBox color themes with swatch previews.
/// </summary>
public partial class ColorThemePicker : UserControl
{
    public static readonly StyledProperty<IReadOnlyList<ThemeOptionViewModel>?> OptionsProperty =
        AvaloniaProperty.Register<ColorThemePicker, IReadOnlyList<ThemeOptionViewModel>?>(nameof(Options));

    public static readonly StyledProperty<string> ActiveThemeNameProperty =
        AvaloniaProperty.Register<ColorThemePicker, string>(nameof(ActiveThemeName), "Obsidian");

    public static readonly StyledProperty<string> ActiveSeriesCodeProperty =
        AvaloniaProperty.Register<ColorThemePicker, string>(nameof(ActiveSeriesCode), "22.6");

    public static readonly StyledProperty<IBrush?> ActivePrimaryBrushProperty =
        AvaloniaProperty.Register<ColorThemePicker, IBrush?>(nameof(ActivePrimaryBrush), Brushes.Black);

    public static readonly StyledProperty<ICommand?> SelectThemeCommandProperty =
        AvaloniaProperty.Register<ColorThemePicker, ICommand?>(nameof(SelectThemeCommand));

    public ColorThemePicker()
    {
        InitializeComponent();
        PickerFlyoutContent.DataContext = this;
    }

    public IReadOnlyList<ThemeOptionViewModel>? Options
    {
        get => GetValue(OptionsProperty);
        set => SetValue(OptionsProperty, value);
    }

    public string ActiveThemeName
    {
        get => GetValue(ActiveThemeNameProperty);
        set => SetValue(ActiveThemeNameProperty, value);
    }

    public string ActiveSeriesCode
    {
        get => GetValue(ActiveSeriesCodeProperty);
        set => SetValue(ActiveSeriesCodeProperty, value);
    }

    public IBrush? ActivePrimaryBrush
    {
        get => GetValue(ActivePrimaryBrushProperty);
        set => SetValue(ActivePrimaryBrushProperty, value);
    }

    public ICommand? SelectThemeCommand
    {
        get => GetValue(SelectThemeCommandProperty);
        set => SetValue(SelectThemeCommandProperty, value);
    }

    private void OnPickerTriggerClicked(object? sender, RoutedEventArgs e)
    {
        PickerFlyoutContent.DataContext = this;
        FlyoutBase.ShowAttachedFlyout(PickerTriggerButton);
    }

    private void OnThemeOptionClicked(object? sender, RoutedEventArgs e)
    {
        FlyoutBase.GetAttachedFlyout(PickerTriggerButton)?.Hide();
    }
}
