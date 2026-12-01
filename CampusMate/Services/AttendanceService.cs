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
/// Entity Framework Core SQLite implementation of <see cref="IAttendanceService"/> enforcing
/// multi-session duplicate prevention, SQL GROUP BY summaries, skip/recovery margins, and quick-marking.
/// </summary>
public sealed class AttendanceService : IAttendanceService
{
    private readonly IDbContextFactory<CampusMateDbContext> _contextFactory;
    private readonly ISemesterService? _semesterService;
    private readonly IAppPreferencesService? _preferencesService;

    public AttendanceService(
        IDbContextFactory<CampusMateDbContext> contextFactory,
        ISemesterService? semesterService = null,
        IAppPreferencesService? preferencesService = null)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        _contextFactory = contextFactory;
        _semesterService = semesterService;
        _preferencesService = preferencesService;
    }

    public Task<Attendance?> GetAttendanceForCourseAndDateAsync(
        int courseId,
        DateOnly classDate,
        CancellationToken cancellationToken = default) =>
        GetAttendanceForCourseAndDateAsync(courseId, classDate, AttendanceSessionType.Regular, cancellationToken);

    public async Task<Attendance?> GetAttendanceForCourseAndDateAsync(
        int courseId,
        DateOnly classDate,
        AttendanceSessionType sessionType,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            return await context.Attendances
                .AsNoTracking()
                .Include(a => a.Course)
                .FirstOrDefaultAsync(
                    a => a.CourseId == courseId && a.ClassDate == classDate && a.SessionType == sessionType,
                    cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "AttendanceService.GetAttendanceForCourseAndDateAsync");
        }
    }

    public async Task<AttendanceHistoryItem?> GetAttendanceByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var entity = await context.Attendances
                .AsNoTracking()
                .Include(a => a.Course)
                .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

            return entity is null ? null : new AttendanceHistoryItem(entity);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "AttendanceService.GetAttendanceByIdAsync");
        }
    }

    public async Task<IReadOnlyList<AttendanceHistoryItem>> GetAttendanceHistoryAsync(
        int? courseId = null,
        AttendanceStatusFilter statusFilter = AttendanceStatusFilter.All,
        DateOnly? dateFilter = null,
        string? searchText = null,
        bool sortAscending = false,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var query = BuildFilteredAttendanceHistoryQuery(context, courseId, statusFilter, dateFilter, searchText, sortAscending);
            var rows = await query.ToListAsync(cancellationToken);
            return rows.Select(a => new AttendanceHistoryItem(a)).ToList();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "AttendanceService.GetAttendanceHistoryAsync");
        }
    }

    public async Task<(IReadOnlyList<AttendanceHistoryItem> Items, bool HasMore)> GetAttendanceHistoryPagedAsync(
        int limit,
        int? courseId = null,
        AttendanceStatusFilter statusFilter = AttendanceStatusFilter.All,
        DateOnly? dateFilter = null,
        string? searchText = null,
        bool sortAscending = false,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var clampedLimit = Math.Clamp(limit, 1, 2000);
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var query = BuildFilteredAttendanceHistoryQuery(context, courseId, statusFilter, dateFilter, searchText, sortAscending);
            var rows = await query.Take(clampedLimit + 1).ToListAsync(cancellationToken);
            var hasMore = rows.Count > clampedLimit;
            var items = rows.Take(clampedLimit).Select(a => new AttendanceHistoryItem(a)).ToList();
            return (items, hasMore);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "AttendanceService.GetAttendanceHistoryPagedAsync");
        }
    }

    public Task<PagedResult<AttendanceHistoryItem>> GetAttendanceHistoryPageAsync(
        int pageNumber,
        int pageSize = 30,
        int? courseId = null,
        AttendanceStatusFilter statusFilter = AttendanceStatusFilter.All,
        DateOnly? dateFilter = null,
        string? searchText = null,
        bool sortAscending = false,
        CancellationToken cancellationToken = default) =>
        DatabaseErrorTranslator.ExecuteAsync("AttendanceService.GetAttendanceHistoryPageAsync", async () =>
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
            var query = BuildFilteredAttendanceHistoryQuery(context, courseId, statusFilter, dateFilter, searchText, sortAscending);
            return await query.ExecutePagedAsync(pageNumber, pageSize, a => new AttendanceHistoryItem(a), cancellationToken).ConfigureAwait(false);
        });

    private IQueryable<Attendance> BuildFilteredAttendanceHistoryQuery(
        CampusMateDbContext context,
        int? courseId,
        AttendanceStatusFilter statusFilter,
        DateOnly? dateFilter,
        string? searchText,
        bool sortAscending)
    {
        IQueryable<Attendance> query = context.Attendances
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

        query = statusFilter switch
        {
            AttendanceStatusFilter.Present => query.Where(a => a.Status == AttendanceStatus.Present),
            AttendanceStatusFilter.Absent => query.Where(a => a.Status == AttendanceStatus.Absent),
            AttendanceStatusFilter.Late => query.Where(a => a.Status == AttendanceStatus.Late),
            AttendanceStatusFilter.Excused => query.Where(a => a.Status == AttendanceStatus.Excused),
            _ => query
        };

        if (dateFilter.HasValue)
        {
            query = query.Where(a => a.ClassDate == dateFilter.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var pattern = AcademicValidators.BuildContainsLikePattern(searchText);
            query = query.Where(a =>
                (a.Course != null && EF.Functions.Like(a.Course.CourseCode, pattern, AcademicValidators.LikeEscapeCharacter)) ||
                (a.Course != null && EF.Functions.Like(a.Course.CourseName, pattern, AcademicValidators.LikeEscapeCharacter)) ||
                (a.Remarks != null && EF.Functions.Like(a.Remarks, pattern, AcademicValidators.LikeEscapeCharacter)));
        }

        return sortAscending
            ? query.OrderBy(a => a.ClassDate).ThenBy(a => a.Id)
            : query.OrderByDescending(a => a.ClassDate).ThenByDescending(a => a.Id);
    }

    public async Task<(IReadOnlyList<CourseAttendanceSummary> Courses, OverallAttendanceSummary Overall)> GetAttendanceSummariesAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var globalTarget = _preferencesService?.LoadTargetAttendancePercent() ?? 75.0;
            var lateWeight = _preferencesService?.LoadLateAttendanceWeight() ?? 0.0;
            var activeSemesterId = _semesterService?.ActiveWorkspaceSemesterId;

            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            IQueryable<Course> coursesQuery = context.Courses.AsNoTracking();
            if (activeSemesterId.HasValue)
            {
                coursesQuery = coursesQuery.Where(c => c.SemesterId == activeSemesterId.Value);
            }

            var courses = await coursesQuery
                .OrderBy(c => c.CourseCode)
                .ToListAsync(cancellationToken);

            var courseIds = courses.Select(c => c.Id).ToHashSet();

            var countsByCourse = await context.Attendances
                .AsNoTracking()
                .Where(a => !activeSemesterId.HasValue || courseIds.Contains(a.CourseId))
                .GroupBy(a => a.CourseId)
                .Select(g => new
                {
                    CourseId = g.Key,
                    PresentCount = g.Count(a => a.Status == AttendanceStatus.Present),
                    AbsentCount = g.Count(a => a.Status == AttendanceStatus.Absent),
                    LateCount = g.Count(a => a.Status == AttendanceStatus.Late),
                    ExcusedCount = g.Count(a => a.Status == AttendanceStatus.Excused)
                })
                .ToDictionaryAsync(x => x.CourseId, cancellationToken);

            var courseSummaries = new List<CourseAttendanceSummary>(courses.Count);
            foreach (var course in courses)
            {
                countsByCourse.TryGetValue(course.Id, out var counts);
                courseSummaries.Add(AttendanceCalculator.CalculateCourseSummaryFromCounts(
                    course,
                    counts?.PresentCount ?? 0,
                    counts?.AbsentCount ?? 0,
                    counts?.LateCount ?? 0,
                    counts?.ExcusedCount ?? 0,
                    globalTarget,
                    lateWeight));
            }

            var overall = AttendanceCalculator.CalculateOverallSummary(courseSummaries, globalTarget, lateWeight);
            return (courseSummaries, overall);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "AttendanceService.GetAttendanceSummariesAsync");
        }
    }

    public async Task<IReadOnlyList<QuickMarkScheduleItem>> GetTodaysQuickMarkItemsAsync(
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var now = currentDateTime ?? DateTime.Now;
            var todayDate = DateOnly.FromDateTime(now);
            var todayDay = now.DayOfWeek;
            var activeSemesterId = _semesterService?.ActiveWorkspaceSemesterId;

            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            IQueryable<ClassSchedule> scheduleQuery = context.ClassSchedules
                .AsNoTracking()
                .Include(cs => cs.Course)
                .Where(cs => cs.DayOfWeek == todayDay);

            if (activeSemesterId.HasValue)
            {
                scheduleQuery = scheduleQuery.Where(cs => cs.Course.SemesterId == activeSemesterId.Value);
            }

            var todaysSchedules = await scheduleQuery
                .OrderBy(cs => cs.StartTime)
                .ThenBy(cs => cs.EndTime)
                .ToListAsync(cancellationToken);

            if (todaysSchedules.Count == 0)
            {
                return [];
            }

            var todaysRecords = await context.Attendances
                .AsNoTracking()
                .Where(a => a.ClassDate == todayDate)
                .ToListAsync(cancellationToken);

            // Detect courses with multiple classes scheduled today so 1st maps to Lecture and 2nd to Lab cleanly.
            var countByCourse = todaysSchedules
                .GroupBy(cs => cs.CourseId)
                .ToDictionary(g => g.Key, g => g.Count());
            var seenIndexByCourse = new Dictionary<int, int>();

            var items = new List<QuickMarkScheduleItem>(todaysSchedules.Count);
            foreach (var schedule in todaysSchedules)
            {
                var occurrenceIndex = seenIndexByCourse.GetValueOrDefault(schedule.CourseId, 0);
                seenIndexByCourse[schedule.CourseId] = occurrenceIndex + 1;

                var suggestedSession = countByCourse[schedule.CourseId] == 1
                    ? AttendanceSessionType.Regular
                    : occurrenceIndex switch
                    {
                        0 => AttendanceSessionType.Lecture,
                        1 => AttendanceSessionType.Lab,
                        _ => AttendanceSessionType.Extra
                    };

                var existing = todaysRecords.FirstOrDefault(a =>
                    a.CourseId == schedule.CourseId && a.SessionType == suggestedSession);

                items.Add(new QuickMarkScheduleItem(
                    CourseId: schedule.CourseId,
                    CourseCode: schedule.Course?.CourseCode ?? $"Course #{schedule.CourseId}",
                    CourseName: schedule.Course?.CourseName ?? "Unknown Course",
                    TimeRangeDisplay: $"{ClassScheduleItem.FormatTime(schedule.StartTime)} – {ClassScheduleItem.FormatTime(schedule.EndTime)}",
                    Room: schedule.Room,
                    SuggestedSessionType: suggestedSession,
                    LoggedStatus: existing?.Status));
            }

            return items;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "AttendanceService.GetTodaysQuickMarkItemsAsync");
        }
    }

    public async Task<Attendance> QuickMarkAttendanceAsync(
        int courseId,
        DateOnly classDate,
        AttendanceStatus status,
        AttendanceSessionType sessionType = AttendanceSessionType.Regular,
        string? remarks = null,
        CancellationToken cancellationToken = default)
    {
        var input = new AttendanceInput(courseId, classDate, status, remarks, sessionType);
        var errors = AcademicValidators.ValidateAttendance(input);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var normalized = AcademicValidators.NormalizeAttendance(input);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            var courseExists = await context.Courses.AnyAsync(c => c.Id == normalized.CourseId, cancellationToken);
            if (!courseExists)
            {
                throw new InputValidationException("The selected course does not exist.");
            }

            var existing = await context.Attendances.FirstOrDefaultAsync(
                a => a.CourseId == normalized.CourseId &&
                     a.ClassDate == normalized.ClassDate &&
                     a.SessionType == normalized.SessionType,
                cancellationToken);

            if (existing is not null)
            {
                existing.Status = normalized.Status;
                if (!string.IsNullOrWhiteSpace(normalized.Remarks))
                {
                    existing.Remarks = normalized.Remarks;
                }

                await context.SaveChangesAsync(cancellationToken);
                return existing;
            }

            var created = new Attendance
            {
                CourseId = normalized.CourseId,
                ClassDate = normalized.ClassDate,
                SessionType = normalized.SessionType,
                Status = normalized.Status,
                Remarks = normalized.Remarks,
                CreatedAt = DateTime.UtcNow
            };

            context.Attendances.Add(created);
            await context.SaveChangesAsync(cancellationToken);
            return created;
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
            throw DatabaseErrorTranslator.Translate(ex, "AttendanceService.QuickMarkAttendanceAsync");
        }
    }

    public async Task<Attendance> CreateAttendanceAsync(
        AttendanceInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = AcademicValidators.ValidateAttendance(input);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var normalized = AcademicValidators.NormalizeAttendance(input);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            var courseExists = await context.Courses.AnyAsync(c => c.Id == normalized.CourseId, cancellationToken);
            if (!courseExists)
            {
                throw new InputValidationException(
                    "The selected course does not exist. Please add or select a valid course.",
                    new Dictionary<string, string>(StringComparer.Ordinal)
                    {
                        [nameof(Attendance.CourseId)] = "Selected course was not found in the database."
                    });
            }

            var duplicateExists = await context.Attendances.AnyAsync(
                a => a.CourseId == normalized.CourseId &&
                     a.ClassDate == normalized.ClassDate &&
                     a.SessionType == normalized.SessionType,
                cancellationToken);

            if (duplicateExists)
            {
                throw new DatabaseOperationException(
                    DatabaseErrorKind.DuplicateRecord,
                    $"Attendance ({normalized.SessionType}) for {normalized.ClassDate:MMM d, yyyy} has already been recorded for this course.",
                    $"Duplicate Attendance prevented on CourseId={normalized.CourseId}, ClassDate={normalized.ClassDate:yyyy-MM-dd}, Session={normalized.SessionType}.");
            }

            var entity = new Attendance
            {
                CourseId = normalized.CourseId,
                ClassDate = normalized.ClassDate,
                SessionType = normalized.SessionType,
                Status = normalized.Status,
                Remarks = normalized.Remarks,
                CreatedAt = DateTime.UtcNow
            };

            context.Attendances.Add(entity);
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
            throw DatabaseErrorTranslator.Translate(ex, "AttendanceService.CreateAttendanceAsync");
        }
    }

    public async Task<Attendance> UpdateAttendanceAsync(
        int id,
        AttendanceInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = AcademicValidators.ValidateAttendance(input);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var normalized = AcademicValidators.NormalizeAttendance(input);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            var existing = await context.Attendances.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
            if (existing is null)
            {
                throw new InputValidationException("The selected attendance entry could not be found. It may have been deleted.");
            }

            var courseExists = await context.Courses.AnyAsync(c => c.Id == normalized.CourseId, cancellationToken);
            if (!courseExists)
            {
                throw new InputValidationException(
                    "The selected course does not exist.",
                    new Dictionary<string, string>(StringComparer.Ordinal)
                    {
                        [nameof(Attendance.CourseId)] = "Selected course was not found in the database."
                    });
            }

            var duplicateExists = await context.Attendances.AnyAsync(
                a => a.Id != id &&
                     a.CourseId == normalized.CourseId &&
                     a.ClassDate == normalized.ClassDate &&
                     a.SessionType == normalized.SessionType,
                cancellationToken);

            if (duplicateExists)
            {
                throw new DatabaseOperationException(
                    DatabaseErrorKind.DuplicateRecord,
                    $"Another {normalized.SessionType} attendance entry already exists for {normalized.ClassDate:MMM d, yyyy} in this course.",
                    $"Duplicate Attendance conflict on Id={id}, CourseId={normalized.CourseId}, ClassDate={normalized.ClassDate:yyyy-MM-dd}, Session={normalized.SessionType}.");
            }

            existing.CourseId = normalized.CourseId;
            existing.ClassDate = normalized.ClassDate;
            existing.SessionType = normalized.SessionType;
            existing.Status = normalized.Status;
            existing.Remarks = normalized.Remarks;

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
            throw DatabaseErrorTranslator.Translate(ex, "AttendanceService.UpdateAttendanceAsync");
        }
    }

    public async Task<bool> DeleteAttendanceAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var existing = await context.Attendances.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
            if (existing is null)
            {
                return false;
            }

            await SyncTombstoneHelper.RecordDeletionAsync(context, nameof(Attendance), existing.SyncId, cancellationToken);
            context.Attendances.Remove(existing);
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "AttendanceService.DeleteAttendanceAsync");
        }
    }
}
