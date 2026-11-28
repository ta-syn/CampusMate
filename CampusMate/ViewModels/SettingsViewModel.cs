using System;
using System.Collections.Generic;
using CampusMate.Data;
using CampusMate.Models;
using CampusMate.Services;
using CommunityToolkit.Mvvm.Input;

namespace CampusMate.ViewModels;

/// <summary>
/// Settings ViewModel supporting live Light/Dark theme switching, verified environment and SQLite status,
/// and design-system component pattern demonstrations for future modules.
/// </summary>
public sealed class SettingsViewModel : PageViewModelBase
{
    private readonly IThemeService _themeService;
    private bool _cleanedUp;

    public SettingsViewModel(
        IAppInfoService appInfoService,
        IThemeService themeService,
        IDatabasePathProvider databasePathProvider,
        IDatabaseInitializer databaseInitializer)
        : base(
            section: AppSection.Settings,
            title: "Settings",
            subtitle: "Theme switching, verified environment & SQLite status, and UI pattern showcase",
            sectionTag: "SETTINGS · RELEASE v1.0.0",
            description:
                "Switch between Light and Dark themes immediately without restarting and inspect verified " +
                "environment and local SQLite status.",
            plannedPhase: "v1.0.0 · Release",
            plannedCapabilities:
            [
                "Selected Light or Dark theme applies immediately during active session (resets to Light on restart)",
                "Local SQLite backups are supported by copying campusmate.db safely outside the workspace"
            ])
    {
        ArgumentNullException.ThrowIfNull(appInfoService);
        ArgumentNullException.ThrowIfNull(themeService);
        ArgumentNullException.ThrowIfNull(databasePathProvider);
        ArgumentNullException.ThrowIfNull(databaseInitializer);

        _themeService = themeService;

        ApplicationName = appInfoService.ApplicationName;
        AppVersion = appInfoService.Version;
        TargetFramework = appInfoService.TargetFramework;
        UiFramework = appInfoService.UiFramework;
        PhaseStatus = appInfoService.PhaseStatus;
        RuntimePlatform = appInfoService.RuntimePlatform;
        DatabasePath = databasePathProvider.DatabaseFilePath;

        if (databaseInitializer.LastStatus is { } status)
        {
            DatabaseStatus = status.StatusMessage;
            DatabaseStatusTone = status.IsConnected ? SemanticTone.Success : SemanticTone.Warning;
        }
        else if (!string.IsNullOrWhiteSpace(databaseInitializer.LastErrorMessage))
        {
            DatabaseStatus = databaseInitializer.LastErrorMessage;
            DatabaseStatusTone = SemanticTone.Danger;
        }
        else
        {
            DatabaseStatus = "Configured (SQLite)";
            DatabaseStatusTone = SemanticTone.Primary;
        }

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
    public string DatabasePath { get; }
    public string DatabaseStatus { get; }
    public SemanticTone DatabaseStatusTone { get; }

    public IReadOnlyList<string> SemesterPreviewOptions { get; }

    public IRelayCommand SetLightThemeCommand { get; }
    public IRelayCommand SetDarkThemeCommand { get; }

    public bool IsLightTheme => !_themeService.IsDarkTheme;
    public bool IsDarkTheme => _themeService.IsDarkTheme;
    public string ActiveThemeLabel => IsDarkTheme ? "Dark Theme (#10131C)" : "Light Theme (#F6F7FB)";

    public override void OnNavigatedFrom()
    {
        if (_cleanedUp)
        {
            return;
        }

        _themeService.ThemeChanged -= OnThemeChanged;
        _cleanedUp = true;
    }

    private void OnThemeChanged(AppThemeMode _)
    {
        OnPropertyChanged(nameof(IsLightTheme));
        OnPropertyChanged(nameof(IsDarkTheme));
        OnPropertyChanged(nameof(ActiveThemeLabel));
    }
}
