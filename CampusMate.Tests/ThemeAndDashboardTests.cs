using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

[Collection("AvaloniaUiState")]
public sealed class ThemeAndDashboardTests : IDisposable
{
    private readonly List<string> _tempDbPaths = [];

    private ServiceProvider CreateTestProvider()
    {
        var tempDbPath = Path.Combine(
            Path.GetTempPath(),
            "CampusMateTests",
            $"theme_dash_{Guid.NewGuid():N}.db");
        _tempDbPaths.Add(tempDbPath);

        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, tempDbPath);
        var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync().GetAwaiter().GetResult();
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
    public void ThemeService_SupportsLightDarkAndLiveSystemSync_AndNotifiesSubscribers()
    {
        AppThemeMode? appliedTheme = null;
        var osIsDark = false;
        var themeService = new ThemeService(
            mode => appliedTheme = mode,
            () => osIsDark);

        var notifications = new List<AppThemeMode>();
        themeService.ThemeChanged += mode => notifications.Add(mode);

        // Fresh default resolves OS System mode cleanly
        Assert.Equal(AppThemeMode.System, themeService.CurrentTheme);
        Assert.True(themeService.IsSystemMode);
        Assert.False(themeService.IsDarkTheme);

        // Simulate live OS System switch Light -> Dark while synced to System
        osIsDark = true;
        themeService.NotifySystemThemeChanged();
        Assert.True(themeService.IsDarkTheme);
        Assert.Equal(AppThemeMode.Dark, themeService.EffectiveTheme);
        Assert.Single(notifications, AppThemeMode.System);

        // Cycle System -> Light -> Dark -> System cleanly
        themeService.ToggleTheme();
        Assert.Equal(AppThemeMode.Light, themeService.CurrentTheme);
        Assert.False(themeService.IsDarkTheme);
        Assert.Equal(AppThemeMode.Light, appliedTheme);

        themeService.ToggleTheme();
        Assert.Equal(AppThemeMode.Dark, themeService.CurrentTheme);
        Assert.True(themeService.IsDarkTheme);
        Assert.Equal(AppThemeMode.Dark, appliedTheme);

        themeService.ToggleTheme();
        Assert.Equal(AppThemeMode.System, themeService.CurrentTheme);
        Assert.True(themeService.IsDarkTheme); // OS is still Dark!

        Assert.Equal([AppThemeMode.System, AppThemeMode.Light, AppThemeMode.Dark, AppThemeMode.System], notifications);
    }

    [Fact]
    public async Task MainViewModel_HasExpectedSidebarGroups_AndCommandsWork()
    {
        var ct = TestContext.Current.CancellationToken;
        using var provider = CreateTestProvider();
        await provider.GetRequiredService<IAuthService>().RegisterAsync(new RegisterStudentInput(
            "Nishan", "2023-1", "nishan@uni.edu", "CSE", "Uni", "Fall 2026", "Pass123", "Pass123"), ct);

        var mainVm = provider.GetRequiredService<MainViewModel>();

        Assert.Equal(
            ["MAIN", "ACADEMICS", "PRODUCTIVITY", "SYSTEM"],
            mainVm.NavigationGroups.Select(g => g.GroupTitle).ToArray());

        var groupedSections = mainVm.NavigationGroups
            .SelectMany(g => g.Items)
            .Select(i => i.Section)
            .ToList();

        Assert.Equal(Enum.GetValues<AppSection>().Length, groupedSections.Count);
        foreach (var section in Enum.GetValues<AppSection>())
        {
            Assert.Contains(section, groupedSections);
        }

        // Verify Theme Commands & UI properties across Light, Dark & System
        var changed = new HashSet<string?>();
        mainVm.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        Assert.Equal(AppThemeMode.System, mainVm.CurrentThemeMode);
        Assert.Equal("System", mainVm.ThemeButtonLabel);
        Assert.Equal("IconSystem", mainVm.ThemeIconKey);

        mainVm.SetLightThemeCommand.Execute(null);
        Assert.Equal(AppThemeMode.Light, mainVm.CurrentThemeMode);
        Assert.False(mainVm.IsDarkTheme);
        Assert.Equal("Dark", mainVm.ThemeButtonLabel);
        Assert.Equal("IconMoon", mainVm.ThemeIconKey);

        mainVm.ToggleThemeCommand.Execute(null);
        Assert.Equal(AppThemeMode.Dark, mainVm.CurrentThemeMode);
        Assert.True(mainVm.IsDarkTheme);
        Assert.Equal("Light", mainVm.ThemeButtonLabel);
        Assert.Equal("IconSun", mainVm.ThemeIconKey);

        mainVm.SetSystemThemeCommand.Execute(null);
        Assert.Equal(AppThemeMode.System, mainVm.CurrentThemeMode);

        Assert.Contains(nameof(MainViewModel.CurrentThemeMode), changed);
        Assert.Contains(nameof(MainViewModel.IsDarkTheme), changed);
        Assert.Contains(nameof(MainViewModel.ThemeButtonLabel), changed);

        // Verify Profile Shortcut Command
        mainVm.OpenProfileCommand.Execute(null);
        Assert.Equal(AppSection.Profile, mainVm.CurrentSection);
        Assert.IsType<ProfileViewModel>(mainVm.CurrentPage);
    }

