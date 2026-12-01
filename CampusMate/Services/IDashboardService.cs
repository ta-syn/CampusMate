using System;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Loads live academic summary snapshots for the Dashboard directly from SQLite.
/// </summary>
public interface IDashboardService
{
    Task<DashboardSummarySnapshot> GetDashboardSnapshotAsync(
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default);
}
