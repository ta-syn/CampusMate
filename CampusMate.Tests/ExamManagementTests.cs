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

public sealed class ExamManagementTests : IDisposable
{
    private readonly string _tempDbPath;
    private readonly ServiceProvider _provider;

    public ExamManagementTests()
    {
        _tempDbPath = Path.Combine(
            Path.GetTempPath(),
            "CampusMateTests",
            $"exams_{Guid.NewGuid():N}.db");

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
    public void ExamCountdown_CalculatesExactCalendarDaysWithoutFakeClockTimes()
    {
        var today = new DateOnly(2026, 12, 10);

        Exam MakeExam(DateOnly date) => new()
        {
            Id = 1,
            CourseId = 1,
            Title = "Test Exam",
            ExamDate = date.ToDateTime(TimeOnly.MinValue),
            ExamType = ExamType.Midterm
        };

        var examToday = AcademicDeadlinesCalculator.ToExamListItem(MakeExam(today), today);
        var examTomorrow = AcademicDeadlinesCalculator.ToExamListItem(MakeExam(today.AddDays(1)), today);
        var examIn3Days = AcademicDeadlinesCalculator.ToExamListItem(MakeExam(today.AddDays(3)), today);
        var examIn7Days = AcademicDeadlinesCalculator.ToExamListItem(MakeExam(today.AddDays(7)), today);
        var examPassed = AcademicDeadlinesCalculator.ToExamListItem(MakeExam(today.AddDays(-2)), today);

        Assert.Equal("Exam today", examToday.CountdownLabel);
        Assert.True(examToday.IsUpcoming);

        Assert.Equal("Exam tomorrow", examTomorrow.CountdownLabel);
        Assert.True(examTomorrow.IsUpcoming);

        Assert.Equal("Exam in 3 days", examIn3Days.CountdownLabel);
        Assert.Equal("Exam in 7 days", examIn7Days.CountdownLabel);

        Assert.Equal("Exam date passed", examPassed.CountdownLabel);
        Assert.True(examPassed.IsCompleted);
        Assert.False(examPassed.IsUpcoming);
    }

    [Fact]
    public async Task ExamService_CrudUpcomingCompletedSortingFiltersAndPersistence_WorkWithSqlite()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseService = _provider.GetRequiredService<ICourseService>();
        var examService = _provider.GetRequiredService<IExamService>();

        var cse3101 = await courseService.CreateCourseAsync(
            new CourseInput("CSE 3101", "Software Engineering", 3.0, "Dr. Rahman", null), ct);
        var cse3205 = await courseService.CreateCourseAsync(
            new CourseInput("CSE 3205", "Database Systems", 3.0, "Prof. Karim", null), ct);

        var simulatedNow = new DateTime(2026, 12, 10, 11, 0, 0);
        var today = DateOnly.FromDateTime(simulatedNow);

        // Create exams out of order: +7 days, -3 days (completed), +1 day (tomorrow), +3 days
        var finalExam = await examService.CreateExamAsync(new ExamInput(
            cse3101.Id, "Final Exam", ExamType.Final, today.AddDays(7), "Auditorium", "Full syllabus"), ct);
        var pastQuiz = await examService.CreateExamAsync(new ExamInput(
            cse3205.Id, "Class Test 01", ExamType.ClassTest, today.AddDays(-3), "Room 202", null), ct);
        var tomorrowQuiz = await examService.CreateExamAsync(new ExamInput(
            cse3101.Id, "Quiz 02", ExamType.Quiz, today.AddDays(1), "Room 402", "Ch 1-2"), ct);
        var midtermPractical = await examService.CreateExamAsync(new ExamInput(
            cse3205.Id, "SQL Practical", ExamType.Practical, today.AddDays(3), "Lab 204", "Live SQL queries"), ct);

        // Retrieve single
        var fetched = await examService.GetExamByIdAsync(tomorrowQuiz.Id, simulatedNow, ct);
        Assert.NotNull(fetched);
        Assert.Equal("Exam tomorrow", fetched.CountdownLabel);
        Assert.Equal("CSE 3101", fetched.CourseCode);

        // Upcoming sorted chronologically: tomorrowQuiz (+1), midtermPractical (+3), finalExam (+7)
        var upcoming = await examService.GetExamsAsync(
            statusFilter: ExamStatusFilter.Upcoming,
            sortBy: ExamSortOption.NearestFirst,
            currentDateTime: simulatedNow,
            cancellationToken: ct);
        Assert.Equal(3, upcoming.Count);
        Assert.Equal(tomorrowQuiz.Id, upcoming[0].Id);
        Assert.Equal(midtermPractical.Id, upcoming[1].Id);
        Assert.Equal(finalExam.Id, upcoming[2].Id);

        // Completed exams returns pastQuiz (-3 days) without assuming grades
        var completed = await examService.GetExamsAsync(
            statusFilter: ExamStatusFilter.Completed,
            currentDateTime: simulatedNow,
            cancellationToken: ct);
        Assert.Single(completed);
        Assert.Equal(pastQuiz.Id, completed[0].Id);
        Assert.Equal("Exam date passed", completed[0].CountdownLabel);
        Assert.Equal("Class Test", completed[0].ExamTypeLabel);

        // Search & filter by ExamType and Course
        Assert.Single(await examService.GetExamsAsync(
            searchText: "Live SQL", currentDateTime: simulatedNow, cancellationToken: ct));
        Assert.Equal(2, (await examService.GetExamsAsync(
            courseId: cse3205.Id, currentDateTime: simulatedNow, cancellationToken: ct)).Count);
        Assert.Single(await examService.GetExamsAsync(
            examTypeFilter: ExamType.Final, currentDateTime: simulatedNow, cancellationToken: ct));
        Assert.Empty(await examService.GetExamsAsync(
            searchText: "no_such_exam", currentDateTime: simulatedNow, cancellationToken: ct));

        // LatestFirst sort puts furthest date first cleanly
        var latestFirst = await examService.GetExamsAsync(
            sortBy: ExamSortOption.LatestFirst, currentDateTime: simulatedNow, cancellationToken: ct);
        Assert.Equal(finalExam.Id, latestFirst[0].Id);

        // Update exam preserves ID & saves cleanly
        var updated = await examService.UpdateExamAsync(midtermPractical.Id, new ExamInput(
            cse3205.Id, "SQL Practical Updated", ExamType.Practical, today.AddDays(4), "Lab 301", "Updated room"), ct);
        Assert.Equal(midtermPractical.Id, updated.Id);
        Assert.Equal("Lab 301", updated.Location);

        // Persistence check via fresh DbContext
        var factory = _provider.GetRequiredService<IDbContextFactory<CampusMateDbContext>>();
        await using (var verifyCtx = await factory.CreateDbContextAsync(ct))
        {
            Assert.Equal(4, await verifyCtx.Exams.CountAsync(ct));
        }

        // Delete removes exam only and leaves parent Course untouched
        Assert.True(await examService.DeleteExamAsync(pastQuiz.Id, ct));
        Assert.NotNull(await courseService.GetCourseByIdAsync(cse3205.Id, ct));
        Assert.Equal(3, (await examService.GetExamsAsync(currentDateTime: simulatedNow, cancellationToken: ct)).Count);
    }

