using System;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Manages live switching across Light, Dark, and OS System theme synchronization.
/// </summary>
public interface IThemeService
{
    AppThemeMode CurrentTheme { get; }

    AppThemeMode EffectiveTheme { get; }

    bool IsDarkTheme { get; }

    bool IsLightMode { get; }

    bool IsDarkMode { get; }

    bool IsSystemMode { get; }

    event Action<AppThemeMode>? ThemeChanged;

    void SetTheme(AppThemeMode mode);

    void ToggleTheme();

    void NotifySystemThemeChanged();
}
