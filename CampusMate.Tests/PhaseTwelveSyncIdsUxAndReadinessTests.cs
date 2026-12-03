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
/// Phase XII verification suite elevating User Experience, Scalability, and Professional Readiness:
/// - Immutable SyncId matching across renames + SyncTombstone deletion propagation across E2EE .cmvault merges
/// - Database maintenance (WAL checkpoint + optimize + VACUUM) and zero-PII diagnostics report generation
/// - Dirty-form unsaved changes guard across Courses, Routine, Assignments, Exams, and StudyPlanner
/// - First-time empty Dashboard onboarding checklist lifecycle
/// </summary>
public sealed class PhaseTwelveSyncIdsUxAndReadinessTests : IDisposable
{
    private readonly string _tempDir;
    private readonly List<ServiceProvider> _providers = [];

    public PhaseTwelveSyncIdsUxAndReadinessTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CampusMateTests", $"phase12_{Guid.NewGuid():N}");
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
            // Ignore temp cleanup races on CI.
        }
    }

    private ServiceProvider CreateWorkspace(string name)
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
    public async Task EncryptedVaultMerge_UsesImmutableSyncIdForRenames_AndPropagatesTombstoneDeletions()
    {
        var ct = TestContext.Current.CancellationToken;
        using var deviceA = CreateWorkspace("sync_device_a");
        using var deviceB = CreateWorkspace("sync_device_b");

        var courseSvcA = deviceA.GetRequiredService<ICourseService>();
        var assignSvcA = deviceA.GetRequiredService<IAssignmentService>();
        var noteSvcA = deviceA.GetRequiredService<INoteService>();
        var vaultSvcA = deviceA.GetRequiredService<IEncryptedVaultService>();

        var courseSvcB = deviceB.GetRequiredService<ICourseService>();
        var assignSvcB = deviceB.GetRequiredService<IAssignmentService>();
        var noteSvcB = deviceB.GetRequiredService<INoteService>();
        var vaultSvcB = deviceB.GetRequiredService<IEncryptedVaultService>();

        // 1. Seed initial entities on Device A and merge baseline into Device B
        var courseA = await courseSvcA.CreateCourseAsync(
            new CourseInput("CSE310", "Original Systems", 3.0, "Prof. Tanenbaum", null), ct);
        var due = DateOnly.FromDateTime(DateTime.Today.AddDays(5));
        var assignA = await assignSvcA.CreateAssignmentAsync(
            new AssignmentInput(courseA.Id, "Initial Brief", "v1", due, TaskPriority.Medium, AssignmentStatus.Pending), ct);
        await noteSvcA.CreateNoteAsync(new NoteInput(courseA.Id, "Keep Note", "Important formula", true), ct);
        var deletedNoteA = await noteSvcA.CreateNoteAsync(new NoteInput(courseA.Id, "Delete Me Later", "Temporary scratch", false), ct);

        var baselineVault = Path.Combine(_tempDir, "baseline.cmvault");
        await vaultSvcA.ExportEncryptedVaultAsync(baselineVault, "SyncKey#2026!", ct);
        await vaultSvcB.MergeEncryptedVaultAsync(baselineVault, "SyncKey#2026!", ct);

        Assert.Equal(2, (await noteSvcB.GetNotesAsync(cancellationToken: ct)).Count);

        await Task.Delay(65, ct);

        // 2. Device A renames CourseCode & Assignment Title (matched cleanly via immutable SyncId) and deletes 1 Note (Tombstone)
        await courseSvcA.UpdateCourseAsync(
            courseA.Id,
            new CourseInput("CSE310R", "Renamed Distributed Systems", 3.0, "Prof. Tanenbaum", "Renamed syllabus"), ct);
        await assignSvcA.UpdateAssignmentAsync(
            assignA.Id,
            new AssignmentInput(courseA.Id, "Final Brief Renamed", "Updated brief", due, TaskPriority.High, AssignmentStatus.InProgress), ct);
        Assert.True(await noteSvcA.DeleteNoteAsync(deletedNoteA.Id, ct));

        var deltaVault = Path.Combine(_tempDir, "delta_rename_delete.cmvault");
        await vaultSvcA.ExportEncryptedVaultAsync(deltaVault, "SyncKey#2026!", ct);
        var mergeSummary = await vaultSvcB.MergeEncryptedVaultAsync(deltaVault, "SyncKey#2026!", ct);

        // Verify renames updated existing records without duplication & tombstone deleted the removed note
        Assert.True(mergeSummary.UpdatedCount >= 2, $"Expected >=2 updates via SyncId rename, got {mergeSummary.UpdatedCount}");
        Assert.True(mergeSummary.DeletedByTombstoneCount >= 1, $"Expected >=1 tombstone deletion, got {mergeSummary.DeletedByTombstoneCount}");

        var coursesB = await courseSvcB.GetCoursesAsync(cancellationToken: ct);
        Assert.Single(coursesB);
        Assert.Equal("CSE310R", coursesB[0].CourseCode);

        var assignsB = await assignSvcB.GetAssignmentsAsync(cancellationToken: ct);
        Assert.Single(assignsB);
        Assert.Equal("Final Brief Renamed", assignsB[0].Title);

        var notesB = await noteSvcB.GetNotesAsync(cancellationToken: ct);
        Assert.Single(notesB);
        Assert.Equal("Keep Note", notesB[0].Title);

        // Re-merging older baseline vault must NOT resurrect the deleted note (local tombstone blocks it)
        var replaySummary = await vaultSvcB.MergeEncryptedVaultAsync(baselineVault, "SyncKey#2026!", ct);
        Assert.Single(await noteSvcB.GetNotesAsync(cancellationToken: ct));
        Assert.True(replaySummary.SkippedNewerLocalCount >= 1);
    }

    [Fact]
    public async Task DatabaseMaintenance_CompactAndDiagnosticsReport_SucceedCleanlyWithZeroPii()
    {
        var ct = TestContext.Current.CancellationToken;
        using var workspace = CreateWorkspace("maint_diag");
        var auth = workspace.GetRequiredService<IAuthService>();
        await auth.RegisterAsync(new RegisterStudentInput(
            "Hidden Student PII",
            "24-88888-1",
            "hidden.pii@university.edu",
            "CSE",
            "AIUB",
            "Fall 2026",
            "Maint@Pass2026",
            "Maint@Pass2026"), ct);

        var courses = workspace.GetRequiredService<ICourseService>();
        await courses.CreateCourseAsync(new CourseInput("MNT101", "Database Tuning", 3.0, null, null), ct);

        var dbSvc = workspace.GetRequiredService<IDatabaseService>();
        var maintenance = await dbSvc.CompactAndOptimizeAsync(ct);
        Assert.True(maintenance.BytesAfter > 0);

        var diagnostics = await dbSvc.BuildDiagnosticsReportAsync("1.2.0", ct);
        Assert.Contains("App Version: v1.2.0", diagnostics, StringComparison.Ordinal);
        Assert.Contains("Encrypted At Rest (SQLCipher AES-256): True", diagnostics, StringComparison.Ordinal);
        Assert.Contains("journal_mode=wal", diagnostics, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure_delete=1", diagnostics, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Hidden Student PII", diagnostics, StringComparison.Ordinal);
        Assert.DoesNotContain("hidden.pii@university.edu", diagnostics, StringComparison.Ordinal);

        var settingsVm = workspace.GetRequiredService<SettingsViewModel>();
        var vmSummary = await settingsVm.CompactDatabaseAsync(ct);
        Assert.NotNull(vmSummary);
        Assert.Equal(SemanticTone.Success, settingsVm.FeedbackTone);
    }

    [Fact]
    public async Task DirtyFormNavigationGuard_ProtectsOpenUnsavedFormsAcrossAllModalWorkspaces()
    {
        var ct = TestContext.Current.CancellationToken;
        using var workspace = CreateWorkspace("dirty_guards");

        var courseSvc = workspace.GetRequiredService<ICourseService>();
        await courseSvc.CreateCourseAsync(new CourseInput("UX101", "Interaction Design", 3.0, null, null), ct);

        static void AssertDirtyGuard(WorkspacePageViewModelBase vm, Action dirtySetup, Func<bool> isFormOpen)
        {
            dirtySetup();
            Assert.True(isFormOpen());

            var navigated = false;
            Assert.False(vm.TryLeavePage(() => navigated = true));
            Assert.True(vm.IsDiscardConfirmVisible);
            Assert.False(navigated);

            vm.CancelDiscardChangesCommand.Execute(null);
            Assert.False(vm.IsDiscardConfirmVisible);
            Assert.True(isFormOpen());
            Assert.False(navigated);

            Assert.False(vm.TryLeavePage(() => navigated = true));
            vm.ConfirmDiscardChangesCommand.Execute(null);
            Assert.False(vm.IsDiscardConfirmVisible);
            Assert.False(isFormOpen());
            Assert.True(navigated);
        }

        var coursesVm = workspace.GetRequiredService<CoursesViewModel>();
        await coursesVm.InitializationTask;
        AssertDirtyGuard(coursesVm, () =>
        {
            coursesVm.BeginAddCourse();
            coursesVm.CourseCodeInput = "DRAFT99";
        }, () => coursesVm.IsFormOpen);

        var routineVm = workspace.GetRequiredService<RoutineViewModel>();
        await routineVm.InitializationTask;
        AssertDirtyGuard(routineVm, () =>
        {
            routineVm.BeginAddSchedule();
            routineVm.RoomInput = "Room 402";
        }, () => routineVm.IsFormOpen);

        var assignVm = workspace.GetRequiredService<AssignmentsViewModel>();
        await assignVm.InitializationTask;
        AssertDirtyGuard(assignVm, () =>
        {
            assignVm.BeginAddAssignment();
            assignVm.TitleInput = "Half-written report";
        }, () => assignVm.IsFormOpen);

        var examVm = workspace.GetRequiredService<ExamsViewModel>();
        await examVm.InitializationTask;
        AssertDirtyGuard(examVm, () =>
        {
            examVm.BeginAddExam();
            examVm.TitleInput = "Midterm draft";
        }, () => examVm.IsFormOpen);

        var plannerVm = workspace.GetRequiredService<StudyPlannerViewModel>();
        await plannerVm.InitializationTask;
        AssertDirtyGuard(plannerVm, () =>
        {
            plannerVm.BeginAddTask();
            plannerVm.TitleInput = "Revise chapter 3";
        }, () => plannerVm.IsFormOpen);
    }

    [Fact]
    public async Task DashboardViewModel_ShowsFirstRunQuickStartChecklistWhenEmpty_AndHidesAfterAddingCourse()
    {
        var ct = TestContext.Current.CancellationToken;
        using var workspace = CreateWorkspace("onboarding_dash");

        var dashVm = workspace.GetRequiredService<DashboardViewModel>();
        await dashVm.InitializationTask;
        Assert.True(dashVm.ShowFirstRunChecklist);

        await workspace.GetRequiredService<ICourseService>()
            .CreateCourseAsync(new CourseInput("ONB101", "Orientation", 3.0, null, null), ct);
        await dashVm.LoadDashboardAsync(cancellationToken: ct);
        Assert.False(dashVm.ShowFirstRunChecklist);
    }

    [Fact]
    public async Task EncryptedVaultMerge_UpdatesClassScheduleAttendanceAndExam_UsingUpdatedAt()
    {
        var ct = TestContext.Current.CancellationToken;
        using var deviceA = CreateWorkspace("sync_v13_a");
        using var deviceB = CreateWorkspace("sync_v13_b");

        var courseSvcA = deviceA.GetRequiredService<ICourseService>();
        var routineSvcA = deviceA.GetRequiredService<IClassRoutineService>();
        var attendanceSvcA = deviceA.GetRequiredService<IAttendanceService>();
        var examSvcA = deviceA.GetRequiredService<IExamService>();
        var vaultSvcA = deviceA.GetRequiredService<IEncryptedVaultService>();

        var routineSvcB = deviceB.GetRequiredService<IClassRoutineService>();
        var attendanceSvcB = deviceB.GetRequiredService<IAttendanceService>();
        var examSvcB = deviceB.GetRequiredService<IExamService>();
        var vaultSvcB = deviceB.GetRequiredService<IEncryptedVaultService>();

        var courseA = await courseSvcA.CreateCourseAsync(
            new CourseInput("CSE410", "Distributed Algorithms", 3.0, "Dr. Raynal", null), ct);
        var scheduleA = await routineSvcA.CreateScheduleAsync(
            new ClassScheduleInput(courseA.Id, DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 30), "Room 301", AttendanceSessionType.Lecture), ct);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var attendanceA = await attendanceSvcA.CreateAttendanceAsync(
            new AttendanceInput(courseA.Id, today, AttendanceStatus.Absent, "Overslept"), ct);
        var examA = await examSvcA.CreateExamAsync(
            new ExamInput(courseA.Id, "Midterm 1", ExamType.Midterm, today.AddDays(10), "Hall A", "Ch 1-4", StartTime: new TimeOnly(10, 0)), ct);

        var baselinePath = Path.Combine(_tempDir, "v13_base.cmvault");
        await vaultSvcA.ExportEncryptedVaultAsync(baselinePath, "SyncPass#2026", ct);
        await vaultSvcB.MergeEncryptedVaultAsync(baselinePath, "SyncPass#2026", ct);

        Assert.Single(await routineSvcB.GetAllSchedulesAsync(ct));
        Assert.Single(await attendanceSvcB.GetAttendanceHistoryAsync(cancellationToken: ct));
        Assert.Single((await examSvcB.GetExamOverviewAsync(cancellationToken: ct)).AllItems);

        await Task.Delay(65, ct);

        // Update all three entities on Device A (now tracked via UpdatedAt)
        await routineSvcA.UpdateScheduleAsync(
            scheduleA.Id,
            new ClassScheduleInput(courseA.Id, DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 30), "Lab 505 Updated", AttendanceSessionType.Lab), ct);
        await attendanceSvcA.UpdateAttendanceAsync(
            attendanceA.Id,
            new AttendanceInput(courseA.Id, today, AttendanceStatus.Present, "Verified makeup attendance"), ct);
        await examSvcA.UpdateExamAsync(
            examA.Id,
            new ExamInput(courseA.Id, "Midterm 1 Revised", ExamType.Midterm, today.AddDays(10), "Hall B", "Ch 1-5", 46, 50, 30, StartTime: new TimeOnly(10, 0)), ct);

        var deltaPath = Path.Combine(_tempDir, "v13_delta.cmvault");
        await vaultSvcA.ExportEncryptedVaultAsync(deltaPath, "SyncPass#2026", ct);
        var summary = await vaultSvcB.MergeEncryptedVaultAsync(deltaPath, "SyncPass#2026", ct);

        Assert.True(summary.UpdatedCount >= 3, $"Expected >=3 UpdatedAt merges, got {summary.UpdatedCount}");

        var updatedScheduleB = Assert.Single(await routineSvcB.GetAllSchedulesAsync(ct));
        Assert.Equal("Lab 505 Updated", updatedScheduleB.Room);
        Assert.Equal(AttendanceSessionType.Lab, updatedScheduleB.SessionKind);

        var updatedAttendanceB = Assert.Single(await attendanceSvcB.GetAttendanceHistoryAsync(cancellationToken: ct));
        Assert.Equal(AttendanceStatus.Present, updatedAttendanceB.Status);
        Assert.Equal("Verified makeup attendance", updatedAttendanceB.Remarks);

        var updatedExamB = Assert.Single((await examSvcB.GetExamOverviewAsync(cancellationToken: ct)).AllItems);
        Assert.Equal("Midterm 1 Revised", updatedExamB.Title);
        Assert.Equal("Hall B", updatedExamB.Location);
        Assert.Equal(46, updatedExamB.ObtainedMarks);
    }

    [Fact]
    public async Task AuditRegressionGuards_ExportCanExecute_NotePinTimestamp_IcsDueSkipAndCanonicalRecoveryLockout()
    {
        var ct = TestContext.Current.CancellationToken;
        using var provider = CreateWorkspace("audit_regression_guards");

        var auth = provider.GetRequiredService<IAuthService>();
        var courseSvc = provider.GetRequiredService<ICourseService>();
        var assignSvc = provider.GetRequiredService<IAssignmentService>();
        var noteSvc = provider.GetRequiredService<INoteService>();
        var coursesVm = provider.GetRequiredService<CoursesViewModel>();
        var assignmentsVm = provider.GetRequiredService<AssignmentsViewModel>();

        // 1. ExportCsv commands transition CanExecute cleanly once items load
        Assert.False(coursesVm.ExportCoursesCsvCommand.CanExecute(null));
        Assert.False(assignmentsVm.ExportAssignmentsCsvCommand.CanExecute(null));

        var course = await courseSvc.CreateCourseAsync(
            new CourseInput("CSE401", "Compilers", 3.0, "Dr. Aho", null), ct);
        var assignment = await assignSvc.CreateAssignmentAsync(
            new AssignmentInput(
                course.Id,
                "Parser Lab",
                "LL(1)",
                DateOnly.FromDateTime(DateTime.Today.AddDays(3)),
                TaskPriority.High,
                AssignmentStatus.Pending,
                DueTime: new TimeOnly(14, 0)),
            ct);

        await coursesVm.InitializationTask;
        await coursesVm.RefreshCommand.ExecuteAsync(null);
        await assignmentsVm.InitializationTask;
        await assignmentsVm.RefreshCommand.ExecuteAsync(null);

        Assert.True(coursesVm.ExportCoursesCsvCommand.CanExecute(null));
        Assert.True(assignmentsVm.ExportAssignmentsCsvCommand.CanExecute(null));

        // 2. Pinning a note preserves its content-edit UpdatedAt timestamp intentionally
        var note = await noteSvc.CreateNoteAsync(new NoteInput(course.Id, "Sync Pin", "Body", false), ct);
        var initialUpdated = note.UpdatedAt;
        await Task.Delay(30, ct);
        var pinned = await noteSvc.SetNotePinnedAsync(note.Id, true, ct);
        Assert.True(pinned.IsPinned);
        Assert.Equal(initialUpdated, pinned.UpdatedAt);

        // 3. Exported .ics assignment "Due:" events do not import back as recurring classes, and \\n unescapes cleanly
        var allAssignments = await assignSvc.GetAssignmentsAsync(cancellationToken: ct);
        var exportedIcs = IcsCalendarSerializer.SerializeAcademicCalendar([], allAssignments);
        var parsedBack = IcsCalendarSerializer.ParseIcsSchedules(exportedIcs);
        Assert.Empty(parsedBack);
        Assert.Equal("Literal\\nEscaped\nNewline", IcsCalendarSerializer.UnescapeText("Literal\\\\nEscaped\\nNewline"));

        // 4. Recovery lockout cannot be bypassed by switching from StudentId to Email
        await auth.RegisterAsync(new RegisterStudentInput(
            "Nishan Auditor",
            "23-53919-3",
            "23-53919-3@student.aiub.edu",
            "CSE",
            "AIUB",
            "Fall 2026",
            "AuditPass#2026",
            "AuditPass#2026"), ct);

        const string wrong24CharRecoveryKey = "AAAA-BBBB-CCCC-DDDD-EEEE-FFFF";
        for (var i = 0; i < 5; i++)
        {
            await Assert.ThrowsAsync<InputValidationException>(() =>
                auth.ResetPasswordWithRecoveryKeyAsync("23-53919-3", wrong24CharRecoveryKey, "NewPass#2026", "NewPass#2026", ct));
        }

        var emailLockEx = await Assert.ThrowsAsync<InputValidationException>(() =>
            auth.ResetPasswordWithRecoveryKeyAsync("23-53919-3@student.aiub.edu", wrong24CharRecoveryKey, "NewPass#2026", "NewPass#2026", ct));
        Assert.Contains("Wait", emailLockEx.GetFieldError("RecoveryKey") ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }
}
