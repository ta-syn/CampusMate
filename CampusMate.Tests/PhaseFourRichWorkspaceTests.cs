using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CampusMate.Data;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using CampusMate.Views.Components;
using CampusMate.Views.Components.Charts;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

/// <summary>
/// Phase IV verification suite covering rich schema extensions, RFC-5545 .ics export,
/// persistent Pomodoro Focus Timer, native Markdown AST &amp; #tag snippet search,
/// Notification Center inbox &amp; snooze/dismiss, native vector analytics charts,
/// SHA-256 verified update downloader (valid + tampered checksum rejection), and Command Palette (> actions).
/// </summary>
[Collection("AvaloniaUiState")]
public sealed class PhaseFourRichWorkspaceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _tempDbPath;
    private readonly ServiceProvider _provider;

    public PhaseFourRichWorkspaceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CampusMateTests", $"phase4_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _tempDbPath = Path.Combine(_tempDir, "campusmate_p4.db");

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
    public async Task RichWorkspaceSchema_CourseColors_SessionKinds_TimedDeadlines_And_LongTaggedNotes_Persist()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseSvc = _provider.GetRequiredService<ICourseService>();
        var routineSvc = _provider.GetRequiredService<IClassRoutineService>();
        var assignmentSvc = _provider.GetRequiredService<IAssignmentService>();
        var examSvc = _provider.GetRequiredService<IExamService>();
        var noteSvc = _provider.GetRequiredService<INoteService>();

        var course = await courseSvc.CreateCourseAsync(new CourseInput(
            "CSE 4201",
            "Computer Graphics",
            3.0,
            "Dr. Sen",
            "Shaders & rendering",
            ColorHex: "#8b5cf6"), ct);
        Assert.Equal("#8B5CF6", course.ColorHex);

        var sched = await routineSvc.CreateScheduleAsync(new ClassScheduleInput(
            course.Id, DayOfWeek.Monday, new TimeOnly(10, 0), new TimeOnly(11, 30), "Lab 502", AttendanceSessionType.Lab), ct);
        Assert.Equal(AttendanceSessionType.Lab, sched.SessionKind);

        var assignment = await assignmentSvc.CreateAssignmentAsync(new AssignmentInput(
            course.Id, "Raytracer", null, new DateOnly(2026, 12, 10), TaskPriority.High, AssignmentStatus.Pending,
            DueTime: new TimeOnly(23, 59)), ct);
        Assert.Equal(new TimeOnly(23, 59), assignment.DueTime);

        var exam = await examSvc.CreateExamAsync(new ExamInput(
            course.Id, "Final Practical", ExamType.Practical, new DateOnly(2026, 12, 22), "Hall C", null,
            StartTime: new TimeOnly(14, 0), DurationMinutes: 120), ct);
        Assert.Equal(new TimeOnly(14, 0), exam.StartTime);
        Assert.Equal(120, exam.DurationMinutes);

        // Long 18,000-char Markdown note (> old 10k limit) + #tags filtering
        var longBody = "# Rendering Pipeline\n- [x] Clipping & Rasterization\n\n" + new string('A', 17_500) + " PhongReflectionKeyword end";
        var note = await noteSvc.CreateNoteAsync(new NoteInput(
            course.Id,
            "Graphics Master Sheet",
            longBody,
            IsPinned: true,
            Tags: "Final, #Shaders #final #math"), ct);

        Assert.Equal("#final #shaders #math", note.Tags);

        var filtered = await noteSvc.GetNotesAsync(
            searchText: "PhongReflectionKeyword",
            courseFilter: null,
            pinFilter: NotePinFilter.All,
            sortBy: NoteSortOption.RecentlyUpdated,
            tagFilter: "shaders",
            cancellationToken: ct);

        Assert.Single(filtered);
        Assert.Contains("PhongReflectionKeyword", filtered[0].ContentPreview, StringComparison.Ordinal);
        Assert.True(filtered[0].HasTags);
    }

    [Fact]
    public async Task IcsCalendarSerializer_GeneratesValidRfc5545EventsWithEscaping()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseSvc = _provider.GetRequiredService<ICourseService>();
        var routineSvc = _provider.GetRequiredService<IClassRoutineService>();

        var course = await courseSvc.CreateCourseAsync(new CourseInput("CSE 3102", "Algorithms; Part I, Graph", 3.0, null, null), ct);
        await routineSvc.CreateScheduleAsync(new ClassScheduleInput(
            course.Id, DayOfWeek.Wednesday, new TimeOnly(9, 30), new TimeOnly(11, 0), "Room 301, North", AttendanceSessionType.Lecture), ct);

        var schedules = await routineSvc.GetAllSchedulesAsync(ct);
        var assign = new AssignmentListItem(
            new Assignment { Id = 12, CourseId = course.Id, Course = course, Title = "Submit HW1", DueDate = new DateTime(2026, 12, 10), DueTime = new TimeOnly(18, 0), Priority = TaskPriority.High, Status = AssignmentStatus.Pending },
            new DateOnly(2026, 12, 10), false, false, 5, AssignmentDeadlineState.DueSoon, "Due Soon", SemanticTone.Warning, "Pending", SemanticTone.Warning, "High", SemanticTone.Danger);
        var exam = AcademicDeadlinesCalculator.ToExamListItem(
            new Exam { Id = 7, CourseId = course.Id, Course = course, Title = "Midterm", ExamType = ExamType.Midterm, ExamDate = new DateTime(2026, 12, 15), StartTime = new TimeOnly(10, 0), DurationMinutes = 90, Location = "Room 101" },
            new DateOnly(2026, 12, 5));

        var ics = IcsCalendarSerializer.SerializeAcademicCalendar(schedules, [assign], [exam], new DateOnly(2026, 12, 1));
        Assert.Contains("BEGIN:VCALENDAR\r\n", ics, StringComparison.Ordinal);
        Assert.Contains("RRULE:FREQ=WEEKLY;BYDAY=WE\r\n", ics, StringComparison.Ordinal);
        Assert.Contains(@"Algorithms\; Part I\, Graph", ics, StringComparison.Ordinal);
        Assert.Contains("DTSTART:20261210T180000\r\n", ics, StringComparison.Ordinal);
        Assert.Contains("DTEND:20261215T113000\r\n", ics, StringComparison.Ordinal);
        Assert.Contains("END:VCALENDAR\r\n", ics, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FocusTimerService_CompletingPomodoroSession_LogsMinutesToLinkedStudyTask()
    {
        var ct = TestContext.Current.CancellationToken;
        var plannerSvc = _provider.GetRequiredService<IStudyPlannerService>();
        using var focusSvc = _provider.GetRequiredService<IFocusTimerService>();

        var task = await plannerSvc.CreateTaskAsync(new StudyTaskInput("Revise Trees & Graphs", null, DateOnly.FromDateTime(DateTime.Today), TaskPriority.High, false, EstimatedMinutes: 50), ct);

        int? completedMinutes = null;
        focusSvc.SessionCompleted += (_, mins) => completedMinutes = mins;

        focusSvc.Start(FocusSessionMode.Focus, customMinutes: 25, linkedTaskId: task.Id, linkedTaskTitle: task.Title);
        Assert.True(focusSvc.CurrentState.IsRunning);
        focusSvc.Pause();
        Assert.True(focusSvc.CurrentState.IsPaused);
        focusSvc.Resume();
        Assert.True(focusSvc.CurrentState.IsRunning);

        await focusSvc.AdvanceTickAsync(25 * 60, ct);

        Assert.Equal(25, completedMinutes);
        Assert.Equal(FocusTimerState.Completed, focusSvc.CurrentState.State);
        Assert.Equal(1, focusSvc.CurrentState.CompletedFocusSessionsToday);

        var updatedTask = await plannerSvc.GetTaskByIdAsync(task.Id, cancellationToken: ct);
        Assert.NotNull(updatedTask);
        Assert.Equal(25, updatedTask.LoggedFocusMinutes);
    }

    [Fact]
    public async Task MarkdownBlockParser_ParsesHeadingsChecklistsQuotesCodeAndInlines()
    {
        var md = """
        # Lecture Summary
        ## Key Theorems
        - [x] Verify **base case** works
        - [ ] Prove *inductive* step with `O(n log n)`
        > Always verify corner cases cleanly.
        1. First step
        ```csharp
        Console.WriteLine("Hello");
        ```
        ---
        Final ***bold italic*** paragraph.
        """;

        var blocks = MarkdownBlockParser.Parse(md);
        Assert.Contains(blocks, b => b is MarkdownHeadingBlock { Level: 1 });
        Assert.Contains(blocks, b => b is MarkdownHeadingBlock { Level: 2 });
        Assert.Contains(blocks, b => b is MarkdownChecklistBlock { IsChecked: true });
        Assert.Contains(blocks, b => b is MarkdownChecklistBlock { IsChecked: false } cb &&
            cb.Inlines.Any(i => i.Kind == MarkdownInlineKind.InlineCode && i.Text == "O(n log n)"));
        Assert.Contains(blocks, b => b is MarkdownQuoteBlock);
        Assert.Contains(blocks, b => b is MarkdownNumberedBlock { NumberLabel: "1." });
        Assert.Contains(blocks, b => b is MarkdownCodeBlock { Language: "csharp" });
        Assert.Contains(blocks, b => b is MarkdownHorizontalRuleBlock);
        Assert.Contains(blocks, b => b is MarkdownParagraphBlock pb && pb.Inlines.Any(i => i.Kind == MarkdownInlineKind.BoldItalic));
    }

    [Fact]
    public async Task ReminderScheduler_GeneratesDeduplicatedAlerts_AndSupportsSnoozeAndDismiss()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseSvc = _provider.GetRequiredService<ICourseService>();
        var routineSvc = _provider.GetRequiredService<IClassRoutineService>();
        var assignmentSvc = _provider.GetRequiredService<IAssignmentService>();
        var attendanceSvc = _provider.GetRequiredService<IAttendanceService>();
        var scheduler = _provider.GetRequiredService<IReminderSchedulerService>();

        var nowLocal = new DateTime(2026, 12, 7, 9, 0, 0); // Monday 09:00 AM
        var course = await courseSvc.CreateCourseAsync(new CourseInput("CSE 4100", "Software Design", 3.0, null, null, TargetAttendancePercent: 80), ct);
        await routineSvc.CreateScheduleAsync(new ClassScheduleInput(course.Id, DayOfWeek.Monday, new TimeOnly(9, 20), new TimeOnly(10, 50), "Room 404"), ct);
        await assignmentSvc.CreateAssignmentAsync(new AssignmentInput(course.Id, "UML Diagram", null, new DateOnly(2026, 12, 7), TaskPriority.High, AssignmentStatus.Pending), ct);
        await attendanceSvc.CreateAttendanceAsync(new AttendanceInput(course.Id, new DateOnly(2026, 12, 6), AttendanceStatus.Absent, null), ct);

        await scheduler.RefreshAcademicRemindersAsync(nowLocal, ct);
        var items = scheduler.VisibleNotifications;
        Assert.True(items.Count >= 3);
        Assert.Contains(items, n => n.Category == NotificationCategory.ClassStarting);
        Assert.Contains(items, n => n.Category == NotificationCategory.AssignmentDeadline);
        Assert.Contains(items, n => n.Category == NotificationCategory.AttendanceAlert);

        var first = items[0];
        var utcNow = new DateTimeOffset(DateTime.SpecifyKind(nowLocal, DateTimeKind.Local)).ToUniversalTime();
        scheduler.Snooze(first.Id, TimeSpan.FromMinutes(30), utcNow);
        Assert.DoesNotContain(scheduler.VisibleNotifications, n => n.Id == first.Id);

        var second = scheduler.VisibleNotifications[0];
        scheduler.Dismiss(second.Id);
        await scheduler.RefreshAcademicRemindersAsync(nowLocal, ct);
        Assert.DoesNotContain(scheduler.VisibleNotifications, n => n.Id == second.Id);
    }

    [Fact]
    public async Task AppUpdateService_DownloadAndVerify_AcceptsMatchingSha256_AndDeletesCorruptMismatch()
    {
        var ct = TestContext.Current.CancellationToken;
        var installerBytes = Encoding.UTF8.GetBytes("FAKE_CAMPUSMATE_INSTALLER_PAYLOAD_v2.0.0");
        var validSha256 = Convert.ToHexString(SHA256.HashData(installerBytes)).ToLowerInvariant();
        var sumsValid = $"{validSha256}  CampusMate-2.0.0-macOS-arm64.dmg\n";
        var sumsTampered = $"{new string('f', 64)}  CampusMate-2.0.0-macOS-arm64.dmg\n";

        var releaseJson = """
        {
          "tag_name": "v2.0.0",
          "name": "CampusMate v2.0.0",
          "html_url": "https://github.com/ta-syn/CampusMate/releases/tag/v2.0.0",
          "assets": [
            { "name": "CampusMate-2.0.0-macOS-arm64.dmg", "browser_download_url": "https://github.com/ta-syn/CampusMate/releases/download/v2.0.0/CampusMate-2.0.0-macOS-arm64.dmg", "state": "uploaded" },
            { "name": "SHA256SUMS.txt", "browser_download_url": "https://github.com/ta-syn/CampusMate/releases/download/v2.0.0/SHA256SUMS.txt", "state": "uploaded" }
          ]
        }
        """;

        var serveTampered = false;
        var handler = new StubUpdateHandler(req =>
        {
            var url = req.RequestUri!.ToString();
            if (url.Contains("api.github.com", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(releaseJson, Encoding.UTF8, "application/json") };
            }

            if (url.EndsWith("SHA256SUMS.txt", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(serveTampered ? sumsTampered : sumsValid, Encoding.UTF8, "text/plain") };
            }

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(installerBytes) };
        });

        using var updater = new AppUpdateService(new StubAppInfoService("1.0.0"), handler, OSPlatform.OSX, Architecture.Arm64);
        var checkResult = await updater.CheckForUpdatesAsync(isUserInitiated: true, ct);
        Assert.Equal(AppUpdateStatus.UpdateAvailable, checkResult.Status);

        var downloadDir = Path.Combine(_tempDir, "UpdateTest");
        var verified = await updater.DownloadAndVerifyUpdateAsync(downloadDir, cancellationToken: ct);
        Assert.Equal(AppUpdateDownloadStatus.VerifiedReady, verified.Status);
        Assert.True(verified.ChecksumVerified);
        Assert.NotNull(verified.DownloadedFilePath);
        Assert.True(File.Exists(verified.DownloadedFilePath));

        // Now verify corrupt payload / mismatched checksum deletes any partial file cleanly
        serveTampered = true;
        var downloadDir2 = Path.Combine(_tempDir, "UpdateTestTampered");
        var tampered = await updater.DownloadAndVerifyUpdateAsync(downloadDir2, cancellationToken: ct);
        Assert.Equal(AppUpdateDownloadStatus.VerificationFailed, tampered.Status);
        Assert.False(tampered.ChecksumVerified);
        Assert.Empty(Directory.GetFiles(downloadDir2));
    }

    [Fact]
    public async Task CommandPalette_And_DataExportService_ExecuteQuickActionsAndBuildHtmlReport()
    {
        var ct = TestContext.Current.CancellationToken;
        var mainVm = _provider.GetRequiredService<MainViewModel>();
        await mainVm.AuthInitializationTask;
        var authSvc = _provider.GetRequiredService<IAuthService>();
        await authSvc.RegisterAsync(new RegisterStudentInput("Nishan Rahman", "23-53919-3", "nishan@aiub.edu", "CSE", "AIUB", "Fall 2026", "Pass1234", "Pass1234"), ct);

        mainVm.GlobalSearchText = "> focus";
        await mainVm.PendingGlobalSearchTask;
        Assert.True(mainVm.ShowGlobalSearchOverlay);
        Assert.Contains(mainVm.GlobalSearchResults, r => r.CommandActionKey == "act:focus-25");

        mainVm.MoveGlobalSearchSelection(0);
        Assert.True(mainVm.ExecuteSelectedGlobalSearchResult());
        Assert.True(mainVm.FocusTimer.IsRunning);

        var exportSvc = _provider.GetRequiredService<IDataExportService>();
        var html = exportSvc.BuildAcademicReportHtml(
            authSvc.CurrentStudent,
            null,
            new GpaSummaryMetrics(3.85, "3.85 / 4.00", 12, 4, 4, "4 courses", SemanticTone.Success),
            [], [], [], []);
        Assert.Contains("Nishan Rahman", html, StringComparison.Ordinal);
        Assert.Contains("3.85 / 4.00", html, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public void PhaseFourChartsAndMarkdownComponents_RenderCleanlyInHeadlessMode()
    {
        var bars = new List<AttendanceBarPoint>
        {
            new(1, "CSE3101", "Algorithms", 88.5, 75.0, 16, "#0EA5E9", true),
            new(2, "CSE3102", "Databases", 66.7, 75.0, 12, "#F43F5E", false)
        };
        var cells = DashboardAnalyticsCalculator.BuildStudyHeatmap([], new DateOnly(2026, 12, 7), 16);
        var workload = new List<WorkloadDayPoint>
        {
            new(new DateOnly(2026, 12, 7), "Dec 7", 2, 1, 3, true),
            new(new DateOnly(2026, 12, 8), "Dec 8", 1, 0, 1, false)
        };

        var panel = new StackPanel
        {
            Width = 760,
            Spacing = 12,
            Children =
            {
                new AttendanceTrendChart { Items = bars },
                new StudyHeatmapControl { Cells = cells },
                new WorkloadTimelineChart { Points = workload },
                new MarkdownNoteView { MarkdownText = "# Hello **World**\n- [x] Checklist `test`" },
                new RoutineTimeGrid()
            }
        };

        var window = new Window { Width = 800, Height = 700, Content = panel };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        using var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        window.Close();
    }

    private sealed class StubAppInfoService : IAppInfoService
    {
        public StubAppInfoService(string version) => Version = version;
        public string ApplicationName => "CampusMate";
        public string Subtitle => "Test";
        public string PhaseStatus => "Phase IV";
        public string Version { get; }
        public string TargetFramework => ".NET 10.0";
        public string UiFramework => "Avalonia 11.3";
        public string RuntimePlatform => "macOS";
    }

    private sealed class StubUpdateHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;
        public StubUpdateHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) => _responder = responder;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(_responder(request));
    }
}
