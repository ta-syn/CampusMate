using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Manages course exam CRUD, upcoming vs completed separation, calendar countdowns,
/// filtering, sorting, and summary metrics backed by SQLite.
/// </summary>
public interface IExamService
{
    Task<IReadOnlyList<ExamListItem>> GetExamsAsync(
        string? searchText = null,
        ExamStatusFilter statusFilter = ExamStatusFilter.All,
        ExamType? examTypeFilter = null,
        int? courseId = null,
        ExamSortOption sortBy = ExamSortOption.NearestFirst,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default);

    async Task<PagedResult<ExamListItem>> GetExamsPageAsync(
        int pageNumber,
        int pageSize = 25,
        string? searchText = null,
        ExamStatusFilter statusFilter = ExamStatusFilter.All,
        ExamType? examTypeFilter = null,
        int? courseId = null,
        ExamSortOption sortBy = ExamSortOption.NearestFirst,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default)
    {
        var all = await GetExamsAsync(searchText, statusFilter, examTypeFilter, courseId, sortBy, currentDateTime, cancellationToken);
        return all.SlicePaged(pageNumber, pageSize);
    }

    Task<ExamListItem?> GetExamByIdAsync(
        int id,
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default);

    Task<(ExamSummaryMetrics Summary, IReadOnlyList<ExamListItem> AllItems)> GetExamOverviewAsync(
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default);

    Task<Exam> CreateExamAsync(
        ExamInput input,
        CancellationToken cancellationToken = default);

    Task<Exam> UpdateExamAsync(
        int id,
        ExamInput input,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteExamAsync(
        int id,
        CancellationToken cancellationToken = default);
}
