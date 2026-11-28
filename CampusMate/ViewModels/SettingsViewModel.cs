using System;
using System.Collections.Generic;
using CampusMate.Models;
using CampusMate.Services;
using CommunityToolkit.Mvvm.Input;

namespace CampusMate.ViewModels;

/// <summary>
/// Settings ViewModel supporting live Light/Dark theme switching, verified environment metadata,
/// and design-system component pattern demonstrations for future modules.
/// </summary>
public sealed class SettingsViewModel : PageViewModelBase
{
    private readonly IThemeService _themeService;

    public SettingsViewModel(IAppInfoService appInfoService, IThemeService themeService)
        : base(
            section: AppSection.Settings,
            title: "Settings",
            subtitle: "Theme switching, verified environment table, and reusable UI pattern foundation",
            sectionTag: "SETTINGS · THEME ACTIVE",
            description:
                "Switch between Light and Dark themes immediately without restarting, inspect verified " +
                "environment details, and preview reusable form, table, and feedback patterns.",
            plannedPhase: "Phase 04+",
            plannedCapabilities:
            [
                "Persist user theme and attendance threshold settings in SQLite",
                "Local database backup and export utilities"
            ])
    {
        ArgumentNullException.ThrowIfNull(appInfoService);
        ArgumentNullException.ThrowIfNull(themeService);

        _themeService = themeService;

        ApplicationName = appInfoService.ApplicationName;
        AppVersion = appInfoService.Version;
        TargetFramework = appInfoService.TargetFramework;
        UiFramework = appInfoService.UiFramework;
        PhaseStatus = appInfoService.PhaseStatus;
        RuntimePlatform = appInfoService.RuntimePlatform;

        SemesterPreviewOptions = ["Fall 2026", "Spring 2027", "Summer 2027"];

        SetLightThemeCommand = new RelayCommand(() => _themeService.SetTheme(AppThemeMode.Light));
        SetDarkThemeCommand = new RelayCommand(() => _themeService.SetTheme(AppThemeMode.Dark));

        _themeService.ThemeChanged += OnThemeChanged;
    }

    public string ApplicationName { get; }
    public string AppVersion { get; }
    public string TargetFramework { get; }
    public string UiFramework { get; }
    public string PhaseStatus { get; }
    public string RuntimePlatform { get; }

    public IReadOnlyList<string> SemesterPreviewOptions { get; }

    public IRelayCommand SetLightThemeCommand { get; }
    public IRelayCommand SetDarkThemeCommand { get; }

    public bool IsLightTheme => !_themeService.IsDarkTheme;
    public bool IsDarkTheme => _themeService.IsDarkTheme;
    public string ActiveThemeLabel => IsDarkTheme ? "Dark Theme (#10131C)" : "Light Theme (#F6F7FB)";

    private void OnThemeChanged(AppThemeMode _)
    {
        OnPropertyChanged(nameof(IsLightTheme));
        OnPropertyChanged(nameof(IsDarkTheme));
        OnPropertyChanged(nameof(ActiveThemeLabel));
    }
}
