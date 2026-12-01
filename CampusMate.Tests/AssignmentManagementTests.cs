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

public sealed class AssignmentManagementTests : IDisposable
{
    private readonly string _tempDbPath;
    private readonly ServiceProvider _provider;

    public AssignmentManagementTests()
    {
        _tempDbPath = Path.Combine(
            Path.GetTempPath(),
            "CampusMateTests",
            $"assignments_{Guid.NewGuid():N}.db");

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
    public async Task AssignmentService_CrudSearchFiltersSortingAndPersistence_WorkWithSqlite()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseService = _provider.GetRequiredService<ICourseService>();
        var assignmentService = _provider.GetRequiredService<IAssignmentService>();

        var cse3101 = await courseService.CreateCourseAsync(
            new CourseInput("CSE 3101", "Software Engineering", 3.0, "Dr. Rahman", null), ct);
        var cse3205 = await courseService.CreateCourseAsync(
            new CourseInput("CSE 3205", "Database Systems", 3.0, "Prof. Karim", null), ct);

        var simulatedNow = new DateTime(2026, 12, 10, 14, 0, 0);
        var today = DateOnly.FromDateTime(simulatedNow);

        // Create Pending past-due, InProgress due-today, and Submitted past-due assignments
        var a1 = await assignmentService.CreateAssignmentAsync(new AssignmentInput(
            cse3101.Id,
            "Architecture Proposal",
            "Submit layered architecture diagram",
            today.AddDays(-2),
            TaskPriority.High,
            AssignmentStatus.Pending), ct);

        var a2 = await assignmentService.CreateAssignmentAsync(new AssignmentInput(
            cse3205.Id,
            "SQL Normalization Lab",
            "3NF and BCNF proofs",
            today,
            TaskPriority.Medium,
            AssignmentStatus.InProgress), ct);

        var a3 = await assignmentService.CreateAssignmentAsync(new AssignmentInput(
            cse3101.Id,
            "Design Doc v1",
            null,
            today.AddDays(-5),
            TaskPriority.Low,
            AssignmentStatus.Submitted), ct);

        var a4 = await assignmentService.CreateAssignmentAsync(new AssignmentInput(
            cse3205.Id,
            "Query Optimization Report",
            "Analyze B-tree indexes",
            today.AddDays(4),
            TaskPriority.High,
            AssignmentStatus.Pending), ct);

        // Retrieve single & all
        var loadedSingle = await assignmentService.GetAssignmentByIdAsync(a2.Id, simulatedNow, ct);
        Assert.NotNull(loadedSingle);
        Assert.Equal("Due Today", loadedSingle.DeadlineLabel);
        Assert.Equal("CSE 3205", loadedSingle.CourseCode);

        var all = await assignmentService.GetAssignmentsAsync(currentDateTime: simulatedNow, cancellationToken: ct);
        Assert.Equal(4, all.Count);

        // Submitted past-due is NEVER marked Overdue; Pending past-due IS Overdue while keeping StoredStatus=Pending
        var a1Item = all.Single(x => x.Id == a1.Id);
        var a3Item = all.Single(x => x.Id == a3.Id);
        var a4Item = all.Single(x => x.Id == a4.Id);

        Assert.True(a1Item.IsOverdue);
        Assert.Equal(AssignmentStatus.Pending, a1Item.StoredStatus);
        Assert.Contains("Overdue", a1Item.DeadlineLabel);

        Assert.False(a3Item.IsOverdue);
        Assert.True(a3Item.IsSubmitted);
        Assert.Equal("Submitted", a3Item.DeadlineLabel);

        Assert.Equal(AssignmentDeadlineState.DueSoon, a4Item.DeadlineState);

        // Verify DueTomorrow (+1 day) and Upcoming (>7 days) classification explicitly
        var tomorrowItem = AcademicDeadlinesCalculator.ToAssignmentListItem(new Assignment
        {
            CourseId = cse3101.Id,
            Title = "Tomorrow Check",
            DueDate = today.AddDays(1).ToDateTime(TimeOnly.MinValue),
            Status = AssignmentStatus.Pending
        }, today);
        var farUpcomingItem = AcademicDeadlinesCalculator.ToAssignmentListItem(new Assignment
        {
            CourseId = cse3101.Id,
            Title = "Term Project",
            DueDate = today.AddDays(10).ToDateTime(TimeOnly.MinValue),
            Status = AssignmentStatus.Pending
        }, today);
        Assert.Equal(AssignmentDeadlineState.DueTomorrow, tomorrowItem.DeadlineState);
        Assert.Equal("Due Tomorrow", tomorrowItem.DeadlineLabel);
        Assert.Equal(AssignmentDeadlineState.Upcoming, farUpcomingItem.DeadlineState);

        // Filters & Search (Title, Course, Description, Status, Priority)
        Assert.Single(await assignmentService.GetAssignmentsAsync(
            searchText: "Architecture", currentDateTime: simulatedNow, cancellationToken: ct));
        Assert.Equal(2, (await assignmentService.GetAssignmentsAsync(
            courseId: cse3101.Id, currentDateTime: simulatedNow, cancellationToken: ct)).Count);
        Assert.Equal(2, (await assignmentService.GetAssignmentsAsync(
            searchText: "CSE 3101", currentDateTime: simulatedNow, cancellationToken: ct)).Count);
        Assert.Single(await assignmentService.GetAssignmentsAsync(
            searchText: "BCNF", currentDateTime: simulatedNow, cancellationToken: ct));
        Assert.Empty(await assignmentService.GetAssignmentsAsync(
            searchText: "nonexistent_topic", currentDateTime: simulatedNow, cancellationToken: ct));

        var sortedByPriority = await assignmentService.GetAssignmentsAsync(
            sortBy: AssignmentSortOption.Priority, currentDateTime: simulatedNow, cancellationToken: ct);
        Assert.Equal(TaskPriority.High, sortedByPriority[0].Priority);
        Assert.Equal(TaskPriority.Low, sortedByPriority[^1].Priority);

        Assert.Equal(2, (await assignmentService.GetAssignmentsAsync(
            statusFilter: AssignmentFilterOption.Pending, currentDateTime: simulatedNow, cancellationToken: ct)).Count);
        Assert.Single(await assignmentService.GetAssignmentsAsync(
            statusFilter: AssignmentFilterOption.Overdue, currentDateTime: simulatedNow, cancellationToken: ct));
        Assert.Single(await assignmentService.GetAssignmentsAsync(
            statusFilter: AssignmentFilterOption.Submitted, currentDateTime: simulatedNow, cancellationToken: ct));
        Assert.Equal(2, (await assignmentService.GetAssignmentsAsync(
            priorityFilter: TaskPriority.High, currentDateTime: simulatedNow, cancellationToken: ct)).Count);

        // Sort by Due Date ascending
        var sortedByDue = await assignmentService.GetAssignmentsAsync(
            sortBy: AssignmentSortOption.DueDate, currentDateTime: simulatedNow, cancellationToken: ct);
        Assert.Equal(a3.Id, sortedByDue[0].Id); // Dec 5
        Assert.Equal(a1.Id, sortedByDue[1].Id); // Dec 8
        Assert.Equal(a4.Id, sortedByDue[^1].Id); // Dec 14

        // Update assignment & verify timestamps/values persist
        var updated = await assignmentService.UpdateAssignmentAsync(a1.Id, new AssignmentInput(
            cse3101.Id,
            "Architecture Proposal Final",
            "Submitted revised diagram",
            today.AddDays(-2),
            TaskPriority.High,
            AssignmentStatus.InProgress), ct);
        Assert.Equal(a1.Id, updated.Id);
        Assert.Equal("Architecture Proposal Final", updated.Title);

        // InProgress with past due date is STILL overdue until Submitted
        var updatedItem = await assignmentService.GetAssignmentByIdAsync(a1.Id, simulatedNow, ct);
        Assert.NotNull(updatedItem);
        Assert.True(updatedItem.IsOverdue);
        Assert.Equal(AssignmentStatus.InProgress, updatedItem.StoredStatus);

        // Verify persistence after reopening fresh DbContext
        var factory = _provider.GetRequiredService<IDbContextFactory<CampusMateDbContext>>();
        await using (var verifyCtx = await factory.CreateDbContextAsync(ct))
        {
            Assert.Equal(4, await verifyCtx.Assignments.CountAsync(ct));
        }

        // Delete removes assignment only and leaves parent Course untouched
        Assert.True(await assignmentService.DeleteAssignmentAsync(a4.Id, ct));
        Assert.NotNull(await courseService.GetCourseByIdAsync(cse3205.Id, ct));
        Assert.Equal(3, (await assignmentService.GetAssignmentsAsync(currentDateTime: simulatedNow, cancellationToken: ct)).Count);
    }

