using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Performs WAL-safe SQLite database backup exports and verified schema-checked restores.
/// </summary>
public interface IDatabaseBackupService
{
    /// <summary>
    /// Exports a consistent snapshot of the live SQLite database to <paramref name="destinationFilePath"/>.
    /// </summary>
    Task<DatabaseBackupSummary> ExportBackupAsync(string destinationFilePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates and restores a previously exported CampusMate SQLite backup into the active storage path,
    /// applies any pending migrations, and locks the current auth session safely.
    /// </summary>
    Task<DatabaseRestoreSummary> RestoreBackupAsync(string sourceFilePath, CancellationToken cancellationToken = default);
}
