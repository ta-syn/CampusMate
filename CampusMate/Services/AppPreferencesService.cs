using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using CampusMate.Data;
using CampusMate.Infrastructure;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// JSON-backed preferences store saved cleanly beside campusmate.db
/// so production settings persist safely while test temp directories stay 100% isolated.
/// </summary>
public sealed class AppPreferencesService : IAppPreferencesService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _preferencesFilePath;
    private readonly object _syncLock = new();

    public AppPreferencesService(IDatabasePathProvider databasePathProvider)
    {
        ArgumentNullException.ThrowIfNull(databasePathProvider);
        _preferencesFilePath = GetPreferencesFilePath(databasePathProvider.DatabaseFilePath);
    }

    public string PreferencesFilePath => _preferencesFilePath;

    public static string GetPreferencesFilePath(string databaseFilePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseFilePath);
        return $"{databaseFilePath}.prefs.json";
    }

    public AppThemeMode LoadThemeMode()
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe();
            if (payload is not null &&
                Enum.TryParse<AppThemeMode>(payload.ThemeMode, ignoreCase: true, out var parsed) &&
                Enum.IsDefined(parsed))
            {
                return parsed;
            }

            return AppThemeMode.System;
        }
    }

    public void SaveThemeMode(AppThemeMode mode)
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe() ?? new PreferencesPayload();
            payload.ThemeMode = mode.ToString();
            WritePayloadUnsafe(payload);
        }
    }

    public AppColorTheme LoadColorTheme()
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe();
            return ThemeCatalog.ParseOrDefault(payload?.ColorTheme);
        }
    }

    public void SaveColorTheme(AppColorTheme theme)
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe() ?? new PreferencesPayload();
            payload.ColorTheme = ThemeCatalog.GetDefinition(theme).Key;
            WritePayloadUnsafe(payload);
        }
    }

    public GlassThemeSettings LoadGlassSettings()
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe();
            if (payload is null)
            {
                return GlassThemeSettings.Default;
            }

            var backdrop = GlassBackdropKind.AuroraPrism;
            if (!string.IsNullOrWhiteSpace(payload.GlassBackdropKind) &&
                Enum.TryParse<GlassBackdropKind>(payload.GlassBackdropKind, ignoreCase: true, out var parsedBackdrop) &&
                Enum.IsDefined(parsedBackdrop))
            {
                backdrop = parsedBackdrop;
            }

            return new GlassThemeSettings(
                IsEnabled: payload.GlassEnabled ?? false,
                BackdropKind: backdrop,
                CustomWallpaperPath: payload.GlassCustomWallpaperPath,
                BlurRadius: payload.GlassBlurRadius ?? GlassThemeSettings.DefaultBlurRadius,
                SurfaceOpacity: payload.GlassSurfaceOpacity ?? GlassThemeSettings.DefaultSurfaceOpacity,
                BackdropClarity: payload.GlassBackdropClarity ?? GlassThemeSettings.DefaultBackdropClarity,
                ProtectReadability: payload.GlassProtectReadability ?? true).Normalize();
        }
    }

    public void SaveGlassSettings(GlassThemeSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var normalized = settings.Normalize();

        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe() ?? new PreferencesPayload();
            payload.GlassEnabled = normalized.IsEnabled;
            payload.GlassBackdropKind = normalized.BackdropKind.ToString();
            payload.GlassCustomWallpaperPath = normalized.CustomWallpaperPath;
            payload.GlassBlurRadius = normalized.BlurRadius;
            payload.GlassSurfaceOpacity = normalized.SurfaceOpacity;
            payload.GlassBackdropClarity = normalized.BackdropClarity;
            payload.GlassProtectReadability = normalized.ProtectReadability;
            WritePayloadUnsafe(payload);
        }
    }

    public bool LoadAutoCheckUpdates()
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe();
            return payload?.AutoCheckUpdates ?? true;
        }
    }

    public void SaveAutoCheckUpdates(bool enabled)
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe() ?? new PreferencesPayload();
            payload.AutoCheckUpdates = enabled;
            WritePayloadUnsafe(payload);
        }
    }

    public GradeScalePreset LoadGradeScalePreset()
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe();
            if (payload is not null &&
                !string.IsNullOrWhiteSpace(payload.GradeScalePreset) &&
                Enum.TryParse<GradeScalePreset>(payload.GradeScalePreset, ignoreCase: true, out var parsed) &&
                Enum.IsDefined(parsed))
            {
                return parsed;
            }

            return GradeScalePreset.Aiub40;
        }
    }

    public void SaveGradeScalePreset(GradeScalePreset preset)
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe() ?? new PreferencesPayload();
            payload.GradeScalePreset = preset.ToString();
            WritePayloadUnsafe(payload);
        }
    }

    public double LoadTargetAttendancePercent()
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe();
            if (payload?.TargetAttendancePercent is { } target && double.IsFinite(target))
            {
                return Math.Clamp(target, 50.0, 100.0);
            }

            return 75.0;
        }
    }

    public void SaveTargetAttendancePercent(double percent)
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe() ?? new PreferencesPayload();
            payload.TargetAttendancePercent = Math.Clamp(percent, 50.0, 100.0);
            WritePayloadUnsafe(payload);
        }
    }

    public double LoadLateAttendanceWeight()
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe();
            if (payload?.LateAttendanceWeight is { } weight && double.IsFinite(weight))
            {
                return Math.Clamp(weight, 0.0, 1.0);
            }

            return 0.0;
        }
    }

    public void SaveLateAttendanceWeight(double weight)
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe() ?? new PreferencesPayload();
            payload.LateAttendanceWeight = Math.Clamp(weight, 0.0, 1.0);
            WritePayloadUnsafe(payload);
        }
    }

    public int? LoadActiveSemesterId()
    {
        lock (_syncLock)
        {
            return ReadPayloadUnsafe()?.ActiveSemesterId;
        }
    }

    public void SaveActiveSemesterId(int? semesterId)
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe() ?? new PreferencesPayload();
            payload.ActiveSemesterId = semesterId is > 0 ? semesterId : null;
            WritePayloadUnsafe(payload);
        }
    }

    public bool LoadSidebarCollapsed()
    {
        lock (_syncLock)
        {
            return ReadPayloadUnsafe()?.SidebarCollapsed ?? false;
        }
    }

    public void SaveSidebarCollapsed(bool collapsed)
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe() ?? new PreferencesPayload();
            payload.SidebarCollapsed = collapsed;
            WritePayloadUnsafe(payload);
        }
    }

    public bool LoadDesktopNotificationsEnabled()
    {
        lock (_syncLock)
        {
            return ReadPayloadUnsafe()?.DesktopNotificationsEnabled ?? false;
        }
    }

    public void SaveDesktopNotificationsEnabled(bool enabled)
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe() ?? new PreferencesPayload();
            payload.DesktopNotificationsEnabled = enabled;
            WritePayloadUnsafe(payload);
        }
    }

    public bool LoadAiAssistantEnabled()
    {
        lock (_syncLock)
        {
            return ReadPayloadUnsafe()?.AiAssistantEnabled ?? false;
        }
    }

    public void SaveAiAssistantEnabled(bool enabled)
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe() ?? new PreferencesPayload();
            payload.AiAssistantEnabled = enabled;
            WritePayloadUnsafe(payload);
        }
    }

    public string LoadAiEndpointUrl()
    {
        lock (_syncLock)
        {
            var val = ReadPayloadUnsafe()?.AiEndpointUrl;
            return string.IsNullOrWhiteSpace(val) ? "http://localhost:11434/v1/chat/completions" : val.Trim();
        }
    }

    public void SaveAiEndpointUrl(string endpointUrl)
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe() ?? new PreferencesPayload();
            payload.AiEndpointUrl = string.IsNullOrWhiteSpace(endpointUrl)
                ? "http://localhost:11434/v1/chat/completions"
                : endpointUrl.Trim();
            WritePayloadUnsafe(payload);
        }
    }

    public string LoadAiModelName()
    {
        lock (_syncLock)
        {
            var val = ReadPayloadUnsafe()?.AiModelName;
            return string.IsNullOrWhiteSpace(val) ? "llama3.2" : val.Trim();
        }
    }

    public bool LoadMinimizeToTrayOnClose()
    {
        lock (_syncLock)
        {
            return ReadPayloadUnsafe()?.MinimizeToTrayOnClose ?? false;
        }
    }

    public void SaveMinimizeToTrayOnClose(bool enabled)
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe() ?? new PreferencesPayload();
            payload.MinimizeToTrayOnClose = enabled;
            WritePayloadUnsafe(payload);
        }
    }

    public bool LoadKeepSignedIn()
    {
        lock (_syncLock)
        {
            return ReadPayloadUnsafe()?.KeepSignedIn ?? true;
        }
    }

    public void SaveKeepSignedIn(bool enabled)
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe() ?? new PreferencesPayload();
            payload.KeepSignedIn = enabled;
            WritePayloadUnsafe(payload);
        }
    }

    public void SaveAiModelName(string modelName)
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe() ?? new PreferencesPayload();
            payload.AiModelName = string.IsNullOrWhiteSpace(modelName) ? "llama3.2" : modelName.Trim();
            WritePayloadUnsafe(payload);
        }
    }

    public IReadOnlyDictionary<string, ReminderPersistedState> LoadReminderStates()
    {
        lock (_syncLock)
        {
            var payload = ReadPayloadUnsafe();
            if (payload?.ReminderStates is null || payload.ReminderStates.Count == 0)
            {
                return new Dictionary<string, ReminderPersistedState>(StringComparer.Ordinal);
            }

            var cutoffUtc = DateTimeOffset.UtcNow.AddDays(-30);
            var loaded = new Dictionary<string, ReminderPersistedState>(StringComparer.Ordinal);
            foreach (var (key, state) in payload.ReminderStates)
            {
                if (!string.IsNullOrWhiteSpace(key) && state is not null && state.UpdatedAtUtc >= cutoffUtc)
                {
                    loaded[key] = state;
                }
            }

            return loaded;
        }
    }

    public void SaveReminderStates(IReadOnlyDictionary<string, ReminderPersistedState> states)
    {
        ArgumentNullException.ThrowIfNull(states);

        lock (_syncLock)
        {
            var cutoffUtc = DateTimeOffset.UtcNow.AddDays(-30);
            var pruned = new Dictionary<string, ReminderPersistedState>(StringComparer.Ordinal);
            foreach (var (key, state) in states)
            {
                if (!string.IsNullOrWhiteSpace(key) &&
                    state is not null &&
                    state.UpdatedAtUtc >= cutoffUtc &&
                    (state.IsDismissed || state.IsRead || state.SnoozedUntilUtc.HasValue))
                {
                    pruned[key] = state;
                }
            }

            var payload = ReadPayloadUnsafe() ?? new PreferencesPayload();
            payload.ReminderStates = pruned;
            WritePayloadUnsafe(payload);
        }
    }

    private PreferencesPayload? ReadPayloadUnsafe()
    {
        try
        {
            if (!File.Exists(_preferencesFilePath))
            {
                return null;
            }

            var json = File.ReadAllText(_preferencesFilePath);
            return JsonSerializer.Deserialize<PreferencesPayload>(json);
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"Could not read preferences file '{_preferencesFilePath}': {ex.Message}");
            return null;
        }
    }

    private void WritePayloadUnsafe(PreferencesPayload payload)
    {
        var tempPath = $"{_preferencesFilePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            var directory = Path.GetDirectoryName(_preferencesFilePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(payload, JsonOptions);
            FileSecurityHelper.WriteAllTextRestricted(tempPath, json);
            File.Move(tempPath, _preferencesFilePath, overwrite: true);
            FileSecurityHelper.RestrictOwnerOnlyPermissions(_preferencesFilePath);
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"Could not save preferences file '{_preferencesFilePath}': {ex.Message}");
            try
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch
            {
                // Ignore temp cleanup races.
            }
        }
    }

    private sealed class PreferencesPayload
    {
        public string? ThemeMode { get; set; }
        public string? ColorTheme { get; set; }
        public bool? GlassEnabled { get; set; }
        public string? GlassBackdropKind { get; set; }
        public string? GlassCustomWallpaperPath { get; set; }
        public double? GlassBlurRadius { get; set; }
        public double? GlassSurfaceOpacity { get; set; }
        public double? GlassBackdropClarity { get; set; }
        public bool? GlassProtectReadability { get; set; }
        public bool? AutoCheckUpdates { get; set; }
        public string? GradeScalePreset { get; set; }
        public double? TargetAttendancePercent { get; set; }
        public double? LateAttendanceWeight { get; set; }
        public int? ActiveSemesterId { get; set; }
        public bool? SidebarCollapsed { get; set; }
        public bool? DesktopNotificationsEnabled { get; set; }
        public bool? MinimizeToTrayOnClose { get; set; }
        public bool? KeepSignedIn { get; set; }
        public bool? AiAssistantEnabled { get; set; }
        public string? AiEndpointUrl { get; set; }
        public string? AiModelName { get; set; }
        public Dictionary<string, ReminderPersistedState>? ReminderStates { get; set; }
    }
}
