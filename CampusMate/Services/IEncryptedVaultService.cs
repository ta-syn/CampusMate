using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Exports and restores AES-256-GCM passphrase-encrypted `.cmvault` snapshots for zero-leak local archives
/// and end-to-end encrypted cross-device folder sync (iCloud Drive / OneDrive / USB).
/// </summary>
public interface IEncryptedVaultService
{
    Task<EncryptedVaultSummary> ExportEncryptedVaultAsync(
        string destinationVaultPath,
        string passphrase,
        CancellationToken cancellationToken = default);

    Task<DatabaseRestoreSummary> ImportEncryptedVaultAsync(
        string sourceVaultPath,
        string passphrase,
        CancellationToken cancellationToken = default);

    Task<VaultSyncMergeSummary> MergeEncryptedVaultAsync(
        string sourceVaultPath,
        string passphrase,
        CancellationToken cancellationToken = default) =>
        throw new System.NotSupportedException("Vault merge sync is not supported by this implementation.");
}
