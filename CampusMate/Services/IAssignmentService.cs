using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Manages course assignment CRUD, search/filtering/sorting, deadline tracking,
/// and live assignment summary aggregation backed by SQLite.
/// </summary>
public interface IAssignmentService
{
    Task<IReadOnlyList<AssignmentListItem>> GetAssignmentsAsync(
        string? searchText = null,
        AssignmentFilterOption statusFilter = AssignmentFilterOption.All,
        TaskPriority? priorityFilter = null,
        int? courseId = null,
        AssignmentSortOption sortBy = AssignmentSortOption.DueDate,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default);

    Task<AssignmentListItem?> GetAssignmentByIdAsync(
        int id,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default);

    Task<(AssignmentSummaryMetrics Summary, IReadOnlyList<AssignmentListItem> AllItems)> GetAssignmentOverviewAsync(
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default);

    Task<Assignment> CreateAssignmentAsync(
        AssignmentInput input,
        CancellationToken cancellationToken = default);

    Task<Assignment> UpdateAssignmentAsync(
        int id,
        AssignmentInput input,
        CancellationToken cancellationToken = default);

    Task<Assignment> UpdateAssignmentStatusAsync(
        int id,
        AssignmentStatus status,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAssignmentAsync(
        int id,
        CancellationToken cancellationToken = default);
}
