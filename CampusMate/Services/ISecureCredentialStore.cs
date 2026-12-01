using System.Threading;
using System.Threading.Tasks;

namespace CampusMate.Services;

/// <summary>
/// Stores optional secrets (such as BYOK AI API keys) encrypted locally on disk,
/// strictly separated from plaintext preferences and SQLite tables.
/// </summary>
public interface ISecureCredentialStore
{
    Task SaveSecretAsync(string keyName, string? secretValue, CancellationToken cancellationToken = default);
    Task<string?> LoadSecretAsync(string keyName, CancellationToken cancellationToken = default);
    Task DeleteSecretAsync(string keyName, CancellationToken cancellationToken = default);
}
