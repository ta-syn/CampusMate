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
/// Entity Framework Core SQLite implementation of <see cref="IClassRoutineService"/>
/// providing weekly grouping, today resolution, conflict detection, and safe CRUD.
/// </summary>
public sealed class ClassRoutineService : IClassRoutineService
{
    private readonly IDbContextFactory<CampusMateDbContext> _contextFactory;
    private readonly ISemesterService? _semesterService;

    public ClassRoutineService(
        IDbContextFactory<CampusMateDbContext> contextFactory,
        ISemesterService? semesterService = null)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        _contextFactory = contextFactory;
        _semesterService = semesterService;
    }

    public async Task<IReadOnlyList<ClassScheduleItem>> GetAllSchedulesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            IQueryable<ClassSchedule> query = context.ClassSchedules
                .AsNoTracking()
                .Include(cs => cs.Course);
            if (_semesterService?.ActiveWorkspaceSemesterId is { } activeSemId)
            {
                query = query.Where(cs => cs.Course.SemesterId == activeSemId);
            }

            var schedules = await query.ToListAsync(cancellationToken);

            var weekIndex = BuildWeekIndexLookup();
            return schedules
                .OrderBy(cs => weekIndex[cs.DayOfWeek])
                .ThenBy(cs => cs.StartTime)
                .ThenBy(cs => cs.Course?.CourseCode)
                .Select(cs => new ClassScheduleItem(cs))
                .ToList();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "ClassRoutineService.GetAllSchedulesAsync");
        }
    }

    public async Task<IReadOnlyList<WeekdayScheduleGroup>> GetWeeklyRoutineAsync(
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var now = currentDateTime ?? DateTime.Now;
            var today = now.DayOfWeek;
            var nowTime = TimeOnly.FromDateTime(now);

            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            IQueryable<ClassSchedule> query = context.ClassSchedules
                .AsNoTracking()
                .Include(cs => cs.Course);
            if (_semesterService?.ActiveWorkspaceSemesterId is { } activeSemId)
            {
                query = query.Where(cs => cs.Course.SemesterId == activeSemId);
            }

            var schedules = await query.ToListAsync(cancellationToken);

            var byDay = schedules
                .GroupBy(cs => cs.DayOfWeek)
                .ToDictionary(g => g.Key, g => g.OrderBy(cs => cs.StartTime).ThenBy(cs => cs.Course?.CourseCode).ToList());

            var groups = new List<WeekdayScheduleGroup>(AttendanceCalculator.UniversityWeekOrder.Count);
            foreach (var day in AttendanceCalculator.UniversityWeekOrder)
            {
                var isToday = day == today;
                var items = byDay.TryGetValue(day, out var dayList)
                    ? dayList.Select(cs => new ClassScheduleItem(
                        cs,
                        isToday ? AttendanceCalculator.ClassifyTodayStatus(cs.StartTime, cs.EndTime, nowTime) : null))
                        .ToList()
                    : [];

                groups.Add(new WeekdayScheduleGroup(
                    Day: day,
                    DayTitle: day.ToString(),
                    IsToday: isToday,
                    Classes: items));
            }

            return groups;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "ClassRoutineService.GetWeeklyRoutineAsync");
        }
    }

    public async Task<IReadOnlyList<ClassScheduleItem>> GetTodaysSchedulesAsync(
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var now = currentDateTime ?? DateTime.Now;
            var today = now.DayOfWeek;
            var nowTime = TimeOnly.FromDateTime(now);

            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            IQueryable<ClassSchedule> query = context.ClassSchedules
                .AsNoTracking()
                .Include(cs => cs.Course)
                .Where(cs => cs.DayOfWeek == today);
            if (_semesterService?.ActiveWorkspaceSemesterId is { } activeSemId)
            {
                query = query.Where(cs => cs.Course.SemesterId == activeSemId);
            }

            var todays = await query.ToListAsync(cancellationToken);

            return todays
                .OrderBy(cs => cs.StartTime)
                .ThenBy(cs => cs.EndTime)
                .Select(cs => new ClassScheduleItem(
                    cs,
                    AttendanceCalculator.ClassifyTodayStatus(cs.StartTime, cs.EndTime, nowTime)))
                .ToList();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "ClassRoutineService.GetTodaysSchedulesAsync");
        }
    }

    public async Task<ClassScheduleItem?> GetScheduleByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var entity = await context.ClassSchedules
                .AsNoTracking()
                .Include(cs => cs.Course)
                .FirstOrDefaultAsync(cs => cs.Id == id, cancellationToken);

            return entity is null ? null : new ClassScheduleItem(entity);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "ClassRoutineService.GetScheduleByIdAsync");
        }
    }

    public async Task<IReadOnlyList<ClassScheduleItem>> FindConflictsAsync(
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        int? excludeScheduleId = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var sameDay = await context.ClassSchedules
                .AsNoTracking()
                .Include(cs => cs.Course)
                .Where(cs => cs.DayOfWeek == dayOfWeek && (!excludeScheduleId.HasValue || cs.Id != excludeScheduleId.Value))
                .ToListAsync(cancellationToken);

            return sameDay
                .Where(existing => AttendanceCalculator.HasTimeOverlap(startTime, endTime, existing.StartTime, existing.EndTime))
                .OrderBy(existing => existing.StartTime)
                .Select(existing => new ClassScheduleItem(existing))
                .ToList();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "ClassRoutineService.FindConflictsAsync");
        }
    }

    public async Task<ClassSchedule> CreateScheduleAsync(ClassScheduleInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = AcademicValidators.ValidateClassSchedule(input);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var normalized = AcademicValidators.NormalizeClassSchedule(input);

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
                        [nameof(ClassSchedule.CourseId)] = "Selected course was not found in the database."
                    });
            }

            await EnsureNoOverlapAsync(context, normalized, excludeScheduleId: null, cancellationToken);

            var entity = new ClassSchedule
            {
                CourseId = normalized.CourseId,
                DayOfWeek = normalized.DayOfWeek,
                StartTime = normalized.StartTime,
                EndTime = normalized.EndTime,
                Room = normalized.Room,
                SessionKind = normalized.SessionKind,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            context.ClassSchedules.Add(entity);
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
            throw DatabaseErrorTranslator.Translate(ex, "ClassRoutineService.CreateScheduleAsync");
        }
    }

    public async Task<ClassSchedule> UpdateScheduleAsync(int id, ClassScheduleInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = AcademicValidators.ValidateClassSchedule(input);
        if (errors.Count > 0)
        {
            throw InputValidationException.FromErrors(errors);
        }

        var normalized = AcademicValidators.NormalizeClassSchedule(input);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            var existing = await context.ClassSchedules.FirstOrDefaultAsync(cs => cs.Id == id, cancellationToken);
            if (existing is null)
            {
                throw new InputValidationException("The selected class schedule could not be found. It may have been deleted.");
            }

            var courseExists = await context.Courses.AnyAsync(c => c.Id == normalized.CourseId, cancellationToken);
            if (!courseExists)
            {
                throw new InputValidationException(
                    "The selected course does not exist.",
                    new Dictionary<string, string>(StringComparer.Ordinal)
                    {
                        [nameof(ClassSchedule.CourseId)] = "Selected course was not found in the database."
                    });
            }

            await EnsureNoOverlapAsync(context, normalized, excludeScheduleId: id, cancellationToken);

            existing.CourseId = normalized.CourseId;
            existing.DayOfWeek = normalized.DayOfWeek;
            existing.StartTime = normalized.StartTime;
            existing.EndTime = normalized.EndTime;
            existing.Room = normalized.Room;
            existing.SessionKind = normalized.SessionKind;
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
            throw DatabaseErrorTranslator.Translate(ex, "ClassRoutineService.UpdateScheduleAsync");
        }
    }

    public async Task<bool> DeleteScheduleAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            var existing = await context.ClassSchedules.FirstOrDefaultAsync(cs => cs.Id == id, cancellationToken);
            if (existing is null)
            {
                return false;
            }

            await SyncTombstoneHelper.RecordDeletionAsync(context, nameof(ClassSchedule), existing.SyncId, cancellationToken);
            context.ClassSchedules.Remove(existing);
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "ClassRoutineService.DeleteScheduleAsync");
        }
    }

    private static async Task EnsureNoOverlapAsync(
        CampusMateDbContext context,
        ClassScheduleInput input,
        int? excludeScheduleId,
        CancellationToken cancellationToken)
    {
        var sameDaySchedules = await context.ClassSchedules
            .AsNoTracking()
            .Include(cs => cs.Course)
            .Where(cs => cs.DayOfWeek == input.DayOfWeek && (!excludeScheduleId.HasValue || cs.Id != excludeScheduleId.Value))
            .ToListAsync(cancellationToken);

        var overlapping = sameDaySchedules
            .Where(existing => AttendanceCalculator.HasTimeOverlap(
                input.StartTime, input.EndTime, existing.StartTime, existing.EndTime))
            .OrderBy(existing => existing.StartTime)
            .FirstOrDefault();

        if (overlapping is not null)
        {
            var conflictMessage =
                $"Schedule conflict on {input.DayOfWeek}: overlaps with " +
                $"{overlapping.Course?.CourseCode ?? $"Course #{overlapping.CourseId}"} " +
                $"({ClassScheduleItem.FormatTime(overlapping.StartTime)} – {ClassScheduleItem.FormatTime(overlapping.EndTime)}).";

            throw new InputValidationException(
                conflictMessage,
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [nameof(ClassSchedule.EndTime)] = conflictMessage
                });
        }
    }

    private static Dictionary<DayOfWeek, int> BuildWeekIndexLookup()
    {
        var map = new Dictionary<DayOfWeek, int>(7);
        for (var i = 0; i < AttendanceCalculator.UniversityWeekOrder.Count; i++)
        {
            map[AttendanceCalculator.UniversityWeekOrder[i]] = i;
        }

        return map;
    }
}
