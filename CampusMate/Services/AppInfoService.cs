using System.Reflection;
using System.Runtime.InteropServices;

namespace CampusMate.Services;

/// <summary>
/// Supplies verified application, framework, and operating system metadata.
/// </summary>
public sealed class AppInfoService : IAppInfoService
{
    public string ApplicationName => "CampusMate";

    public string Subtitle => "Your Personal University Life Manager";

    public string Version =>
        typeof(AppInfoService).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion
            .Split('+')[0]
        ?? "1.0.0";

    public string TargetFramework => ".NET 10 LTS (net10.0)";

    public string UiFramework => "Avalonia UI 12.2.0 (MVVM)";

    public string PhaseStatus => "Phase 02 · Architecture & Navigation Shell";

    public string RuntimePlatform =>
        $"{RuntimeInformation.OSDescription.Trim()} ({RuntimeInformation.ProcessArchitecture})";
}