    [Fact]
    public async Task ThemeService_PersistsSelectedThemeAcrossFreshServiceProviders()
    {
        var tempDbPath = Path.Combine(
            Path.GetTempPath(),
            "CampusMateTests",
            $"theme_persist_{Guid.NewGuid():N}.db");
        _tempDbPaths.Add(tempDbPath);

        // Session 1 starts cleanly in System default and switches to Dark theme
        var s1 = new ServiceCollection();
        ServiceRegistration.ConfigureServices(s1, tempDbPath);
        await using (var p1 = s1.BuildServiceProvider())
        {
            await p1.GetRequiredService<IDatabaseInitializer>().InitializeAsync(TestContext.Current.CancellationToken);
            var theme1 = p1.GetRequiredService<IThemeService>();
            Assert.Equal(AppThemeMode.System, theme1.CurrentTheme);
            theme1.SetTheme(AppThemeMode.Dark);
            Assert.True(theme1.IsDarkTheme);
        }

        // Session 2 starts fresh against the same AppData path and restores Dark theme automatically
        var s2 = new ServiceCollection();
        ServiceRegistration.ConfigureServices(s2, tempDbPath);
        await using (var p2 = s2.BuildServiceProvider())
        {
            var theme2 = p2.GetRequiredService<IThemeService>();
            Assert.Equal(AppThemeMode.Dark, theme2.CurrentTheme);
            Assert.True(theme2.IsDarkTheme);

            // Switch to Light and verify persistence updates
            theme2.SetTheme(AppThemeMode.Light);
        }

        var s3 = new ServiceCollection();
        ServiceRegistration.ConfigureServices(s3, tempDbPath);
        await using (var p3 = s3.BuildServiceProvider())
        {
            var theme3 = p3.GetRequiredService<IThemeService>();
            Assert.Equal(AppThemeMode.Light, theme3.CurrentTheme);
            theme3.SetTheme(AppThemeMode.System);
        }

        var s4 = new ServiceCollection();
        ServiceRegistration.ConfigureServices(s4, tempDbPath);
        await using (var p4 = s4.BuildServiceProvider())
        {
            var theme4 = p4.GetRequiredService<IThemeService>();
            Assert.Equal(AppThemeMode.System, theme4.CurrentTheme);
        }
    }

    [Fact]
    public async Task DashboardAndSettingsViewModels_LoadRealSqliteDataAndThemeState()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var provider = CreateTestProvider();

