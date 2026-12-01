using System;
using System.Collections.Generic;

namespace CampusMate.Models;

/// <summary>
/// Immutable SQL-backed page slice returned by paged repository queries.
/// </summary>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int PageNumber,
    int PageSize,
    int TotalCount)
{
    public int TotalPages => TotalCount <= 0
        ? 1
        : (int)Math.Ceiling(TotalCount / (double)Math.Max(1, PageSize));

    public bool HasPreviousPage => PageNumber > 1;

    public bool HasNextPage => PageNumber < TotalPages;

    public bool IsMultiPage => TotalPages > 1;

    public string PageSummary => $"Page {PageNumber} of {TotalPages} ({TotalCount} items)";
}
