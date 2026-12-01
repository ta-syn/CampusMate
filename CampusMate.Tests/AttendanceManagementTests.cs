using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

public sealed class AttendanceManagementTests : IDisposable
{
    private readonly string _tempDbPath;
    private readonly ServiceProvider _provider;

    public AttendanceManagementTests()
    {
        _tempDbPath = Path.Combine(
            Path.GetTempPath(),
            "CampusMateTests",
            $"attendance_{Guid.NewGuid():N}.db");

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
    public void AttendanceCalculator_MatchesAllSpecificationExamplesAndWeightedRule()
    {
        // Example A: Present 7, Absent 2, Late 1 -> 70%
        var pctA = AttendanceCalculator.CalculatePercentage(7, 2, 1);
        Assert.Equal(70.0, pctA);
        Assert.Equal("70%", AttendanceCalculator.FormatPercentage(pctA));

        // Example B: 0 records -> N/A (no division by zero)
        var pctB = AttendanceCalculator.CalculatePercentage(0, 0, 0);
        Assert.Null(pctB);
        Assert.Equal("N/A", AttendanceCalculator.FormatPercentage(pctB));

        // Example D: Present 5, Absent 3, Late 2 -> 50%
        var pctD = AttendanceCalculator.CalculatePercentage(5, 3, 2);
        Assert.Equal(50.0, pctD);
        Assert.Equal("50%", AttendanceCalculator.FormatPercentage(pctD));

        // Example C: Course A 9/10 (90%) + Course B 1/2 (50%) -> Weighted overall = 10/12 = 83.33%
        var courseA = new Course { Id = 1, CourseCode = "CSE 101", CourseName = "Intro" };
        var courseB = new Course { Id = 2, CourseCode = "MAT 101", CourseName = "Calculus" };

        var recordsA = Enumerable.Range(0, 9).Select(i => new Attendance { CourseId = 1, Status = AttendanceStatus.Present })
            .Append(new Attendance { CourseId = 1, Status = AttendanceStatus.Absent });
        var recordsB = new[]
        {
            new Attendance { CourseId = 2, Status = AttendanceStatus.Present },
            new Attendance { CourseId = 2, Status = AttendanceStatus.Late }
        };

        var summaryA = AttendanceCalculator.CalculateCourseSummary(courseA, recordsA);
        var summaryB = AttendanceCalculator.CalculateCourseSummary(courseB, recordsB);
        var overall = AttendanceCalculator.CalculateOverallSummary([summaryA, summaryB]);

        Assert.Equal(90.0, summaryA.AttendancePercentage);
        Assert.Equal(50.0, summaryB.AttendancePercentage);
        Assert.Equal(83.33, overall.OverallPercentage);
        Assert.Equal("83.33%", overall.PercentageDisplay);
    }

    [Fact]
    public async Task AttendanceService_CrudDuplicatePreventionFilteringAndSummaries_WorkWithSqlite()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseService = _provider.GetRequiredService<ICourseService>();
        var attendanceService = _provider.GetRequiredService<IAttendanceService>();

        var course1 = await courseService.CreateCourseAsync(
            new CourseInput("CSE 3101", "Software Engineering", 3.0, "Dr. Rahman", null), ct);
        var course2 = await courseService.CreateCourseAsync(
            new CourseInput("MAT 2201", "Statistics", 3.0, "Dr. Nadia", null), ct);

        // Zero records initially -> N/A
        var (initialCourses, initialOverall) = await attendanceService.GetAttendanceSummariesAsync(ct);
        Assert.Equal(2, initialCourses.Count);
        Assert.Equal("N/A", initialOverall.PercentageDisplay);

        // Invalid CourseId rejected
        await Assert.ThrowsAsync<InputValidationException>(() =>
            attendanceService.CreateAttendanceAsync(
                new AttendanceInput(99999, new DateOnly(2026, 11, 20), AttendanceStatus.Present, null), ct));

        // Create Present, Absent, and Late records
        var d1 = new DateOnly(2026, 11, 20);
        var d2 = new DateOnly(2026, 11, 21);
        var d3 = new DateOnly(2026, 11, 22);

        var r1 = await attendanceService.CreateAttendanceAsync(
            new AttendanceInput(course1.Id, d1, AttendanceStatus.Present, "Intro lecture"), ct);
        var r2 = await attendanceService.CreateAttendanceAsync(
            new AttendanceInput(course1.Id, d2, AttendanceStatus.Absent, "Missed morning bus"), ct);
        var r3 = await attendanceService.CreateAttendanceAsync(
            new AttendanceInput(course2.Id, d3, AttendanceStatus.Late, "Arrived 10m late"), ct);

        // Single record lookup by ID
        var singleById = await attendanceService.GetAttendanceByIdAsync(r1.Id, ct);
        Assert.NotNull(singleById);
        Assert.Equal(AttendanceStatus.Present, singleById.Status);
        Assert.Null(await attendanceService.GetAttendanceByIdAsync(99999, ct));

        // Duplicate Course + ClassDate prevented cleanly
        var dupEx = await Assert.ThrowsAsync<DatabaseOperationException>(() =>
            attendanceService.CreateAttendanceAsync(
                new AttendanceInput(course1.Id, d1, AttendanceStatus.Absent, null), ct));
        Assert.Equal(DatabaseErrorKind.DuplicateRecord, dupEx.ErrorKind);

        // Course, date, status, search filters & chronological date sorting work cleanly
        Assert.Equal(2, (await attendanceService.GetAttendanceHistoryAsync(courseId: course1.Id, cancellationToken: ct)).Count);
        Assert.Single(await attendanceService.GetAttendanceHistoryAsync(dateFilter: d2, cancellationToken: ct));
        Assert.Single(await attendanceService.GetAttendanceHistoryAsync(statusFilter: AttendanceStatusFilter.Present, cancellationToken: ct));
        Assert.Single(await attendanceService.GetAttendanceHistoryAsync(statusFilter: AttendanceStatusFilter.Absent, cancellationToken: ct));
        Assert.Single(await attendanceService.GetAttendanceHistoryAsync(statusFilter: AttendanceStatusFilter.Late, cancellationToken: ct));
        Assert.Single(await attendanceService.GetAttendanceHistoryAsync(searchText: "morning bus", cancellationToken: ct));

        var newestFirst = await attendanceService.GetAttendanceHistoryAsync(sortAscending: false, cancellationToken: ct);
        var oldestFirst = await attendanceService.GetAttendanceHistoryAsync(sortAscending: true, cancellationToken: ct);
        Assert.Equal(d3, newestFirst[0].ClassDate);
        Assert.Equal(d1, oldestFirst[0].ClassDate);

        // Course-wise & overall summaries reflect 1/2 (50%) and 0/1 (0%) -> 1/3 (33.33%)
        var (coursesAfterInsert, overallAfterInsert) = await attendanceService.GetAttendanceSummariesAsync(ct);
        Assert.Equal("50%", coursesAfterInsert.Single(c => c.CourseId == course1.Id).PercentageDisplay);
        Assert.Equal("33.33%", overallAfterInsert.PercentageDisplay);

        // Update Absent -> Present refreshes summary (now 2/3 = 66.67%)
        await attendanceService.UpdateAttendanceAsync(r2.Id, new AttendanceInput(
            course1.Id, d2, AttendanceStatus.Present, "Corrected lab log"), ct);

        var (_, overallAfterUpdate) = await attendanceService.GetAttendanceSummariesAsync(ct);
        Assert.Equal("66.67%", overallAfterUpdate.PercentageDisplay);

        // Delete r3 (Late on MAT 2201) leaves Course intact & refreshes overall to 2/2 = 100%
        Assert.True(await attendanceService.DeleteAttendanceAsync(r3.Id, ct));
        Assert.NotNull(await courseService.GetCourseByIdAsync(course2.Id, ct));

        var (_, overallAfterDelete) = await attendanceService.GetAttendanceSummariesAsync(ct);
        Assert.Equal("100%", overallAfterDelete.PercentageDisplay);
    }

