using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Headless.XUnit;
using CampusMate.Data;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using CampusMate.Views.Components.Charts;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

/// <summary>
/// Development Phase VI verification suite covering:
/// - D1 Windows native toast XML escaping &amp; PowerShell WinRT script generation
/// - D2 52-week study consistency heatmap &amp; course study-hours Donut analytics + headless UI rendering
/// - C4 RFC-5545 `.ics` calendar import parser &amp; RoutineViewModel end-to-end import persistence
/// </summary>
[Collection("AvaloniaUiState")]
public sealed class PhaseSixPolishAndAnalyticsTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _tempDbPath;
    private readonly ServiceProvider _provider;

    public PhaseSixPolishAndAnalyticsTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CampusMateTests", $"phase6_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _tempDbPath = Path.Combine(_tempDir, "campusmate_p6.db");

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
    public void ReminderScheduler_BuildsSafeEscapedWindowsToastScript()
    {
        var script = ReminderSchedulerService.BuildWindowsToastPowerShellScript(
            "Algorithms & <Graphs> \"Midterm\"",
            "Starts in 15m · Room <B-12>");

        Assert.Contains("ToastNotificationManager", script, StringComparison.Ordinal);
        Assert.Contains("Algorithms &amp; &lt;Graphs&gt; &quot;Midterm&quot;", script, StringComparison.Ordinal);
        Assert.Contains("Room &lt;B-12&gt;", script, StringComparison.Ordinal);
        Assert.DoesNotContain("<Graphs>", script, StringComparison.Ordinal);
    }

    [Fact]
    public void DashboardAnalytics_Computes52WeekHeatmap_And_CourseStudyHoursDistribution()
    {
        var today = new DateOnly(2026, 12, 1);
        var updatedStampUtc = today.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Local).ToUniversalTime();
        var c1 = new Course { Id = 1, CourseCode = "CSE 3101", CourseName = "Algorithms", CreditHours = 3.0, ColorHex = "#0EA5E9" };
        var c2 = new Course { Id = 2, CourseCode = "MAT 2201", CourseName = "Discrete Math", CreditHours = 3.0, ColorHex = "#8B5CF6" };

        var t1 = new StudyTask
        {
            Id = 1,
            CourseId = c1.Id,
            Course = c1,
            Title = "DP Practice",
            IsCompleted = true,
            EstimatedMinutes = 40,
            LoggedFocusMinutes = 75,
            UpdatedAt = updatedStampUtc
        };
        var t2 = new StudyTask
        {
            Id = 2,
            CourseId = c2.Id,
            Course = c2,
            Title = "Induction Proofs",
            IsCompleted = true,
            EstimatedMinutes = 45,
            LoggedFocusMinutes = 0,
            UpdatedAt = updatedStampUtc
        };
        var t3 = new StudyTask
        {
            Id = 3,
            CourseId = null,
            Title = "General Planning",
            IsCompleted = false,
            LoggedFocusMinutes = 30,
            UpdatedAt = updatedStampUtc
        };

        var items = new[]
        {
            ProductivityCalculator.ToStudyTaskListItem(t1, today),
            ProductivityCalculator.ToStudyTaskListItem(t2, today),
            ProductivityCalculator.ToStudyTaskListItem(t3, today)
        };

        var heatmap = DashboardAnalyticsCalculator.BuildStudyHeatmap(items, today, weeks: 52);
        Assert.Equal(52 * 7, heatmap.Count);
        Assert.Contains(heatmap, cell => cell.FocusMinutes > 0 || cell.CompletedTasks > 0);

        var coursesById = new Dictionary<int, Course> { [1] = c1, [2] = c2 };
        var shares = DashboardAnalyticsCalculator.BuildStudyHoursDistribution(items, coursesById);

        Assert.Equal(3, shares.Count);
        Assert.Equal("CSE 3101", shares[0].CourseCode);
        Assert.Equal(75, shares[0].Minutes);
        Assert.Equal(1.0, shares.Sum(s => s.ShareFraction), precision: 4);
    }

    [AvaloniaFact]
    public void StudyHoursDonutChart_And_52WeekHeatmap_RenderHeadlesslyWithoutCrash()
    {
        var shares = new[]
        {
            new CourseStudySharePoint(1, "CSE 3101", "Algorithms", 90, 0.6, "#0EA5E9"),
            new CourseStudySharePoint(2, "MAT 2201", "Linear Algebra", 60, 0.4, "#10B981")
        };

        var donut = new StudyHoursDonutChart
        {
            Width = 340,
            Height = 140,
            Items = shares
        };
        donut.Measure(new Size(340, 140));
        donut.Arrange(new Rect(0, 0, 340, 140));
        Assert.Equal(140, donut.DesiredSize.Height);

        var heatmapCells = DashboardAnalyticsCalculator.BuildStudyHeatmap([], new DateOnly(2026, 12, 1), weeks: 52);
        var heatmap = new StudyHeatmapControl
        {
            Width = 640,
            Height = 134,
            Cells = heatmapCells
        };
        heatmap.Measure(new Size(640, 134));
        heatmap.Arrange(new Rect(0, 0, 640, 134));
        Assert.Equal(364, heatmap.Cells.Count);
    }

    [Fact]
    public async Task IcsCalendarSerializer_And_RoutineViewModel_ImportIcsSchedules_Cleanly()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseSvc = _provider.GetRequiredService<ICourseService>();
        var routineSvc = _provider.GetRequiredService<IClassRoutineService>();

        var course = await courseSvc.CreateCourseAsync(
            new CourseInput("CSE 4205", "Compiler Design", 3.0, "Dr. Karim", null, ColorHex: "#3B82F6"),
            ct);

        var icsPayload = """
        BEGIN:VCALENDAR
        VERSION:2.0
        BEGIN:VEVENT
        DTSTART:20261207T093000
        DTEND:20261207T110000
        RRULE:FREQ=WEEKLY;BYDAY=MO,WE
        SUMMARY:[CSE 4205] Compiler Design (Lecture)
        LOCATION:Room 302\, Annex
        END:VEVENT
        BEGIN:VEVENT
        DTSTART:20261210T100000
        DTEND:20261210T113000
        SUMMARY:Exam: [CSE 4205] Midterm Exam
        LOCATION:Hall A
        END:VEVENT
        END:VCALENDAR
        """;

        var parsed = IcsCalendarSerializer.ParseIcsSchedules(icsPayload);
        Assert.Equal(2, parsed.Count);
        Assert.Equal("CSE 4205", parsed[0].CourseCodeHint);
        Assert.Equal(DayOfWeek.Monday, parsed[0].DayOfWeek);
        Assert.Equal(DayOfWeek.Wednesday, parsed[1].DayOfWeek);
        Assert.Equal("Room 302, Annex", parsed[0].Room);
        Assert.Equal(AttendanceSessionType.Lecture, parsed[0].SessionKind);

        var icsFile = Path.Combine(_tempDir, "semester_import.ics");
        await File.WriteAllTextAsync(icsFile, icsPayload, ct);

        var routineVm = _provider.GetRequiredService<RoutineViewModel>();
        await routineVm.OnNavigatedToAsync();

        var importedCount = await routineVm.ImportCalendarIcsAsync(icsFile, ct);
        Assert.Equal(2, importedCount);

        var saved = await routineSvc.GetAllSchedulesAsync(ct);
        Assert.Equal(2, saved.Count);
        Assert.All(saved, s => Assert.Equal(course.Id, s.CourseId));

        // Re-importing same file skips overlaps cleanly without duplicating slots
        var secondRun = await routineVm.ImportCalendarIcsAsync(icsFile, ct);
        Assert.Equal(0, secondRun);
        Assert.Equal(2, (await routineSvc.GetAllSchedulesAsync(ct)).Count);
    }
}
