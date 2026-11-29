using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Persists lightweight non-sensitive user preferences (theme selection, update checks)
/// alongside the local SQLite database cleanly across restarts.
/// </summary>
public interface IAppPreferencesService
{
    string PreferencesFilePath { get; }
    AppThemeMode LoadThemeMode();
    void SaveThemeMode(AppThemeMode mode);
    bool LoadAutoCheckUpdates();
    void SaveAutoCheckUpdates(bool enabled);
}
