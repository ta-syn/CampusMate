using System;
using Avalonia;
using Avalonia.Styling;
using Avalonia.Threading;
using CampusMate.Models;

using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Services;

/// <summary>
/// Controls runtime Light/Dark ThemeVariant switching without requiring an app restart
/// and persists the user's selected theme safely across restarts via <see cref="IAppPreferencesService"/>.
/// </summary>
public sealed class ThemeService : IThemeService
{
    private readonly IAppPreferencesService? _preferencesService;
    private readonly Action<AppThemeMode>? _applyThemeOverride;

    public ThemeService()
        : this(preferencesService: null, applyThemeOverride: null)
    {
    }

    [ActivatorUtilitiesConstructor]
    public ThemeService(IAppPreferencesService preferencesService)
        : this(preferencesService, applyThemeOverride: null)
    {
        ArgumentNullException.ThrowIfNull(preferencesService);
    }

    public ThemeService(Action<AppThemeMode>? applyThemeOverride)
        : this(preferencesService: null, applyThemeOverride: applyThemeOverride)
    {
    }

    private ThemeService(
        IAppPreferencesService? preferencesService,
        Action<AppThemeMode>? applyThemeOverride)
    {
        _preferencesService = preferencesService;
        _applyThemeOverride = applyThemeOverride;

        var initialTheme = _preferencesService?.LoadThemeMode() ?? AppThemeMode.Light;
        ApplyTheme(initialTheme, persistPreference: false);
    }

    public AppThemeMode CurrentTheme { get; private set; }

    public bool IsDarkTheme => CurrentTheme == AppThemeMode.Dark;

    public event Action<AppThemeMode>? ThemeChanged;

    public void SetTheme(AppThemeMode mode) => ApplyTheme(mode, persistPreference: true);

    public void ToggleTheme() =>
        SetTheme(IsDarkTheme ? AppThemeMode.Light : AppThemeMode.Dark);

    private void ApplyTheme(AppThemeMode mode, bool persistPreference)
    {
        CurrentTheme = mode;

        if (persistPreference)
        {
            _preferencesService?.SaveThemeMode(mode);
        }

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
}
