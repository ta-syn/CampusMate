using System;
using Avalonia;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using CampusMate.Models;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Services;

/// <summary>
/// Controls runtime Light/Dark/System ThemeVariant switching with zero startup flash,
/// listens live to OS appearance changes when set to System, and persists selections cleanly.
/// </summary>
public sealed class ThemeService : IThemeService, IDisposable
{
    private readonly IAppPreferencesService? _preferencesService;
    private readonly Action<AppThemeMode>? _applyThemeOverride;
    private readonly Func<bool>? _systemDarkOverride;
    private Application? _attachedApp;
    private IPlatformSettings? _attachedPlatformSettings;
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

        var initialTheme = _preferencesService?.LoadThemeMode() ?? AppThemeMode.System;
        ApplyTheme(initialTheme, persistPreference: false);
    }

    public AppThemeMode CurrentTheme { get; private set; }

    public AppThemeMode EffectiveTheme => CurrentTheme switch
    {
        AppThemeMode.Dark => AppThemeMode.Dark,
        AppThemeMode.Light => AppThemeMode.Light,
        _ => ResolveSystemIsDark() ? AppThemeMode.Dark : AppThemeMode.Light
    };

    public bool IsDarkTheme => EffectiveTheme == AppThemeMode.Dark;

    public bool IsLightMode => CurrentTheme == AppThemeMode.Light;

    public bool IsDarkMode => CurrentTheme == AppThemeMode.Dark;

    public bool IsSystemMode => CurrentTheme == AppThemeMode.System;

    public event Action<AppThemeMode>? ThemeChanged;

    public void SetTheme(AppThemeMode mode) => ApplyTheme(mode, persistPreference: true);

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

    private void ApplyTheme(AppThemeMode mode, bool persistPreference)
    {
        CurrentTheme = mode;

        if (persistPreference)
        {
            _preferencesService?.SaveThemeMode(mode);
        }

        AttachOsThemeListener();

        if (_applyThemeOverride is not null)
        {
            _applyThemeOverride(mode);
        }
        else if (Application.Current is { } app)
        {
            var variant = mode switch
            {
                AppThemeMode.Dark => ThemeVariant.Dark,
                AppThemeMode.Light => ThemeVariant.Light,
                _ => ThemeVariant.Default
            };

            if (Dispatcher.UIThread.CheckAccess())
            {
                app.RequestedThemeVariant = variant;
                ThemeChanged?.Invoke(mode);
            }
            else
            {
                Dispatcher.UIThread.Post(() =>
                {
                    app.RequestedThemeVariant = variant;
                    ThemeChanged?.Invoke(mode);
                });
            }

            return;
        }

        ThemeChanged?.Invoke(mode);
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
