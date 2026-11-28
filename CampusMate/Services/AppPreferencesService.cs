using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using CampusMate.Data;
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
        try
        {
            if (!File.Exists(_preferencesFilePath))
            {
                return AppThemeMode.System;
            }

            var json = File.ReadAllText(_preferencesFilePath);
            var payload = JsonSerializer.Deserialize<PreferencesPayload>(json);
            if (payload is not null &&
                Enum.TryParse<AppThemeMode>(payload.ThemeMode, ignoreCase: true, out var parsed) &&
                Enum.IsDefined(parsed))
            {
                return parsed;
            }
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"Could not read preferences file '{_preferencesFilePath}': {ex.Message}");
        }

        return AppThemeMode.System;
    }

    public void SaveThemeMode(AppThemeMode mode)
    {
        try
        {
            var directory = Path.GetDirectoryName(_preferencesFilePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var payload = new PreferencesPayload { ThemeMode = mode.ToString() };
            var json = JsonSerializer.Serialize(payload, JsonOptions);
            File.WriteAllText(_preferencesFilePath, json);
        }
        catch (Exception ex)
        {
            Trace.TraceWarning($"Could not save preferences file '{_preferencesFilePath}': {ex.Message}");
        }
    }

    private sealed class PreferencesPayload
    {
        public string? ThemeMode { get; set; }
    }
}
