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

public sealed class StudyPlannerTests : IDisposable
{
    private readonly string _tempDbPath;
    private readonly ServiceProvider _provider;

    public StudyPlannerTests()
    {
        _tempDbPath = Path.Combine(
            Path.GetTempPath(),
            "CampusMateTests",
            $"planner_{Guid.NewGuid():N}.db");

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
    public void ProductivityCalculator_MatchesAllCalculationExamplesAndWeekBoundaries()
    {
        // Example A: 7 / 10 -> 70%
        var pctA = ProductivityCalculator.CalculateCompletionPercentage(7, 10);
        Assert.Equal(70.0, pctA);
        Assert.Equal("70%", ProductivityCalculator.FormatPercentage(pctA));

        // Example B: 0 / 0 -> N/A (zero-safe)
        var pctB = ProductivityCalculator.CalculateCompletionPercentage(0, 0);
        Assert.Null(pctB);
        Assert.Equal("N/A", ProductivityCalculator.FormatPercentage(pctB));

        // Example C: 5 / 5 -> 100%
        var pctC = ProductivityCalculator.CalculateCompletionPercentage(5, 5);
        Assert.Equal(100.0, pctC);
        Assert.Equal("100%", ProductivityCalculator.FormatPercentage(pctC));

        // Example D: 2 / 8 -> 25%
        var pctD = ProductivityCalculator.CalculateCompletionPercentage(2, 8);
        Assert.Equal(25.0, pctD);
        Assert.Equal("25%", ProductivityCalculator.FormatPercentage(pctD));

        // Week boundaries: Monday start across Nov/Dec and Dec/Jan transitions
        Assert.Equal(new DateOnly(2026, 11, 30), ProductivityCalculator.GetMondayOfWeek(new DateOnly(2026, 12, 3)));
        Assert.Equal(new DateOnly(2026, 12, 28), ProductivityCalculator.GetMondayOfWeek(new DateOnly(2027, 1, 2)));

        // Overdue vs Completed classification: completed tasks are NEVER Overdue
        var today = new DateOnly(2026, 12, 10);
        var (statusOverdue, _, _) = ProductivityCalculator.ClassifyStudyTaskStatus(today.AddDays(-2), false, today);
        var (statusCompletedPast, _, _) = ProductivityCalculator.ClassifyStudyTaskStatus(today.AddDays(-2), true, today);
        var (statusPendingToday, _, _) = ProductivityCalculator.ClassifyStudyTaskStatus(today, false, today);
        var (statusPendingFuture, _, _) = ProductivityCalculator.ClassifyStudyTaskStatus(today.AddDays(2), false, today);

        Assert.Equal(StudyTaskStatusState.Overdue, statusOverdue);
        Assert.Equal(StudyTaskStatusState.Completed, statusCompletedPast);
        Assert.Equal(StudyTaskStatusState.Pending, statusPendingToday);
        Assert.Equal(StudyTaskStatusState.Pending, statusPendingFuture);
    }

    [Fact]
    public async Task StudyPlannerService_CrudStatusCompletionFiltersSortingAndPersistence_WorkWithSqlite()
    {
        var ct = TestContext.Current.CancellationToken;
        var plannerService = _provider.GetRequiredService<IStudyPlannerService>();

        var simulatedNow = new DateTime(2026, 12, 10, 10, 0, 0);
        var today = DateOnly.FromDateTime(simulatedNow);

        // Validation checks
        await Assert.ThrowsAsync<InputValidationException>(() =>
            plannerService.CreateTaskAsync(new StudyTaskInput("   ", null, today, TaskPriority.Medium, false), ct));
        await Assert.ThrowsAsync<InputValidationException>(() =>
            plannerService.CreateTaskAsync(new StudyTaskInput("Task", null, today, (TaskPriority)99, false), ct));

        // Create tasks: overdue, due today, upcoming, undated, completed past-due
        var tOverdue = await plannerService.CreateTaskAsync(new StudyTaskInput(
            "Revise OSI Layers", "TCP/IP stack", today.AddDays(-1), TaskPriority.High, false), ct);
        await Task.Delay(15, ct);
        var tToday = await plannerService.CreateTaskAsync(new StudyTaskInput(
            "Solve BCNF Practice", "Problems 1–5", today, TaskPriority.Medium, false), ct);
        await Task.Delay(15, ct);
        var tUpcoming = await plannerService.CreateTaskAsync(new StudyTaskInput(
            "Draft Architecture Slides", null, today.AddDays(3), TaskPriority.Low, false), ct);
        await Task.Delay(15, ct);
        var tUndated = await plannerService.CreateTaskAsync(new StudyTaskInput(
            "Organize Terminal Bookmarks", "Standalone prep checklist", null, TaskPriority.Low, false), ct);
        await Task.Delay(15, ct);
        var tCompleted = await plannerService.CreateTaskAsync(new StudyTaskInput(
            "Install Dotnet Tools", "Already completed", today.AddDays(-3), TaskPriority.Low, true), ct);

        // Retrieve & verify Overdue/Completed/Pending (including undated -> Pending, never Overdue)
        var loaded = await plannerService.GetTaskByIdAsync(tOverdue.Id, simulatedNow, ct);
        Assert.NotNull(loaded);
        Assert.True(loaded.IsOverdue);
        Assert.Equal(StudyTaskStatusState.Overdue, loaded.CalculatedStatus);

        var loadedUndated = await plannerService.GetTaskByIdAsync(tUndated.Id, simulatedNow, ct);
        Assert.NotNull(loadedUndated);
        Assert.False(loadedUndated.IsOverdue);
        Assert.Equal(StudyTaskStatusState.Pending, loadedUndated.CalculatedStatus);
        Assert.Equal("No due date", loadedUndated.DueDateDisplay);

        var loadedDone = await plannerService.GetTaskByIdAsync(tCompleted.Id, simulatedNow, ct);
        Assert.NotNull(loadedDone);
        Assert.False(loadedDone.IsOverdue);
        Assert.Equal(StudyTaskStatusState.Completed, loadedDone.CalculatedStatus);

        // Search across Title & Description, Status filter, Priority filter
        Assert.Single(await plannerService.GetTasksAsync(searchText: "BCNF", currentDateTime: simulatedNow, cancellationToken: ct));
        Assert.Single(await plannerService.GetTasksAsync(searchText: "TCP/IP", currentDateTime: simulatedNow, cancellationToken: ct));
        Assert.Single(await plannerService.GetTasksAsync(statusFilter: StudyTaskFilterOption.Overdue, currentDateTime: simulatedNow, cancellationToken: ct));
        Assert.Single(await plannerService.GetTasksAsync(statusFilter: StudyTaskFilterOption.Completed, currentDateTime: simulatedNow, cancellationToken: ct));
        Assert.Equal(4, (await plannerService.GetTasksAsync(statusFilter: StudyTaskFilterOption.Pending, currentDateTime: simulatedNow, cancellationToken: ct)).Count);
        Assert.Single(await plannerService.GetTasksAsync(priorityFilter: TaskPriority.High, currentDateTime: simulatedNow, cancellationToken: ct));

        // Verify all 5 deterministic StudyTaskSortOption orders
        var sortedDue = await plannerService.GetTasksAsync(sortBy: StudyTaskSortOption.DueDate, currentDateTime: simulatedNow, cancellationToken: ct);
        Assert.Equal(tOverdue.Id, sortedDue[0].Id); // incomplete earliest due date
        Assert.Equal(tCompleted.Id, sortedDue[^1].Id); // completed at end

        var sortedPriority = await plannerService.GetTasksAsync(sortBy: StudyTaskSortOption.Priority, currentDateTime: simulatedNow, cancellationToken: ct);
        Assert.Equal(tOverdue.Id, sortedPriority[0].Id); // incomplete High priority first

        var sortedRecentCreated = await plannerService.GetTasksAsync(sortBy: StudyTaskSortOption.RecentlyCreated, currentDateTime: simulatedNow, cancellationToken: ct);
        Assert.Equal(tCompleted.Id, sortedRecentCreated[0].Id);

        var sortedTitle = await plannerService.GetTasksAsync(sortBy: StudyTaskSortOption.Title, currentDateTime: simulatedNow, cancellationToken: ct);
        Assert.Equal("Draft Architecture Slides", sortedTitle[0].Title);

        // Mark completed & reopen cleanly (1/5 = 20% -> 2/5 = 40% -> 1/5 = 20%)
        await plannerService.SetTaskCompletionAsync(tToday.Id, true, ct);
        var (afterComplete, _) = await plannerService.GetPlannerOverviewAsync(currentDateTime: simulatedNow, cancellationToken: ct);
        Assert.Equal("40%", afterComplete.CompletionPercentageDisplay); // 2 of 5

        await plannerService.SetTaskCompletionAsync(tToday.Id, false, ct);
        var (afterReopen, _) = await plannerService.GetPlannerOverviewAsync(currentDateTime: simulatedNow, cancellationToken: ct);
        Assert.Equal("20%", afterReopen.CompletionPercentageDisplay); // 1 of 5

        // Update task preserves ID and surfaces top under RecentlyUpdated
        await Task.Delay(20, ct);
        var updated = await plannerService.UpdateTaskAsync(tUpcoming.Id, new StudyTaskInput(
            "Finalize Architecture Slides", "Added diagrams", today.AddDays(4), TaskPriority.High, false), ct);
        Assert.Equal(tUpcoming.Id, updated.Id);

        var sortedRecentUpdated = await plannerService.GetTasksAsync(sortBy: StudyTaskSortOption.RecentlyUpdated, currentDateTime: simulatedNow, cancellationToken: ct);
        Assert.Equal(tUpcoming.Id, sortedRecentUpdated[0].Id);

        // Reopen fresh DbContext to confirm persistence
        var factory = _provider.GetRequiredService<IDbContextFactory<CampusMateDbContext>>();
        await using (var verifyCtx = await factory.CreateDbContextAsync(ct))
        {
            Assert.Equal(5, await verifyCtx.StudyTasks.CountAsync(ct));
        }

        // Delete removes task cleanly
        Assert.True(await plannerService.DeleteTaskAsync(tCompleted.Id, ct));
        Assert.Equal(4, (await plannerService.GetTasksAsync(currentDateTime: simulatedNow, cancellationToken: ct)).Count);
    }

    [Fact]
    public async Task StudyPlannerViewModel_NavigatesWeeksAcrossMonthAndYearBoundaries_AndConfirmsDelete()
    {
        var ct = TestContext.Current.CancellationToken;
        var plannerService = _provider.GetRequiredService<IStudyPlannerService>();

        var dec30 = new DateTime(2026, 12, 30, 10, 0, 0); // Week Mon Dec 28, 2026 .. Sun Jan 3, 2027
        await plannerService.CreateTaskAsync(new StudyTaskInput("Dec 30 Daily Study Goal", "Today's daily section check", new DateOnly(2026, 12, 30), TaskPriority.High, false), ct);
        await plannerService.CreateTaskAsync(new StudyTaskInput("New Year Prep", null, new DateOnly(2027, 1, 2), TaskPriority.High, false), ct);
        await plannerService.CreateTaskAsync(new StudyTaskInput("Previous Week Task", null, new DateOnly(2026, 12, 24), TaskPriority.Medium, false), ct);

        var vm = _provider.GetRequiredService<StudyPlannerViewModel>();
        await vm.LoadPlannerAsync(dec30, ct);

        Assert.Equal(new DateOnly(2026, 12, 28), vm.CurrentWeekStartMonday);
        Assert.Equal(7, vm.WeeklyDays.Count);
        Assert.Single(vm.TodayTasks);
        Assert.Equal("Dec 30 Daily Study Goal", vm.TodayTasks[0].Title);
        Assert.Equal(2, vm.OverdueAndUpcomingTasks.Count); // Previous Week Task + New Year Prep

        var jan2Col = vm.WeeklyDays.Single(d => d.Date == new DateOnly(2027, 1, 2));
        Assert.Equal(1, jan2Col.TotalCount);
        vm.SelectPlannerDay(jan2Col);
        Assert.Single(vm.SelectedDayTasks);
        Assert.Equal("New Year Prep", vm.SelectedDayTasks[0].Title);

        // Move back to Dec 21 week and confirm task appears cleanly across year boundary
        vm.MoveToPreviousWeek();
        Assert.Equal(new DateOnly(2026, 12, 21), vm.CurrentWeekStartMonday);
        Assert.Equal(1, vm.WeeklyDays.Single(d => d.Date == new DateOnly(2026, 12, 24)).TotalCount);

        vm.MoveToNextWeek();
        Assert.Equal(new DateOnly(2026, 12, 28), vm.CurrentWeekStartMonday);

        // Delete task via ViewModel confirmation
        vm.RequestDeleteTask(vm.FilteredTasks[0]);
        Assert.True(vm.IsDeleteConfirmVisible);
        Assert.True(await vm.ConfirmDeleteAsync(ct));
        Assert.Equal(2, vm.Summary.TotalCount);
    }

    [Fact]
    public async Task StudyPlannerViewModel_StepSelectedDayAndBoundary_CrossWeekBoundariesCleanly()
    {
        var ct = TestContext.Current.CancellationToken;
        var dec30 = new DateTime(2026, 12, 30, 10, 0, 0); // Week Mon Dec 28, 2026 .. Sun Jan 3, 2027
        var vm = _provider.GetRequiredService<StudyPlannerViewModel>();
        await vm.LoadPlannerAsync(dec30, ct);

        Assert.Equal(new DateOnly(2026, 12, 28), vm.CurrentWeekStartMonday);

        // Jump to Sunday boundary at end of 2026->2027 transition week
        vm.SelectWeekBoundaryDay(endOfWeek: true);
        Assert.Equal(new DateOnly(2027, 1, 3), vm.SelectedDayDate);

        // Stepping +1 day crosses into next week starting Mon Jan 4, 2027
        vm.StepSelectedDay(1);
        Assert.Equal(new DateOnly(2027, 1, 4), vm.CurrentWeekStartMonday);
        Assert.Equal(new DateOnly(2027, 1, 4), vm.SelectedDayDate);

        // Stepping -1 day crosses cleanly back to Sun Jan 3, 2027
        vm.StepSelectedDay(-1);
        Assert.Equal(new DateOnly(2026, 12, 28), vm.CurrentWeekStartMonday);
        Assert.Equal(new DateOnly(2027, 1, 3), vm.SelectedDayDate);

        // Home boundary selects Monday of current week
        vm.SelectWeekBoundaryDay(endOfWeek: false);
        Assert.Equal(new DateOnly(2026, 12, 28), vm.SelectedDayDate);
    }

    [Fact]
    public async Task StudyPlannerViewModel_ExcludesUnscheduledTasksFromOverdueAndUpcomingQueue()
    {
        var ct = TestContext.Current.CancellationToken;
        var plannerService = _provider.GetRequiredService<IStudyPlannerService>();
        var dec30 = new DateTime(2026, 12, 30, 10, 0, 0);

        await plannerService.CreateTaskAsync(new StudyTaskInput("Unscheduled Backlog Item", null, null, TaskPriority.Low, false), ct);
        await plannerService.CreateTaskAsync(new StudyTaskInput("Dated Upcoming Item", null, new DateOnly(2026, 12, 31), TaskPriority.High, false), ct);

        var vm = _provider.GetRequiredService<StudyPlannerViewModel>();
        await vm.LoadPlannerAsync(dec30, ct);

        Assert.Equal(2, vm.FilteredTasks.Count);
        var queueItem = Assert.Single(vm.OverdueAndUpcomingTasks);
        Assert.Equal("Dated Upcoming Item", queueItem.Title);
    }
}