    [Fact]
    public async Task AssignmentService_ValidationRejectsInvalidInputsCleanly()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseService = _provider.GetRequiredService<ICourseService>();
        var assignmentService = _provider.GetRequiredService<IAssignmentService>();

        var course = await courseService.CreateCourseAsync(
            new CourseInput("PHY 101", "Physics", 3.0, null, null), ct);

        // Whitespace and over-length (>160) titles rejected
        await Assert.ThrowsAsync<InputValidationException>(() =>
            assignmentService.CreateAssignmentAsync(new AssignmentInput(
                course.Id, "   ", null, new DateOnly(2026, 12, 15), TaskPriority.Medium, AssignmentStatus.Pending), ct));

        await Assert.ThrowsAsync<InputValidationException>(() =>
            assignmentService.CreateAssignmentAsync(new AssignmentInput(
                course.Id, new string('T', 161), null, new DateOnly(2026, 12, 15), TaskPriority.Medium, AssignmentStatus.Pending), ct));

        // Nonexistent course rejected
        await Assert.ThrowsAsync<InputValidationException>(() =>
            assignmentService.CreateAssignmentAsync(new AssignmentInput(
                99999, "Lab 1", null, new DateOnly(2026, 12, 15), TaskPriority.Medium, AssignmentStatus.Pending), ct));

