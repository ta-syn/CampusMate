using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Manages student note CRUD, course-wise &amp; independent note filtering,
/// pinning persisted in SQLite, text search, predictable sorting, and overview metrics.
/// </summary>
public interface INoteService
{
    /// <summary>
    /// Queries notes with optional course filtering:
    /// null = all notes, 0 = independent notes (CourseId == null), > 0 = specific CourseId.
    /// </summary>
    Task<IReadOnlyList<NoteListItem>> GetNotesAsync(
        string? searchText = null,
        int? courseFilter = null,
        NotePinFilter pinFilter = NotePinFilter.All,
        NoteSortOption sortBy = NoteSortOption.RecentlyUpdated,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<NoteListItem>> GetNotesAsync(
        string? searchText,
        int? courseFilter,
        NotePinFilter pinFilter,
        NoteSortOption sortBy,
        string? tagFilter,
        CancellationToken cancellationToken = default) =>
        GetNotesAsync(searchText, courseFilter, pinFilter, sortBy, cancellationToken);

    async Task<(IReadOnlyList<NoteListItem> Items, bool HasMore)> GetNotesPagedAsync(
        int limit,
        string? searchText = null,
        int? courseFilter = null,
        NotePinFilter pinFilter = NotePinFilter.All,
        NoteSortOption sortBy = NoteSortOption.RecentlyUpdated,
        string? tagFilter = null,
        CancellationToken cancellationToken = default)
    {
        var all = await GetNotesAsync(searchText, courseFilter, pinFilter, sortBy, tagFilter, cancellationToken);
        var clamped = Math.Max(1, limit);
        var hasMore = all.Count > clamped;
        return (hasMore ? all.Take(clamped).ToList() : all, hasMore);
    }

    async Task<PagedResult<NoteListItem>> GetNotesPageAsync(
        int pageNumber,
        int pageSize = 25,
        string? searchText = null,
        int? courseFilter = null,
        NotePinFilter pinFilter = NotePinFilter.All,
        NoteSortOption sortBy = NoteSortOption.RecentlyUpdated,
        string? tagFilter = null,
        CancellationToken cancellationToken = default)
    {
        var all = await GetNotesAsync(searchText, courseFilter, pinFilter, sortBy, tagFilter, cancellationToken);
        return all.SlicePaged(pageNumber, pageSize);
    }

    Task<NoteListItem?> GetNoteByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<(NoteSummaryMetrics Summary, IReadOnlyList<NoteListItem> AllNotes)> GetNotesOverviewAsync(
        CancellationToken cancellationToken = default);

    Task<NoteSummaryMetrics> GetNotesDashboardSummaryAsync(
        CancellationToken cancellationToken = default);

    Task<Note> CreateNoteAsync(NoteInput input, CancellationToken cancellationToken = default);

    Task<Note> UpdateNoteAsync(int id, NoteInput input, CancellationToken cancellationToken = default);

    Task<Note> SetNotePinnedAsync(int id, bool isPinned, CancellationToken cancellationToken = default);

    Task<bool> DeleteNoteAsync(int id, CancellationToken cancellationToken = default);
}