        var studentSvc = provider.GetRequiredService<IStudentService>();
        var courseSvc = provider.GetRequiredService<ICourseService>();
        var routineSvc = provider.GetRequiredService<IClassRoutineService>();
        var attendanceSvc = provider.GetRequiredService<IAttendanceService>();
        var assignmentSvc = provider.GetRequiredService<IAssignmentService>();
        var examSvc = provider.GetRequiredService<IExamService>();
        var noteSvc = provider.GetRequiredService<INoteService>();
        var studySvc = provider.GetRequiredService<IStudyPlannerService>();

        var dashboardVm = provider.GetRequiredService<DashboardViewModel>();
        await dashboardVm.InitializationTask;

        // 1. Empty SQLite database exposes honest empty states (no hardcoded mock data)
        Assert.Equal("Welcome to CampusMate", dashboardVm.GreetingHeading);
        Assert.Equal(8, dashboardVm.SummaryMetrics.Count);
        Assert.Equal("0", dashboardVm.SummaryMetrics[0].Value);
        Assert.Equal("0", dashboardVm.SummaryMetrics[3].Value); // Pending Assignments
        Assert.Equal("0", dashboardVm.SummaryMetrics[4].Value); // Overdue Assignments
        Assert.Equal("0", dashboardVm.SummaryMetrics[5].Value); // Upcoming Exams
        Assert.Equal("0", dashboardVm.SummaryMetrics[6].Value); // Study Notes
        Assert.Equal("N/A", dashboardVm.SummaryMetrics[7].Value); // Study Progress (0 tasks => N/A)
        Assert.Equal("N/A", dashboardVm.OverallAttendanceBadgeText);
        Assert.True(dashboardVm.HasNoClassesToday);
        Assert.True(dashboardVm.HasNoAttendanceData);
        Assert.True(dashboardVm.HasNoUpcomingAssignments);
        Assert.True(dashboardVm.HasNoUpcomingExams);
        Assert.True(dashboardVm.HasNoRecentNotes);
        Assert.True(dashboardVm.HasNoStudyOverviewTasks);

        // 2. Seed real records across all modules and refresh Dashboard
        await studentSvc.CreateProfileAsync(
            new StudentInput("Nishan", "2023-1", "nishan@uni.edu", "CSE", "Uni", "Fall 2026"), ct);
        var c1 = await courseSvc.CreateCourseAsync(
            new CourseInput("CSE 3101", "Software Engineering", 3.0, "Dr. Rahman", null), ct);

        var simulatedToday = new DateTime(2026, 11, 28, 10, 0, 0); // Saturday 10:00 AM
        var todayDate = DateOnly.FromDateTime(simulatedToday);

        await routineSvc.CreateScheduleAsync(
            new ClassScheduleInput(c1.Id, DayOfWeek.Saturday, new TimeOnly(9, 0), new TimeOnly(10, 30), "Room 402"), ct);
        await attendanceSvc.CreateAttendanceAsync(
            new AttendanceInput(c1.Id, todayDate, AttendanceStatus.Present, null), ct);

        // Overdue Pending assignment + Submitted past-due assignment (must be excluded from Overdue count) + upcoming assignment
        await assignmentSvc.CreateAssignmentAsync(
            new AssignmentInput(c1.Id, "Overdue ER Diagram", null, todayDate.AddDays(-1), TaskPriority.High, AssignmentStatus.Pending), ct);
        await assignmentSvc.CreateAssignmentAsync(
            new AssignmentInput(c1.Id, "Old Submitted Proposal", null, todayDate.AddDays(-3), TaskPriority.Low, AssignmentStatus.Submitted), ct);
        var upcomingAssignment = await assignmentSvc.CreateAssignmentAsync(
            new AssignmentInput(c1.Id, "UI Prototype", null, todayDate.AddDays(2), TaskPriority.Medium, AssignmentStatus.InProgress), ct);

