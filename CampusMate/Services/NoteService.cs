using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusMate.Services;

/// <summary>
/// Entity Framework Core SQLite implementation of <see cref="INoteService"/>
/// enforcing validation, optional Course lookup, SQL search, pinning, and sorting.
/// </summary>
public sealed class NoteService : INoteService
{
    private readonly IDbContextFactory<CampusMateDbContext> _contextFactory;
    private readonly ISemesterService? _semesterService;

    public NoteService(
        IDbContextFactory<CampusMateDbContext> contextFactory,
        ISemesterService? semesterService = null)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        _contextFactory = contextFactory;
        _semesterService = semesterService;
    }

    public Task<IReadOnlyList<NoteListItem>> GetNotesAsync(
        string? searchText = null,
        int? courseFilter = null,
        NotePinFilter pinFilter = NotePinFilter.All,
        NoteSortOption sortBy = NoteSortOption.RecentlyUpdated,
        CancellationToken cancellationToken = default) =>
        GetNotesAsync(searchText, courseFilter, pinFilter, sortBy, tagFilter: null, cancellationToken);

    public async Task<IReadOnlyList<NoteListItem>> GetNotesAsync(
        string? searchText,
        int? courseFilter,
        NotePinFilter pinFilter,
        NoteSortOption sortBy,
        string? tagFilter,
        CancellationToken cancellationToken = default)
    {
        var (items, _) = await GetNotesCoreAsync(
            limit: null,
            searchText: searchText,
            courseFilter: courseFilter,
            pinFilter: pinFilter,
            sortBy: sortBy,
            tagFilter: tagFilter,
            cancellationToken: cancellationToken);
        return items;
    }

    public async Task<(IReadOnlyList<NoteListItem> Items, bool HasMore)> GetNotesPagedAsync(
        int limit,
        string? searchText = null,
        int? courseFilter = null,
        NotePinFilter pinFilter = NotePinFilter.All,
        NoteSortOption sortBy = NoteSortOption.RecentlyUpdated,
        string? tagFilter = null,
        CancellationToken cancellationToken = default)
    {
        var clampedLimit = Math.Clamp(limit, 1, 2000);
        return await GetNotesCoreAsync(
            limit: clampedLimit,
            searchText: searchText,
            courseFilter: courseFilter,
            pinFilter: pinFilter,
            sortBy: sortBy,
            tagFilter: tagFilter,
            cancellationToken: cancellationToken);
    }

    public Task<PagedResult<NoteListItem>> GetNotesPageAsync(
        int pageNumber,
        int pageSize = 25,
        string? searchText = null,
        int? courseFilter = null,
        NotePinFilter pinFilter = NotePinFilter.All,
        NoteSortOption sortBy = NoteSortOption.RecentlyUpdated,
        string? tagFilter = null,
        CancellationToken cancellationToken = default) =>
        DatabaseErrorTranslator.ExecuteAsync("NoteService.GetNotesPageAsync", async () =>
        {
            var normalizedTag = NoteSnippetHelper.NormalizeTagsString(tagFilter);
            if (!string.IsNullOrEmpty(normalizedTag) || sortBy is NoteSortOption.TitleAsc or NoteSortOption.TitleDesc)
            {
                var all = await GetNotesAsync(searchText, courseFilter, pinFilter, sortBy, tagFilter, cancellationToken).ConfigureAwait(false);
                return all.SlicePaged(pageNumber, pageSize);
            }

            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
            IQueryable<Note> query = context.Notes.AsNoTracking().Include(n => n.Course);

            if (courseFilter.HasValue)
            {
                query = courseFilter.Value == 0
                    ? query.Where(n => n.CourseId == null)
                    : query.Where(n => n.CourseId == courseFilter.Value);
            }
            else if (_semesterService?.ActiveWorkspaceSemesterId is { } activeSemId)
            {
                query = query.Where(n => n.CourseId == null || n.Course!.SemesterId == activeSemId);
            }

            query = pinFilter switch
            {
                NotePinFilter.PinnedOnly => query.Where(n => n.IsPinned),
                NotePinFilter.UnpinnedOnly => query.Where(n => !n.IsPinned),
                _ => query
            };

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                var pattern = AcademicValidators.BuildContainsLikePattern(searchText);
                query = query.Where(n =>
                    EF.Functions.Like(n.Title, pattern, AcademicValidators.LikeEscapeCharacter) ||
                    EF.Functions.Like(n.Content, pattern, AcademicValidators.LikeEscapeCharacter) ||
                    (n.Tags != null && EF.Functions.Like(n.Tags, pattern, AcademicValidators.LikeEscapeCharacter)) ||
                    (n.Course != null && EF.Functions.Like(n.Course.CourseCode, pattern, AcademicValidators.LikeEscapeCharacter)) ||
                    (n.Course != null && EF.Functions.Like(n.Course.CourseName, pattern, AcademicValidators.LikeEscapeCharacter)));
            }

            query = sortBy switch
            {
                NoteSortOption.RecentlyCreated => query.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id),
                NoteSortOption.OldestFirst => query.OrderBy(n => n.CreatedAt).ThenBy(n => n.Id),
                _ => query.OrderByDescending(n => n.UpdatedAt).ThenByDescending(n => n.Id)
            };

            return await query.ExecutePagedAsync(pageNumber, pageSize, n => new NoteListItem(n, searchText), cancellationToken).ConfigureAwait(false);
        });

    private async Task<(IReadOnlyList<NoteListItem> Items, bool HasMore)> GetNotesCoreAsync(
        int? limit,
        string? searchText,
        int? courseFilter,
        NotePinFilter pinFilter,
        NoteSortOption sortBy,
        string? tagFilter,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            IQueryable<Note> query = context.Notes
                .AsNoTracking()
                .Include(n => n.Course);

            if (courseFilter.HasValue)
            {
                query = courseFilter.Value == 0
                    ? query.Where(n => n.CourseId == null)
                    : query.Where(n => n.CourseId == courseFilter.Value);
            }
            else if (_semesterService?.ActiveWorkspaceSemesterId is { } activeSemId)
            {
                query = query.Where(n => n.CourseId == null || n.Course!.SemesterId == activeSemId);
            }

            query = pinFilter switch
            {
                NotePinFilter.PinnedOnly => query.Where(n => n.IsPinned),
                NotePinFilter.UnpinnedOnly => query.Where(n => !n.IsPinned),
                _ => query
            };

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                var pattern = AcademicValidators.BuildContainsLikePattern(searchText);
                query = query.Where(n =>
                    EF.Functions.Like(n.Title, pattern, AcademicValidators.LikeEscapeCharacter) ||
                    EF.Functions.Like(n.Content, pattern, AcademicValidators.LikeEscapeCharacter) ||
                    (n.Tags != null && EF.Functions.Like(n.Tags, pattern, AcademicValidators.LikeEscapeCharacter)) ||
                    (n.Course != null && EF.Functions.Like(n.Course.CourseCode, pattern, AcademicValidators.LikeEscapeCharacter)) ||
                    (n.Course != null && EF.Functions.Like(n.Course.CourseName, pattern, AcademicValidators.LikeEscapeCharacter)));
            }

            var normalizedTag = NoteSnippetHelper.NormalizeTagsString(tagFilter);
            if (!string.IsNullOrEmpty(normalizedTag))
            {
                var tagPattern = AcademicValidators.BuildContainsLikePattern(normalizedTag);
                query = query.Where(n => n.Tags != null && EF.Functions.Like(n.Tags, tagPattern, AcademicValidators.LikeEscapeCharacter));
            }

            query = sortBy switch
            {
                NoteSortOption.RecentlyCreated => query.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id),
                NoteSortOption.OldestFirst => query.OrderBy(n => n.CreatedAt).ThenBy(n => n.Id),
                NoteSortOption.TitleAsc => query.OrderBy(n => n.Title).ThenByDescending(n => n.UpdatedAt),
                NoteSortOption.TitleDesc => query.OrderByDescending(n => n.Title).ThenByDescending(n => n.UpdatedAt),
                _ => query.OrderByDescending(n => n.UpdatedAt).ThenByDescending(n => n.Id)
            };

            var canApplySqlTake = limit.HasValue &&
                                  string.IsNullOrEmpty(normalizedTag) &&
                                  sortBy is not (NoteSortOption.TitleAsc or NoteSortOption.TitleDesc);

            var rows = canApplySqlTake
                ? await query.Take(limit!.Value + 1).ToListAsync(cancellationToken)
                : await query.ToListAsync(cancellationToken);

            if (!string.IsNullOrEmpty(normalizedTag))
            {
                rows = rows
                    .Where(n => NoteSnippetHelper.ParseTags(n.Tags).Contains(normalizedTag, StringComparer.OrdinalIgnoreCase))
                    .ToList();
            }

            var projected = rows.Select(n => new NoteListItem(n, searchText));
            var ordered = sortBy switch
            {
                NoteSortOption.TitleAsc => projected
                    .OrderBy(n => n.Title, StringComparer.OrdinalIgnoreCase)
                    .ThenByDescending(n => n.SourceNote.UpdatedAt)
                    .ToList(),
                NoteSortOption.TitleDesc => projected
                    .OrderByDescending(n => n.Title, StringComparer.OrdinalIgnoreCase)
                    .ThenByDescending(n => n.SourceNote.UpdatedAt)
                    .ToList(),
                _ => projected.ToList()
            };

            if (limit.HasValue)
            {
                var hasMore = ordered.Count > limit.Value;
                var sliced = hasMore ? ordered.Take(limit.Value).ToList() : ordered;
                return (sliced, hasMore);
            }

            return (ordered, false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "NoteService.GetNotesAsync");
        }
    }

    public async Task<NoteListItem?> GetNoteByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var entity = await context.Notes
                .AsNoTracking()
                .Include(n => n.Course)
                .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

            return entity is null ? null : new NoteListItem(entity);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "NoteService.GetNoteByIdAsync");
        }
    }

    public async Task<(NoteSummaryMetrics Summary, IReadOnlyList<NoteListItem> AllNotes)> GetNotesOverviewAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            IQueryable<Note> query = context.Notes
                .AsNoTracking()
                .Include(n => n.Course);
            if (_semesterService?.ActiveWorkspaceSemesterId is { } activeSemId)
            {
                query = query.Where(n => n.CourseId == null || n.Course!.SemesterId == activeSemId);
            }

            var rows = await query
                .OrderByDescending(n => n.UpdatedAt)
                .ThenByDescending(n => n.Id)
                .ToListAsync(cancellationToken);

            var items = rows.Select(n => new NoteListItem(n)).ToList();
            var summary = ProductivityCalculator.SummarizeNotes(items);
            return (summary, items);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "NoteService.GetNotesOverviewAsync");
        }
    }

    public async Task<NoteSummaryMetrics> GetNotesDashboardSummaryAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            IQueryable<Note> scopedNotes = context.Notes.AsNoTracking();
            if (_semesterService?.ActiveWorkspaceSemesterId is { } activeSemId)
            {
                scopedNotes = scopedNotes.Where(n => n.CourseId == null || n.Course!.SemesterId == activeSemId);
            }

            var counts = await scopedNotes
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Total = g.Count(),
                    Pinned = g.Count(n => n.IsPinned),
                    CourseLinked = g.Count(n => n.CourseId != null)
                })
                .FirstOrDefaultAsync(cancellationToken);

            var recentEntities = await scopedNotes
                .Include(n => n.Course)
                .OrderByDescending(n => n.UpdatedAt)
                .ThenByDescending(n => n.Id)
                .Take(5)
                .Select(n => new Note
                {
                    Id = n.Id,
                    CourseId = n.CourseId,
                    Course = n.Course,
                    Title = n.Title,
                    Content = n.Content.Length > 260 ? n.Content.Substring(0, 260) : n.Content,
                    IsPinned = n.IsPinned,
                    CreatedAt = n.CreatedAt,
                    UpdatedAt = n.UpdatedAt
                })
                .ToListAsync(cancellationToken);

            var recentItems = recentEntities.Select(n => new NoteListItem(n)).ToList();
            var total = counts?.Total ?? 0;
            var courseLinked = counts?.CourseLinked ?? 0;

            return new NoteSummaryMetrics(
                TotalCount: total,
                PinnedCount: counts?.Pinned ?? 0,
                CourseLinkedCount: courseLinked,
                IndependentCount: total - courseLinked,
                RecentNotes: recentItems,
                PinnedNotes: []);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "NoteService.GetNotesDashboardSummaryAsync");
        }
    }

    public async Task<Note> CreateNoteAsync(NoteInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = AcademicValidators.ValidateNote(input);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var normalized = AcademicValidators.NormalizeNote(input);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            await EnsureOptionalCourseExistsAsync(context, normalized.CourseId, cancellationToken);

            var nowUtc = DateTime.UtcNow;
            var entity = new Note
            {
                CourseId = normalized.CourseId,
                Title = normalized.Title,
                Content = normalized.Content,
                Tags = normalized.Tags,
                IsPinned = normalized.IsPinned,
                CreatedAt = nowUtc,
                UpdatedAt = nowUtc
            };

            context.Notes.Add(entity);
            await context.SaveChangesAsync(cancellationToken);
            return entity;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (InputValidationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "NoteService.CreateNoteAsync");
        }
    }

    public async Task<Note> UpdateNoteAsync(int id, NoteInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = AcademicValidators.ValidateNote(input);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var normalized = AcademicValidators.NormalizeNote(input);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var existing = await context.Notes.FirstOrDefaultAsync(n => n.Id == id, cancellationToken);
            if (existing is null)
            {
                throw new InputValidationException("The selected note could not be found. It may have been deleted.");
            }

            await EnsureOptionalCourseExistsAsync(context, normalized.CourseId, cancellationToken);

            existing.CourseId = normalized.CourseId;
            existing.Title = normalized.Title;
            existing.Content = normalized.Content;
            existing.Tags = normalized.Tags;
            existing.IsPinned = normalized.IsPinned;
            existing.UpdatedAt = DateTime.UtcNow;

            await context.SaveChangesAsync(cancellationToken);
            return existing;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (InputValidationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "NoteService.UpdateNoteAsync");
        }
    }

    public async Task<Note> SetNotePinnedAsync(int id, bool isPinned, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var existing = await context.Notes.FirstOrDefaultAsync(n => n.Id == id, cancellationToken);
            if (existing is null)
            {
                throw new InputValidationException("The selected note could not be found.");
            }

            existing.IsPinned = isPinned;
            await context.SaveChangesAsync(cancellationToken);
            return existing;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (InputValidationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "NoteService.SetNotePinnedAsync");
        }
    }

    public async Task<bool> DeleteNoteAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var existing = await context.Notes.FirstOrDefaultAsync(n => n.Id == id, cancellationToken);
            if (existing is null)
            {
                return false;
            }

            await SyncTombstoneHelper.RecordDeletionAsync(context, nameof(Note), existing.SyncId, cancellationToken);
            context.Notes.Remove(existing);
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "NoteService.DeleteNoteAsync");
        }
    }

    private static async Task EnsureOptionalCourseExistsAsync(
        CampusMateDbContext context,
        int? courseId,
        CancellationToken cancellationToken)
    {
        if (!courseId.HasValue)
        {
            return;
        }

        var exists = await context.Courses.AnyAsync(c => c.Id == courseId.Value, cancellationToken);
        if (!exists)
        {
            throw new InputValidationException(
                "The selected course does not exist. Select another course or choose Independent Note.",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [nameof(Note.CourseId)] = "Selected course was not found in the database."
                });
        }
    }
}
