using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using CampusMate.Infrastructure;
using CampusMate.Models;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Services;

/// <summary>
/// Controls runtime Light/Dark/System ThemeVariant and 10-palette color theme switching
/// with zero startup flash, live OS appearance tracking, and persistent preferences.
/// </summary>
public sealed class ThemeService : IThemeService, IDisposable
{
    private readonly IAppPreferencesService? _preferencesService;
    private readonly Action<AppThemeMode>? _applyThemeOverride;
    private readonly Func<bool>? _systemDarkOverride;
    private Application? _attachedApp;
    private IPlatformSettings? _attachedPlatformSettings;
    private ResourceDictionary? _activeDynamicThemeDict;
    private AppColorTheme? _appliedResourceColorTheme;
    private (bool IsEnabled, double SurfaceOpacity, bool ProtectReadability, bool UsesOsDesktopBackdrop)? _appliedPaletteSignature;
    private bool _osListenerAttached;
    private bool _disposed;

    public ThemeService()
        : this(preferencesService: null, applyThemeOverride: null, systemDarkOverride: null)
    {
    }

    [ActivatorUtilitiesConstructor]
    public ThemeService(IAppPreferencesService preferencesService)
        : this(preferencesService, applyThemeOverride: null, systemDarkOverride: null)
    {
        ArgumentNullException.ThrowIfNull(preferencesService);
    }

    public ThemeService(
        Action<AppThemeMode>? applyThemeOverride,
        Func<bool>? systemDarkOverride = null)
        : this(preferencesService: null, applyThemeOverride: applyThemeOverride, systemDarkOverride: systemDarkOverride)
    {
    }

    private ThemeService(
        IAppPreferencesService? preferencesService,
        Action<AppThemeMode>? applyThemeOverride,
        Func<bool>? systemDarkOverride)
    {
        _preferencesService = preferencesService;
        _applyThemeOverride = applyThemeOverride;
        _systemDarkOverride = systemDarkOverride;

        AttachOsThemeListener();

        CurrentColorTheme = _preferencesService?.LoadColorTheme() ?? ThemeCatalog.DefaultColorTheme;
        CurrentGlassSettings = (_preferencesService?.LoadGlassSettings() ?? GlassThemeSettings.Default).Normalize();
        var initialTheme = _preferencesService?.LoadThemeMode() ?? AppThemeMode.System;
        ApplyAppearanceAndPalette(
            initialTheme,
            CurrentColorTheme,
            CurrentGlassSettings,
            persistMode: false,
            persistColor: false,
            persistGlass: false);
    }

    public AppThemeMode CurrentTheme { get; private set; }

    public AppThemeMode EffectiveTheme => CurrentTheme switch
    {
        AppThemeMode.Dark => AppThemeMode.Dark,
        AppThemeMode.Light => AppThemeMode.Light,
        _ => ResolveSystemIsDark() ? AppThemeMode.Dark : AppThemeMode.Light
    };

    public AppColorTheme CurrentColorTheme { get; private set; } = ThemeCatalog.DefaultColorTheme;

    public ThemeDefinition CurrentThemeDefinition => ThemeCatalog.GetDefinition(CurrentColorTheme);

    public IReadOnlyList<ThemeDefinition> AvailableColorThemes => ThemeCatalog.AllThemes;

    public GlassThemeSettings CurrentGlassSettings { get; private set; } = GlassThemeSettings.Default;

    public bool IsGlassEnabled => CurrentGlassSettings.IsEnabled;

    public bool IsDarkTheme => EffectiveTheme == AppThemeMode.Dark;

    public bool IsLightMode => CurrentTheme == AppThemeMode.Light;

    public bool IsDarkMode => CurrentTheme == AppThemeMode.Dark;

    public bool IsSystemMode => CurrentTheme == AppThemeMode.System;

    public event Action<AppThemeMode>? ThemeChanged;

    public event Action<AppColorTheme>? ColorThemeChanged;

