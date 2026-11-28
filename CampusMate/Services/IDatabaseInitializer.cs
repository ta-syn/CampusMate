using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Initializes the local SQLite database safely on application startup.
/// </summary>
public interface IDatabaseInitializer
{
    DatabaseHealthStatus? LastStatus { get; }
    string? LastErrorMessage { get; }
    Task<DatabaseHealthStatus> InitializeAsync(CancellationToken cancellationToken = default);
}
