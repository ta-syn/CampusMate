using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using CampusMate.Data;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using CampusMate.Views.Components;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

/// <summary>
/// Development Phase VII verification suite covering:
/// - C4 Unified 6x7 Monthly Academic Calendar Grid + RoutineViewModel month navigation
/// - F3 Focused FormModalOverlay with Escape/busy guard in headless Avalonia
/// - G2 SQL-backed incremental Load More paging for Attendance History and Notes
/// </summary>
[Collection("AvaloniaUiState")]
public sealed class PhaseSevenCalendarModalsAndPagingTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _tempDbPath;
    private readonly ServiceProvider _provider;

    public PhaseSevenCalendarModalsAndPagingTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CampusMateTests", $"phase7_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _tempDbPath = Path.Combine(_tempDir, "campusmate_p7.db");

        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, _tempDbPath);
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
            // Ignore temp cleanup locks on CI.
        }
    }

    [Fact]
    public async Task MonthlyCalendarGrid_MergesClassesAssignmentsExamsAndTasks_And_NavigatesMonths()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseSvc = _provider.GetRequiredService<ICourseService>();
        var routineSvc = _provider.GetRequiredService<IClassRoutineService>();
        var assignmentSvc = _provider.GetRequiredService<IAssignmentService>();
        var examSvc = _provider.GetRequiredService<IExamService>();
        var plannerSvc = _provider.GetRequiredService<IStudyPlannerService>();

        var course = await courseSvc.CreateCourseAsync(
            new CourseInput("CSE 4301", "Machine Learning", 3.0, "Dr. Noor", null, ColorHex: "#10B981"),
            ct);

        var targetDate = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 15);
        await routineSvc.CreateScheduleAsync(new ClassScheduleInput(
            course.Id, targetDate.DayOfWeek, new TimeOnly(10, 0), new TimeOnly(11, 30), "Room 201", AttendanceSessionType.Lecture), ct);
        await assignmentSvc.CreateAssignmentAsync(new AssignmentInput(
            course.Id, "SVM Report", null, targetDate, TaskPriority.High, AssignmentStatus.Pending), ct);
        await examSvc.CreateExamAsync(new ExamInput(
            course.Id, "ML Quiz", ExamType.Quiz, targetDate, "Room 201", null), ct);
        await plannerSvc.CreateTaskAsync(new StudyTaskInput(
            "Revise Kernels", null, targetDate, TaskPriority.Medium, false, course.Id, EstimatedMinutes: 40), ct);

        var routineVm = _provider.GetRequiredService<RoutineViewModel>();
        await routineVm.OnNavigatedToAsync();

        routineVm.SetMonthViewModeCommand.Execute(null);
        Assert.True(routineVm.ShowMonthView);
        Assert.False(routineVm.ShowTimeGridView);
        Assert.False(routineVm.ShowWeeklyListView);
        Assert.Equal(42, routineVm.CalendarDays.Count);

        var targetCell = System.Linq.Enumerable.First(routineVm.CalendarDays, c => c.Date == targetDate);
        Assert.Equal(4, targetCell.EventCount);
        Assert.True(targetCell.HasExamOrAssignment);

        routineVm.SelectCalendarDayCommand.Execute(targetCell);
        Assert.Equal(targetDate, routineVm.SelectedCalendarDay?.Date);

        var initialTitle = routineVm.MonthTitleDisplay;
        routineVm.NextMonthCommand.Execute(null);
        Assert.NotEqual(initialTitle, routineVm.MonthTitleDisplay);
        routineVm.PreviousMonthCommand.Execute(null);
        Assert.Equal(initialTitle, routineVm.MonthTitleDisplay);
    }

    [AvaloniaFact]
    public void FormModalOverlay_HandlesEscapeWhenNotBusy_AndBlocksWhenBusy()
    {
        var cancelledCount = 0;
        var overlay = new FormModalOverlay
        {
            CancelCommand = new RelayCommand(() => cancelledCount++),
            ModalContent = new TextBlock { Text = "Modal Inner Form" },
            IsOpen = true,
            IsBusy = true
        };

        var win = new Window { Content = overlay };
        win.Show();

        // While busy, Escape must not close/cancel the form
        overlay.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = Key.Escape
        });
        Assert.Equal(0, cancelledCount);

        // Once not busy, Escape invokes CancelCommand cleanly
        overlay.IsBusy = false;
        overlay.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = Key.Escape
        });
        Assert.Equal(1, cancelledCount);
        win.Close();
    }

    [Fact]
    public async Task AttendanceHistory_IncrementalLoadMorePaging_LoadsNextSliceCleanly()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseSvc = _provider.GetRequiredService<ICourseService>();
        var attendanceSvc = _provider.GetRequiredService<IAttendanceService>();

        var course = await courseSvc.CreateCourseAsync(
            new CourseInput("CSE 4302", "Software Architecture", 3.0, "Prof. Hadi", null),
            ct);

        var start = new DateOnly(2026, 1, 1);
        for (var i = 0; i < 55; i++)
        {
            await attendanceSvc.QuickMarkAttendanceAsync(
                course.Id,
                start.AddDays(i),
                AttendanceStatus.Present,
                AttendanceSessionType.Lecture,
                remarks: $"Session #{i + 1}",
                cancellationToken: ct);
        }

        var vm = _provider.GetRequiredService<AttendanceViewModel>();
        await vm.OnNavigatedToAsync();

        Assert.Equal(AttendanceViewModel.HistoryPageSize, vm.AttendanceHistory.Count);
        Assert.True(vm.HasMoreHistoryItems);

        await vm.LoadMoreHistoryAsync(ct);
        Assert.Equal(55, vm.AttendanceHistory.Count);
        Assert.False(vm.HasMoreHistoryItems);
    }

    [Fact]
    public async Task Notes_IncrementalLoadMorePaging_LoadsNextSliceCleanly()
    {
        var ct = TestContext.Current.CancellationToken;
        var noteSvc = _provider.GetRequiredService<INoteService>();

        for (var i = 0; i < 55; i++)
        {
            await noteSvc.CreateNoteAsync(
                new NoteInput(null, $"Lecture Note {i + 1:00}", $"Body paragraph for topic {i + 1}.", IsPinned: false),
                ct);
        }

        var vm = _provider.GetRequiredService<NotesViewModel>();
        await vm.OnNavigatedToAsync();

        Assert.Equal(NotesViewModel.NotesPageSize, vm.FilteredNotes.Count);
        Assert.True(vm.HasMoreNotes);

        await vm.LoadMoreNotesAsync(ct);
        Assert.Equal(55, vm.FilteredNotes.Count);
        Assert.False(vm.HasMoreNotes);
    }

    [Fact]
    public async Task AssignmentService_UpdateAssignmentStatus_NormalizesCompletedAliasToSubmitted()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseSvc = _provider.GetRequiredService<ICourseService>();
        var assignmentSvc = _provider.GetRequiredService<IAssignmentService>();

        var course = await courseSvc.CreateCourseAsync(
            new CourseInput("CSE 4399", "Capstone Project", 3.0, "Prof. Malik", null),
            ct);
        var created = await assignmentSvc.CreateAssignmentAsync(
            new AssignmentInput(course.Id, "Final Submission", null, new DateOnly(2026, 12, 20), TaskPriority.High, AssignmentStatus.Pending),
            ct);

        var updated = await assignmentSvc.UpdateAssignmentStatusAsync(created.Id, AssignmentStatus.Completed, ct);
        Assert.Equal(AssignmentStatus.Submitted, updated.Status);
    }
}
