using System;
using System.Threading.Tasks;

namespace CampusMate.Services;

/// <summary>
/// Launches validated HTTPS destinations in the user's default system browser.
/// </summary>
public interface IExternalLauncherService
{
    Task<bool> OpenTrustedReleaseUriAsync(Uri uri);
}
