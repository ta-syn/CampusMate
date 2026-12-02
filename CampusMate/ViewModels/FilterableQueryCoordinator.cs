using System;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;

namespace CampusMate.ViewModels;

/// <summary>
/// Coordinates superseding filter/search/history queries with deterministic cancellation
/// and safe exception translation so ViewModels never duplicate CancellationTokenSource boilerplate.
/// </summary>
public sealed class FilterableQueryCoordinator
{
    private CancellationTokenSource? _queryCts;

    /// <summary>
    /// Tracks the latest in-flight filter/search query so unit tests and callers can await completion deterministically.
    /// </summary>
    public Task PendingTask { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Cancels any previous query and runs <paramref name="queryAction"/> under a fresh linked cancellation token.
    /// </summary>
    public Task RunAsync(
        Func<CancellationToken, Task> queryAction,
        Action<string> onError)
    {
        ArgumentNullException.ThrowIfNull(queryAction);
        ArgumentNullException.ThrowIfNull(onError);

        var nextCts = new CancellationTokenSource();
        var previous = Interlocked.Exchange(ref _queryCts, nextCts);
        previous?.Cancel();

        PendingTask = ExecuteSafeAsync(nextCts, queryAction, onError);
        return PendingTask;
    }

    /// <summary>
    /// Cancels the active query token if one is still tracked (disposal occurs safely inside <see cref="ExecuteSafeAsync"/>).
    /// </summary>
    public void Cancel()
    {
        var current = Interlocked.Exchange(ref _queryCts, null);
        current?.Cancel();
    }

    private async Task ExecuteSafeAsync(
        CancellationTokenSource cts,
        Func<CancellationToken, Task> queryAction,
        Action<string> onError)
    {
        try
        {
            await queryAction(cts.Token);
        }
        catch (OperationCanceledException)
        {
            // Superseded by a newer search/filter query or navigation away.
        }
        catch (DatabaseOperationException ex)
        {
            onError(ex.UserMessage);
        }
        finally
        {
            Interlocked.CompareExchange(ref _queryCts, null, cts);
            cts.Dispose();
        }
    }
}
