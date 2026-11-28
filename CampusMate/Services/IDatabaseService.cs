using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Provides clean, beginner-friendly database access, connection diagnostics,
/// and transaction helpers without heavy generic repository abstractions.
/// </summary>
public interface IDatabaseService
{
    Task<DatabaseHealthStatus> CheckConnectionAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetTableNamesAsync(CancellationToken cancellationToken = default);

    Task ExecuteInTransactionAsync(
        Func<CampusMateDbContext, Task> operation,
        CancellationToken cancellationToken = default);
}
