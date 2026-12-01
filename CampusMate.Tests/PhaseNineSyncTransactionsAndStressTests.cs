using System;
using System.Collections.Generic;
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

/// <summary>
/// Phase IX verification suite elevating Functionality &amp; Backend reliability:
/// - True bi-directional AES-256-GCM .cmvault conflict-safe LWW merge sync across independent SQLite workspaces
/// - Transactional StudyPlanner batch completion (with recurring spawning) and completed cleanup
/// - Durable Notification Center dismissed/snoozed state persistence across scheduler restarts
/// - Multi-threaded SQLite WAL parallel read/write stress safety
/// </summary>
public sealed class PhaseNineSyncTransactionsAndStressTests : IDisposable
{
    private readonly string _tempDir;
    private readonly List<ServiceProvider> _providers = [];

    public PhaseNineSyncTransactionsAndStressTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CampusMateTests", $"phase9_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        foreach (var provider in _providers)
        {
            provider.Dispose();
        }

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

    private ServiceProvider CreateInitializedWorkspace(string name)
    {
        var dbPath = Path.Combine(_tempDir, $"{name}.db");
        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, dbPath);
        var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync().GetAwaiter().GetResult();
        _providers.Add(provider);
        return provider;
    }

    [Fact]
    public async Task EncryptedVaultService_MergeEncryptedVaultAsync_ReconcilesInsertsNewerUpdatesAndPreservesNewerLocalEdits()
    {
        var ct = TestContext.Current.CancellationToken;
        using var deviceA = CreateInitializedWorkspace("device_a");
        using var deviceB = CreateInitializedWorkspace("device_b");

        var courseServiceA = deviceA.GetRequiredService<ICourseService>();
        var assignmentServiceA = deviceA.GetRequiredService<IAssignmentService>();
        var noteServiceA = deviceA.GetRequiredService<INoteService>();
        var plannerServiceA = deviceA.GetRequiredService<IStudyPlannerService>();
        var vaultServiceA = deviceA.GetRequiredService<IEncryptedVaultService>();

        var courseServiceB = deviceB.GetRequiredService<ICourseService>();
        var assignmentServiceB = deviceB.GetRequiredService<IAssignmentService>();
        var noteServiceB = deviceB.GetRequiredService<INoteService>();
        var plannerServiceB = deviceB.GetRequiredService<IStudyPlannerService>();
        var vaultServiceB = deviceB.GetRequiredService<IEncryptedVaultService>();

        // 1. Seed shared course + assignment on Device B first
        var courseB = await courseServiceB.CreateCourseAsync(
            new CourseInput("CSC410", "Distributed Systems", 3.0, "Old Prof", null), ct);
        var dueDate = DateOnly.FromDateTime(DateTime.Today.AddDays(4));
        var assignB = await assignmentServiceB.CreateAssignmentAsync(
            new AssignmentInput(courseB.Id, "Paxos Lab", "Initial brief", dueDate, TaskPriority.High, AssignmentStatus.InProgress), ct);

        // 2. Device A creates its copy and has NEWER InstructorName on CSC410
        var courseA = await courseServiceA.CreateCourseAsync(
            new CourseInput("CSC410", "Distributed Systems", 3.0, "Prof. Lamport", "Updated course notes"), ct);
        var assignA = await assignmentServiceA.CreateAssignmentAsync(
            new AssignmentInput(courseA.Id, "Paxos Lab", "Older peer description", dueDate, TaskPriority.Medium, AssignmentStatus.Pending), ct);

        await Task.Delay(35, ct);

        // Device B makes a NEWER update to Paxos Lab (must NOT be overwritten by older Device A)
        await assignmentServiceB.UpdateAssignmentAsync(
            assignB.Id,
            new AssignmentInput(courseB.Id, "Paxos Lab", "Device B Final Submitted Work", dueDate, TaskPriority.High, AssignmentStatus.Submitted, 95, 100), ct);

        await Task.Delay(35, ct);

        // Device A updates course instructor later than Device B AND adds peer-only Note + StudyTask
        await courseServiceA.UpdateCourseAsync(
            courseA.Id,
            new CourseInput("CSC410", "Distributed Systems", 3.0, "Dr. Leslie Lamport", "Merged syllabus description"), ct);
        await noteServiceA.CreateNoteAsync(
            new NoteInput(courseA.Id, "Raft Notes", "Leader election safety properties", IsPinned: true, Tags: "consensus,exam"), ct);
        await plannerServiceA.CreateTaskAsync(
            new StudyTaskInput("Review Chandy-Lamport", "Snapshot exercise", dueDate, TaskPriority.High, IsCompleted: false, CourseId: courseA.Id, AssignmentId: assignA.Id), ct);

        // 3. Export encrypted .cmvault from Device A
        var vaultPath = Path.Combine(_tempDir, "device_a_sync.cmvault");
        await vaultServiceA.ExportEncryptedVaultAsync(vaultPath, "CampusMate#Sync2026!", ct);

        // Wrong passphrase rejects deterministically and leaves DB untouched
        await Assert.ThrowsAsync<InputValidationException>(async () =>
            await vaultServiceB.MergeEncryptedVaultAsync(vaultPath, "WrongPassphrase99!", ct));

        // 4. Merge encrypted .cmvault into Device B
        var summary = await vaultServiceB.MergeEncryptedVaultAsync(vaultPath, "CampusMate#Sync2026!", ct);

        Assert.True(summary.InsertedCount >= 2, $"Expected >=2 inserts (Note + StudyTask), got {summary.InsertedCount}");
        Assert.True(summary.UpdatedCount >= 1, $"Expected >=1 update (newer Course), got {summary.UpdatedCount}");
        Assert.True(summary.SkippedNewerLocalCount >= 1, $"Expected >=1 local win (newer Assignment), got {summary.SkippedNewerLocalCount}");

        var mergedCourse = (await courseServiceB.GetCoursesAsync(cancellationToken: ct)).Single(c => c.CourseCode == "CSC410");
        Assert.Equal("Dr. Leslie Lamport", mergedCourse.InstructorName);

        var mergedAssignment = (await assignmentServiceB.GetAssignmentsAsync(cancellationToken: ct)).Single(a => a.Title == "Paxos Lab");
        Assert.Equal(AssignmentStatus.Submitted, mergedAssignment.StoredStatus);
        Assert.Equal("Device B Final Submitted Work", mergedAssignment.Description);

        var mergedNotes = await noteServiceB.GetNotesAsync(cancellationToken: ct);
        Assert.Contains(mergedNotes, n => n.Title == "Raft Notes" && n.CourseCode == "CSC410");

        var mergedTasks = await plannerServiceB.GetTasksAsync(cancellationToken: ct);
        Assert.Contains(mergedTasks, t => t.Title == "Review Chandy-Lamport" && t.CourseCode == "CSC410");
    }

    [Fact]
    public async Task SettingsViewModel_MergeEncryptedVaultAsync_MergesThroughViewModelCommand()
    {
        var ct = TestContext.Current.CancellationToken;
        using var peer = CreateInitializedWorkspace("vm_peer");
        using var host = CreateInitializedWorkspace("vm_host");

        var peerCourses = peer.GetRequiredService<ICourseService>();
        await peerCourses.CreateCourseAsync(new CourseInput("ENG202", "Technical Writing", 3.0, "Prof. Orwell", null), ct);
        var vaultPath = Path.Combine(_tempDir, "vm_peer.cmvault");
        await peer.GetRequiredService<IEncryptedVaultService>().ExportEncryptedVaultAsync(vaultPath, "VaultSync!2026", ct);

        var settingsVm = host.GetRequiredService<SettingsViewModel>();
        settingsVm.VaultPassphraseInput = "VaultSync!2026";
        var summary = await settingsVm.MergeEncryptedVaultAsync(vaultPath, ct);

        Assert.NotNull(summary);
        Assert.True(summary!.InsertedCount >= 1);
        Assert.Equal(SemanticTone.Success, settingsVm.FeedbackTone);
        Assert.Contains("E2EE Sync merged cleanly:", settingsVm.FeedbackMessage, StringComparison.Ordinal);
        Assert.Equal(string.Empty, settingsVm.VaultPassphraseInput);

        var hostCourses = await host.GetRequiredService<ICourseService>().GetCoursesAsync(cancellationToken: ct);
        Assert.Contains(hostCourses, c => c.CourseCode == "ENG202");
    }

    [Fact]
    public async Task StudyPlannerService_And_ViewModel_BatchCompleteAndClearCompletedAreTransactional()
    {
        var ct = TestContext.Current.CancellationToken;
        using var workspace = CreateInitializedWorkspace("planner_batch");
        var plannerService = workspace.GetRequiredService<IStudyPlannerService>();
        var today = DateOnly.FromDateTime(DateTime.Today);

        await plannerService.CreateTaskAsync(
            new StudyTaskInput("Overdue Reading", null, today.AddDays(-2), TaskPriority.High, IsCompleted: false), ct);
        await plannerService.CreateTaskAsync(
            new StudyTaskInput("Daily Flashcards", null, today, TaskPriority.Medium, IsCompleted: false, RecurrenceRule: StudyRecurrenceRule.Daily), ct);
        await plannerService.CreateTaskAsync(
            new StudyTaskInput("Future Term Paper", null, today.AddDays(5), TaskPriority.Low, IsCompleted: false), ct);

        var completedCount = await plannerService.CompleteDueTasksBatchAsync(today, ct);
        Assert.Equal(2, completedCount);

        var allAfterComplete = await plannerService.GetTasksAsync(cancellationToken: ct);
        Assert.Contains(allAfterComplete, t => t.Title == "Overdue Reading" && t.IsCompleted);
        Assert.Contains(allAfterComplete, t => t.Title == "Daily Flashcards" && t.IsCompleted);
        // Recurring daily task queued tomorrow's pending instance inside the same transaction
        Assert.Contains(allAfterComplete, t => t.Title == "Daily Flashcards" && !t.IsCompleted && t.DueDate == today.AddDays(1));
        Assert.Contains(allAfterComplete, t => t.Title == "Future Term Paper" && !t.IsCompleted);

        var vm = workspace.GetRequiredService<StudyPlannerViewModel>();
        await vm.InitializationTask;
        Assert.True(vm.CanClearCompletedTasks);
        Assert.Equal(2, vm.CompletedTasksCount);

        var removed = await vm.ClearCompletedTasksAsync(ct);
        Assert.Equal(2, removed);
        Assert.False(vm.CanClearCompletedTasks);
        Assert.Equal(SemanticTone.Success, vm.FeedbackTone);

        var remaining = await plannerService.GetTasksAsync(cancellationToken: ct);
        Assert.Equal(2, remaining.Count);
        Assert.All(remaining, t => Assert.False(t.IsCompleted));
    }

    [Fact]
    public async Task ReminderSchedulerService_PersistsDismissedAndSnoozedStatesAcrossRestarts()
    {
        var ct = TestContext.Current.CancellationToken;
        using var workspace = CreateInitializedWorkspace("reminder_persist");
        var courses = workspace.GetRequiredService<ICourseService>();
        var assignments = workspace.GetRequiredService<IAssignmentService>();
        var routine = workspace.GetRequiredService<IClassRoutineService>();
        var exams = workspace.GetRequiredService<IExamService>();
        var attendance = workspace.GetRequiredService<IAttendanceService>();
        var prefs = workspace.GetRequiredService<IAppPreferencesService>();

        var nowLocal = new DateTime(2026, 11, 20, 9, 0, 0, DateTimeKind.Local);
        var today = DateOnly.FromDateTime(nowLocal);

        var course = await courses.CreateCourseAsync(new CourseInput("PHY101", "Mechanics", 3.0, "Dr. Newton", null), ct);
        await assignments.CreateAssignmentAsync(
            new AssignmentInput(course.Id, "Kinematics Problem Set", null, today, TaskPriority.High, AssignmentStatus.Pending), ct);
        await assignments.CreateAssignmentAsync(
            new AssignmentInput(course.Id, "Lab Worksheet 2", null, today, TaskPriority.Medium, AssignmentStatus.Pending), ct);

        var scheduler1 = new ReminderSchedulerService(routine, assignments, exams, attendance, prefs);
        await scheduler1.RefreshAcademicRemindersAsync(nowLocal, ct);

        var problemSetAlert = scheduler1.VisibleNotifications.Single(n => n.Title == "Kinematics Problem Set");
        var labAlert = scheduler1.VisibleNotifications.Single(n => n.Title == "Lab Worksheet 2");

        // Dismiss one and Snooze the other for 2 hours
        scheduler1.Dismiss(problemSetAlert.Id);
        var baseUtc = new DateTimeOffset(DateTime.SpecifyKind(nowLocal, DateTimeKind.Local)).ToUniversalTime();
        scheduler1.Snooze(labAlert.Id, TimeSpan.FromHours(2), baseUtc);

        Assert.Empty(scheduler1.VisibleNotifications);

        // Simulate app restart with a brand-new ReminderSchedulerService backed by same .prefs.json
        var scheduler2 = new ReminderSchedulerService(routine, assignments, exams, attendance, prefs);
        await scheduler2.RefreshAcademicRemindersAsync(nowLocal.AddMinutes(30), ct);

        // Both dismissed and still-snoozed items stay suppressed
        Assert.DoesNotContain(scheduler2.VisibleNotifications, n => n.Title == "Kinematics Problem Set");
        Assert.DoesNotContain(scheduler2.VisibleNotifications, n => n.Title == "Lab Worksheet 2");

        // Advance clock past 2-hour snooze: snoozed item wakes up while dismissed stays suppressed forever
        await scheduler2.RefreshAcademicRemindersAsync(nowLocal.AddHours(3), ct);
        Assert.DoesNotContain(scheduler2.VisibleNotifications, n => n.Title == "Kinematics Problem Set");
        Assert.Contains(scheduler2.VisibleNotifications, n => n.Title == "Lab Worksheet 2");
    }

    [Fact]
    public async Task SqliteWalConcurrencyStress_ParallelWritesAndReadsSucceedDeterministically()
    {
        var ct = TestContext.Current.CancellationToken;
        using var workspace = CreateInitializedWorkspace("wal_stress");
        var courseService = workspace.GetRequiredService<ICourseService>();
        var noteService = workspace.GetRequiredService<INoteService>();
        var plannerService = workspace.GetRequiredService<IStudyPlannerService>();
        var dashboardService = workspace.GetRequiredService<IDashboardService>();
        var attendanceService = workspace.GetRequiredService<IAttendanceService>();

        var baseCourse = await courseService.CreateCourseAsync(
            new CourseInput("WAL100", "Concurrent Systems", 3.0, "Prof. Gray", null), ct);

        var writeTasks = Enumerable.Range(1, 8)
            .Select(i => (Task)noteService.CreateNoteAsync(
                new NoteInput(baseCourse.Id, $"WAL Note {i:00}", $"Concurrent markdown body #{i}", IsPinned: i % 2 == 0), ct))
            .Concat(Enumerable.Range(1, 8).Select(i => (Task)plannerService.CreateTaskAsync(
                new StudyTaskInput($"WAL Task {i:00}", null, DateOnly.FromDateTime(DateTime.Today.AddDays(i)), TaskPriority.Medium, false, baseCourse.Id), ct)));

        var readTasks = Enumerable.Range(1, 16)
            .Select(i => i % 2 == 0
                ? (Task)dashboardService.GetDashboardSnapshotAsync(cancellationToken: ct)
                : (Task)attendanceService.GetAttendanceSummariesAsync(ct));

        await Task.WhenAll(writeTasks.Concat(readTasks));

        var notes = await noteService.GetNotesAsync(cancellationToken: ct);
        var tasks = await plannerService.GetTasksAsync(cancellationToken: ct);

        Assert.Equal(8, notes.Count);
        Assert.Equal(8, tasks.Count);
    }
}
