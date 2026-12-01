using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Manages weekly class schedule CRUD, weekday grouping, today's schedule resolution,
/// and time-overlap conflict detection backed by SQLite.
/// </summary>
public interface IClassRoutineService
{
    Task<IReadOnlyList<ClassScheduleItem>> GetAllSchedulesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WeekdayScheduleGroup>> GetWeeklyRoutineAsync(
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ClassScheduleItem>> GetTodaysSchedulesAsync(
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default);

    Task<ClassScheduleItem?> GetScheduleByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ClassScheduleItem>> FindConflictsAsync(
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        int? excludeScheduleId = null,
        CancellationToken cancellationToken = default);

    Task<ClassSchedule> CreateScheduleAsync(ClassScheduleInput input, CancellationToken cancellationToken = default);

    Task<ClassSchedule> UpdateScheduleAsync(int id, ClassScheduleInput input, CancellationToken cancellationToken = default);

    Task<bool> DeleteScheduleAsync(int id, CancellationToken cancellationToken = default);
}