    [Fact]
    public async Task ExamService_And_ViewModel_ValidateInputsAndConfirmDelete()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseService = _provider.GetRequiredService<ICourseService>();
        var course = await courseService.CreateCourseAsync(
            new CourseInput("MAT 201", "Discrete Math", 3.0, null, null), ct);

        var examService = _provider.GetRequiredService<IExamService>();

        // Reject whitespace title, over-length location, nonexistent course, invalid ExamType, default date
        await Assert.ThrowsAsync<InputValidationException>(() =>
            examService.CreateExamAsync(new ExamInput(course.Id, "  ", ExamType.Quiz, new DateOnly(2026, 12, 20), null, null), ct));
        await Assert.ThrowsAsync<InputValidationException>(() =>
            examService.CreateExamAsync(new ExamInput(course.Id, "Quiz 1", ExamType.Quiz, new DateOnly(2026, 12, 20), new string('L', 121), null), ct));
        await Assert.ThrowsAsync<InputValidationException>(() =>
            examService.CreateExamAsync(new ExamInput(99999, "Quiz 1", ExamType.Quiz, new DateOnly(2026, 12, 20), null, null), ct));
        await Assert.ThrowsAsync<InputValidationException>(() =>
            examService.CreateExamAsync(new ExamInput(course.Id, "Quiz 1", (ExamType)99, new DateOnly(2026, 12, 20), null, null), ct));
        await Assert.ThrowsAsync<InputValidationException>(() =>
            examService.CreateExamAsync(new ExamInput(course.Id, "Quiz 1", ExamType.Quiz, default, null, null), ct));

        var vm = _provider.GetRequiredService<ExamsViewModel>();
        var now = new DateTime(2026, 12, 10, 9, 0, 0);
        await vm.LoadExamsAsync(now, ct);

        Assert.True(vm.ShowEmptyExamsState);

        vm.BeginAddExam();
        vm.TitleInput = ""; // invalid
        vm.LocationInput = "Room 109";
        Assert.False(await vm.SaveExamAsync(ct));
        Assert.NotNull(vm.TitleError);
        Assert.Equal("Room 109", vm.LocationInput);

        vm.TitleInput = "Discrete Midterm";
        vm.ExamDateInput = now.Date.AddDays(1); // Exam tomorrow -> raises in-app alert
        Assert.True(await vm.SaveExamAsync(ct));

        Assert.Single(vm.UpcomingExams);
        Assert.Empty(vm.CompletedExams);
        Assert.Single(vm.DeadlineAlerts);

        vm.ToggleOrShowDetails(vm.UpcomingExams[0]);
        Assert.True(vm.IsDetailOpen);

        vm.BeginEditExam(vm.UpcomingExams[0]);
        vm.TitleInput = "Discrete Midterm Updated";
        Assert.True(await vm.SaveExamAsync(ct));
        Assert.Equal("Discrete Midterm Updated", vm.SelectedExamDetail?.Title);

        vm.RequestDeleteExam(vm.UpcomingExams[0]);
        Assert.True(vm.IsDeleteConfirmVisible);
        Assert.True(await vm.ConfirmDeleteAsync(ct));
        Assert.Equal(0, vm.Summary.TotalCount);
    }
}
