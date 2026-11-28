using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using CampusMate.Models;

namespace CampusMate.Views.Components;

/// <summary>
/// Reusable three-state segmented control for Light, Dark, and live OS System theme synchronization.
/// </summary>
public partial class ThemeSwitcher : UserControl
{
    public static readonly StyledProperty<AppThemeMode> SelectedModeProperty =
        AvaloniaProperty.Register<ThemeSwitcher, AppThemeMode>(nameof(SelectedMode), AppThemeMode.System);

    public static readonly StyledProperty<ICommand?> LightCommandProperty =
        AvaloniaProperty.Register<ThemeSwitcher, ICommand?>(nameof(LightCommand));

    public static readonly StyledProperty<ICommand?> DarkCommandProperty =
        AvaloniaProperty.Register<ThemeSwitcher, ICommand?>(nameof(DarkCommand));

    public static readonly StyledProperty<ICommand?> SystemCommandProperty =
        AvaloniaProperty.Register<ThemeSwitcher, ICommand?>(nameof(SystemCommand));

    public ThemeSwitcher()
    {
        InitializeComponent();
        UpdateActiveClasses();
    }

    public AppThemeMode SelectedMode
    {
        get => GetValue(SelectedModeProperty);
        set => SetValue(SelectedModeProperty, value);
    }

    public ICommand? LightCommand
    {
        get => GetValue(LightCommandProperty);
        set => SetValue(LightCommandProperty, value);
    }

    public ICommand? DarkCommand
    {
        get => GetValue(DarkCommandProperty);
        set => SetValue(DarkCommandProperty, value);
    }

    public ICommand? SystemCommand
    {
        get => GetValue(SystemCommandProperty);
        set => SetValue(SystemCommandProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectedModeProperty)
        {
            UpdateActiveClasses();
        }
    }

    private void UpdateActiveClasses()
    {
        LightButton?.Classes.Set("active", SelectedMode == AppThemeMode.Light);
        DarkButton?.Classes.Set("active", SelectedMode == AppThemeMode.Dark);
        SystemButton?.Classes.Set("active", SelectedMode == AppThemeMode.System);
    }
}