    [Fact]
    public async Task AttendanceViewModel_AutoDetectsExistingCourseDateToPreventDuplicates()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseService = _provider.GetRequiredService<ICourseService>();
        var course = await courseService.CreateCourseAsync(
            new CourseInput("CSE 405", "Computer Graphics", 3.0, null, null), ct);

        var vm = _provider.GetRequiredService<AttendanceViewModel>();
        await vm.InitializationTask;

        vm.SelectedFormCourse = vm.CourseOptions.First(o => o.Value == course.Id);
        vm.ClassDateInput = new DateTime(2026, 11, 25);
        vm.SelectedStatusInput = AttendanceStatus.Present;
        vm.RemarksInput = "First click";

        Assert.True(await vm.SaveAttendanceAsync(ct));
        Assert.True(vm.IsExistingRecordLoaded);
        Assert.Equal("100%", vm.OverallPercentageDisplay);

        // Repeated save updates existing entry rather than failing or inserting duplicate
        vm.SelectedStatusInput = AttendanceStatus.Late;
        vm.RemarksInput = "Updated click";
        Assert.True(await vm.SaveAttendanceAsync(ct));
        Assert.Single(vm.AttendanceHistory);
        Assert.Equal(AttendanceStatus.Late, vm.AttendanceHistory[0].Status);
        Assert.Equal("0%", vm.OverallPercentageDisplay);

        // Live history search updates PendingHistoryQueryTask cleanly
        vm.HistorySearchText = "NoSuchAttendanceTerm";
        await vm.PendingHistoryQueryTask;
        Assert.Empty(vm.AttendanceHistory);
        vm.ClearHistoryFilters();
        await vm.PendingHistoryQueryTask;
        Assert.Single(vm.AttendanceHistory);
    }

    [Fact]
    public async Task AttendanceViewModel_DoesNotOverwriteUserModifiedStatusOrRemarksDuringLookup()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseService = _provider.GetRequiredService<ICourseService>();
        var attendanceService = _provider.GetRequiredService<IAttendanceService>();
        var course = await courseService.CreateCourseAsync(
            new CourseInput("CSE 409", "Distributed Systems", 3.0, null, null), ct);

        var targetDate = new DateOnly(2026, 11, 20);
        await attendanceService.CreateAttendanceAsync(new AttendanceInput(
            course.Id,
            targetDate,
            AttendanceStatus.Present,
            "Original saved note"), ct);

        var vm = _provider.GetRequiredService<AttendanceViewModel>();
        await vm.InitializationTask;

        vm.SelectedFormCourse = vm.CourseOptions.First(o => o.Value == course.Id);
        vm.ClassDateInput = targetDate.ToDateTime(TimeOnly.MinValue);

        // User changes status & remarks right away before a background lookup/load finishes
        vm.SelectedStatusInput = AttendanceStatus.Absent;
        vm.RemarksInput = "My unsaved edit";

        await vm.LoadAttendanceAsync(ct);

        Assert.True(vm.IsExistingRecordLoaded);
        Assert.Equal(AttendanceStatus.Absent, vm.SelectedStatusInput);
        Assert.Equal("My unsaved edit", vm.RemarksInput);
    }
}
