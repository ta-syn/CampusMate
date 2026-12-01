using System;
using System.IO;

namespace CampusMate.Infrastructure;

/// <summary>
/// Applies strict owner-only permissions (POSIX 0600) across local SQLite databases, encryption keys,
/// keystores, preferences JSON, and exported encrypted vault artifacts.
/// </summary>
public static class FileSecurityHelper
{
    public static void RestrictOwnerOnlyPermissions(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || OperatingSystem.IsWindows() || !File.Exists(filePath))
        {
            return;
        }

        try
        {
            File.SetUnixFileMode(filePath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
        catch
        {
            // Ignore filesystems that do not support POSIX file modes cleanly.
        }
    }

    public static void RestrictDatabaseArtifactsPermissions(string databaseFilePath)
    {
        if (string.IsNullOrWhiteSpace(databaseFilePath))
        {
            return;
        }

        RestrictOwnerOnlyPermissions(databaseFilePath);
        RestrictOwnerOnlyPermissions($"{databaseFilePath}-wal");
        RestrictOwnerOnlyPermissions($"{databaseFilePath}-shm");
        RestrictOwnerOnlyPermissions($"{databaseFilePath}.dbkey");
        RestrictOwnerOnlyPermissions($"{databaseFilePath}.prefs.json");
        RestrictOwnerOnlyPermissions($"{databaseFilePath}.secrets.json");
        RestrictOwnerOnlyPermissions($"{databaseFilePath}.keystore");
    }
}
