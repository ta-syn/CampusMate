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
/// Entity Framework Core SQLite implementation of <see cref="IExamService"/>
/// enforcing validation, parent Course referential integrity, calendar countdowns, and sorting.
/// </summary>
public sealed class ExamService : IExamService
{
    private readonly IDbContextFactory<CampusMateDbContext> _contextFactory;
    private readonly ISemesterService? _semesterService;

    public ExamService(
        IDbContextFactory<CampusMateDbContext> contextFactory,
        ISemesterService? semesterService = null)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        _contextFactory = contextFactory;
        _semesterService = semesterService;
    }

    public async Task<IReadOnlyList<ExamListItem>> GetExamsAsync(
        string? searchText = null,
        ExamStatusFilter statusFilter = ExamStatusFilter.All,
        ExamType? examTypeFilter = null,
        int? courseId = null,
        ExamSortOption sortBy = ExamSortOption.NearestFirst,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var todayLocal = AcademicDeadlinesCalculator.NormalizeToLocalDate(currentDateTime ?? DateTime.Now);
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            IQueryable<Exam> query = context.Exams
                .AsNoTracking()
                .Include(e => e.Course);

            if (courseId.HasValue && courseId.Value > 0)
            {
                query = query.Where(e => e.CourseId == courseId.Value);
            }
            else if (_semesterService?.ActiveWorkspaceSemesterId is { } activeSemId)
            {
                query = query.Where(e => e.Course.SemesterId == activeSemId);
            }

            if (examTypeFilter.HasValue)
            {
                query = query.Where(e => e.ExamType == examTypeFilter.Value);
            }

            // Narrow query window via IX_Exams_ExamDate index with a +/- 1 day timezone safety margin.
            query = statusFilter switch
            {
                ExamStatusFilter.Upcoming => query.Where(e => e.ExamDate >= todayLocal.AddDays(-1).ToDateTime(TimeOnly.MinValue)),
                ExamStatusFilter.Completed => query.Where(e => e.ExamDate <= todayLocal.AddDays(1).ToDateTime(TimeOnly.MaxValue)),
                _ => query
            };

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                var pattern = AcademicValidators.BuildContainsLikePattern(searchText);
                query = query.Where(e =>
                    EF.Functions.Like(e.Title, pattern, AcademicValidators.LikeEscapeCharacter) ||
                    (e.Location != null && EF.Functions.Like(e.Location, pattern, AcademicValidators.LikeEscapeCharacter)) ||
                    (e.Notes != null && EF.Functions.Like(e.Notes, pattern, AcademicValidators.LikeEscapeCharacter)) ||
                    (e.Course != null && EF.Functions.Like(e.Course.CourseCode, pattern, AcademicValidators.LikeEscapeCharacter)) ||
                    (e.Course != null && EF.Functions.Like(e.Course.CourseName, pattern, AcademicValidators.LikeEscapeCharacter)));
            }

            var entities = await query.ToListAsync(cancellationToken);
            var projected = entities
                .Select(e => AcademicDeadlinesCalculator.ToExamListItem(e, todayLocal));

            projected = statusFilter switch
            {
                ExamStatusFilter.Upcoming => projected.Where(e => e.IsUpcoming),
                ExamStatusFilter.Completed => projected.Where(e => e.IsCompleted),
                _ => projected
            };

            return SortExams(projected, sortBy).ToList();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "ExamService.GetExamsAsync");
        }
    }

    public Task<PagedResult<ExamListItem>> GetExamsPageAsync(
        int pageNumber,
        int pageSize = 25,
        string? searchText = null,
        ExamStatusFilter statusFilter = ExamStatusFilter.All,
        ExamType? examTypeFilter = null,
        int? courseId = null,
        ExamSortOption sortBy = ExamSortOption.NearestFirst,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default) =>
        DatabaseErrorTranslator.ExecuteAsync("ExamService.GetExamsPageAsync", async () =>
        {
            var todayLocal = AcademicDeadlinesCalculator.NormalizeToLocalDate(currentDateTime ?? DateTime.Now);
            var todayStart = todayLocal.ToDateTime(TimeOnly.MinValue);
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);

            IQueryable<Exam> query = context.Exams
                .AsNoTracking()
                .Include(e => e.Course);

            if (courseId.HasValue && courseId.Value > 0)
            {
                query = query.Where(e => e.CourseId == courseId.Value);
            }
            else if (_semesterService?.ActiveWorkspaceSemesterId is { } activeSemId)
            {
                query = query.Where(e => e.Course.SemesterId == activeSemId);
            }

            if (examTypeFilter.HasValue)
            {
                query = query.Where(e => e.ExamType == examTypeFilter.Value);
            }

            query = statusFilter switch
            {
                ExamStatusFilter.Upcoming => query.Where(e => e.ExamDate >= todayStart),
                ExamStatusFilter.Completed => query.Where(e => e.ExamDate < todayStart),
                _ => query
            };

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                var pattern = AcademicValidators.BuildContainsLikePattern(searchText);
                query = query.Where(e =>
                    EF.Functions.Like(e.Title, pattern, AcademicValidators.LikeEscapeCharacter) ||
                    (e.Location != null && EF.Functions.Like(e.Location, pattern, AcademicValidators.LikeEscapeCharacter)) ||
                    (e.Notes != null && EF.Functions.Like(e.Notes, pattern, AcademicValidators.LikeEscapeCharacter)) ||
                    EF.Functions.Like(e.Course.CourseCode, pattern, AcademicValidators.LikeEscapeCharacter) ||
                    EF.Functions.Like(e.Course.CourseName, pattern, AcademicValidators.LikeEscapeCharacter));
            }

            query = sortBy switch
            {
                ExamSortOption.LatestFirst => query.OrderByDescending(e => e.ExamDate).ThenBy(e => EF.Functions.Collate(e.Title, "NOCASE")),
                ExamSortOption.RecentlyAdded => query.OrderByDescending(e => e.CreatedAt).ThenByDescending(e => e.Id),
                ExamSortOption.Title => query.OrderBy(e => EF.Functions.Collate(e.Title, "NOCASE")).ThenBy(e => e.ExamDate),
                _ => query
                    .OrderBy(e => e.ExamDate < todayStart)
                    .ThenBy(e => e.ExamDate)
                    .ThenBy(e => EF.Functions.Collate(e.Title, "NOCASE"))
            };

            return await query.ExecutePagedAsync(
                pageNumber,
                pageSize,
                e => AcademicDeadlinesCalculator.ToExamListItem(e, todayLocal),
                cancellationToken).ConfigureAwait(false);
        });

    public async Task<ExamListItem?> GetExamByIdAsync(
        int id,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var todayLocal = AcademicDeadlinesCalculator.NormalizeToLocalDate(currentDateTime ?? DateTime.Now);
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            var entity = await context.Exams
                .AsNoTracking()
                .Include(e => e.Course)
                .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

            return entity is null
                ? null
                : AcademicDeadlinesCalculator.ToExamListItem(entity, todayLocal);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "ExamService.GetExamByIdAsync");
        }
    }

    public async Task<(ExamSummaryMetrics Summary, IReadOnlyList<ExamListItem> AllItems)> GetExamOverviewAsync(
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var todayLocal = AcademicDeadlinesCalculator.NormalizeToLocalDate(currentDateTime ?? DateTime.Now);
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            IQueryable<Exam> query = context.Exams
                .AsNoTracking()
                .Include(e => e.Course);
            if (_semesterService?.ActiveWorkspaceSemesterId is { } activeSemId)
            {
                query = query.Where(e => e.Course.SemesterId == activeSemId);
            }

            var entities = await query.ToListAsync(cancellationToken);

            var allItems = SortExams(
                entities.Select(e => AcademicDeadlinesCalculator.ToExamListItem(e, todayLocal)),
                ExamSortOption.NearestFirst).ToList();

            var summary = AcademicDeadlinesCalculator.SummarizeExams(allItems);
            return (summary, allItems);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "ExamService.GetExamOverviewAsync");
        }
    }

    public async Task<Exam> CreateExamAsync(
        ExamInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = AcademicValidators.ValidateExam(input);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var normalized = AcademicValidators.NormalizeExam(input);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            await EnsureCourseExistsAsync(context, normalized.CourseId, cancellationToken);

            var entity = new Exam
            {
                CourseId = normalized.CourseId,
                Title = normalized.Title,
                ExamDate = normalized.ExamDate.ToDateTime(TimeOnly.MinValue),
                StartTime = normalized.StartTime,
                DurationMinutes = normalized.DurationMinutes,
                ExamType = normalized.ExamType,
                Location = normalized.Location,
                Notes = normalized.Notes,
                ObtainedMarks = normalized.ObtainedMarks,
                MaxMarks = normalized.MaxMarks,
                WeightPercentage = normalized.WeightPercentage,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            context.Exams.Add(entity);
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
            throw DatabaseErrorTranslator.Translate(ex, "ExamService.CreateExamAsync");
        }
    }

    public async Task<Exam> UpdateExamAsync(
        int id,
        ExamInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = AcademicValidators.ValidateExam(input);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var normalized = AcademicValidators.NormalizeExam(input);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            var existing = await context.Exams.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
            if (existing is null)
            {
                throw new InputValidationException("The selected exam could not be found. It may have been deleted.");
            }

            await EnsureCourseExistsAsync(context, normalized.CourseId, cancellationToken);

            existing.CourseId = normalized.CourseId;
            existing.Title = normalized.Title;
            existing.ExamType = normalized.ExamType;
            existing.ExamDate = normalized.ExamDate.ToDateTime(TimeOnly.MinValue);
            existing.StartTime = normalized.StartTime;
            existing.DurationMinutes = normalized.DurationMinutes;
            existing.Location = normalized.Location;
            existing.Notes = normalized.Notes;
            existing.ObtainedMarks = normalized.ObtainedMarks;
            existing.MaxMarks = normalized.MaxMarks;
            existing.WeightPercentage = normalized.WeightPercentage;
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
            throw DatabaseErrorTranslator.Translate(ex, "ExamService.UpdateExamAsync");
        }
    }

    public async Task<bool> DeleteExamAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var existing = await context.Exams.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
            if (existing is null)
            {
                return false;
            }

            await SyncTombstoneHelper.RecordDeletionAsync(context, nameof(Exam), existing.SyncId, cancellationToken);
            context.Exams.Remove(existing);
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "ExamService.DeleteExamAsync");
        }
    }

    private static async Task EnsureCourseExistsAsync(
        CampusMateDbContext context,
        int courseId,
        CancellationToken cancellationToken)
    {
        var courseExists = await context.Courses.AnyAsync(c => c.Id == courseId, cancellationToken);
        if (!courseExists)
        {
            throw new InputValidationException(
                "The selected course does not exist. Please add or select a valid course.",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [nameof(Exam.CourseId)] = "Selected course was not found in the database."
                });
        }
    }

    private static IEnumerable<ExamListItem> SortExams(
        IEnumerable<ExamListItem> items,
        ExamSortOption sortBy) => sortBy switch
        {
            ExamSortOption.LatestFirst => items
                .OrderByDescending(e => e.ExamDate)
                .ThenBy(e => e.Title, StringComparer.OrdinalIgnoreCase),
            ExamSortOption.RecentlyAdded => items
                .OrderByDescending(e => e.SourceExam.CreatedAt)
                .ThenByDescending(e => e.Id),
            ExamSortOption.Title => items
                .OrderBy(e => e.Title, StringComparer.OrdinalIgnoreCase)
                .ThenBy(e => e.ExamDate),
            _ => items
                .OrderBy(e => e.IsCompleted)
                .ThenBy(e => e.IsCompleted ? -e.ExamDate.DayNumber : e.ExamDate.DayNumber)
                .ThenBy(e => e.Title, StringComparer.OrdinalIgnoreCase)
        };
}
