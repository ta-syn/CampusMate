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

public sealed class CourseManagementTests : IDisposable
{
    private readonly string _tempDbPath;
    private readonly ServiceProvider _provider;

    public CourseManagementTests()
    {
        _tempDbPath = Path.Combine(
            Path.GetTempPath(),
            "CampusMateTests",
            $"course_mgmt_{Guid.NewGuid():N}.db");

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
                try { File.Delete(file); } catch { /* ignore temp cleanup races */ }
            }
        }
    }

    [Fact]
    public async Task CourseService_CrudAndDuplicateCodeValidation_WorksEndToEnd()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseService = _provider.GetRequiredService<ICourseService>();

        // 1. Create
        var created = await courseService.CreateCourseAsync(new CourseInput(
            CourseCode: "CSE 3101",
            CourseName: "Software Engineering",
            CreditHours: 3.0,
            InstructorName: "Dr. Rahman",
            Description: "MVVM architecture & SQLite"), ct);

        Assert.True(created.Id > 0);

        // 2. Read by ID & Count
        Assert.Equal(1, await courseService.GetCourseCountAsync(ct));
        var loadedById = await courseService.GetCourseByIdAsync(created.Id, ct);
        Assert.NotNull(loadedById);
        Assert.Equal("CSE 3101", loadedById.CourseCode);

        // 3. Duplicate course code prevented (case-insensitive)
        var dupEx = await Assert.ThrowsAsync<InputValidationException>(() =>
            courseService.CreateCourseAsync(new CourseInput(
                CourseCode: "cse 3101",
                CourseName: "Duplicate Software Eng",
                CreditHours: 3.0,
                InstructorName: null,
                Description: null), ct));
        Assert.NotNull(dupEx.GetFieldError(nameof(Course.CourseCode)));

        // 4. Negative or over-max credit hours prevented while 0-credit pass/fail courses are supported cleanly
        var badCreditEx = await Assert.ThrowsAsync<InputValidationException>(() =>
            courseService.CreateCourseAsync(new CourseInput(
                CourseCode: "CSE 3102",
                CourseName: "Invalid Credit Course",
                CreditHours: -0.5,
                InstructorName: null,
                Description: null), ct));
        Assert.NotNull(badCreditEx.GetFieldError(nameof(Course.CreditHours)));

        var zeroCreditCourse = await courseService.CreateCourseAsync(new CourseInput(
            CourseCode: "CSE 3103",
            CourseName: "Zero Credit Seminar",
            CreditHours: 0.0,
            InstructorName: null,
            Description: null), ct);
        Assert.Equal(0.0, zeroCreditCourse.CreditHours);
        Assert.True(await courseService.DeleteCourseAsync(zeroCreditCourse.Id, ct));

        // 5. Update course
        var updated = await courseService.UpdateCourseAsync(created.Id, new CourseInput(
            CourseCode: "CSE 3101",
            CourseName: "Software Engineering & Design",
            CreditHours: 4.0,
            InstructorName: "Prof. Karim",
            Description: "Updated syllabus"), ct);
        Assert.Equal(4.0, updated.CreditHours);
        Assert.Equal("Prof. Karim", updated.InstructorName);

        // Reopen fresh DbContext to confirm persistence
        var factory = _provider.GetRequiredService<IDbContextFactory<CampusMateDbContext>>();
        await using (var verifyCtx = await factory.CreateDbContextAsync(ct))
        {
            var persisted = await verifyCtx.Courses.SingleAsync(ct);
            Assert.Equal("Software Engineering & Design", persisted.CourseName);
        }

        // 6. Delete clean course succeeds
        Assert.True(await courseService.DeleteCourseAsync(created.Id, ct));
        Assert.Empty(await courseService.GetCoursesAsync(cancellationToken: ct));
    }

    [Fact]
    public async Task CourseService_SearchFilterAndSort_ReturnExpectedResults()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseService = _provider.GetRequiredService<ICourseService>();

        var c1 = await courseService.CreateCourseAsync(new CourseInput("ENG 101", "Academic Writing", 2.0, "Ms. Nadia", null), ct);
        await Task.Delay(15, ct);
        var c2 = await courseService.CreateCourseAsync(new CourseInput("CSE 201", "Data Structures", 3.0, "Dr. Rahman", null), ct);
        await Task.Delay(15, ct);
        var c3 = await courseService.CreateCourseAsync(new CourseInput("CSE 410", "Artificial Intelligence", 4.0, "Dr. Tasnim", null), ct);

        // Search by partial course code (case-insensitive)
        var byCode = await courseService.GetCoursesAsync(searchText: "cse", cancellationToken: ct);
        Assert.Equal(2, byCode.Count);

        // Search by course name
        var byName = await courseService.GetCoursesAsync(searchText: "structures", cancellationToken: ct);
        Assert.Single(byName);
        Assert.Equal(c2.Id, byName[0].Id);

        // Search by instructor
        var byInstructor = await courseService.GetCoursesAsync(searchText: "nadia", cancellationToken: ct);
        Assert.Single(byInstructor);
        Assert.Equal(c1.Id, byInstructor[0].Id);

        // Empty search results
        var noMatch = await courseService.GetCoursesAsync(searchText: "NonExistentSubject", cancellationToken: ct);
        Assert.Empty(noMatch);

        // Filter by credit hours
        var fourPlus = await courseService.GetCoursesAsync(creditFilter: CourseCreditFilter.FourOrMore, cancellationToken: ct);
        Assert.Single(fourPlus);
        Assert.Equal(c3.Id, fourPlus[0].Id);

        // Sort options
        var sortedByName = await courseService.GetCoursesAsync(sortBy: CourseSortOption.CourseName, cancellationToken: ct);
        Assert.Equal(["Academic Writing", "Artificial Intelligence", "Data Structures"], sortedByName.Select(c => c.CourseName).ToArray());

        var sortedByCredits = await courseService.GetCoursesAsync(sortBy: CourseSortOption.CreditHours, cancellationToken: ct);
        Assert.Equal([4.0, 3.0, 2.0], sortedByCredits.Select(c => c.CreditHours).ToArray());

        var sortedByRecent = await courseService.GetCoursesAsync(sortBy: CourseSortOption.RecentlyAdded, cancellationToken: ct);
        Assert.Equal(c3.Id, sortedByRecent[0].Id);
    }

    [Fact]
    public async Task CourseService_DeleteRestrictsCoursesWithRelatedAcademicRecords_AndPreservesNotes()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseService = _provider.GetRequiredService<ICourseService>();
        var dbService = _provider.GetRequiredService<IDatabaseService>();

        var protectedCourse = await courseService.CreateCourseAsync(
            new CourseInput("CSE 320", "Operating Systems", 3.0, "Dr. Kabir", null), ct);

        var noteOnlyCourse = await courseService.CreateCourseAsync(
            new CourseInput("HUM 102", "Ethics", 2.0, null, null), ct);

        await dbService.ExecuteInTransactionAsync(ctx =>
        {
            ctx.Assignments.Add(new Assignment
            {
                CourseId = protectedCourse.Id,
                Title = "CPU Scheduling Lab",
                DueDate = DateTime.UtcNow.AddDays(5)
            });

            ctx.Notes.Add(new Note
            {
                CourseId = noteOnlyCourse.Id,
                Title = "Lecture 1 Summary",
                Content = "Keep this note even if the course is deleted."
            });

            return Task.CompletedTask;
        }, ct);

        // Course with linked assignment cannot be deleted silently
        var fkEx = await Assert.ThrowsAsync<DatabaseOperationException>(() =>
            courseService.DeleteCourseAsync(protectedCourse.Id, ct));
        Assert.Equal(DatabaseErrorKind.ForeignKeyConstraint, fkEx.ErrorKind);
        Assert.Contains("assignment", fkEx.UserMessage, StringComparison.OrdinalIgnoreCase);

        // Course and assignment both remain intact
        Assert.NotNull(await courseService.GetCourseByIdAsync(protectedCourse.Id, ct));

        // Course with only linked Note can be deleted cleanly (Note.CourseId -> NULL)
        Assert.True(await courseService.DeleteCourseAsync(noteOnlyCourse.Id, ct));
        var factory = _provider.GetRequiredService<IDbContextFactory<CampusMateDbContext>>();
        await using var verifyCtx = await factory.CreateDbContextAsync(ct);
        var preservedNote = await verifyCtx.Notes.SingleAsync(ct);
        Assert.Null(preservedNote.CourseId);
    }

    [Fact]
    public async Task CoursesViewModel_EndToEndStatesValidationSearchAndDeletion_WorkCleanly()
    {
        var ct = TestContext.Current.CancellationToken;
        var vm = _provider.GetRequiredService<CoursesViewModel>();
        await vm.InitializationTask;

        Assert.True(vm.ShowEmptyCoursesState);

        // Validation failure keeps entered form data intact
        vm.BeginAddCourse();
        vm.CourseCodeInput = "CSE 401";
        vm.CourseNameInput = "Compiler Design";
        vm.CreditHoursInput = "invalid";
        vm.InstructorNameInput = "Dr. Alam";

        Assert.False(await vm.SaveCourseAsync(ct));
        Assert.NotNull(vm.CreditHoursError);
        Assert.Equal("CSE 401", vm.CourseCodeInput);
        Assert.Equal("Compiler Design", vm.CourseNameInput);

        // Fix credit hours and save
        vm.CreditHoursInput = "3.0";
        Assert.True(await vm.SaveCourseAsync(ct));
        Assert.Equal(1, vm.TotalCourseCount);
        Assert.Single(vm.FilteredCourses);
        Assert.True(vm.ShowCourseList);

        // Add second course
        vm.BeginAddCourse();
        vm.CourseCodeInput = "MAT 201";
        vm.CourseNameInput = "Linear Algebra";
        vm.CreditHoursInput = "3.0";
        vm.InstructorNameInput = "Prof. Chowdhury";
        Assert.True(await vm.SaveCourseAsync(ct));
        Assert.Equal(2, vm.TotalCourseCount);

        // Search with no match updates state cleanly
        vm.SearchText = "Quantum";
        await vm.PendingQueryTask;
        Assert.True(vm.ShowNoMatchingResultsState);
        Assert.Empty(vm.FilteredCourses);

        // Clear search restores full list
        vm.ClearFilters();
        await vm.PendingQueryTask;
        Assert.Equal(2, vm.FilteredCourses.Count);
        Assert.True(vm.ShowCourseList);

        // Edit selected course
        var target = vm.FilteredCourses.First(c => c.CourseCode == "CSE 401");
        vm.BeginEditCourse(target);
        Assert.True(vm.IsEditMode);
        vm.CourseNameInput = "Compiler Construction";
        Assert.True(await vm.SaveCourseAsync(ct));
        Assert.Contains(vm.FilteredCourses, c => c.CourseName == "Compiler Construction");

        // Request & confirm delete
        var toDelete = vm.FilteredCourses.First(c => c.CourseCode == "MAT 201");
        await vm.RequestDeleteCourseAsync(toDelete, ct);
        Assert.True(vm.IsDeleteConfirmVisible);
        Assert.True(await vm.ConfirmDeleteAsync(ct));
        Assert.Equal(1, vm.TotalCourseCount);
    }

    [Fact]
    public async Task CourseService_SearchesByDescriptionText()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseService = _provider.GetRequiredService<ICourseService>();
        await courseService.CreateCourseAsync(
            new CourseInput("CSE 430", "Machine Learning", 3.0, "Dr. Karim", "Gradient descent and neural networks"), ct);
        await courseService.CreateCourseAsync(
            new CourseInput("ENG 102", "Composition", 3.0, "Ms. Rahman", "Academic essay structure"), ct);

        var matches = await courseService.GetCoursesAsync(searchText: "neural", cancellationToken: ct);
        var match = Assert.Single(matches);
        Assert.Equal("CSE 430", match.CourseCode);
    }
}
