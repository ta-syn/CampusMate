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
/// Entity Framework Core SQLite implementation of <see cref="IAssignmentService"/>
/// enforcing validation, parent Course referential integrity, calculated overdue logic, and sorting.
/// </summary>
public sealed class AssignmentService : IAssignmentService
{
    private readonly IDbContextFactory<CampusMateDbContext> _contextFactory;
    private readonly ISemesterService? _semesterService;

    public AssignmentService(
        IDbContextFactory<CampusMateDbContext> contextFactory,
        ISemesterService? semesterService = null)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        _contextFactory = contextFactory;
        _semesterService = semesterService;
    }

    public async Task<IReadOnlyList<AssignmentListItem>> GetAssignmentsAsync(
        string? searchText = null,
        AssignmentFilterOption statusFilter = AssignmentFilterOption.All,
        TaskPriority? priorityFilter = null,
        int? courseId = null,
        AssignmentSortOption sortBy = AssignmentSortOption.DueDate,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var todayLocal = AcademicDeadlinesCalculator.NormalizeToLocalDate(currentDateTime ?? DateTime.Now);
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            IQueryable<Assignment> query = context.Assignments
                .AsNoTracking()
                .Include(a => a.Course);

            if (courseId.HasValue && courseId.Value > 0)
            {
                query = query.Where(a => a.CourseId == courseId.Value);
            }
            else if (_semesterService?.ActiveWorkspaceSemesterId is { } activeSemId)
            {
                query = query.Where(a => a.Course.SemesterId == activeSemId);
            }

            if (priorityFilter.HasValue)
            {
                query = query.Where(a => a.Priority == priorityFilter.Value);
            }

            query = statusFilter switch
            {
                AssignmentFilterOption.Pending => query.Where(a => a.Status == AssignmentStatus.Pending),
                AssignmentFilterOption.InProgress => query.Where(a => a.Status == AssignmentStatus.InProgress),
                AssignmentFilterOption.Submitted => query.Where(a =>
                    a.Status == AssignmentStatus.Submitted || a.Status == AssignmentStatus.Completed),
                AssignmentFilterOption.Overdue => query.Where(a =>
                    a.Status != AssignmentStatus.Submitted && a.Status != AssignmentStatus.Completed),
                _ => query
            };

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                var pattern = AcademicValidators.BuildContainsLikePattern(searchText);
                query = query.Where(a =>
                    EF.Functions.Like(a.Title, pattern, AcademicValidators.LikeEscapeCharacter) ||
                    (a.Description != null && EF.Functions.Like(a.Description, pattern, AcademicValidators.LikeEscapeCharacter)) ||
                    (a.Course != null && EF.Functions.Like(a.Course.CourseCode, pattern, AcademicValidators.LikeEscapeCharacter)) ||
                    (a.Course != null && EF.Functions.Like(a.Course.CourseName, pattern, AcademicValidators.LikeEscapeCharacter)));
            }

            var entities = await query.ToListAsync(cancellationToken);
            var projected = entities
                .Select(a => AcademicDeadlinesCalculator.ToAssignmentListItem(a, todayLocal));

            projected = statusFilter switch
            {
                AssignmentFilterOption.Pending => projected.Where(a =>
                    !a.IsSubmitted && a.StoredStatus != AssignmentStatus.InProgress),
                AssignmentFilterOption.InProgress => projected.Where(a =>
                    !a.IsSubmitted && a.StoredStatus == AssignmentStatus.InProgress),
                AssignmentFilterOption.Submitted => projected.Where(a => a.IsSubmitted),
                AssignmentFilterOption.Overdue => projected.Where(a => a.IsOverdue),
                _ => projected
            };

            return SortAssignments(projected, sortBy).ToList();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "AssignmentService.GetAssignmentsAsync");
        }
    }

    public Task<PagedResult<AssignmentListItem>> GetAssignmentsPageAsync(
        int pageNumber,
        int pageSize = 25,
        string? searchText = null,
        AssignmentFilterOption statusFilter = AssignmentFilterOption.All,
        TaskPriority? priorityFilter = null,
        int? courseId = null,
        AssignmentSortOption sortBy = AssignmentSortOption.DueDate,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default) =>
        DatabaseErrorTranslator.ExecuteAsync("AssignmentService.GetAssignmentsPageAsync", async () =>
        {
            if (sortBy == AssignmentSortOption.Status)
            {
                var all = await GetAssignmentsAsync(searchText, statusFilter, priorityFilter, courseId, sortBy, currentDateTime, cancellationToken).ConfigureAwait(false);
                return all.SlicePaged(pageNumber, pageSize);
            }

            var todayLocal = AcademicDeadlinesCalculator.NormalizeToLocalDate(currentDateTime ?? DateTime.Now);
            var todayStart = todayLocal.ToDateTime(TimeOnly.MinValue);
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);

            IQueryable<Assignment> query = context.Assignments
                .AsNoTracking()
                .Include(a => a.Course);

            if (courseId.HasValue && courseId.Value > 0)
            {
                query = query.Where(a => a.CourseId == courseId.Value);
            }
            else if (_semesterService?.ActiveWorkspaceSemesterId is { } activeSemId)
            {
                query = query.Where(a => a.Course.SemesterId == activeSemId);
            }

            if (priorityFilter.HasValue)
            {
                query = query.Where(a => a.Priority == priorityFilter.Value);
            }

            query = statusFilter switch
            {
                AssignmentFilterOption.Pending => query.Where(a => a.Status == AssignmentStatus.Pending),
                AssignmentFilterOption.InProgress => query.Where(a => a.Status == AssignmentStatus.InProgress),
                AssignmentFilterOption.Submitted => query.Where(a =>
                    a.Status == AssignmentStatus.Submitted || a.Status == AssignmentStatus.Completed),
                AssignmentFilterOption.Overdue => query.Where(a =>
                    a.Status != AssignmentStatus.Submitted &&
                    a.Status != AssignmentStatus.Completed &&
                    a.DueDate < todayStart),
                _ => query
            };

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                var pattern = AcademicValidators.BuildContainsLikePattern(searchText);
                query = query.Where(a =>
                    EF.Functions.Like(a.Title, pattern, AcademicValidators.LikeEscapeCharacter) ||
                    (a.Description != null && EF.Functions.Like(a.Description, pattern, AcademicValidators.LikeEscapeCharacter)) ||
                    EF.Functions.Like(a.Course.CourseCode, pattern, AcademicValidators.LikeEscapeCharacter) ||
                    EF.Functions.Like(a.Course.CourseName, pattern, AcademicValidators.LikeEscapeCharacter));
            }

            query = sortBy switch
            {
                AssignmentSortOption.RecentlyAdded => query.OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id),
                AssignmentSortOption.Title => query.OrderBy(a => EF.Functions.Collate(a.Title, "NOCASE")).ThenBy(a => a.DueDate),
                AssignmentSortOption.Priority => query
                    .OrderByDescending(a => a.Priority == TaskPriority.High ? 2 : a.Priority == TaskPriority.Medium ? 1 : 0)
                    .ThenBy(a => a.DueDate)
                    .ThenBy(a => EF.Functions.Collate(a.Title, "NOCASE")),
                _ => query
                    .OrderBy(a => a.DueDate)
                    .ThenByDescending(a => a.Priority == TaskPriority.High ? 2 : a.Priority == TaskPriority.Medium ? 1 : 0)
                    .ThenBy(a => EF.Functions.Collate(a.Title, "NOCASE"))
            };

            return await query.ExecutePagedAsync(
                pageNumber,
                pageSize,
                a => AcademicDeadlinesCalculator.ToAssignmentListItem(a, todayLocal),
                cancellationToken).ConfigureAwait(false);
        });

    public async Task<AssignmentListItem?> GetAssignmentByIdAsync(
        int id,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var todayLocal = AcademicDeadlinesCalculator.NormalizeToLocalDate(currentDateTime ?? DateTime.Now);
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            var entity = await context.Assignments
                .AsNoTracking()
                .Include(a => a.Course)
                .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

            return entity is null
                ? null
                : AcademicDeadlinesCalculator.ToAssignmentListItem(entity, todayLocal);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "AssignmentService.GetAssignmentByIdAsync");
        }
    }

    public async Task<(AssignmentSummaryMetrics Summary, IReadOnlyList<AssignmentListItem> AllItems)> GetAssignmentOverviewAsync(
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var todayLocal = AcademicDeadlinesCalculator.NormalizeToLocalDate(currentDateTime ?? DateTime.Now);
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            IQueryable<Assignment> query = context.Assignments
                .AsNoTracking()
                .Include(a => a.Course);
            if (_semesterService?.ActiveWorkspaceSemesterId is { } activeSemId)
            {
                query = query.Where(a => a.Course.SemesterId == activeSemId);
            }

            var entities = await query.ToListAsync(cancellationToken);

            var allItems = entities
                .Select(a => AcademicDeadlinesCalculator.ToAssignmentListItem(a, todayLocal))
                .OrderBy(a => a.DueDate)
                .ThenByDescending(a => a.Priority)
                .ThenBy(a => a.Title, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var summary = AcademicDeadlinesCalculator.SummarizeAssignments(allItems);
            return (summary, allItems);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "AssignmentService.GetAssignmentOverviewAsync");
        }
    }

    public async Task<Assignment> CreateAssignmentAsync(
        AssignmentInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = AcademicValidators.ValidateAssignment(input);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var normalized = AcademicValidators.NormalizeAssignment(input);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            await EnsureCourseExistsAsync(context, normalized.CourseId, cancellationToken);

            var nowUtc = DateTime.UtcNow;
            var entity = new Assignment
            {
                CourseId = normalized.CourseId,
                Title = normalized.Title,
                Description = normalized.Description,
                DueDate = normalized.DueDate.ToDateTime(TimeOnly.MinValue),
                DueTime = normalized.DueTime,
                Status = normalized.Status,
                Priority = normalized.Priority,
                ObtainedMarks = normalized.ObtainedMarks,
                MaxMarks = normalized.MaxMarks,
                WeightPercentage = normalized.WeightPercentage,
                CreatedAt = nowUtc,
                UpdatedAt = nowUtc
            };

            context.Assignments.Add(entity);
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
            throw DatabaseErrorTranslator.Translate(ex, "AssignmentService.CreateAssignmentAsync");
        }
    }

    public async Task<Assignment> UpdateAssignmentAsync(
        int id,
        AssignmentInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = AcademicValidators.ValidateAssignment(input);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var normalized = AcademicValidators.NormalizeAssignment(input);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            var existing = await context.Assignments.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
            if (existing is null)
            {
                throw new InputValidationException("The selected assignment could not be found. It may have been deleted.");
            }

            await EnsureCourseExistsAsync(context, normalized.CourseId, cancellationToken);

            existing.CourseId = normalized.CourseId;
            existing.Title = normalized.Title;
            existing.Description = normalized.Description;
            existing.DueDate = normalized.DueDate.ToDateTime(TimeOnly.MinValue);
            existing.DueTime = normalized.DueTime;
            existing.Status = normalized.Status;
            existing.Priority = normalized.Priority;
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
            throw DatabaseErrorTranslator.Translate(ex, "AssignmentService.UpdateAssignmentAsync");
        }
    }

    public async Task<Assignment> UpdateAssignmentStatusAsync(
        int id,
        AssignmentStatus status,
        CancellationToken cancellationToken = default)
    {
        if (status is not (AssignmentStatus.Pending or AssignmentStatus.InProgress or AssignmentStatus.Submitted or AssignmentStatus.Completed))
        {
            throw new InputValidationException("Assignment status must be Pending, In Progress, or Submitted.");
        }

        var normalizedStatus = status == AssignmentStatus.Completed
            ? AssignmentStatus.Submitted
            : status;

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var existing = await context.Assignments.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
            if (existing is null)
            {
                throw new InputValidationException("The selected assignment could not be found.");
            }

            existing.Status = normalizedStatus;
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
            throw DatabaseErrorTranslator.Translate(ex, "AssignmentService.UpdateAssignmentStatusAsync");
        }
    }

    public async Task<bool> DeleteAssignmentAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var existing = await context.Assignments.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
            if (existing is null)
            {
                return false;
            }

            await SyncTombstoneHelper.RecordDeletionAsync(context, nameof(Assignment), existing.SyncId, cancellationToken);
            context.Assignments.Remove(existing);
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "AssignmentService.DeleteAssignmentAsync");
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
                    [nameof(Assignment.CourseId)] = "Selected course was not found in the database."
                });
        }
    }

    private static IEnumerable<AssignmentListItem> SortAssignments(
        IEnumerable<AssignmentListItem> items,
        AssignmentSortOption sortBy) => sortBy switch
        {
            AssignmentSortOption.RecentlyAdded => items
                .OrderByDescending(a => a.SourceAssignment.CreatedAt)
                .ThenByDescending(a => a.Id),
            AssignmentSortOption.Title => items
                .OrderBy(a => a.Title, StringComparer.OrdinalIgnoreCase)
                .ThenBy(a => a.DueDate),
            AssignmentSortOption.Priority => items
                .OrderByDescending(a => a.Priority)
                .ThenBy(a => a.DueDate)
                .ThenBy(a => a.Title, StringComparer.OrdinalIgnoreCase),
            AssignmentSortOption.Status => items
                .OrderBy(a => a.DeadlineState)
                .ThenBy(a => a.DueDate),
            _ => items
                .OrderBy(a => a.DueDate)
                .ThenByDescending(a => a.Priority)
                .ThenBy(a => a.Title, StringComparer.OrdinalIgnoreCase)
        };
}
