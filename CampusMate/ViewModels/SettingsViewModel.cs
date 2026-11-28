using CampusMate.Models;
using CampusMate.Services;

namespace CampusMate.ViewModels;

/// <summary>
/// Initial navigation destination ViewModel for Settings, displaying verified environment metadata.
/// </summary>
public sealed class SettingsViewModel : PageViewModelBase
{
    public SettingsViewModel(IAppInfoService appInfoService)
        : base(
            section: AppSection.Settings,
            title: "Settings",
            subtitle: "Application preferences, theme options, and environment info",
            sectionTag: "SETTINGS  ·  INITIAL SHELL",
            description:
                "This workspace is reserved for theme preferences, academic term settings, and " +
                "local database backup controls in future phases.",
            plannedPhase: "a future feature module",
            plannedCapabilities:
            [
                "Theme preference override (System / Light / Dark)",
                "Academic semester & attendance threshold configuration",
                "Local SQLite database export and backup tools"
            ])
    {
        ApplicationName = appInfoService.ApplicationName;
        AppVersion = appInfoService.Version;
        TargetFramework = appInfoService.TargetFramework;
        UiFramework = appInfoService.UiFramework;
        PhaseStatus = appInfoService.PhaseStatus;
        RuntimePlatform = appInfoService.RuntimePlatform;
    }

    public string ApplicationName { get; }
    public string AppVersion { get; }
    public string TargetFramework { get; }
    public string UiFramework { get; }
    public string PhaseStatus { get; }
    public string RuntimePlatform { get; }
}
