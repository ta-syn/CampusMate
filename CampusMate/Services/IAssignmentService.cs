using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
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

    async Task<PagedResult<AssignmentListItem>> GetAssignmentsPageAsync(
        int pageNumber,
        int pageSize = 25,
        string? searchText = null,
        AssignmentFilterOption statusFilter = AssignmentFilterOption.All,
        TaskPriority? priorityFilter = null,
        int? courseId = null,
        AssignmentSortOption sortBy = AssignmentSortOption.DueDate,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default)
    {
        var all = await GetAssignmentsAsync(searchText, statusFilter, priorityFilter, courseId, sortBy, currentDateTime, cancellationToken);
        return all.SlicePaged(pageNumber, pageSize);
    }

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
