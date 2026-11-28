using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Persists lightweight non-sensitive user preferences (Light/Dark/System theme selection)
/// alongside the local SQLite database cleanly across restarts.
/// </summary>
public interface IAppPreferencesService
{
    string PreferencesFilePath { get; }
    AppThemeMode LoadThemeMode();
    void SaveThemeMode(AppThemeMode mode);
}
