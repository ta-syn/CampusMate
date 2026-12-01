using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Manages personal StudyTask CRUD, Course/Assignment/Exam links, recurring study habits,
/// study minute tracking, daily/weekly date planning, and zero-safe progress metrics backed by SQLite.
/// </summary>
public interface IStudyPlannerService
{
    Task<IReadOnlyList<StudyTaskListItem>> GetTasksAsync(
        string? searchText = null,
        StudyTaskFilterOption statusFilter = StudyTaskFilterOption.All,
        TaskPriority? priorityFilter = null,
        StudyTaskSortOption sortBy = StudyTaskSortOption.DueDate,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default) =>
        GetTasksAsync(searchText, statusFilter, priorityFilter, courseFilter: null, recurrenceFilter: null, sortBy, currentDateTime, cancellationToken);

    Task<IReadOnlyList<StudyTaskListItem>> GetTasksAsync(
        string? searchText,
        StudyTaskFilterOption statusFilter,
        TaskPriority? priorityFilter,
        int? courseFilter,
        StudyRecurrenceRule? recurrenceFilter,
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

    Task<StudyTask> LogStudyMinutesAsync(
        int id,
        int minutesToAdd,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteTaskAsync(
        int id,
        CancellationToken cancellationToken = default);
}
