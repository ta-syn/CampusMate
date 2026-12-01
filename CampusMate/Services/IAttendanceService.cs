using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Manages attendance logging, multi-session (Lecture/Lab/Tutorial) support, duplicate prevention,
/// configurable target skip/recovery summaries, 1-click daily quick-mark, and history queries.
/// </summary>
public interface IAttendanceService
{
    Task<Attendance?> GetAttendanceForCourseAndDateAsync(
        int courseId,
        DateOnly classDate,
        CancellationToken cancellationToken = default) =>
        GetAttendanceForCourseAndDateAsync(courseId, classDate, AttendanceSessionType.Regular, cancellationToken);

    Task<Attendance?> GetAttendanceForCourseAndDateAsync(
        int courseId,
        DateOnly classDate,
        AttendanceSessionType sessionType,
        CancellationToken cancellationToken = default);

    Task<AttendanceHistoryItem?> GetAttendanceByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceHistoryItem>> GetAttendanceHistoryAsync(
        int? courseId = null,
        AttendanceStatusFilter statusFilter = AttendanceStatusFilter.All,
        DateOnly? dateFilter = null,
        string? searchText = null,
        bool sortAscending = false,
        CancellationToken cancellationToken = default);

    async Task<(IReadOnlyList<AttendanceHistoryItem> Items, bool HasMore)> GetAttendanceHistoryPagedAsync(
        int limit,
        int? courseId = null,
        AttendanceStatusFilter statusFilter = AttendanceStatusFilter.All,
        DateOnly? dateFilter = null,
        string? searchText = null,
        bool sortAscending = false,
        CancellationToken cancellationToken = default)
    {
        var all = await GetAttendanceHistoryAsync(
            courseId,
            statusFilter,
            dateFilter,
            searchText,
            sortAscending,
            cancellationToken);
        var clamped = Math.Max(1, limit);
        var hasMore = all.Count > clamped;
        return (hasMore ? all.Take(clamped).ToList() : all, hasMore);
    }

    async Task<PagedResult<AttendanceHistoryItem>> GetAttendanceHistoryPageAsync(
        int pageNumber,
        int pageSize = 30,
        int? courseId = null,
        AttendanceStatusFilter statusFilter = AttendanceStatusFilter.All,
        DateOnly? dateFilter = null,
        string? searchText = null,
        bool sortAscending = false,
        CancellationToken cancellationToken = default)
    {
        var all = await GetAttendanceHistoryAsync(courseId, statusFilter, dateFilter, searchText, sortAscending, cancellationToken);
        return all.SlicePaged(pageNumber, pageSize);
    }

    Task<(IReadOnlyList<CourseAttendanceSummary> Courses, OverallAttendanceSummary Overall)> GetAttendanceSummariesAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<QuickMarkScheduleItem>> GetTodaysQuickMarkItemsAsync(
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default);

    Task<Attendance> QuickMarkAttendanceAsync(
        int courseId,
        DateOnly classDate,
        AttendanceStatus status,
        AttendanceSessionType sessionType = AttendanceSessionType.Regular,
        string? remarks = null,
        CancellationToken cancellationToken = default);

    Task<Attendance> CreateAttendanceAsync(AttendanceInput input, CancellationToken cancellationToken = default);

    Task<Attendance> UpdateAttendanceAsync(int id, AttendanceInput input, CancellationToken cancellationToken = default);

    Task<bool> DeleteAttendanceAsync(int id, CancellationToken cancellationToken = default);
}
