using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using CampusMate.Views;
using CampusMate.Views.Components;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

[Collection("AvaloniaUiState")]
public sealed class GlobalSearchTests : IDisposable
{
    private readonly List<string> _tempDbPaths = [];

    private ServiceProvider CreateSeededProvider(out Course cseCourse, out Course mathCourse)
    {
        var tempDbPath = Path.Combine(
            Path.GetTempPath(),
            "CampusMateTests",
            $"global_search_{Guid.NewGuid():N}.db");
        _tempDbPaths.Add(tempDbPath);

        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, tempDbPath);
        var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync().GetAwaiter().GetResult();

        var auth = provider.GetRequiredService<IAuthService>();
        auth.RegisterAsync(new RegisterStudentInput(
            FullName: "Md. Ta-syn Islam Nishan",
            StudentId: "23-53919-3",
            Email: "23-53919-3@student.aiub.edu",
            Department: "Computer Science & Engineering",
            University: "American International University-Bangladesh (AIUB)",
            Semester: "Fall 2026 · 6th Semester",
            Password: "Password@123",
            ConfirmPassword: "Password@123")).GetAwaiter().GetResult();

        var courseService = provider.GetRequiredService<ICourseService>();
        cseCourse = courseService.CreateCourseAsync(new CourseInput(
            "CSE 3205",
            "Database Management Systems",
            3.0,
            "Dr. Rahman",
            "Relational normalization, SQL indexing, and ACID transactions.")).GetAwaiter().GetResult();
        mathCourse = courseService.CreateCourseAsync(new CourseInput(
            "MAT 2101",
            "Linear Algebra & Matrices",
            3.0,
            "Prof. Farida",
            "Vector spaces and 100% rigorous proofs.")).GetAwaiter().GetResult();

        var today = DateOnly.FromDateTime(DateTime.Today);

        provider.GetRequiredService<IClassRoutineService>().CreateScheduleAsync(
            new ClassScheduleInput(cseCourse.Id, DayOfWeek.Monday, new TimeOnly(9, 30), new TimeOnly(11, 0), "Lab 204 · Eng Wing"))
            .GetAwaiter().GetResult();

        provider.GetRequiredService<IAttendanceService>().CreateAttendanceAsync(
            new AttendanceInput(cseCourse.Id, today.AddDays(-1), AttendanceStatus.Present, "Normalization lab briefing"))
            .GetAwaiter().GetResult();

        provider.GetRequiredService<IAssignmentService>().CreateAssignmentAsync(
            new AssignmentInput(cseCourse.Id, "BCNF Schema Lab", "Normalize ER diagrams to BCNF.", today.AddDays(2), TaskPriority.High, AssignmentStatus.InProgress))
            .GetAwaiter().GetResult();

        provider.GetRequiredService<IExamService>().CreateExamAsync(
            new ExamInput(cseCourse.Id, "Database Midterm", ExamType.Midterm, today.AddDays(5), "Annex Room 401", "Focus on indexing and joins."))
            .GetAwaiter().GetResult();

        provider.GetRequiredService<INoteService>().CreateNoteAsync(
            new NoteInput(cseCourse.Id, "ডাটাবেস নরমালাইজেশন নোট", "100% lossless join and BCNF rules covered in Lab 204.", IsPinned: true))
            .GetAwaiter().GetResult();

        provider.GetRequiredService<IStudyPlannerService>().CreateTaskAsync(
            new StudyTaskInput("Practice SQL indexing queries", "Review B-Tree and Database recovery notes.", today.AddDays(1), TaskPriority.Medium, false))
            .GetAwaiter().GetResult();