    public event Action<GlassThemeSettings>? GlassThemeChanged;

    public void SetTheme(AppThemeMode mode) =>
        ApplyAppearanceAndPalette(mode, CurrentColorTheme, CurrentGlassSettings, persistMode: true, persistColor: false, persistGlass: false);

    public void SetColorTheme(AppColorTheme colorTheme) =>
        ApplyAppearanceAndPalette(CurrentTheme, colorTheme, CurrentGlassSettings, persistMode: false, persistColor: true, persistGlass: false);

    public void SetGlassSettings(GlassThemeSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var normalized = settings.Normalize();
        ApplyAppearanceAndPalette(CurrentTheme, CurrentColorTheme, normalized, persistMode: false, persistColor: false, persistGlass: true);
    }

    public void SetGlassEnabled(bool enabled) =>
        SetGlassSettings(CurrentGlassSettings with { IsEnabled = enabled });

    public void ApplyGlassPreset(GlassPresetKind preset) =>
        SetGlassSettings(GlassThemeSettings.FromPreset(preset, CurrentGlassSettings));

    public void ToggleTheme() => SetTheme(CurrentTheme switch
    {
        AppThemeMode.Light => AppThemeMode.Dark,
        AppThemeMode.Dark => AppThemeMode.System,
        _ => AppThemeMode.Light
    });

    public void NotifySystemThemeChanged()
    {
        if (CurrentTheme != AppThemeMode.System)
        {
            return;
        }

        if (_applyThemeOverride is null &&
            Application.Current is not null &&
            !Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => ThemeChanged?.Invoke(CurrentTheme));
            return;
        }

