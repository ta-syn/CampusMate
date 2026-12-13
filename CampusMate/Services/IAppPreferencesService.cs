using System;
using System.Collections.Generic;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Persists lightweight non-sensitive user preferences (theme, update checks,
/// grading scale preset, attendance targets, and active semester filter) cleanly beside campusmate.db.
/// </summary>
public interface IAppPreferencesService
{
    string PreferencesFilePath { get; }
    AppThemeMode LoadThemeMode();
    void SaveThemeMode(AppThemeMode mode);
    AppColorTheme LoadColorTheme() => AppColorTheme.Obsidian;
    void SaveColorTheme(AppColorTheme theme) { }
    GlassThemeSettings LoadGlassSettings() => GlassThemeSettings.Default;
    void SaveGlassSettings(GlassThemeSettings settings) { }
    bool LoadAutoCheckUpdates();
    void SaveAutoCheckUpdates(bool enabled);
    GradeScalePreset LoadGradeScalePreset();
    void SaveGradeScalePreset(GradeScalePreset preset);
    double LoadTargetAttendancePercent();
    void SaveTargetAttendancePercent(double percent);
    double LoadLateAttendanceWeight();
    void SaveLateAttendanceWeight(double weight);
    int? LoadActiveSemesterId();
    void SaveActiveSemesterId(int? semesterId);
    bool LoadSidebarCollapsed();
    void SaveSidebarCollapsed(bool collapsed);
    bool LoadDesktopNotificationsEnabled();
    void SaveDesktopNotificationsEnabled(bool enabled);
    bool LoadMinimizeToTrayOnClose();
    void SaveMinimizeToTrayOnClose(bool enabled);
    bool LoadKeepSignedIn() => true;
    void SaveKeepSignedIn(bool enabled) { }
    bool LoadAiAssistantEnabled();
    void SaveAiAssistantEnabled(bool enabled);
    string LoadAiEndpointUrl();
    void SaveAiEndpointUrl(string endpointUrl);
    string LoadAiModelName();
    void SaveAiModelName(string modelName);

    IReadOnlyDictionary<string, ReminderPersistedState> LoadReminderStates() =>
        new Dictionary<string, ReminderPersistedState>(StringComparer.Ordinal);

    void SaveReminderStates(IReadOnlyDictionary<string, ReminderPersistedState> states)
    {
    }
}
