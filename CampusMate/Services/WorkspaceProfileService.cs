using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CampusMate.Data;
using CampusMate.Infrastructure;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Registry persisted inside <c>profiles.json</c> enabling separate isolated SQLite databases
/// on shared computers without changing any production single-user behavior.
/// </summary>
public sealed class WorkspaceProfileService : IWorkspaceProfileService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _rootDirectory;
    private readonly string _registryPath;
    private readonly object _syncLock = new();

    public WorkspaceProfileService(IDatabasePathProvider databasePathProvider)
    {
        ArgumentNullException.ThrowIfNull(databasePathProvider);
        var dir = databasePathProvider.DatabaseDirectory;
        _rootDirectory = string.Equals(Path.GetFileName(dir), "profiles", StringComparison.OrdinalIgnoreCase)
            ? Path.GetDirectoryName(dir) ?? dir
            : dir;
        _registryPath = Path.Combine(_rootDirectory, "profiles.json");
        ActiveDatabasePath = databasePathProvider.DatabaseFilePath;
    }

    public string ActiveDatabasePath { get; }

    public IReadOnlyList<WorkspaceProfileEntry> GetProfiles()
    {
        lock (_syncLock)
        {
            var registry = EnsureRegistryUnsafe();
            return registry.Profiles
                .Select(p => new WorkspaceProfileEntry(
                    p.Id,
                    p.DisplayName,
                    p.RelativeDatabasePath,
                    string.Equals(p.Id, registry.ActiveProfileId, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }
    }

    public WorkspaceProfileEntry CreateProfile(string displayName)
    {
        var trimmed = (displayName ?? string.Empty).Trim();
        if (trimmed.Length < 2 || trimmed.Length > 50 || !trimmed.Any(char.IsLetterOrDigit))
        {
            throw new InputValidationException("Enter a workspace profile name (2–50 letters or digits).");
        }

        lock (_syncLock)
        {
            var registry = EnsureRegistryUnsafe();
            if (registry.Profiles.Any(p => string.Equals(p.DisplayName, trimmed, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InputValidationException($"A workspace profile named \"{trimmed}\" already exists.");
            }

            var id = $"p_{Guid.NewGuid():N}"[..12];
            var relDb = Path.Combine("profiles", $"{id}.db");
            var created = new ProfileRecord
            {
                Id = id,
                DisplayName = trimmed,
                RelativeDatabasePath = relDb
            };
            registry.Profiles.Add(created);
            WriteRegistryUnsafe(registry);

            return new WorkspaceProfileEntry(created.Id, created.DisplayName, created.RelativeDatabasePath, IsActive: false);
        }
    }

    public bool SetActiveProfile(string profileId)
    {
        if (string.IsNullOrWhiteSpace(profileId))
        {
            return false;
        }

        lock (_syncLock)
        {
            var registry = EnsureRegistryUnsafe();
            var match = registry.Profiles.FirstOrDefault(p => string.Equals(p.Id, profileId, StringComparison.OrdinalIgnoreCase));
            if (match is null)
            {
                return false;
            }

            registry.ActiveProfileId = match.Id;
            WriteRegistryUnsafe(registry);
            return true;
        }
    }

    private ProfileRegistry EnsureRegistryUnsafe()
    {
        if (File.Exists(_registryPath))
        {
            try
            {
                var json = File.ReadAllText(_registryPath);
                var loaded = JsonSerializer.Deserialize<ProfileRegistry>(json);
                if (loaded is not null && loaded.Profiles.Count > 0)
                {
                    if (string.IsNullOrWhiteSpace(loaded.ActiveProfileId))
                    {
                        loaded.ActiveProfileId = loaded.Profiles[0].Id;
                    }

                    return loaded;
                }
            }
            catch
            {
                // Recover gracefully with clean default registry
            }
        }

        var defaultRegistry = new ProfileRegistry
        {
            ActiveProfileId = "default",
            Profiles =
            [
                new ProfileRecord
                {
                    Id = "default",
                    DisplayName = "Primary Workspace",
                    RelativeDatabasePath = DatabasePathProvider.DatabaseFileName
                }
            ]
        };
        return defaultRegistry;
    }

    private void WriteRegistryUnsafe(ProfileRegistry registry)
    {
        Directory.CreateDirectory(_rootDirectory);
        Directory.CreateDirectory(Path.Combine(_rootDirectory, "profiles"));
        var json = JsonSerializer.Serialize(registry, JsonOptions);
        var tmp = $"{_registryPath}.{Guid.NewGuid():N}.tmp";
        File.WriteAllText(tmp, json);
        FileSecurityHelper.RestrictOwnerOnlyPermissions(tmp);
        File.Move(tmp, _registryPath, overwrite: true);
        FileSecurityHelper.RestrictOwnerOnlyPermissions(_registryPath);
    }

    private sealed class ProfileRegistry
    {
        public string ActiveProfileId { get; set; } = "default";
        public List<ProfileRecord> Profiles { get; set; } = [];
    }

    private sealed class ProfileRecord
    {
        public string Id { get; set; } = "default";
        public string DisplayName { get; set; } = "Primary Workspace";
        public string RelativeDatabasePath { get; set; } = DatabasePathProvider.DatabaseFileName;
    }
}
