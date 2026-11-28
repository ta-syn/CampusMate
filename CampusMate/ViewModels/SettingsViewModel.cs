using System;
using CampusMate.Data;
using CampusMate.Models;
using CampusMate.Services;
using CommunityToolkit.Mvvm.Input;

namespace CampusMate.ViewModels;

/// <summary>
/// Settings ViewModel supporting live persistent Light/Dark theme switching,
/// verified environment, SQLite storage, backup guidance, and local security status.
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
            subtitle: "Appearance, environment health, local storage & offline security",
            sectionTag: "SETTINGS · RELEASE v1.0.0",
            description:
                "Switch between Light and Dark themes immediately without restarting and inspect verified " +
                "environment, storage path, and offline security status.",
            plannedPhase: "v1.0.0 · Release",
            plannedCapabilities:
            [
                "Selected Light or Dark theme applies immediately and persists cleanly across app restarts",
                "Local SQLite backups are supported by copying campusmate.db safely outside the workspace",
                "Offline registration and PBKDF2-SHA256 login protect local student data across sessions"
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
        PreferencesPath = AppPreferencesService.GetPreferencesFilePath(databasePathProvider.DatabaseFilePath);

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
    public string PreferencesPath { get; }
    public string DatabaseStatus { get; }
    public SemanticTone DatabaseStatusTone { get; }
    public string AccountSecuritySummary => "Offline Registration & Login (PBKDF2-SHA256)";
    public string StorageEngineSummary => "SQLite Write-Ahead Logging (WAL) · ForeignKeys=True · Restrict / SetNull";
    public string IsolationPrivacyNote =>
        "Every user who installs CampusMate.app gets their own private database inside their local macOS " +
        "Application Support user folder — no personal student accounts or academic data are bundled inside the installer.";
    public string ManualBackupCommandHint =>
        "Quit CampusMate (Cmd + Q) cleanly, then copy campusmate.db or run sqlite3 \".backup\" before updates.";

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
