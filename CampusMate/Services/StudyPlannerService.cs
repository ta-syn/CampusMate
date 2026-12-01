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
/// Entity Framework Core SQLite implementation of <see cref="IStudyPlannerService"/> supporting
/// Course/Assignment/Exam links, recurring study habits, study duration tracking, and daily/weekly planning.
/// </summary>
public sealed class StudyPlannerService : IStudyPlannerService
{
    private readonly IDbContextFactory<CampusMateDbContext> _contextFactory;
    private readonly ISemesterService? _semesterService;

    public StudyPlannerService(
        IDbContextFactory<CampusMateDbContext> contextFactory,
        ISemesterService? semesterService = null)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        _contextFactory = contextFactory;
        _semesterService = semesterService;
    }

    public Task<IReadOnlyList<StudyTaskListItem>> GetTasksAsync(
        string? searchText = null,
        StudyTaskFilterOption statusFilter = StudyTaskFilterOption.All,
        TaskPriority? priorityFilter = null,
        StudyTaskSortOption sortBy = StudyTaskSortOption.DueDate,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default) =>
        GetTasksAsync(searchText, statusFilter, priorityFilter, courseFilter: null, recurrenceFilter: null, sortBy, currentDateTime, cancellationToken);

    public async Task<IReadOnlyList<StudyTaskListItem>> GetTasksAsync(
        string? searchText,
        StudyTaskFilterOption statusFilter,
        TaskPriority? priorityFilter,
        int? courseFilter,
        StudyRecurrenceRule? recurrenceFilter,
        StudyTaskSortOption sortBy = StudyTaskSortOption.DueDate,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var todayLocal = AcademicDeadlinesCalculator.NormalizeToLocalDate(currentDateTime ?? DateTime.Now);
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            IQueryable<StudyTask> query = context.StudyTasks
                .AsNoTracking()
                .Include(st => st.Course)
                .Include(st => st.Assignment)
                .Include(st => st.Exam);

            if (courseFilter.HasValue)
            {
                query = courseFilter.Value == 0
                    ? query.Where(st => st.CourseId == null)
                    : query.Where(st => st.CourseId == courseFilter.Value);
            }
            else if (_semesterService?.ActiveWorkspaceSemesterId is { } activeSemId)
            {
                query = query.Where(st => st.CourseId == null || st.Course!.SemesterId == activeSemId);
            }

            if (recurrenceFilter.HasValue)
            {
                query = query.Where(st => st.RecurrenceRule == recurrenceFilter.Value);
            }

            if (priorityFilter.HasValue)
            {
                query = query.Where(st => st.Priority == priorityFilter.Value);
            }

            query = statusFilter switch
            {
                StudyTaskFilterOption.Pending => query.Where(st => !st.IsCompleted),
                StudyTaskFilterOption.Completed => query.Where(st => st.IsCompleted),
                StudyTaskFilterOption.Overdue => query.Where(st => !st.IsCompleted && st.DueDate != null),
                _ => query
            };

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                var pattern = AcademicValidators.BuildContainsLikePattern(searchText);
                query = query.Where(st =>
                    EF.Functions.Like(st.Title, pattern, AcademicValidators.LikeEscapeCharacter) ||
                    (st.Description != null && EF.Functions.Like(st.Description, pattern, AcademicValidators.LikeEscapeCharacter)) ||
                    (st.Course != null && EF.Functions.Like(st.Course.CourseCode, pattern, AcademicValidators.LikeEscapeCharacter)) ||
                    (st.Assignment != null && EF.Functions.Like(st.Assignment.Title, pattern, AcademicValidators.LikeEscapeCharacter)) ||
                    (st.Exam != null && EF.Functions.Like(st.Exam.Title, pattern, AcademicValidators.LikeEscapeCharacter)));
            }

            var entities = await query.ToListAsync(cancellationToken);
            var projected = entities.Select(st => ProductivityCalculator.ToStudyTaskListItem(st, todayLocal));

            projected = statusFilter switch
            {
                StudyTaskFilterOption.Pending => projected.Where(st => !st.IsCompleted),
                StudyTaskFilterOption.Completed => projected.Where(st => st.IsCompleted),
                StudyTaskFilterOption.Overdue => projected.Where(st => st.IsOverdue),
                _ => projected
            };

            return SortTasks(projected, sortBy).ToList();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "StudyPlannerService.GetTasksAsync");
        }
    }

    public Task<PagedResult<StudyTaskListItem>> GetTasksPageAsync(
        int pageNumber,
        int pageSize = 25,
        string? searchText = null,
        StudyTaskFilterOption statusFilter = StudyTaskFilterOption.All,
        TaskPriority? priorityFilter = null,
        int? courseFilter = null,
        StudyRecurrenceRule? recurrenceFilter = null,
        StudyTaskSortOption sortBy = StudyTaskSortOption.DueDate,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default) =>
        DatabaseErrorTranslator.ExecuteAsync("StudyPlannerService.GetTasksPageAsync", async () =>
        {
            var todayLocal = AcademicDeadlinesCalculator.NormalizeToLocalDate(currentDateTime ?? DateTime.Now);
            var todayStart = todayLocal.ToDateTime(TimeOnly.MinValue);
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);

            IQueryable<StudyTask> query = context.StudyTasks
                .AsNoTracking()
                .Include(st => st.Course)
                .Include(st => st.Assignment)
                .Include(st => st.Exam);

            if (courseFilter.HasValue)
            {
                query = courseFilter.Value == 0
                    ? query.Where(st => st.CourseId == null)
                    : query.Where(st => st.CourseId == courseFilter.Value);
            }
            else if (_semesterService?.ActiveWorkspaceSemesterId is { } activeSemId)
            {
                query = query.Where(st => st.CourseId == null || st.Course!.SemesterId == activeSemId);
            }

            if (recurrenceFilter.HasValue)
            {
                query = query.Where(st => st.RecurrenceRule == recurrenceFilter.Value);
            }

            if (priorityFilter.HasValue)
            {
                query = query.Where(st => st.Priority == priorityFilter.Value);
            }

            query = statusFilter switch
            {
                StudyTaskFilterOption.Pending => query.Where(st => !st.IsCompleted),
                StudyTaskFilterOption.Completed => query.Where(st => st.IsCompleted),
                StudyTaskFilterOption.Overdue => query.Where(st => !st.IsCompleted && st.DueDate != null && st.DueDate < todayStart),
                _ => query
            };

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                var pattern = AcademicValidators.BuildContainsLikePattern(searchText);
                query = query.Where(st =>
                    EF.Functions.Like(st.Title, pattern, AcademicValidators.LikeEscapeCharacter) ||
                    (st.Description != null && EF.Functions.Like(st.Description, pattern, AcademicValidators.LikeEscapeCharacter)) ||
                    (st.Course != null && EF.Functions.Like(st.Course.CourseCode, pattern, AcademicValidators.LikeEscapeCharacter)) ||
                    (st.Assignment != null && EF.Functions.Like(st.Assignment.Title, pattern, AcademicValidators.LikeEscapeCharacter)) ||
                    (st.Exam != null && EF.Functions.Like(st.Exam.Title, pattern, AcademicValidators.LikeEscapeCharacter)));
            }

            query = sortBy switch
            {
                StudyTaskSortOption.RecentlyCreated => query.OrderByDescending(st => st.CreatedAt).ThenByDescending(st => st.Id),
                StudyTaskSortOption.RecentlyUpdated => query.OrderByDescending(st => st.UpdatedAt).ThenByDescending(st => st.Id),
                StudyTaskSortOption.Priority => query
                    .OrderBy(st => st.IsCompleted)
                    .ThenByDescending(st => st.Priority == TaskPriority.High ? 2 : st.Priority == TaskPriority.Medium ? 1 : 0)
                    .ThenBy(st => st.DueDate ?? DateTime.MaxValue),
                StudyTaskSortOption.Title => query
                    .OrderBy(st => EF.Functions.Collate(st.Title, "NOCASE"))
                    .ThenBy(st => st.DueDate ?? DateTime.MaxValue),
                _ => query
                    .OrderBy(st => st.IsCompleted)
                    .ThenBy(st => st.DueDate ?? DateTime.MaxValue)
                    .ThenByDescending(st => st.Priority == TaskPriority.High ? 2 : st.Priority == TaskPriority.Medium ? 1 : 0)
                    .ThenBy(st => EF.Functions.Collate(st.Title, "NOCASE"))
            };

            return await query.ExecutePagedAsync(
                pageNumber,
                pageSize,
                st => ProductivityCalculator.ToStudyTaskListItem(st, todayLocal),
                cancellationToken).ConfigureAwait(false);
        });

    public async Task<StudyTaskListItem?> GetTaskByIdAsync(
        int id,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var todayLocal = AcademicDeadlinesCalculator.NormalizeToLocalDate(currentDateTime ?? DateTime.Now);
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var entity = await context.StudyTasks
                .AsNoTracking()
                .Include(st => st.Course)
                .Include(st => st.Assignment)
                .Include(st => st.Exam)
                .FirstOrDefaultAsync(st => st.Id == id, cancellationToken);

            return entity is null ? null : ProductivityCalculator.ToStudyTaskListItem(entity, todayLocal);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "StudyPlannerService.GetTaskByIdAsync");
        }
    }

    public async Task<(StudyPlannerSummaryMetrics Summary, IReadOnlyList<StudyTaskListItem> AllTasks)> GetPlannerOverviewAsync(
        DateOnly? weekStartMonday = null,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var todayLocal = AcademicDeadlinesCalculator.NormalizeToLocalDate(currentDateTime ?? DateTime.Now);
            var effectiveWeekStart = weekStartMonday ?? ProductivityCalculator.GetMondayOfWeek(todayLocal);

            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            IQueryable<StudyTask> query = context.StudyTasks
                .AsNoTracking()
                .Include(st => st.Course)
                .Include(st => st.Assignment)
                .Include(st => st.Exam);

            if (_semesterService?.ActiveWorkspaceSemesterId is { } activeSemId)
            {
                query = query.Where(st => st.CourseId == null || st.Course!.SemesterId == activeSemId);
            }

            var entities = await query.ToListAsync(cancellationToken);

            var allTasks = SortTasks(
                entities.Select(st => ProductivityCalculator.ToStudyTaskListItem(st, todayLocal)),
                StudyTaskSortOption.DueDate).ToList();

            var summary = ProductivityCalculator.SummarizeStudyTasks(allTasks, effectiveWeekStart, todayLocal);
            return (summary, allTasks);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "StudyPlannerService.GetPlannerOverviewAsync");
        }
    }

    public async Task<StudyTask> CreateTaskAsync(
        StudyTaskInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = AcademicValidators.ValidateStudyTask(input);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var normalized = AcademicValidators.NormalizeStudyTask(input);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var resolvedCourseId = await ResolveAndValidateLinksAsync(
                context, normalized.CourseId, normalized.AssignmentId, normalized.ExamId, cancellationToken);

            var nowUtc = DateTime.UtcNow;

            var entity = new StudyTask
            {
                CourseId = resolvedCourseId,
                AssignmentId = normalized.AssignmentId,
                ExamId = normalized.ExamId,
                Title = normalized.Title,
                Description = normalized.Description,
                DueDate = normalized.DueDate?.ToDateTime(TimeOnly.MinValue),
                Priority = normalized.Priority,
                EstimatedMinutes = normalized.EstimatedMinutes,
                RecurrenceRule = normalized.RecurrenceRule,
                IsCompleted = normalized.IsCompleted,
                CreatedAt = nowUtc,
                UpdatedAt = nowUtc
            };

            context.StudyTasks.Add(entity);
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
            throw DatabaseErrorTranslator.Translate(ex, "StudyPlannerService.CreateTaskAsync");
        }
    }

    public async Task<StudyTask> UpdateTaskAsync(
        int id,
        StudyTaskInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = AcademicValidators.ValidateStudyTask(input);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var normalized = AcademicValidators.NormalizeStudyTask(input);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var existing = await context.StudyTasks.FirstOrDefaultAsync(st => st.Id == id, cancellationToken);
            if (existing is null)
            {
                throw new InputValidationException("The selected study task could not be found. It may have been deleted.");
            }

            var resolvedCourseId = await ResolveAndValidateLinksAsync(
                context, normalized.CourseId, normalized.AssignmentId, normalized.ExamId, cancellationToken);

            existing.CourseId = resolvedCourseId;
            existing.AssignmentId = normalized.AssignmentId;
            existing.ExamId = normalized.ExamId;
            existing.Title = normalized.Title;
            existing.Description = normalized.Description;
            existing.DueDate = normalized.DueDate?.ToDateTime(TimeOnly.MinValue);
            existing.Priority = normalized.Priority;
            existing.EstimatedMinutes = normalized.EstimatedMinutes;
            existing.RecurrenceRule = normalized.RecurrenceRule;
            existing.IsCompleted = normalized.IsCompleted;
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
            throw DatabaseErrorTranslator.Translate(ex, "StudyPlannerService.UpdateTaskAsync");
        }
    }

    public async Task<StudyTask> SetTaskCompletionAsync(
        int id,
        bool isCompleted,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var existing = await context.StudyTasks.FirstOrDefaultAsync(st => st.Id == id, cancellationToken);
            if (existing is null)
            {
                throw new InputValidationException("The selected study task could not be found.");
            }

            var transitionedToDone = isCompleted && !existing.IsCompleted;
            existing.IsCompleted = isCompleted;
            existing.UpdatedAt = DateTime.UtcNow;

            if (transitionedToDone && existing.RecurrenceRule != StudyRecurrenceRule.None)
            {
                await TryQueueNextRecurrenceAsync(context, existing, DateTime.UtcNow, cancellationToken);
            }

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
            throw DatabaseErrorTranslator.Translate(ex, "StudyPlannerService.SetTaskCompletionAsync");
        }
    }

    public async Task<StudyTask> LogStudyMinutesAsync(
        int id,
        int minutesToAdd,
        CancellationToken cancellationToken = default)
    {
        if (minutesToAdd <= 0 || minutesToAdd > 600)
        {
            throw new InputValidationException("Study session duration must be between 1 and 600 minutes.");
        }

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var existing = await context.StudyTasks.FirstOrDefaultAsync(st => st.Id == id, cancellationToken);
            if (existing is null)
            {
                throw new InputValidationException("The selected study task could not be found.");
            }

            existing.LoggedFocusMinutes = Math.Clamp(existing.LoggedFocusMinutes + minutesToAdd, 0, 100_000);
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
            throw DatabaseErrorTranslator.Translate(ex, "StudyPlannerService.LogStudyMinutesAsync");
        }
    }

    public async Task<bool> DeleteTaskAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var existing = await context.StudyTasks.FirstOrDefaultAsync(st => st.Id == id, cancellationToken);
            if (existing is null)
            {
                return false;
            }

            await SyncTombstoneHelper.RecordDeletionAsync(context, nameof(StudyTask), existing.SyncId, cancellationToken);
            context.StudyTasks.Remove(existing);
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "StudyPlannerService.DeleteTaskAsync");
        }
    }

    public async Task<int> CompleteDueTasksBatchAsync(
        DateOnly upToDateLocal,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

            IQueryable<StudyTask> query = context.StudyTasks
                .Where(st => !st.IsCompleted && st.DueDate != null);

            if (_semesterService?.ActiveWorkspaceSemesterId is { } activeSemId)
            {
                query = query.Where(st => st.CourseId == null || st.Course!.SemesterId == activeSemId);
            }

            var candidates = await query.ToListAsync(cancellationToken);
            var matching = candidates
                .Where(st => st.DueDate.HasValue &&
                             AcademicDeadlinesCalculator.NormalizeToLocalDate(st.DueDate.Value) <= upToDateLocal)
                .ToList();

            if (matching.Count == 0)
            {
                await transaction.CommitAsync(cancellationToken);
                return 0;
            }

            var nowUtc = DateTime.UtcNow;
            foreach (var task in matching)
            {
                task.IsCompleted = true;
                task.UpdatedAt = nowUtc;

                if (task.RecurrenceRule != StudyRecurrenceRule.None)
                {
                    await TryQueueNextRecurrenceAsync(context, task, nowUtc, cancellationToken);
                }
            }

            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return matching.Count;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "StudyPlannerService.CompleteDueTasksBatchAsync");
        }
    }

    public async Task<int> ClearCompletedTasksAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

            IQueryable<StudyTask> query = context.StudyTasks.Where(st => st.IsCompleted);
            if (_semesterService?.ActiveWorkspaceSemesterId is { } activeSemId)
            {
                query = query.Where(st => st.CourseId == null || st.Course!.SemesterId == activeSemId);
            }

            var completed = await query.ToListAsync(cancellationToken);
            if (completed.Count == 0)
            {
                await transaction.CommitAsync(cancellationToken);
                return 0;
            }

            foreach (var doneTask in completed)
            {
                await SyncTombstoneHelper.RecordDeletionAsync(context, nameof(StudyTask), doneTask.SyncId, cancellationToken);
            }

            context.StudyTasks.RemoveRange(completed);
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return completed.Count;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "StudyPlannerService.ClearCompletedTasksAsync");
        }
    }

    private static async Task TryQueueNextRecurrenceAsync(
        CampusMateDbContext context,
        StudyTask existing,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var baseDate = existing.DueDate.HasValue
            ? AcademicDeadlinesCalculator.NormalizeToLocalDate(existing.DueDate.Value)
            : DateOnly.FromDateTime(DateTime.Today);
        var nextDueDate = ComputeNextRecurrenceDate(baseDate, existing.RecurrenceRule);
        var nextDueDateTime = nextDueDate.ToDateTime(TimeOnly.MinValue);

        var queuedLocally = context.StudyTasks.Local.Any(st =>
            !st.IsCompleted &&
            string.Equals(st.Title, existing.Title, StringComparison.Ordinal) &&
            st.DueDate == nextDueDateTime &&
            st.RecurrenceRule == existing.RecurrenceRule);

        if (queuedLocally)
        {
            return;
        }

        var nextAlreadyExists = await context.StudyTasks
            .AsNoTracking()
            .AnyAsync(
                st => !st.IsCompleted &&
                      st.Title == existing.Title &&
                      st.DueDate == nextDueDateTime &&
                      st.RecurrenceRule == existing.RecurrenceRule,
                cancellationToken);

        if (nextAlreadyExists)
        {
            return;
        }

        context.StudyTasks.Add(new StudyTask
        {
            CourseId = existing.CourseId,
            AssignmentId = existing.AssignmentId,
            ExamId = existing.ExamId,
            Title = existing.Title,
            Description = existing.Description,
            DueDate = nextDueDateTime,
            Priority = existing.Priority,
            EstimatedMinutes = existing.EstimatedMinutes,
            RecurrenceRule = existing.RecurrenceRule,
            IsCompleted = false,
            CreatedAt = nowUtc,
            UpdatedAt = nowUtc
        });
    }

    internal static DateOnly ComputeNextRecurrenceDate(DateOnly baseDate, StudyRecurrenceRule rule)
    {
        return rule switch
        {
            StudyRecurrenceRule.Daily => baseDate.AddDays(1),
            StudyRecurrenceRule.Weekly => baseDate.AddDays(7),
            StudyRecurrenceRule.Weekdays => NextWeekday(baseDate),
            _ => baseDate
        };
    }

    private static DateOnly NextWeekday(DateOnly date)
    {
        var candidate = date.AddDays(1);
        while (candidate.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            candidate = candidate.AddDays(1);
        }

        return candidate;
    }

    private static async Task<int?> ResolveAndValidateLinksAsync(
        CampusMateDbContext context,
        int? courseId,
        int? assignmentId,
        int? examId,
        CancellationToken cancellationToken)
    {
        var resolvedCourseId = courseId;

        if (assignmentId is > 0)
        {
            var assignmentCourse = await context.Assignments
                .AsNoTracking()
                .Where(a => a.Id == assignmentId.Value)
                .Select(a => (int?)a.CourseId)
                .FirstOrDefaultAsync(cancellationToken);

            if (!assignmentCourse.HasValue)
            {
                throw new InputValidationException(
                    "The linked assignment was not found.",
                    new Dictionary<string, string>(StringComparer.Ordinal)
                    {
                        [nameof(StudyTask.AssignmentId)] = "Selected assignment no longer exists."
                    });
            }

            resolvedCourseId ??= assignmentCourse.Value;
        }

        if (examId is > 0)
        {
            var examCourse = await context.Exams
                .AsNoTracking()
                .Where(e => e.Id == examId.Value)
                .Select(e => (int?)e.CourseId)
                .FirstOrDefaultAsync(cancellationToken);

            if (!examCourse.HasValue)
            {
                throw new InputValidationException(
                    "The linked exam was not found.",
                    new Dictionary<string, string>(StringComparer.Ordinal)
                    {
                        [nameof(StudyTask.ExamId)] = "Selected exam no longer exists."
                    });
            }

            resolvedCourseId ??= examCourse.Value;
        }

        if (resolvedCourseId is > 0 &&
            !await context.Courses.AsNoTracking().AnyAsync(c => c.Id == resolvedCourseId.Value, cancellationToken))
        {
            throw new InputValidationException(
                "The linked course was not found.",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [nameof(StudyTask.CourseId)] = "Selected course no longer exists."
                });
        }

        return resolvedCourseId;
    }

    private static IEnumerable<StudyTaskListItem> SortTasks(
        IEnumerable<StudyTaskListItem> items,
        StudyTaskSortOption sortBy) => sortBy switch
        {
            StudyTaskSortOption.RecentlyCreated => items
                .OrderByDescending(t => t.SourceTask.CreatedAt)
                .ThenByDescending(t => t.Id),
            StudyTaskSortOption.RecentlyUpdated => items
                .OrderByDescending(t => t.SourceTask.UpdatedAt)
                .ThenByDescending(t => t.Id),
            StudyTaskSortOption.Priority => items
                .OrderBy(t => t.IsCompleted)
                .ThenByDescending(t => t.Priority)
                .ThenBy(t => t.DueDate ?? DateOnly.MaxValue),
            StudyTaskSortOption.Title => items
                .OrderBy(t => t.Title, StringComparer.OrdinalIgnoreCase)
                .ThenBy(t => t.DueDate ?? DateOnly.MaxValue),
            _ => items
                .OrderBy(t => t.IsCompleted)
                .ThenBy(t => t.DueDate ?? DateOnly.MaxValue)
                .ThenByDescending(t => t.Priority)
                .ThenBy(t => t.Title, StringComparer.OrdinalIgnoreCase)
        };
}
