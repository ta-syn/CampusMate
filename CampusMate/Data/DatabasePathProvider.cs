using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace CampusMate.Data;

/// <summary>
/// Resolves the platform-appropriate application data directory for CampusMate's SQLite file
/// (e.g., ~/Library/Application Support/CampusMate/campusmate.db on macOS).
/// </summary>
public sealed class DatabasePathProvider : IDatabasePathProvider
{
    public const string DatabaseFileName = "campusmate.db";

    public DatabasePathProvider()
        : this(GetDefaultDatabaseFilePath())
    {
    }

    public DatabasePathProvider(string databaseFilePath)
    {
        if (string.IsNullOrWhiteSpace(databaseFilePath))
        {
            throw new ArgumentException("Database file path cannot be empty.", nameof(databaseFilePath));
        }

        DatabaseFilePath = Path.GetFullPath(databaseFilePath);
        DatabaseDirectory = Path.GetDirectoryName(DatabaseFilePath)
            ?? throw new InvalidOperationException($"Could not determine parent directory for '{DatabaseFilePath}'.");
    }

    public string DatabaseDirectory { get; }

    public string DatabaseFilePath { get; }

    public void EnsureDirectoryExists()
    {
        Directory.CreateDirectory(DatabaseDirectory);
    }

    public string GetConnectionString()
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = DatabaseFilePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true,
            DefaultTimeout = 5
        };

        return builder.ConnectionString;
    }

    public static string GetDefaultDatabaseFilePath()
    {
        string baseDirectory;
        if (OperatingSystem.IsMacOS())
        {
            var userHome = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            baseDirectory = Path.Combine(userHome, "Library", "Application Support");
        }
        else
        {
            baseDirectory = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        }

        return ResolveActiveWorkspaceDatabasePath(Path.Combine(baseDirectory, "CampusMate"));
    }

    private static string ResolveActiveWorkspaceDatabasePath(string rootDir)
    {
        try
        {
            var registryPath = Path.Combine(rootDir, "profiles.json");
            if (File.Exists(registryPath))
            {
                using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(registryPath));
                var root = doc.RootElement;
                if (root.TryGetProperty("ActiveProfileId", out var activeIdProp) &&
                    root.TryGetProperty("Profiles", out var profilesProp) &&
                    activeIdProp.GetString() is { Length: > 0 } activeId &&
                    profilesProp.ValueKind == System.Text.Json.JsonValueKind.Array)
                {
                    foreach (var entry in profilesProp.EnumerateArray())
                    {
                        if (entry.TryGetProperty("Id", out var idProp) &&
                            string.Equals(idProp.GetString(), activeId, StringComparison.OrdinalIgnoreCase) &&
                            entry.TryGetProperty("RelativeDatabasePath", out var relProp) &&
                            relProp.GetString() is { Length: > 0 } relPath &&
                            !Path.IsPathRooted(relPath) &&
                            !relPath.Contains("..", StringComparison.Ordinal))
                        {
                            return Path.GetFullPath(Path.Combine(rootDir, relPath));
                        }
                    }
                }
            }
        }
        catch
        {
            // Fall back safely to default database path on malformed profile registry.
        }

        return Path.Combine(rootDir, DatabaseFileName);
    }
}
