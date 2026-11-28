using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Manages attendance logging, duplicate course+date protection, editing, deletion,
/// filtered history queries, and weighted attendance summaries backed by SQLite.
/// </summary>
public interface IAttendanceService
{
    Task<Attendance?> GetAttendanceForCourseAndDateAsync(
        int courseId,
        DateOnly classDate,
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

    Task<(IReadOnlyList<CourseAttendanceSummary> Courses, OverallAttendanceSummary Overall)> GetAttendanceSummariesAsync(
        CancellationToken cancellationToken = default);

    Task<Attendance> CreateAttendanceAsync(AttendanceInput input, CancellationToken cancellationToken = default);

    Task<Attendance> UpdateAttendanceAsync(int id, AttendanceInput input, CancellationToken cancellationToken = default);

    Task<bool> DeleteAttendanceAsync(int id, CancellationToken cancellationToken = default);
}