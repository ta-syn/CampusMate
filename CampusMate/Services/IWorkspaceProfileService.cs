using System.Collections.Generic;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Manages multiple isolated student SQLite workspace profiles stored under the user's app-data directory.
/// </summary>
public interface IWorkspaceProfileService
{
    IReadOnlyList<WorkspaceProfileEntry> GetProfiles();
    WorkspaceProfileEntry CreateProfile(string displayName);
    bool SetActiveProfile(string profileId);
    string ActiveDatabasePath { get; }
}