        // Upcoming Midterm (+3 days) + Past Class Test (-2 days, must be excluded from UpcomingExams)
        await examSvc.CreateExamAsync(
            new ExamInput(c1.Id, "Midterm Exam", ExamType.Midterm, todayDate.AddDays(3), "Hall B", null), ct);
        await examSvc.CreateExamAsync(
            new ExamInput(c1.Id, "Past Quiz", ExamType.Quiz, todayDate.AddDays(-2), "Room 101", null), ct);

        // Notes (1 pinned course note + 1 independent note)
        await noteSvc.CreateNoteAsync(
            new NoteInput(c1.Id, "MVVM Pattern Summary", "ViewModels notify Views via INotifyPropertyChanged.", IsPinned: true), ct);
        await noteSvc.CreateNoteAsync(
            new NoteInput(null, "General Study Checklist", "Weekly preparation goals.", IsPinned: false), ct);

        // Study Tasks (1 completed today, 1 pending today, 1 overdue, 1 completed earlier => 2/4 = 50%)
        var todayPendingTask = await studySvc.CreateTaskAsync(
            new StudyTaskInput("Review DI Lifetimes", "Singleton vs Transient.", todayDate, TaskPriority.High, IsCompleted: false), ct);
        await studySvc.CreateTaskAsync(
            new StudyTaskInput("Finish Reading Ch. 3", null, todayDate, TaskPriority.Medium, IsCompleted: true), ct);
        await studySvc.CreateTaskAsync(
            new StudyTaskInput("Past Due Drill", null, todayDate.AddDays(-2), TaskPriority.High, IsCompleted: false), ct);
        await studySvc.CreateTaskAsync(
            new StudyTaskInput("Completed Undated Note Sync", null, null, TaskPriority.Low, IsCompleted: true), ct);

        await dashboardVm.LoadDashboardAsync(simulatedToday, ct);

        Assert.Contains("Nishan", dashboardVm.StudentContextLabel);
        Assert.Equal("1", dashboardVm.SummaryMetrics[0].Value); // 1 course
        Assert.Equal("1", dashboardVm.SummaryMetrics[1].Value); // 1 class today
        Assert.Equal("2", dashboardVm.SummaryMetrics[3].Value); // 2 active assignments (Pending + InProgress)
        Assert.Equal("1", dashboardVm.SummaryMetrics[4].Value); // 1 Overdue (Submitted excluded!)
        Assert.Equal("1", dashboardVm.SummaryMetrics[5].Value); // 1 Upcoming exam (Past Quiz excluded!)
        Assert.Equal("2", dashboardVm.SummaryMetrics[6].Value); // 2 Study Notes
        Assert.Equal("50%", dashboardVm.SummaryMetrics[7].Value); // 2/4 Study Tasks completed = 50%
        Assert.Equal("100%", dashboardVm.OverallAttendanceBadgeText);
        Assert.Equal("50%", dashboardVm.StudySummaryBadgeText);
        Assert.Equal(50, dashboardVm.StudyCompletionProgressValue);
        Assert.True(dashboardVm.HasClassesToday);
        Assert.True(dashboardVm.HasAttendanceOverview);
        Assert.True(dashboardVm.HasUpcomingAssignments);
        Assert.True(dashboardVm.HasUpcomingExams);
        Assert.True(dashboardVm.HasRecentNotes);
        Assert.True(dashboardVm.HasStudyOverviewTasks);
        Assert.Equal(2, dashboardVm.UpcomingAssignments.Count);
        Assert.Single(dashboardVm.UpcomingExams);
        Assert.Single(dashboardVm.DeadlineReminders); // 1 Overdue assignment reminder
        Assert.Equal(2, dashboardVm.RecentNotes.Count);
        Assert.Equal("General Study Checklist", dashboardVm.RecentNotes[0].Title); // Most recently created/updated note first
        Assert.Equal(2, dashboardVm.TodayStudyTasks.Count); // Incomplete Today task first, completed Today task below
        Assert.False(dashboardVm.TodayStudyTasks[0].IsCompleted);
        Assert.True(dashboardVm.TodayStudyTasks[1].IsCompleted);
        Assert.Equal(2, dashboardVm.UpcomingStudyTasks.Count); // Overdue + Today incomplete study tasks

