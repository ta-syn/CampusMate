namespace CampusMate.Services;

/// <summary>
/// Provides shared read-only application and runtime metadata across ViewModels.
/// </summary>
public interface IAppInfoService
{
    string ApplicationName { get; }
    string Subtitle { get; }
    string Version { get; }
    string TargetFramework { get; }
    string UiFramework { get; }
    string PhaseStatus { get; }
    string RuntimePlatform { get; }
}
