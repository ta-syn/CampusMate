using System;
using System.Threading.Tasks;
using CampusMate.Infrastructure;

namespace CampusMate.Services;

/// <summary>
/// Opens validated HTTPS GitHub release and installer URLs through Avalonia's TopLevel Launcher.
/// </summary>
public sealed class ExternalLauncherService : IExternalLauncherService
{
    public async Task<bool> OpenTrustedReleaseUriAsync(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);

        if (!AppUpdateService.IsTrustedGitHubReleaseUri(uri))
        {
            return false;
        }

        var topLevel = TopLevelResolver.ResolveActiveTopLevel();
        if (topLevel is null)
        {
            return false;
        }

        return await topLevel.Launcher.LaunchUriAsync(uri);
    }
}
