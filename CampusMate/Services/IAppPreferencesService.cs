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
    bool LoadAiAssistantEnabled();
    void SaveAiAssistantEnabled(bool enabled);
    string LoadAiEndpointUrl();
    void SaveAiEndpointUrl(string endpointUrl);
    string LoadAiModelName();
    void SaveAiModelName(string modelName);
}
