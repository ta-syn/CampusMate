using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Manages personal StudyTask CRUD, daily/weekly date planning, overdue calculation,
/// completion state transitions, and zero-safe progress metrics backed by SQLite.
/// </summary>
public interface IStudyPlannerService
{
    Task<IReadOnlyList<StudyTaskListItem>> GetTasksAsync(
        string? searchText = null,
        StudyTaskFilterOption statusFilter = StudyTaskFilterOption.All,
        TaskPriority? priorityFilter = null,
        StudyTaskSortOption sortBy = StudyTaskSortOption.DueDate,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default);

    Task<StudyTaskListItem?> GetTaskByIdAsync(
        int id,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default);

    Task<(StudyPlannerSummaryMetrics Summary, IReadOnlyList<StudyTaskListItem> AllTasks)> GetPlannerOverviewAsync(
        DateOnly? weekStartMonday = null,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default);

    Task<StudyTask> CreateTaskAsync(
        StudyTaskInput input,
        CancellationToken cancellationToken = default);

    Task<StudyTask> UpdateTaskAsync(
        int id,
        StudyTaskInput input,
        CancellationToken cancellationToken = default);

    Task<StudyTask> SetTaskCompletionAsync(
        int id,
        bool isCompleted,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteTaskAsync(
        int id,
        CancellationToken cancellationToken = default);
}
