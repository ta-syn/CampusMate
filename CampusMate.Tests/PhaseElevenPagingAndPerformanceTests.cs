using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CampusMate.Data;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using CampusMate.Views.Components;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

/// <summary>
/// Phase XI verification suite for Performance &amp; Code Quality upgrades:
/// - True SQL CountAsync + Skip/Take PagedResult slices across Assignments, Exams, StudyTasks, Notes, and Attendance
/// - ViewModel NextPage/PreviousPage navigation + automatic reset to Page 1 on filter/search change
/// - Precompiled EF Core queries for hot identity, startup profile, and current-semester reads
/// - Headless Avalonia PagerBar component rendering &amp; command binding
/// </summary>
[Collection("AvaloniaUiState")]
public sealed class PhaseElevenPagingAndPerformanceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _dbPath;
    private readonly ServiceProvider _provider;

    public PhaseElevenPagingAndPerformanceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CampusMateTests", $"phase11_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _dbPath = Path.Combine(_tempDir, "campusmate_p11.db");

        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, _dbPath);
        _provider = services.BuildServiceProvider();
        _provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync().GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        _provider.Dispose();
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // Ignore temp cleanup races on CI.
        }
    }

    [Fact]
    public async Task SqlitePagination_AssignmentsExamsAndStudyTasks_ExecuteSqlSkipTakeWindowsCleanly()
    {
        var ct = TestContext.Current.CancellationToken;
        var factory = _provider.GetRequiredService<IDbContextFactory<CampusMateDbContext>>();
        var baseDate = new DateOnly(2026, 12, 10);

        await using (var ctx = await factory.CreateDbContextAsync(ct))
        {
            var course = new Course
            {
                CourseCode = "PAG101",
                CourseName = "Scalable Queries",
                CreditHours = 3.0,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            ctx.Courses.Add(course);
            await ctx.SaveChangesAsync(ct);

            ctx.Assignments.AddRange(Enumerable.Range(1, 70).Select(i => new Assignment
            {
                CourseId = course.Id,
                Title = $"Assignment {i:00}",
                DueDate = baseDate.AddDays(i).ToDateTime(TimeOnly.MinValue),
                Priority = TaskPriority.Medium,
                Status = AssignmentStatus.Pending,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }));

            ctx.Exams.AddRange(Enumerable.Range(1, 70).Select(i => new Exam
            {
                CourseId = course.Id,
                Title = $"Exam {i:00}",
                ExamDate = baseDate.AddDays(i).ToDateTime(TimeOnly.MinValue),
                ExamType = ExamType.Quiz,
                CreatedAt = DateTime.UtcNow
            }));

            ctx.StudyTasks.AddRange(Enumerable.Range(1, 70).Select(i => new StudyTask
            {
                CourseId = course.Id,
                Title = $"Task {i:00}",
                DueDate = baseDate.AddDays(i).ToDateTime(TimeOnly.MinValue),
                Priority = TaskPriority.High,
                IsCompleted = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }));

            await ctx.SaveChangesAsync(ct);
        }

        var assignSvc = _provider.GetRequiredService<IAssignmentService>();
        var p1 = await assignSvc.GetAssignmentsPageAsync(1, 25, cancellationToken: ct);
        var p3 = await assignSvc.GetAssignmentsPageAsync(3, 25, cancellationToken: ct);
        var pClamped = await assignSvc.GetAssignmentsPageAsync(99, 25, cancellationToken: ct);

        Assert.Equal(25, p1.Items.Count);
        Assert.Equal(70, p1.TotalCount);
        Assert.Equal(3, p1.TotalPages);
        Assert.False(p1.HasPreviousPage);
        Assert.True(p1.HasNextPage);
        Assert.Equal(20, p3.Items.Count);
        Assert.Equal("Assignment 51", p3.Items[0].Title);
        Assert.Equal(3, pClamped.PageNumber);
        Assert.Equal(20, pClamped.Items.Count);

        var examSvc = _provider.GetRequiredService<IExamService>();
        var examPage2 = await examSvc.GetExamsPageAsync(2, 25, currentDateTime: baseDate.ToDateTime(TimeOnly.MinValue), cancellationToken: ct);
        Assert.Equal(25, examPage2.Items.Count);
        Assert.Equal(70, examPage2.TotalCount);
        Assert.Equal("Exam 26", examPage2.Items[0].Title);

        var taskSvc = _provider.GetRequiredService<IStudyPlannerService>();
        var taskPage3 = await taskSvc.GetTasksPageAsync(3, 25, cancellationToken: ct);
        Assert.Equal(20, taskPage3.Items.Count);
        Assert.Equal(70, taskPage3.TotalCount);
        Assert.Equal("Task 51", taskPage3.Items[0].Title);
    }

    [Fact]
    public async Task ViewModels_NextAndPreviousPageCommands_NavigateSqlPagesAndResetOnFilterChange()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseSvc = _provider.GetRequiredService<ICourseService>();
        var course = await courseSvc.CreateCourseAsync(new CourseInput("PGVM200", "Paged Course", 3.0, null, null), ct);

        var factory = _provider.GetRequiredService<IDbContextFactory<CampusMateDbContext>>();
        var baseDate = new DateOnly(2026, 12, 15);
        await using (var ctx = await factory.CreateDbContextAsync(ct))
        {
            ctx.Assignments.AddRange(Enumerable.Range(1, 35).Select(i => new Assignment
            {
                CourseId = course.Id,
                Title = i == 35 ? "Unique Capstone Filter Target" : $"Lab Sheet {i:00}",
                DueDate = baseDate.AddDays(i).ToDateTime(TimeOnly.MinValue),
                Priority = TaskPriority.Medium,
                Status = AssignmentStatus.Pending,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }));
            await ctx.SaveChangesAsync(ct);
        }

        var vm = _provider.GetRequiredService<AssignmentsViewModel>();
        await vm.LoadAssignmentsAsync(baseDate.ToDateTime(TimeOnly.MinValue), ct);

        Assert.True(vm.IsMultiPage);
        Assert.Equal(1, vm.CurrentPage);
        Assert.Equal(2, vm.TotalPages);
        Assert.Equal(30, vm.FilteredAssignments.Count);
        Assert.Equal("Page 1 of 2 (35 items)", vm.PageSummary);
        Assert.False(vm.HasPreviousPage);
        Assert.True(vm.HasNextPage);

        vm.NextPageCommand.Execute(null);
        await WaitUntilAsync(() => vm.CurrentPage == 2 && vm.FilteredAssignments.Count == 5);
        Assert.Equal(5, vm.FilteredAssignments.Count);
        Assert.True(vm.HasPreviousPage);
        Assert.False(vm.HasNextPage);

        vm.SearchText = "Unique Capstone";
        await WaitUntilAsync(() => vm.CurrentPage == 1 && vm.FilteredAssignments.Count == 1);
        Assert.Equal(1, vm.CurrentPage);
        Assert.Single(vm.FilteredAssignments);
        Assert.False(vm.IsMultiPage);
    }

    [Fact]
    public async Task CompiledQueries_IdentityStartupProfileAndCurrentSemester_ReturnAccurateResultsCleanly()
    {
        var ct = TestContext.Current.CancellationToken;
        var auth = _provider.GetRequiredService<IAuthService>();
        await auth.RegisterAsync(new RegisterStudentInput(
            "Compiled Reader",
            "24-77889-1",
            "compiled@test.edu",
            "CSE",
            "AIUB",
            "Spring 2027",
            "Comp@Pass2026",
            "Comp@Pass2026"), ct);

        var studentSvc = _provider.GetRequiredService<IStudentService>();
        var semesterSvc = _provider.GetRequiredService<ISemesterService>();

        var identity = await studentSvc.GetActiveIdentitySummaryAsync(ct);
        var startup = await auth.GetStartupStateAsync(ct);
        var currentSem = await semesterSvc.GetCurrentSemesterAsync(ct);

        Assert.NotNull(identity);
        Assert.Equal("Compiled Reader", identity!.FullName);
        Assert.Equal(AuthMode.Login, startup.Mode);
        Assert.NotNull(currentSem);
        Assert.Equal("Spring 2027", currentSem!.Name);
    }

    [AvaloniaFact]
    public void PagerBar_RendersAndDispatchesNextPreviousCommandsInHeadlessAvalonia()
    {
        var nextClicks = 0;
        var prevClicks = 0;
        var bar = new PagerBar
        {
            PageSummary = "Page 2 of 4 (100 items)",
            HasPreviousPage = true,
            HasNextPage = true,
            IsMultiPage = true,
            PreviousCommand = new RelayCommand(() => prevClicks++),
            NextCommand = new RelayCommand(() => nextClicks++)
        };

        var window = new Window { Width = 640, Height = 120, Content = bar };
        window.Show();
        window.UpdateLayout();

        var buttons = bar.GetVisualDescendants().OfType<Button>().ToList();
        Assert.Equal(2, buttons.Count);

        buttons[0].Command!.Execute(null);
        buttons[1].Command!.Execute(null);
        Assert.Equal(1, prevClicks);
        Assert.Equal(1, nextClicks);

        window.Close();
    }

    private static async Task WaitUntilAsync(Func<bool> condition, int timeoutMs = 4000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (!condition() && DateTime.UtcNow < deadline)
        {
            await Task.Delay(25);
        }

        Assert.True(condition(), "Timed out waiting for async ViewModel query state.");
    }
}
