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

    GlassThemeSettings CurrentGlassSettings => GlassThemeSettings.Default;

    bool IsGlassEnabled => CurrentGlassSettings.IsEnabled;

    bool IsDarkTheme { get; }

    bool IsLightMode { get; }

    bool IsDarkMode { get; }

    bool IsSystemMode { get; }

    event Action<AppThemeMode>? ThemeChanged;

    event Action<AppColorTheme>? ColorThemeChanged { add { } remove { } }

    event Action<GlassThemeSettings>? GlassThemeChanged { add { } remove { } }

    void SetTheme(AppThemeMode mode);

    void SetColorTheme(AppColorTheme colorTheme) { }

    void SetGlassSettings(GlassThemeSettings settings) { }

    void SetGlassEnabled(bool enabled) => SetGlassSettings(CurrentGlassSettings with { IsEnabled = enabled });

    void ApplyGlassPreset(GlassPresetKind preset) =>
        SetGlassSettings(GlassThemeSettings.FromPreset(preset, CurrentGlassSettings));

    void ToggleTheme();

    void NotifySystemThemeChanged();
}
