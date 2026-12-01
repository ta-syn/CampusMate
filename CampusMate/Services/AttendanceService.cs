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
/// Entity Framework Core SQLite implementation of <see cref="IAttendanceService"/>
/// enforcing duplicate course+date prevention, filtered history queries, and weighted attendance math.
/// </summary>
public sealed class AttendanceService : IAttendanceService
{
    private readonly IDbContextFactory<CampusMateDbContext> _contextFactory;

    public AttendanceService(IDbContextFactory<CampusMateDbContext> contextFactory)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        _contextFactory = contextFactory;
    }

    public async Task<Attendance?> GetAttendanceForCourseAndDateAsync(
        int courseId,
        DateOnly classDate,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            return await context.Attendances
                .AsNoTracking()
                .Include(a => a.Course)
                .FirstOrDefaultAsync(a => a.CourseId == courseId && a.ClassDate == classDate, cancellationToken);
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

            IQueryable<Attendance> query = context.Attendances
                .AsNoTracking()
                .Include(a => a.Course);

            if (courseId.HasValue && courseId.Value > 0)
            {
                query = query.Where(a => a.CourseId == courseId.Value);
            }

            query = statusFilter switch
            {
                AttendanceStatusFilter.Present => query.Where(a => a.Status == AttendanceStatus.Present),
                AttendanceStatusFilter.Absent => query.Where(a => a.Status == AttendanceStatus.Absent),
                AttendanceStatusFilter.Late => query.Where(a => a.Status == AttendanceStatus.Late),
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

            query = sortAscending
                ? query.OrderBy(a => a.ClassDate).ThenBy(a => a.Id)
                : query.OrderByDescending(a => a.ClassDate).ThenByDescending(a => a.Id);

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

    public async Task<(IReadOnlyList<CourseAttendanceSummary> Courses, OverallAttendanceSummary Overall)> GetAttendanceSummariesAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            var courses = await context.Courses
                .AsNoTracking()
                .OrderBy(c => c.CourseCode)
                .ToListAsync(cancellationToken);

            var countsByCourse = await context.Attendances
                .AsNoTracking()
                .GroupBy(a => a.CourseId)
                .Select(g => new
                {
                    CourseId = g.Key,
                    PresentCount = g.Count(a => a.Status == AttendanceStatus.Present),
                    AbsentCount = g.Count(a => a.Status == AttendanceStatus.Absent),
                    LateCount = g.Count(a => a.Status == AttendanceStatus.Late)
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
                    counts?.LateCount ?? 0));
            }

            var overall = AttendanceCalculator.CalculateOverallSummary(courseSummaries);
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
                a => a.CourseId == normalized.CourseId && a.ClassDate == normalized.ClassDate,
                cancellationToken);

            if (duplicateExists)
            {
                throw new DatabaseOperationException(
                    DatabaseErrorKind.DuplicateRecord,
                    $"Attendance for {normalized.ClassDate:MMM d, yyyy} has already been recorded for this course. Load or edit the existing entry instead.",
                    $"Duplicate Attendance prevented on CourseId={normalized.CourseId}, ClassDate={normalized.ClassDate:yyyy-MM-dd}.");
            }

            var entity = new Attendance
            {
                CourseId = normalized.CourseId,
                ClassDate = normalized.ClassDate,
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
                a => a.Id != id && a.CourseId == normalized.CourseId && a.ClassDate == normalized.ClassDate,
                cancellationToken);

            if (duplicateExists)
            {
                throw new DatabaseOperationException(
                    DatabaseErrorKind.DuplicateRecord,
                    $"Another attendance entry already exists for {normalized.ClassDate:MMM d, yyyy} in this course.",
                    $"Duplicate Attendance conflict on Id={id}, CourseId={normalized.CourseId}, ClassDate={normalized.ClassDate:yyyy-MM-dd}.");
            }

            existing.CourseId = normalized.CourseId;
            existing.ClassDate = normalized.ClassDate;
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