        // Manually setting Overdue status rejected cleanly
        await Assert.ThrowsAsync<InputValidationException>(() =>
            assignmentService.CreateAssignmentAsync(new AssignmentInput(
                course.Id, "Lab 1", null, new DateOnly(2026, 12, 15), TaskPriority.Medium, AssignmentStatus.Overdue), ct));

        // Invalid date (default) rejected cleanly
        await Assert.ThrowsAsync<InputValidationException>(() =>
            assignmentService.CreateAssignmentAsync(new AssignmentInput(
                course.Id, "Lab 1", null, default, TaskPriority.Medium, AssignmentStatus.Pending), ct));

        // Invalid priority enum rejected cleanly
        await Assert.ThrowsAsync<InputValidationException>(() =>
            assignmentService.CreateAssignmentAsync(new AssignmentInput(
                course.Id, "Lab 1", null, new DateOnly(2026, 12, 15), (TaskPriority)99, AssignmentStatus.Pending), ct));

        // Past due dates ARE allowed cleanly
        var pastAssignment = await assignmentService.CreateAssignmentAsync(new AssignmentInput(
            course.Id, "Late Homework", "Submitted late", new DateOnly(2026, 1, 10), TaskPriority.Low, AssignmentStatus.Pending), ct);
        Assert.True(pastAssignment.Id > 0);
    }

    [Fact]
    public async Task AssignmentsViewModel_ManagesWorkflowValidationQuickSubmitDetailsAndDeleteConfirmation()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseService = _provider.GetRequiredService<ICourseService>();
        await courseService.CreateCourseAsync(new CourseInput("CSE 401", "Compiler Design", 3.0, null, null), ct);

        var vm = _provider.GetRequiredService<AssignmentsViewModel>();
        var now = new DateTime(2026, 12, 10, 9, 0, 0);
        await vm.LoadAssignmentsAsync(now, ct);

        Assert.True(vm.ShowEmptyAssignmentsState);

        vm.BeginAddAssignment();
        vm.TitleInput = "   "; // invalid whitespace
        vm.DescriptionInput = "Keep typed description on error";
        Assert.False(await vm.SaveAssignmentAsync(ct));
        Assert.NotNull(vm.TitleError);
        Assert.Equal("Keep typed description on error", vm.DescriptionInput);

        // Save valid overdue-dated Pending assignment -> triggers Overdue reminder alert
        vm.TitleInput = "Lexical Analyzer";
        vm.DueDateInput = now.Date.AddDays(-1);
        vm.SelectedPriorityInput = TaskPriority.High;
        Assert.True(await vm.SaveAssignmentAsync(ct));

        Assert.Single(vm.FilteredAssignments);
        Assert.Equal(1, vm.Summary.OverdueCount);
        Assert.Single(vm.DeadlineAlerts);

        // Details toggle, live edit refresh & QuickMarkSubmitted switches status and clears Overdue count
        var item = vm.FilteredAssignments[0];
        vm.ToggleOrShowDetails(item);
        Assert.True(vm.IsDetailOpen);

        vm.BeginEditAssignment(item);
        vm.TitleInput = "Lexical Analyzer v2";
        Assert.True(await vm.SaveAssignmentAsync(ct));
        Assert.Equal("Lexical Analyzer v2", vm.SelectedAssignmentDetail?.Title);

        await vm.QuickMarkSubmittedAsync(vm.FilteredAssignments[0], ct);
        Assert.Equal(0, vm.Summary.OverdueCount);
        Assert.Equal(1, vm.Summary.SubmittedCount);
        Assert.Empty(vm.DeadlineAlerts);

        // Delete with confirmation
        vm.RequestDeleteAssignment(vm.FilteredAssignments[0]);
        Assert.True(vm.IsDeleteConfirmVisible);
        Assert.True(await vm.ConfirmDeleteAsync(ct));
        Assert.Equal(0, vm.Summary.TotalCount);
    }

    [Fact]
    public async Task AssignmentsViewModel_QuickMarkSubmitted_PreservesDetailDrawerEvenWhenStatusFilteredOut()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseService = _provider.GetRequiredService<ICourseService>();
        var assignmentService = _provider.GetRequiredService<IAssignmentService>();
        var course = await courseService.CreateCourseAsync(
            new CourseInput("CSE 412", "Software Architecture", 3.0, null, null), ct);

        var created = await assignmentService.CreateAssignmentAsync(new AssignmentInput(
            course.Id,
            "Architecture ADR",
            "Document offline sync boundaries",
            new DateOnly(2026, 12, 15),
            TaskPriority.High,
            AssignmentStatus.Pending), ct);

        var vm = _provider.GetRequiredService<AssignmentsViewModel>();
        await vm.LoadAssignmentsAsync(new DateTime(2026, 12, 10, 9, 0, 0), ct);

        vm.SelectedStatusFilter = vm.StatusFilterOptions.First(o => o.Value == AssignmentFilterOption.Pending);
        await vm.PendingQueryTask;

        var pendingItem = Assert.Single(vm.FilteredAssignments);
        vm.ToggleOrShowDetails(pendingItem);
        Assert.True(vm.IsDetailOpen);

        await vm.QuickMarkSubmittedAsync(pendingItem, ct);

        Assert.Empty(vm.FilteredAssignments);
        Assert.True(vm.IsDetailOpen);
        Assert.NotNull(vm.SelectedAssignmentDetail);
        Assert.Equal(created.Id, vm.SelectedAssignmentDetail.Id);
        Assert.Equal(AssignmentStatus.Submitted, vm.SelectedAssignmentDetail.StoredStatus);
    }
}
