using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Performs real-time SQLite search across all student academic and productivity modules.
/// </summary>
public interface IGlobalSearchService
{
    Task<IReadOnlyList<GlobalSearchResultItem>> SearchAsync(
        string? query,
        int maxResults = 21,
        CancellationToken cancellationToken = default);
}
