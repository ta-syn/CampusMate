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
    public void ThemeService_TogglesBetweenLightAndDark_AndNotifiesSubscribers()
    {
        AppThemeMode? appliedTheme = null;
        var themeService = new ThemeService(mode => appliedTheme = mode);

        var notifications = new List<AppThemeMode>();
        themeService.ThemeChanged += mode => notifications.Add(mode);

        Assert.Equal(AppThemeMode.Light, themeService.CurrentTheme);
        Assert.False(themeService.IsDarkTheme);

        themeService.ToggleTheme();
        Assert.Equal(AppThemeMode.Dark, themeService.CurrentTheme);
        Assert.True(themeService.IsDarkTheme);
        Assert.Equal(AppThemeMode.Dark, appliedTheme);

        themeService.ToggleTheme();
        Assert.Equal(AppThemeMode.Light, themeService.CurrentTheme);
        Assert.False(themeService.IsDarkTheme);
        Assert.Equal([AppThemeMode.Dark, AppThemeMode.Light], notifications);
    }

    [Fact]
    public void MainViewModel_HasExpectedSidebarGroups_AndCommandsWork()
    {
        using var provider = CreateTestProvider();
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

        // Verify Theme Toggle Command & UI properties
        var changed = new HashSet<string?>();
        mainVm.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        Assert.False(mainVm.IsDarkTheme);
        Assert.Equal("Dark", mainVm.ThemeButtonLabel);
        Assert.Equal("IconMoon", mainVm.ThemeIconKey);

        mainVm.ToggleThemeCommand.Execute(null);

        Assert.True(mainVm.IsDarkTheme);
        Assert.Equal("Light", mainVm.ThemeButtonLabel);
        Assert.Equal("IconSun", mainVm.ThemeIconKey);
        Assert.Contains(nameof(MainViewModel.IsDarkTheme), changed);
        Assert.Contains(nameof(MainViewModel.ThemeButtonLabel), changed);

        // Verify Profile Shortcut Command
        mainVm.OpenProfileCommand.Execute(null);
        Assert.Equal(AppSection.Profile, mainVm.CurrentSection);
        Assert.IsType<ProfileViewModel>(mainVm.CurrentPage);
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

        var dashboardVm = provider.GetRequiredService<DashboardViewModel>();
        await dashboardVm.InitializationTask;

        // 1. Empty SQLite database exposes honest empty states (no hardcoded mock data)
        Assert.Equal("Welcome to CampusMate", dashboardVm.GreetingHeading);
        Assert.Equal(6, dashboardVm.SummaryMetrics.Count);
        Assert.Equal("0", dashboardVm.SummaryMetrics[0].Value);
        Assert.Equal("0", dashboardVm.SummaryMetrics[3].Value); // Pending Assignments
        Assert.Equal("0", dashboardVm.SummaryMetrics[4].Value); // Overdue Assignments
        Assert.Equal("0", dashboardVm.SummaryMetrics[5].Value); // Upcoming Exams
        Assert.Equal("N/A", dashboardVm.OverallAttendanceBadgeText);
        Assert.True(dashboardVm.HasNoClassesToday);
        Assert.True(dashboardVm.HasNoAttendanceData);
        Assert.True(dashboardVm.HasNoUpcomingAssignments);
        Assert.True(dashboardVm.HasNoUpcomingExams);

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

        await dashboardVm.LoadDashboardAsync(simulatedToday, ct);

        Assert.Contains("Nishan", dashboardVm.StudentContextLabel);
        Assert.Equal("1", dashboardVm.SummaryMetrics[0].Value); // 1 course
        Assert.Equal("1", dashboardVm.SummaryMetrics[1].Value); // 1 class today
        Assert.Equal("2", dashboardVm.SummaryMetrics[3].Value); // 2 active assignments (Pending + InProgress)
        Assert.Equal("1", dashboardVm.SummaryMetrics[4].Value); // 1 Overdue (Submitted excluded!)
        Assert.Equal("1", dashboardVm.SummaryMetrics[5].Value); // 1 Upcoming exam (Past Quiz excluded!)
        Assert.Equal("100%", dashboardVm.OverallAttendanceBadgeText);
        Assert.True(dashboardVm.HasClassesToday);
        Assert.True(dashboardVm.HasAttendanceOverview);
        Assert.True(dashboardVm.HasUpcomingAssignments);
        Assert.True(dashboardVm.HasUpcomingExams);
        Assert.Equal(2, dashboardVm.UpcomingAssignments.Count);
        Assert.Single(dashboardVm.UpcomingExams);
        Assert.Single(dashboardVm.DeadlineReminders); // 1 Overdue assignment reminder

        // Delete an active assignment and verify Dashboard refreshes accurately
        Assert.True(await assignmentSvc.DeleteAssignmentAsync(upcomingAssignment.Id, ct));
        await dashboardVm.LoadDashboardAsync(simulatedToday, ct);
        Assert.Equal("1", dashboardVm.SummaryMetrics[3].Value);
        Assert.Single(dashboardVm.UpcomingAssignments);

        // Settings theme switching stays verified
        var settingsVm = provider.GetRequiredService<SettingsViewModel>();
        settingsVm.SetDarkThemeCommand.Execute(null);
        Assert.True(settingsVm.IsDarkTheme);
        Assert.Contains("Dark Theme", settingsVm.ActiveThemeLabel);

        settingsVm.SetLightThemeCommand.Execute(null);
        Assert.True(settingsVm.IsLightTheme);
        Assert.Contains("Light Theme", settingsVm.ActiveThemeLabel);
    }
}