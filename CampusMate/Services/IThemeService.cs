using System;
using System.Collections.Generic;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Manages live switching across Light, Dark, and OS System appearance modes
/// alongside the 10 flagship ShareBox color themes.
/// </summary>
public interface IThemeService
{
    AppThemeMode CurrentTheme { get; }

    AppThemeMode EffectiveTheme { get; }

    AppColorTheme CurrentColorTheme => ThemeCatalog.DefaultColorTheme;

    ThemeDefinition CurrentThemeDefinition => ThemeCatalog.GetDefinition(CurrentColorTheme);

    IReadOnlyList<ThemeDefinition> AvailableColorThemes => ThemeCatalog.AllThemes;

    bool IsDarkTheme { get; }

    bool IsLightMode { get; }

    bool IsDarkMode { get; }

    bool IsSystemMode { get; }

    event Action<AppThemeMode>? ThemeChanged;

    event Action<AppColorTheme>? ColorThemeChanged { add { } remove { } }

    void SetTheme(AppThemeMode mode);

    void SetColorTheme(AppColorTheme colorTheme) { }

    void ToggleTheme();

    void NotifySystemThemeChanged();
}