        // Delete an active assignment & complete Today's pending study task, verify Dashboard refreshes accurately
        Assert.True(await assignmentSvc.DeleteAssignmentAsync(upcomingAssignment.Id, ct));
        await studySvc.SetTaskCompletionAsync(todayPendingTask.Id, true, ct);
        await dashboardVm.LoadDashboardAsync(simulatedToday, ct);
        Assert.Equal("1", dashboardVm.SummaryMetrics[3].Value);
        Assert.Single(dashboardVm.UpcomingAssignments);
        Assert.Equal("75%", dashboardVm.SummaryMetrics[7].Value);
        Assert.Equal("75%", dashboardVm.StudySummaryBadgeText);
        Assert.All(dashboardVm.TodayStudyTasks, t => Assert.True(t.IsCompleted));
        Assert.Single(dashboardVm.UpcomingStudyTasks);

        // Settings release version, local storage paths & theme switching stay verified
        var settingsVm = provider.GetRequiredService<SettingsViewModel>();
        Assert.Equal("1.2.0", settingsVm.AppVersion);
        Assert.EndsWith(".prefs.json", settingsVm.PreferencesPath, StringComparison.OrdinalIgnoreCase);
        settingsVm.SetDarkThemeCommand.Execute(null);
        Assert.Equal(AppThemeMode.Dark, settingsVm.CurrentThemeMode);
        Assert.True(settingsVm.IsDarkTheme);
        Assert.Equal("Obsidian Dark (#09090B)", settingsVm.ActiveThemeLabel);

        settingsVm.SetLightThemeCommand.Execute(null);
        Assert.Equal(AppThemeMode.Light, settingsVm.CurrentThemeMode);
        Assert.True(settingsVm.IsLightTheme);
        Assert.Equal("Obsidian Light (#F7F7F8)", settingsVm.ActiveThemeLabel);

        settingsVm.SetSystemThemeCommand.Execute(null);
        Assert.Equal(AppThemeMode.System, settingsVm.CurrentThemeMode);
        Assert.StartsWith("System ·", settingsVm.ActiveThemeLabel);
    }

    [Fact]
    public void AcademicDeadlinesCalculator_BuildInAppReminders_PrioritizesTodayExamOverManyOverdueAssignments()
    {
        var today = new DateOnly(2026, 12, 10);
        var course = new Course { Id = 1, CourseCode = "CSE 401", CourseName = "Compilers" };
        var overdueAssignments = Enumerable.Range(1, 7)
            .Select(i => AcademicDeadlinesCalculator.ToAssignmentListItem(
                new Assignment
                {
                    Id = i,
                    CourseId = 1,
                    Course = course,
                    Title = $"Old Overdue Assignment {i}",
                    DueDate = today.AddDays(-i).ToDateTime(TimeOnly.MinValue),
                    Priority = TaskPriority.High,
                    Status = AssignmentStatus.Pending
                },
                today))
            .ToList();

        var examToday = AcademicDeadlinesCalculator.ToExamListItem(
            new Exam
            {
                Id = 99,
                CourseId = 1,
                Course = course,
                Title = "Final Examination",
                ExamType = ExamType.Final,
                ExamDate = today.ToDateTime(new TimeOnly(9, 0)),
                Location = "Annex 302"
            },
            today);

        var reminders = AcademicDeadlinesCalculator.BuildInAppReminders(
            overdueAssignments,
            [examToday],
            maxCount: 5);

        Assert.Equal(5, reminders.Count);
        Assert.Equal("EXAM TODAY", reminders[0].CategoryBadge);
        Assert.Equal("Final Examination", reminders[0].Title);
    }
}