        ThemeChanged?.Invoke(CurrentTheme);
    }

    private void ApplyAppearanceAndPalette(
        AppThemeMode mode,
        AppColorTheme colorTheme,
        GlassThemeSettings glassSettings,
        bool persistMode,
        bool persistColor,
        bool persistGlass)
    {
        CurrentTheme = mode;
        CurrentColorTheme = colorTheme;
        CurrentGlassSettings = glassSettings.Normalize();

        if (persistMode)
        {
            _preferencesService?.SaveThemeMode(mode);
        }

        if (persistColor)
        {
            _preferencesService?.SaveColorTheme(colorTheme);
        }

        if (persistGlass)
        {
            _preferencesService?.SaveGlassSettings(CurrentGlassSettings);
        }

        AttachOsThemeListener();

        if (_applyThemeOverride is not null)
        {
            _applyThemeOverride(mode);
            if (persistColor)
            {
                ColorThemeChanged?.Invoke(colorTheme);
            }
            if (persistGlass)
            {
                GlassThemeChanged?.Invoke(CurrentGlassSettings);
            }
            ThemeChanged?.Invoke(mode);
            return;
        }

        if (Application.Current is { } app)
        {
            var variant = mode switch
            {
                AppThemeMode.Dark => ThemeVariant.Dark,
                AppThemeMode.Light => ThemeVariant.Light,
                _ => ThemeVariant.Default
            };

            void ApplyOnUi()
            {
                EnsurePaletteDictionaryApplied(app, colorTheme, CurrentGlassSettings);
                if (app.RequestedThemeVariant != variant)
                {
                    app.RequestedThemeVariant = variant;
                }

                if (persistColor)
                {
                    ColorThemeChanged?.Invoke(colorTheme);
                }

                if (persistGlass)
                {
                    GlassThemeChanged?.Invoke(CurrentGlassSettings);
                }

                ThemeChanged?.Invoke(mode);
            }

            if (Dispatcher.UIThread.CheckAccess())
            {
                ApplyOnUi();
            }
            else
            {
                Dispatcher.UIThread.Post(ApplyOnUi);
            }

            return;
        }

        if (persistColor)
        {
            ColorThemeChanged?.Invoke(colorTheme);
        }

        if (persistGlass)
        {
            GlassThemeChanged?.Invoke(CurrentGlassSettings);
        }

        ThemeChanged?.Invoke(mode);
    }

    private void EnsurePaletteDictionaryApplied(
        Application app,
        AppColorTheme colorTheme,
        GlassThemeSettings glassSettings)
    {
        // Only rebuild ResourceDictionary when palette-affecting tokens actually change;
        // dragging Blur/Clarity or switching studio scenes skips MergedDictionaries churn for 60 FPS sliders.
        var signature = (
            glassSettings.IsEnabled,
            Math.Round(glassSettings.SurfaceOpacity, 3),
            glassSettings.ProtectReadability,
            glassSettings.UsesOsDesktopBackdrop);

        if (_appliedResourceColorTheme == colorTheme &&
            _appliedPaletteSignature == signature &&
            _activeDynamicThemeDict is not null &&
            app.Resources.MergedDictionaries.Contains(_activeDynamicThemeDict))
        {
            return;
        }

        var definition = ThemeCatalog.GetDefinition(colorTheme);
        var nextDictionary = ThemeResourceDictionaryBuilder.BuildThemeContainer(definition, glassSettings);

        if (_activeDynamicThemeDict is not null)
        {
            app.Resources.MergedDictionaries.Remove(_activeDynamicThemeDict);
        }

        app.Resources.MergedDictionaries.Add(nextDictionary);
        _activeDynamicThemeDict = nextDictionary;
        _appliedResourceColorTheme = colorTheme;
        _appliedPaletteSignature = signature;
    }

    private bool ResolveSystemIsDark()
    {
        if (_systemDarkOverride is not null)
        {
            return _systemDarkOverride();
        }

        if (Application.Current is { } app)
        {
            var colorValues = app.PlatformSettings?.GetColorValues();
            if (colorValues is not null)
            {
                return colorValues.ThemeVariant == PlatformThemeVariant.Dark;
            }

            if (app.ActualThemeVariant == ThemeVariant.Dark)
            {
                return true;
            }
        }

        return false;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_activeDynamicThemeDict is not null &&
            Application.Current is { } currentApp)
        {
            var dictToRemove = _activeDynamicThemeDict;
            _activeDynamicThemeDict = null;
            _appliedResourceColorTheme = null;
            _appliedPaletteSignature = null;
            if (Dispatcher.UIThread.CheckAccess())
            {
                currentApp.Resources.MergedDictionaries.Remove(dictToRemove);
            }
            else
            {
                Dispatcher.UIThread.Post(() => currentApp.Resources.MergedDictionaries.Remove(dictToRemove));
            }
        }
        else
        {
            _activeDynamicThemeDict = null;
            _appliedResourceColorTheme = null;
            _appliedPaletteSignature = null;
        }

        if (_attachedApp is not null)
        {
            _attachedApp.ActualThemeVariantChanged -= OnAppActualThemeVariantChanged;
            _attachedApp = null;
        }

        if (_attachedPlatformSettings is not null)
        {
            _attachedPlatformSettings.ColorValuesChanged -= OnPlatformColorValuesChanged;
            _attachedPlatformSettings = null;
        }

        _osListenerAttached = false;
    }

    private void AttachOsThemeListener()
    {
        if (_disposed || _osListenerAttached || _applyThemeOverride is not null || Application.Current is not { } app)
        {
            return;
        }

        _attachedApp = app;
        app.ActualThemeVariantChanged += OnAppActualThemeVariantChanged;

        if (app.PlatformSettings is { } platformSettings)
        {
            _attachedPlatformSettings = platformSettings;
            platformSettings.ColorValuesChanged += OnPlatformColorValuesChanged;
        }

        _osListenerAttached = true;
    }

    private void OnAppActualThemeVariantChanged(object? sender, EventArgs e) => NotifySystemThemeChanged();

    private void OnPlatformColorValuesChanged(object? sender, PlatformColorValues e) => NotifySystemThemeChanged();
}
