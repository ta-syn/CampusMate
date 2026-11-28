using System;
using Avalonia;
using Avalonia.Styling;
using Avalonia.Threading;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Controls runtime Light/Dark ThemeVariant switching without requiring an app restart.
/// </summary>
public sealed class ThemeService : IThemeService
{
    private readonly Action<AppThemeMode>? _applyThemeOverride;

    public ThemeService()
        : this(applyThemeOverride: null)
    {
    }

    public ThemeService(Action<AppThemeMode>? applyThemeOverride)
    {
        _applyThemeOverride = applyThemeOverride;
        SetTheme(AppThemeMode.Light);
    }

    public AppThemeMode CurrentTheme { get; private set; }

    public bool IsDarkTheme => CurrentTheme == AppThemeMode.Dark;

    public event Action<AppThemeMode>? ThemeChanged;

    public void SetTheme(AppThemeMode mode)
    {
        CurrentTheme = mode;

        if (_applyThemeOverride is not null)
        {
            _applyThemeOverride(mode);
        }
        else if (Application.Current is { } app)
        {
            var variant = mode == AppThemeMode.Dark
                ? ThemeVariant.Dark
                : ThemeVariant.Light;

            if (Dispatcher.UIThread.CheckAccess())
            {
                app.RequestedThemeVariant = variant;
            }
            else
            {
                Dispatcher.UIThread.Post(() => app.RequestedThemeVariant = variant);
            }
        }

        ThemeChanged?.Invoke(mode);
    }

    public void ToggleTheme() =>
        SetTheme(IsDarkTheme ? AppThemeMode.Light : AppThemeMode.Dark);
}
