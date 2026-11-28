using System;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Manages live switching between Light and Dark application themes.
/// </summary>
public interface IThemeService
{
    AppThemeMode CurrentTheme { get; }

    bool IsDarkTheme { get; }

    event Action<AppThemeMode>? ThemeChanged;

    void SetTheme(AppThemeMode mode);

    void ToggleTheme();
}
