using System.Threading;
using System.Threading.Tasks;

namespace CampusMate.Services;

/// <summary>
/// Opens native device Save / Open dialogs for SQLite backup and restore files.
/// </summary>
public interface IDatabaseFilePicker
{
    /// <summary>
    /// Prompts the user for a destination `.db` file path. Returns null if cancelled or unavailable.
    /// </summary>
    Task<string?> PickExportBackupPathAsync(string suggestedFileName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Prompts the user to select an existing `.db` backup file. Returns null if cancelled or unavailable.
    /// </summary>
    Task<string?> PickRestoreBackupPathAsync(CancellationToken cancellationToken = default);
}
