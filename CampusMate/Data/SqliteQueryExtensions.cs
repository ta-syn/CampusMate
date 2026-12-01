using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusMate.Data;

/// <summary>
/// Shared SQL pagination and deterministic in-memory fallback slice helpers
/// preventing duplicated Skip/Take and page-clamping logic across CampusMate services.
/// </summary>
public static class SqliteQueryExtensions
{
    public static async Task<PagedResult<TProjection>> ExecutePagedAsync<TEntity, TProjection>(
        this IQueryable<TEntity> orderedQuery,
        int pageNumber,
        int pageSize,
        Func<TEntity, TProjection> selector,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(orderedQuery);
        ArgumentNullException.ThrowIfNull(selector);

        var clampedSize = Math.Clamp(pageSize, 1, 200);
        var totalCount = await orderedQuery.CountAsync(cancellationToken).ConfigureAwait(false);
        var totalPages = totalCount <= 0 ? 1 : (int)Math.Ceiling(totalCount / (double)clampedSize);
        var clampedPage = Math.Clamp(pageNumber, 1, totalPages);

        if (totalCount == 0)
        {
            return new PagedResult<TProjection>([], 1, clampedSize, 0);
        }

        var skip = (clampedPage - 1) * clampedSize;
        var rows = await orderedQuery
            .Skip(skip)
            .Take(clampedSize)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return new PagedResult<TProjection>(
            rows.Select(selector).ToList(),
            clampedPage,
            clampedSize,
            totalCount);
    }

    public static PagedResult<T> SlicePaged<T>(
        this IReadOnlyList<T> allItems,
        int pageNumber,
        int pageSize)
    {
        ArgumentNullException.ThrowIfNull(allItems);

        var clampedSize = Math.Clamp(pageSize, 1, 200);
        var totalCount = allItems.Count;
        var totalPages = totalCount <= 0 ? 1 : (int)Math.Ceiling(totalCount / (double)clampedSize);
        var clampedPage = Math.Clamp(pageNumber, 1, totalPages);

        if (totalCount == 0)
        {
            return new PagedResult<T>([], 1, clampedSize, 0);
        }

        var skip = (clampedPage - 1) * clampedSize;
        var pageItems = allItems.Skip(skip).Take(clampedSize).ToList();
        return new PagedResult<T>(pageItems, clampedPage, clampedSize, totalCount);
    }
}
