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

    /// <summary>
    /// Prompts the user for a destination path when exporting `.ics`, `.md`, `.csv`, or `.html` files.
    /// </summary>
    Task<string?> PickSaveTextExportPathAsync(
        string suggestedFileName,
        string title,
        string extension,
        string fileTypeLabel,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<string?>(null);
}
