namespace CampusMate.Data;

/// <summary>
/// Resolves and prepares the local SQLite file path outside source and build folders.
/// </summary>
public interface IDatabasePathProvider
{
    string DatabaseDirectory { get; }
    string DatabaseFilePath { get; }
    string DatabaseKeyFilePath => $"{DatabaseFilePath}.dbkey";
    void EnsureDirectoryExists();
    string GetConnectionString();
    string GetOrCreateDatabaseKey() => string.Empty;
}