        return provider;
    }

    public void Dispose()
    {
        foreach (var path in _tempDbPaths)
        {
            var dir = Path.GetDirectoryName(path);
            if (dir is not null && Directory.Exists(dir))
            {
                foreach (var file in Directory.GetFiles(dir, $"{Path.GetFileName(path)}*"))
                {
                    try { File.Delete(file); } catch { /* ignore cleanup races */ }
                }
            }
        }
    }

    [Fact]
    public async Task SearchAsync_MatchesAcrossAllSevenModules_AndReturnsBalancedResults()
    {
        var ct = TestContext.Current.CancellationToken;
        using var provider = CreateSeededProvider(out _, out _);
        var searchService = provider.GetRequiredService<IGlobalSearchService>();

        var broadCourseMatches = await searchService.SearchAsync("CSE 3205", 21, ct);
        Assert.Contains(broadCourseMatches, r => r.Section == AppSection.Courses && r.ModuleLabel == "Courses");
        Assert.Contains(broadCourseMatches, r => r.Section == AppSection.Routine && r.ModuleLabel == "Class Routine");
        Assert.Contains(broadCourseMatches, r => r.Section == AppSection.Attendance && r.ModuleLabel == "Attendance");
        Assert.Contains(broadCourseMatches, r => r.Section == AppSection.Assignments && r.ModuleLabel == "Assignments");
        Assert.Contains(broadCourseMatches, r => r.Section == AppSection.Exams && r.ModuleLabel == "Exams");
        Assert.Contains(broadCourseMatches, r => r.Section == AppSection.Notes && r.ModuleLabel == "Notes");

        var studyMatches = await searchService.SearchAsync("Database", 21, ct);
        Assert.Contains(studyMatches, r => r.Section == AppSection.StudyPlanner && r.ModuleLabel == "Study Planner");
        Assert.Contains(studyMatches, r => r.Section == AppSection.Exams && r.Title == "Database Midterm");

        var blankMatches = await searchService.SearchAsync("   ", 21, ct);
        Assert.Empty(blankMatches);
    }

    [Fact]
    public async Task SearchAsync_EscapesSqlWildcardsLiterally_AndSupportsBanglaUtf8Queries()
    {
        var ct = TestContext.Current.CancellationToken;
        using var provider = CreateSeededProvider(out _, out _);
        var searchService = provider.GetRequiredService<IGlobalSearchService>();

        // '%' must only match records literally containing '%', never act as a wildcard for everything
        var percentMatches = await searchService.SearchAsync("100%", 21, ct);
        Assert.Equal(2, percentMatches.Count);
        Assert.Contains(percentMatches, r => r.Section == AppSection.Courses && r.Title.Contains("MAT 2101", StringComparison.Ordinal));
        Assert.Contains(percentMatches, r => r.Section == AppSection.Notes && r.Title == "ডাটাবেস নরমালাইজেশন নোট");

        // Bengali UTF-8 substring query must match cleanly
        var banglaMatches = await searchService.SearchAsync("নরমালাইজেশন", 21, ct);
        var banglaHit = Assert.Single(banglaMatches);
        Assert.Equal(AppSection.Notes, banglaHit.Section);
        Assert.Equal("Pinned", banglaHit.BadgeText);
    }

    [Fact]
    public async Task MainViewModel_GlobalSearch_NavigatesToSelectedModule_Reopens_Clears_AndResetsOnLogout()
    {
        using var provider = CreateSeededProvider(out _, out _);
        var mainVm = provider.GetRequiredService<MainViewModel>();
        await mainVm.AuthInitializationTask;
        Assert.True(mainVm.IsAuthenticated);

        // Live query opens overlay and populates matches across modules
        mainVm.GlobalSearchText = "Lab 204";
        await mainVm.PendingGlobalSearchTask;

        Assert.True(mainVm.ShowGlobalSearchOverlay);
        Assert.False(mainVm.IsGlobalSearchBusy);
        Assert.False(mainVm.ShowGlobalSearchLoading);
        Assert.False(mainVm.ShowNoGlobalSearchResults);
        Assert.True(mainVm.HasGlobalSearchResults);
        Assert.Contains("matches across", mainVm.GlobalSearchSummary);

        var noteHit = Assert.Single(mainVm.GlobalSearchResults, r => r.Section == AppSection.Notes);
        mainVm.OpenGlobalSearchResultCommand.Execute(noteHit);

        Assert.False(mainVm.ShowGlobalSearchOverlay);
        Assert.Equal(AppSection.Notes, mainVm.CurrentSection);
        Assert.IsType<NotesViewModel>(mainVm.CurrentPage);

        // Reopening when search box still has query text restores live overlay
        mainVm.ReopenGlobalSearchCommand.Execute(null);
        await mainVm.PendingGlobalSearchTask;
        Assert.True(mainVm.ShowGlobalSearchOverlay);
        Assert.True(mainVm.HasGlobalSearchResults);

        // Non-matching query displays clean empty state
        mainVm.GlobalSearchText = "NonExistentQuantumCourse999";
        await mainVm.PendingGlobalSearchTask;
        Assert.True(mainVm.ShowGlobalSearchOverlay);
        Assert.False(mainVm.HasGlobalSearchResults);
        Assert.True(mainVm.ShowNoGlobalSearchResults);
        Assert.Equal("No matches found", mainVm.GlobalSearchSummary);

        // Clear button clears text, results, summary, and overlay
        mainVm.ClearGlobalSearchCommand.Execute(null);
        await mainVm.PendingGlobalSearchTask;
        Assert.Equal(string.Empty, mainVm.GlobalSearchText);
        Assert.False(mainVm.ShowGlobalSearchOverlay);
        Assert.Empty(mainVm.GlobalSearchResults);

        // Locking / Logout resets active global search query & results cleanly
        mainVm.GlobalSearchText = "Database";
        await mainVm.PendingGlobalSearchTask;
        Assert.True(mainVm.ShowGlobalSearchOverlay);

        mainVm.LogoutCommand.Execute(null);
        await mainVm.AuthInitializationTask;
        Assert.False(mainVm.IsAuthenticated);
        Assert.Equal(string.Empty, mainVm.GlobalSearchText);
        Assert.False(mainVm.ShowGlobalSearchOverlay);
        Assert.Empty(mainVm.GlobalSearchResults);
    }

    [AvaloniaFact]
    public async Task MainWindow_And_SearchField_RenderGlobalSearchOverlayCleanlyInBothThemesAndMinimumResize()
    {
        using var provider = CreateSeededProvider(out _, out _);
        var themeService = provider.GetRequiredService<IThemeService>();
        themeService.SetTheme(AppThemeMode.Dark);

        var mainVm = provider.GetRequiredService<MainViewModel>();
        await mainVm.AuthInitializationTask;

        var window = new MainWindow
        {
            DataContext = mainVm
        };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();

        mainVm.GlobalSearchText = "Database";
        await mainVm.PendingGlobalSearchTask;
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();

        Assert.True(mainVm.ShowGlobalSearchOverlay);
        Assert.True(mainVm.HasGlobalSearchResults);

        using (var darkFrame = window.CaptureRenderedFrame())
        {
            Assert.NotNull(darkFrame);
        }

        // Minimum MacBook resize (920x600) + Light theme
        themeService.SetTheme(AppThemeMode.Light);
        window.Width = 920;
        window.Height = 600;
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();

        using (var lightMinFrame = window.CaptureRenderedFrame())
        {
            Assert.NotNull(lightMinFrame);
        }

        // Test SearchField Clear button visibility and clearing behavior directly, and confirm zero Fluent2 inner borders leak
        var searchField = new SearchField
        {
            Placeholder = "Search notes..."
        };
        var clearBtn = searchField.FindControl<Button>("ClearSearchButton");
        Assert.NotNull(clearBtn);
        Assert.False(clearBtn.IsVisible);

        searchField.Text = "normalization";
        Assert.True(clearBtn.IsVisible);

        searchField.Text = string.Empty;
        Assert.False(clearBtn.IsVisible);

        window.Content = searchField;
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        var innerBox = searchField.FindControl<TextBox>("SearchTextBox");
        Assert.NotNull(innerBox);
        var borderElement = innerBox.GetVisualDescendants().OfType<Border>().FirstOrDefault(b => b.Name == "PART_BorderElement");
        Assert.NotNull(borderElement);
        Assert.Equal(Avalonia.Media.Brushes.Transparent, borderElement.Background);

        window.Close();
    }

    [AvaloniaFact]
    public async Task MainWindow_HandleShortcut_CmdOrCtrlKFocusesGlobalSearchAndReopensOverlayOnlyWhenAuthenticated()
    {
        using var provider = CreateSeededProvider(out _, out _);
        var mainVm = provider.GetRequiredService<MainViewModel>();
        await mainVm.AuthInitializationTask;
        Assert.True(mainVm.IsAuthenticated);

        var window = new MainWindow
        {
            DataContext = mainVm
        };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();

        // Populate search query, dismiss overlay, then verify Cmd+K and Ctrl+K reopen overlay & focus search bar
        mainVm.GlobalSearchText = "Database";
        await mainVm.PendingGlobalSearchTask;
        Assert.True(mainVm.ShowGlobalSearchOverlay);

        Assert.True(window.HandleShortcut(Key.Escape, KeyModifiers.None));
        Assert.False(mainVm.ShowGlobalSearchOverlay);

        Assert.True(window.HandleShortcut(Key.K, KeyModifiers.Meta));
        await mainVm.PendingGlobalSearchTask;
        Dispatcher.UIThread.RunJobs();
        Assert.True(mainVm.ShowGlobalSearchOverlay);

        var searchTextBox = window.GetVisualDescendants()
            .OfType<AppHeader>()
            .First()
            .GetVisualDescendants()
            .OfType<SearchField>()
            .First()
            .FindControl<TextBox>("SearchTextBox");
        Assert.NotNull(searchTextBox);
        Assert.True(searchTextBox.IsFocused);

        Assert.True(window.HandleShortcut(Key.Escape, KeyModifiers.None));
        Assert.False(mainVm.ShowGlobalSearchOverlay);

        Assert.True(window.HandleShortcut(Key.K, KeyModifiers.Control));
        await mainVm.PendingGlobalSearchTask;
        Dispatcher.UIThread.RunJobs();
        Assert.True(mainVm.ShowGlobalSearchOverlay);

        // When locked/unauthenticated, Cmd+K must do nothing
        mainVm.LogoutCommand.Execute(null);
        await mainVm.AuthInitializationTask;
        Assert.False(mainVm.IsAuthenticated);
        Assert.False(window.HandleShortcut(Key.K, KeyModifiers.Meta));
        Assert.False(mainVm.ShowGlobalSearchOverlay);

        window.Close();
    }

    [Fact]
    public async Task GlobalSearchService_SortsSchedulesChronologicallyByUniversityWeek_AndRaisesModuleCap()
    {
        var ct = TestContext.Current.CancellationToken;
        using var provider = CreateSeededProvider(out var cseCourse, out _);
        var routineSvc = provider.GetRequiredService<IClassRoutineService>();
        var noteSvc = provider.GetRequiredService<INoteService>();
        var searchSvc = provider.GetRequiredService<IGlobalSearchService>();

        // Insert Monday after Saturday/Sunday without overlapping seeded 09:30-11:00 Monday slot
        await routineSvc.CreateScheduleAsync(new ClassScheduleInput(
            cseCourse.Id, DayOfWeek.Monday, new TimeOnly(16, 0), new TimeOnly(17, 30), "Room Lab-401"), ct);
        await routineSvc.CreateScheduleAsync(new ClassScheduleInput(
            cseCourse.Id, DayOfWeek.Sunday, new TimeOnly(11, 0), new TimeOnly(12, 30), "Room Lab-401"), ct);
        await routineSvc.CreateScheduleAsync(new ClassScheduleInput(
            cseCourse.Id, DayOfWeek.Saturday, new TimeOnly(14, 0), new TimeOnly(15, 30), "Room Lab-401"), ct);

        var scheduleHits = await searchSvc.SearchAsync("Lab-401", maxResults: 10, cancellationToken: ct);
        Assert.Equal(3, scheduleHits.Count);
        Assert.Equal(["Sat", "Sun", "Mon"], scheduleHits.Select(r => r.BadgeText).ToArray());

        // Verify a single module with 8 matching notes surfaces > 6 results cleanly within limit
        for (var i = 1; i <= 8; i++)
        {
            await noteSvc.CreateNoteAsync(new NoteInput(cseCourse.Id, $"DeepSearchToken Note {i}", "Body text", false), ct);
        }

        var noteHits = await searchSvc.SearchAsync("DeepSearchToken", maxResults: 15, cancellationToken: ct);
        Assert.Equal(8, noteHits.Count);
    }

    [Fact]
    public async Task MainViewModel_OpenGlobalSearchResult_DeepLinksDirectlyToRecordInTargetModule()
    {
        var ct = TestContext.Current.CancellationToken;
        using var provider = CreateSeededProvider(out var cseCourse, out _);
        var noteSvc = provider.GetRequiredService<INoteService>();
        var assignSvc = provider.GetRequiredService<IAssignmentService>();

        var targetNote = await noteSvc.CreateNoteAsync(
            new NoteInput(cseCourse.Id, "ACID Isolation DeepLink", "Serializable snapshot notes", false), ct);
        var targetAssign = await assignSvc.CreateAssignmentAsync(
            new AssignmentInput(cseCourse.Id, "ER Diagram DeepLink", "Deliverable", new DateOnly(2026, 12, 20), TaskPriority.High, AssignmentStatus.Pending), ct);

        var mainVm = provider.GetRequiredService<MainViewModel>();
        await mainVm.AuthInitializationTask;

        var nav = provider.GetRequiredService<INavigationService>();
        mainVm.GlobalSearchText = "ACID Isolation DeepLink";
        await mainVm.PendingGlobalSearchTask;

        var noteHit = Assert.Single(mainVm.GlobalSearchResults);
        mainVm.OpenGlobalSearchResultCommand.Execute(noteHit);
        await nav.PendingNavigationTask;

        var notesVm = Assert.IsType<NotesViewModel>(mainVm.CurrentPage);
        Assert.True(notesVm.IsReaderOpen);
        Assert.Equal(targetNote.Id, notesVm.SelectedNoteReader?.Id);

        mainVm.GlobalSearchText = "ER Diagram DeepLink";
        await mainVm.PendingGlobalSearchTask;
        var assignHit = Assert.Single(mainVm.GlobalSearchResults);
        mainVm.OpenGlobalSearchResultCommand.Execute(assignHit);
        await nav.PendingNavigationTask;

        var assignmentsVm = Assert.IsType<AssignmentsViewModel>(mainVm.CurrentPage);
        Assert.True(assignmentsVm.IsDetailOpen);
        Assert.Equal(targetAssign.Id, assignmentsVm.SelectedAssignmentDetail?.Id);
    }
}
