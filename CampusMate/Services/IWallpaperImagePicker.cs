using System.Threading;
using System.Threading.Tasks;

namespace CampusMate.Services;

public sealed record WallpaperPickResult(
    string? StoredFilePath,
    string? SourceFileName,
    string? ErrorMessage);

/// <summary>
/// Picks, validates, normalizes, and stores a custom Glass background wallpaper inside local app data.
/// </summary>
public interface IWallpaperImagePicker
{
    Task<WallpaperPickResult?> PickWallpaperImageAsync(CancellationToken cancellationToken = default);
}
