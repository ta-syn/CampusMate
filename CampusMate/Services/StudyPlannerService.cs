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
/// Entity Framework Core SQLite implementation of <see cref="IStudyPlannerService"/>
/// enforcing validation, computed Pending/Overdue/Completed semantics, and daily/weekly planning.
/// </summary>
public sealed class StudyPlannerService : IStudyPlannerService
{
    private readonly IDbContextFactory<CampusMateDbContext> _contextFactory;

    public StudyPlannerService(IDbContextFactory<CampusMateDbContext> contextFactory)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        _contextFactory = contextFactory;
    }

    public async Task<IReadOnlyList<StudyTaskListItem>> GetTasksAsync(
        string? searchText = null,
        StudyTaskFilterOption statusFilter = StudyTaskFilterOption.All,
        TaskPriority? priorityFilter = null,
        StudyTaskSortOption sortBy = StudyTaskSortOption.DueDate,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var todayLocal = AcademicDeadlinesCalculator.NormalizeToLocalDate(currentDateTime ?? DateTime.Now);
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            IQueryable<StudyTask> query = context.StudyTasks.AsNoTracking();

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
                    (st.Description != null && EF.Functions.Like(st.Description, pattern, AcademicValidators.LikeEscapeCharacter)));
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
            var entities = await context.StudyTasks
                .AsNoTracking()
                .ToListAsync(cancellationToken);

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
            var nowUtc = DateTime.UtcNow;

            var entity = new StudyTask
            {
                Title = normalized.Title,
                Description = normalized.Description,
                DueDate = normalized.DueDate?.ToDateTime(TimeOnly.MinValue),
                Priority = normalized.Priority,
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

            existing.Title = normalized.Title;
            existing.Description = normalized.Description;
            existing.DueDate = normalized.DueDate?.ToDateTime(TimeOnly.MinValue);
            existing.Priority = normalized.Priority;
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

            existing.IsCompleted = isCompleted;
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
            throw DatabaseErrorTranslator.Translate(ex, "StudyPlannerService.SetTaskCompletionAsync");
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
