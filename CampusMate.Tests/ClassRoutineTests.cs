using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

public sealed class ClassRoutineTests : IDisposable
{
    private readonly string _tempDbPath;
    private readonly ServiceProvider _provider;

    public ClassRoutineTests()
    {
        _tempDbPath = Path.Combine(
            Path.GetTempPath(),
            "CampusMateTests",
            $"routine_{Guid.NewGuid():N}.db");

        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, _tempDbPath);
        _provider = services.BuildServiceProvider();
        _provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync().GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        _provider.Dispose();
        var dir = Path.GetDirectoryName(_tempDbPath);
        if (dir is not null && Directory.Exists(dir))
        {
            foreach (var file in Directory.GetFiles(dir, $"{Path.GetFileName(_tempDbPath)}*"))
            {
                try { File.Delete(file); } catch { /* ignore cleanup races */ }
            }
        }
    }

    [Fact]
    public async Task RoutineService_CrudWeeklyGroupingSortingAndTodaysClasses_WorkWithSqlite()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseService = _provider.GetRequiredService<ICourseService>();
        var routineService = _provider.GetRequiredService<IClassRoutineService>();

        var cse3101 = await courseService.CreateCourseAsync(
            new CourseInput("CSE 3101", "Software Engineering", 3.0, "Dr. Rahman", null), ct);
        var cse3105 = await courseService.CreateCourseAsync(
            new CourseInput("CSE 3105", "Computer Networks", 3.0, "Prof. Karim", null), ct);

        // Add Monday 11:00 BEFORE Monday 09:00 to verify chronological StartTime sorting
        var lateSlot = await routineService.CreateScheduleAsync(new ClassScheduleInput(
            cse3105.Id, DayOfWeek.Monday, new TimeOnly(11, 0), new TimeOnly(12, 30), "Lab 204"), ct);
        var earlySlot = await routineService.CreateScheduleAsync(new ClassScheduleInput(
            cse3101.Id, DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 30), "Room 402"), ct);

        Assert.True(lateSlot.Id > 0);
        Assert.True(earlySlot.Id > 0);

        // Weekly routine includes all 7 days Sat..Fri and sorts Monday classes chronologically
        var monday10am = new DateTime(2026, 11, 30, 10, 0, 0); // Monday 10:00 AM
        var weekly = await routineService.GetWeeklyRoutineAsync(monday10am, ct);
        Assert.Equal(7, weekly.Count);
        Assert.Equal(DayOfWeek.Saturday, weekly[0].Day);
        Assert.Equal(DayOfWeek.Friday, weekly[^1].Day);

        var mondayGroup = weekly.Single(g => g.Day == DayOfWeek.Monday);
        Assert.True(mondayGroup.IsToday);
        Assert.Equal(2, mondayGroup.Classes.Count);
        Assert.Equal("CSE 3101", mondayGroup.Classes[0].CourseCode);
        Assert.Equal("CSE 3105", mondayGroup.Classes[1].CourseCode);

        // Today's classes classify running vs upcoming strictly from clock time
        var todays = await routineService.GetTodaysSchedulesAsync(monday10am, ct);
        Assert.Equal(2, todays.Count);
        Assert.Equal(ScheduleTimeStatus.InProgress, todays[0].TodayStatus); // 09:00-10:30 at 10:00
        Assert.Equal(ScheduleTimeStatus.Upcoming, todays[1].TodayStatus);   // 11:00-12:30 at 10:00

        // When all today's classes have ended (18:00), every slot is Completed
        var mondayEvening = new DateTime(2026, 11, 30, 18, 0, 0);
        var finishedToday = await routineService.GetTodaysSchedulesAsync(mondayEvening, ct);
        Assert.All(finishedToday, slot => Assert.Equal(ScheduleTimeStatus.Completed, slot.TodayStatus));

        // Single schedule retrieval by ID works cleanly
        var fetchedSingle = await routineService.GetScheduleByIdAsync(earlySlot.Id, ct);
        Assert.NotNull(fetchedSingle);
        Assert.Equal("CSE 3101", fetchedSingle.CourseCode);

        // Update schedule room and time cleanly (same ID)
        var updated = await routineService.UpdateScheduleAsync(earlySlot.Id, new ClassScheduleInput(
            cse3101.Id, DayOfWeek.Monday, new TimeOnly(8, 30), new TimeOnly(10, 0), "Room 501"), ct);
        Assert.Equal(earlySlot.Id, updated.Id);
        Assert.Equal("Room 501", updated.Room);

        // Reopen fresh DbContext to prove SQLite persistence across restarts
        var factory = _provider.GetRequiredService<IDbContextFactory<CampusMateDbContext>>();
        await using (var verifyCtx = await factory.CreateDbContextAsync(ct))
        {
            Assert.Equal(2, await verifyCtx.ClassSchedules.CountAsync(ct));
        }

        // Delete schedule removes only the schedule and preserves the parent Course
        Assert.True(await routineService.DeleteScheduleAsync(lateSlot.Id, ct));
        Assert.NotNull(await courseService.GetCourseByIdAsync(cse3105.Id, ct));
        Assert.Single(await routineService.GetAllSchedulesAsync(ct));
    }

    [Fact]
    public async Task RoutineService_ConflictDetectionAndValidation_FollowExactRules()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseService = _provider.GetRequiredService<ICourseService>();
        var routineService = _provider.GetRequiredService<IClassRoutineService>();

        var courseA = await courseService.CreateCourseAsync(
            new CourseInput("CSE 201", "Data Structures", 3.0, null, null), ct);
        var courseB = await courseService.CreateCourseAsync(
            new CourseInput("CSE 202", "Algorithms", 3.0, null, null), ct);

        // Invalid time ranges (EndTime < StartTime and EndTime == StartTime) + over-length room rejected
        await Assert.ThrowsAsync<InputValidationException>(() =>
            routineService.CreateScheduleAsync(new ClassScheduleInput(
                courseA.Id, DayOfWeek.Monday, new TimeOnly(10, 30), new TimeOnly(10, 0), "Room 101"), ct));

        await Assert.ThrowsAsync<InputValidationException>(() =>
            routineService.CreateScheduleAsync(new ClassScheduleInput(
                courseA.Id, DayOfWeek.Monday, new TimeOnly(10, 0), new TimeOnly(10, 0), "Room 101"), ct));

        await Assert.ThrowsAsync<InputValidationException>(() =>
            routineService.CreateScheduleAsync(new ClassScheduleInput(
                courseA.Id, DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0), new string('R', 81)), ct));

        // Nonexistent course rejected cleanly
        await Assert.ThrowsAsync<InputValidationException>(() =>
            routineService.CreateScheduleAsync(new ClassScheduleInput(
                99999, DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0), "Room 101"), ct));

        // Base slot: Monday 09:00-10:30
        var baseSlot = await routineService.CreateScheduleAsync(new ClassScheduleInput(
            courseA.Id, DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 30), "Room 301"), ct);

        // Conflict Example A: Monday 10:00-11:30 overlaps 09:00-10:30 -> BLOCKED
        var conflictEx = await Assert.ThrowsAsync<InputValidationException>(() =>
            routineService.CreateScheduleAsync(new ClassScheduleInput(
                courseB.Id, DayOfWeek.Monday, new TimeOnly(10, 0), new TimeOnly(11, 30), "Room 302"), ct));
        Assert.Contains("Conflict", conflictEx.UserMessage, StringComparison.OrdinalIgnoreCase);

        // Conflict Example B: Back-to-back Monday 10:30-12:00 does NOT overlap -> ALLOWED
        var backToBack = await routineService.CreateScheduleAsync(new ClassScheduleInput(
            courseB.Id, DayOfWeek.Monday, new TimeOnly(10, 30), new TimeOnly(12, 0), "Room 302"), ct);
        Assert.True(backToBack.Id > 0);

        // Conflict Example C: Tuesday 09:00-10:30 on different weekday does NOT overlap -> ALLOWED
        var tuesdaySlot = await routineService.CreateScheduleAsync(new ClassScheduleInput(
            courseB.Id, DayOfWeek.Tuesday, new TimeOnly(9, 0), new TimeOnly(10, 30), "Room 302"), ct);
        Assert.True(tuesdaySlot.Id > 0);

        // Editing an existing record excludes ITSELF from conflict detection (09:00-10:15 stays valid)
        var selfUpdated = await routineService.UpdateScheduleAsync(baseSlot.Id, new ClassScheduleInput(
            courseA.Id, DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 15), "Room 305"), ct);
        Assert.Equal("Room 305", selfUpdated.Room);
    }

    [Fact]
    public async Task RoutineViewModel_ValidatesPreservesInputsAndDeletesWithConfirmation()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseService = _provider.GetRequiredService<ICourseService>();
        await courseService.CreateCourseAsync(new CourseInput("PHY 101", "Physics", 3.0, null, null), ct);

        var vm = _provider.GetRequiredService<RoutineViewModel>();
        await vm.InitializationTask;

        Assert.True(vm.ShowEmptyRoutineState);

        vm.BeginAddSchedule();
        vm.StartTimeInput = new TimeSpan(14, 0, 0);
        vm.EndTimeInput = new TimeSpan(13, 0, 0); // invalid order
        vm.RoomInput = "Science 102";

        Assert.False(await vm.SaveScheduleAsync(ct));
        Assert.NotNull(vm.EndTimeError);
        Assert.Equal("Science 102", vm.RoomInput); // entered data preserved

        vm.EndTimeInput = new TimeSpan(15, 30, 0);
        Assert.True(await vm.SaveScheduleAsync(ct));
        Assert.Equal(1, vm.TotalWeeklyCount);

        var addedItem = vm.WeeklyGroups.SelectMany(g => g.Classes).Single();
        vm.RequestDeleteSchedule(addedItem);
        Assert.True(vm.IsDeleteConfirmVisible);
        Assert.True(await vm.ConfirmDeleteAsync(ct));
        Assert.Equal(0, vm.TotalWeeklyCount);
    }

    [Fact]
    public void AcademicValidators_NormalizesSubMinuteTimes_AndRejectsSubMinuteSameMinuteEnd()
    {
        var normalized = AcademicValidators.NormalizeClassSchedule(new ClassScheduleInput(
            CourseId: 1,
            DayOfWeek: DayOfWeek.Monday,
            StartTime: new TimeOnly(9, 15, 22),
            EndTime: new TimeOnly(10, 45, 59),
            Room: "Room 101"));
        Assert.Equal(new TimeOnly(9, 15), normalized.StartTime);
        Assert.Equal(new TimeOnly(10, 45), normalized.EndTime);

        // 09:00:00 -> 09:00:45 collapses to same minute after minute normalization -> rejected cleanly
        var errors = AcademicValidators.ValidateClassSchedule(new ClassScheduleInput(
            CourseId: 1,
            DayOfWeek: DayOfWeek.Monday,
            StartTime: new TimeOnly(9, 0, 0),
            EndTime: new TimeOnly(9, 0, 45),
            Room: "Room 101"));

        Assert.True(errors.ContainsKey(nameof(ClassSchedule.EndTime)));
    }
}
