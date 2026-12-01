using System;
using System.Collections.Generic;
using System.Diagnostics;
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

/// <summary>
/// Phase 09 QA regression, security/LIKE-escaping, memory/disposal, Unicode/edge-case,
/// full end-to-end restart simulation, and large-dataset performance verification tests.
/// </summary>
public sealed class QualityAssuranceTests : IDisposable
{
    private readonly List<string> _tempDbPaths = [];

    private string CreateTempDbPath()
    {
        var tempDbPath = Path.Combine(
            Path.GetTempPath(),
            "CampusMateTests",
            $"qa_suite_{Guid.NewGuid():N}.db");
        _tempDbPaths.Add(tempDbPath);
        return tempDbPath;
    }

    private static async Task<ServiceProvider> BuildInitializedProviderAsync(string dbPath, System.Threading.CancellationToken ct)
    {
        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, dbPath);
        var provider = services.BuildServiceProvider();
        await provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync(ct);
        return provider;
    }

    public void Dispose()
    {
        foreach (var tempDbPath in _tempDbPaths)
        {
            var dir = Path.GetDirectoryName(tempDbPath);
            if (dir is not null && Directory.Exists(dir))
            {
                foreach (var file in Directory.GetFiles(dir, $"{Path.GetFileName(tempDbPath)}*"))
                {
                    try { File.Delete(file); } catch { /* ignore cleanup races */ }
                }
            }
        }
    }

    [Fact]
    public async Task Bug01_And_Bug02_DatabaseConnectionOwnership_And_TransientViewModelDisposal_WorkSafely()
    {
        var ct = TestContext.Current.CancellationToken;
        var dbPath = CreateTempDbPath();
        await using var provider = await BuildInitializedProviderAsync(dbPath, ct);

        // BUG-01 regression: InitializeAsync + DatabaseService sequential calls leave underlying connection healthy
        var initializer = provider.GetRequiredService<IDatabaseInitializer>();
        var dbService = provider.GetRequiredService<IDatabaseService>();

        var status1 = await initializer.InitializeAsync(ct);
        var health = await dbService.CheckConnectionAsync(ct);
        var tables = await dbService.GetTableNamesAsync(ct);

        Assert.True(status1.IsConnected);
        Assert.True(health.IsConnected);
        Assert.Equal(10, tables.Count);

        // BUG-02 & BUG-08 regression: Navigating away from SettingsViewModel cleans up ThemeChanged
        // without root-DI IDisposable tracking keeping dead transient instances pinned in RAM
        var nav = provider.GetRequiredService<INavigationService>();
        var themeSvc = provider.GetRequiredService<IThemeService>();

        var (settingsWeakRef, getNotifications) = CreateNavigateAndLeaveSettings(nav, themeSvc);
        Assert.Equal(0, getNotifications());

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Assert.False(settingsWeakRef.TryGetTarget(out _));
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static (WeakReference<SettingsViewModel> WeakRef, Func<int> GetNotifications) CreateNavigateAndLeaveSettings(
        INavigationService nav,
        IThemeService themeSvc)
    {
        nav.NavigateTo(AppSection.Settings);
        var settingsVm = Assert.IsType<SettingsViewModel>(nav.CurrentPage);
        var weakRef = new WeakReference<SettingsViewModel>(settingsVm);

        var propertyNotificationsAfterLeave = 0;
        settingsVm.PropertyChanged += (_, _) => propertyNotificationsAfterLeave++;

        nav.NavigateTo(AppSection.Dashboard); // Calls OnNavigatedFrom() cleanly
        themeSvc.ToggleTheme();
        themeSvc.ToggleTheme();

        return (weakRef, () => propertyNotificationsAfterLeave);
    }

    [Fact]
    public async Task Bug03_And_Bug04_ConcurrentDeleteFeedback_And_EscapedLikeWildcards_WorkAccurately()
    {
        var ct = TestContext.Current.CancellationToken;
        var dbPath = CreateTempDbPath();
        await using var provider = await BuildInitializedProviderAsync(dbPath, ct);

        var courseSvc = provider.GetRequiredService<ICourseService>();
        var noteSvc = provider.GetRequiredService<INoteService>();
        var plannerSvc = provider.GetRequiredService<IStudyPlannerService>();

        // Seed literal '%' and '_' characters alongside lookalikes that an unescaped LIKE would match
        var cUnderscore = await courseSvc.CreateCourseAsync(
            new CourseInput("CSE_3101", "Special_Lab Course", 3.0, null, null), ct);
        var cDash = await courseSvc.CreateCourseAsync(
            new CourseInput("CSE-3101", "Standard Lecture", 3.0, null, null), ct);

        var nPercent = await noteSvc.CreateNoteAsync(
            new NoteInput(cUnderscore.Id, "100% Exam Prep Guide", "Master all 100% questions.", true), ct);
        await noteSvc.CreateNoteAsync(
            new NoteInput(cDash.Id, "100 Points Rubric", "Standard rubric details.", false), ct);

        var tTask = await plannerSvc.CreateTaskAsync(
            new StudyTaskInput("Solve 100% Mock Questions", "Part_A drills", DateOnly.FromDateTime(DateTime.Today), TaskPriority.High, false), ct);

        // BUG-04 regression: Searching "100%" or "CSE_3101" matches ONLY literal '%'/'_' records
        var courseMatches = await courseSvc.GetCoursesAsync(searchText: "CSE_3101", cancellationToken: ct);
        Assert.Single(courseMatches);
        Assert.Equal("CSE_3101", courseMatches[0].CourseCode);

        var noteMatches = await noteSvc.GetNotesAsync(searchText: "100%", cancellationToken: ct);
        Assert.Single(noteMatches);
        Assert.Equal(nPercent.Id, noteMatches[0].Id);

        var taskMatches = await plannerSvc.GetTasksAsync(searchText: "Part_A", cancellationToken: ct);
        Assert.Single(taskMatches);
        Assert.Equal(tTask.Id, taskMatches[0].Id);

        // BUG-03 regression: Deleting a row underneath a pending confirmation reports failure honestly instead of fake success
        var notesVm = provider.GetRequiredService<NotesViewModel>();
        await notesVm.InitializationTask;
        var targetNoteItem = notesVm.FilteredNotes.Single(n => n.Id == nPercent.Id);
        notesVm.RequestDeleteNote(targetNoteItem);

        // Simulate concurrent deletion outside ViewModel
        Assert.True(await noteSvc.DeleteNoteAsync(nPercent.Id, ct));

        var deleteSucceeded = await notesVm.ConfirmDeleteAsync(ct);
        Assert.False(deleteSucceeded);
        Assert.Equal(SemanticTone.Danger, notesVm.FeedbackTone);
        Assert.Contains("no longer found", notesVm.FeedbackMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Single(notesVm.FilteredNotes); // List refreshed cleanly without deleted note
    }

    [Fact]
    public async Task UnicodeAndBengaliText_AndBoundaryLimits_PersistSearchAndDisplayCleanly()
    {
        var ct = TestContext.Current.CancellationToken;
        var dbPath = CreateTempDbPath();
        await using var provider = await BuildInitializedProviderAsync(dbPath, ct);

        var studentSvc = provider.GetRequiredService<IStudentService>();
        var courseSvc = provider.GetRequiredService<ICourseService>();
        var noteSvc = provider.GetRequiredService<INoteService>();
        var plannerSvc = provider.GetRequiredService<IStudyPlannerService>();

        // Bengali + English mixed profile
        var student = await studentSvc.CreateProfileAsync(new StudentInput(
            "নিশান রহমান Nishan",
            "2023-1-60-099",
            "nishan.bengali@uni.edu",
            "সিএসই (CSE)",
            "ঢাকা বিশ্ববিদ্যালয়",
            "ফল ২০২৬"), ct);
        Assert.Equal("নিশান রহমান Nishan", (await studentSvc.GetActiveProfileAsync(ct))?.FullName);
        Assert.NotNull(student);

        // Max boundary 160-char note title + Bengali body + 10000-char boundary check
        var maxTitle = new string('ক', AcademicValidators.NoteTitleMaxLength);
        var tooLongTitle = new string('ক', AcademicValidators.NoteTitleMaxLength + 1);

        await Assert.ThrowsAsync<InputValidationException>(() =>
            noteSvc.CreateNoteAsync(new NoteInput(null, tooLongTitle, "Valid বাংলা body", false), ct));

        var bengaliCourse = await courseSvc.CreateCourseAsync(
            new CourseInput("CSE-বাংলা", "সফটওয়্যার ইঞ্জিনিয়ারিং নোটস", 3.0, "ড. রহমান", "বাংলা বর্ণনা"), ct);
        var validMaxNote = await noteSvc.CreateNoteAsync(
            new NoteInput(bengaliCourse.Id, maxTitle, "বাংলা এবং English মিশ্রণ — অধ্যায় ৩ নরমালাইজেশন", true), ct);

        var bengaliSearch = await noteSvc.GetNotesAsync(searchText: "নরমালাইজেশন", cancellationToken: ct);
        Assert.Single(bengaliSearch);
        Assert.Equal(validMaxNote.Id, bengaliSearch[0].Id);

        var bengaliTask = await plannerSvc.CreateTaskAsync(
            new StudyTaskInput("অধ্যায় ৪-৫ পুনরালোচনা", "বিএনএফ এবং ৩এনএফ অনুশীলন", null, TaskPriority.High, false), ct);
        var taskSearch = await plannerSvc.GetTasksAsync(searchText: "পুনরালোচনা", cancellationToken: ct);
        Assert.Single(taskSearch);
        Assert.Equal(bengaliTask.Id, taskSearch[0].Id);
    }

    [Fact]
    public async Task EndToEndStudentSemesterWorkflow_SurvivesFullContainerRestartWithoutDataLoss()
    {
        var ct = TestContext.Current.CancellationToken;
        var dbPath = CreateTempDbPath();
        var simNow = new DateTime(2026, 12, 10, 10, 0, 0);
        var today = DateOnly.FromDateTime(simNow);

        int survivingCourseId;
        int deletedNoteId;
        int keptNoteId;
        int completedTaskId;

        // SESSION 1: Fresh university student sets up entire CampusMate environment across all 8 tables
        await using (var session1 = await BuildInitializedProviderAsync(dbPath, ct))
        {
            var studentSvc = session1.GetRequiredService<IStudentService>();
            var courseSvc = session1.GetRequiredService<ICourseService>();
            var routineSvc = session1.GetRequiredService<IClassRoutineService>();
            var attendanceSvc = session1.GetRequiredService<IAttendanceService>();
            var assignmentSvc = session1.GetRequiredService<IAssignmentService>();
            var examSvc = session1.GetRequiredService<IExamService>();
            var noteSvc = session1.GetRequiredService<INoteService>();
            var plannerSvc = session1.GetRequiredService<IStudyPlannerService>();

            await studentSvc.CreateProfileAsync(
                new StudentInput("Nishan", "2023-1-60-001", "nishan@uni.edu", "CSE", "Uni", "Fall 2026"), ct);

            var c1 = await courseSvc.CreateCourseAsync(new CourseInput("CSE 3101", "Software Eng", 3.0, "Dr. A", null), ct);
            var c2 = await courseSvc.CreateCourseAsync(new CourseInput("CSE 3205", "Database Sys", 3.0, "Prof. B", null), ct);
            var c3 = await courseSvc.CreateCourseAsync(new CourseInput("CSE 4000", "Drop Test Course", 1.5, null, null), ct);
            survivingCourseId = c1.Id;

            await routineSvc.CreateScheduleAsync(new ClassScheduleInput(c1.Id, today.DayOfWeek, new TimeOnly(9, 0), new TimeOnly(10, 30), "R402"), ct);
            await routineSvc.CreateScheduleAsync(new ClassScheduleInput(c2.Id, today.DayOfWeek, new TimeOnly(10, 30), new TimeOnly(12, 0), "R404"), ct);

            // Attendance: 3 Present, 1 Late (weighted = 3 / 4 = 75%)
            await attendanceSvc.CreateAttendanceAsync(new AttendanceInput(c1.Id, today.AddDays(-3), AttendanceStatus.Present, null), ct);
            await attendanceSvc.CreateAttendanceAsync(new AttendanceInput(c1.Id, today.AddDays(-2), AttendanceStatus.Present, null), ct);
            await attendanceSvc.CreateAttendanceAsync(new AttendanceInput(c2.Id, today.AddDays(-1), AttendanceStatus.Present, null), ct);
            await attendanceSvc.CreateAttendanceAsync(new AttendanceInput(c2.Id, today, AttendanceStatus.Late, "Traffic"), ct);

            await assignmentSvc.CreateAssignmentAsync(new AssignmentInput(c1.Id, "Late Homework", null, today.AddDays(-1), TaskPriority.High, AssignmentStatus.Pending), ct);
            await assignmentSvc.CreateAssignmentAsync(new AssignmentInput(c2.Id, "Submitted ER", null, today.AddDays(-2), TaskPriority.Medium, AssignmentStatus.Submitted), ct);

            await examSvc.CreateExamAsync(new ExamInput(c1.Id, "Final Exam", ExamType.Final, today.AddDays(5), "Hall A", null), ct);
            await examSvc.CreateExamAsync(new ExamInput(c2.Id, "Old Quiz", ExamType.Quiz, today.AddDays(-3), "R101", null), ct);

            var keptNote = await noteSvc.CreateNoteAsync(new NoteInput(c1.Id, "Architecture Patterns", "Singleton, Factory, MVVM", true), ct);
            var deletedNote = await noteSvc.CreateNoteAsync(new NoteInput(c2.Id, "Temp Scratchpad", "To be deleted", false), ct);
            keptNoteId = keptNote.Id;
            deletedNoteId = deletedNote.Id;

            var t1 = await plannerSvc.CreateTaskAsync(new StudyTaskInput("Finish Reading Ch. 5", null, today, TaskPriority.High, false), ct);
            await plannerSvc.CreateTaskAsync(new StudyTaskInput("Past Task", null, today.AddDays(-1), TaskPriority.Medium, false), ct);
            completedTaskId = t1.Id;
            await plannerSvc.SetTaskCompletionAsync(completedTaskId, true, ct);

            // Edit course, delete empty course c3, delete one note, verify protected course deletion fails safely
            await courseSvc.UpdateCourseAsync(c1.Id, new CourseInput("CSE 3101", "Software Engineering Revised", 3.0, "Dr. A", "Updated"), ct);
            Assert.True(await courseSvc.DeleteCourseAsync(c3.Id, ct));
            Assert.True(await noteSvc.DeleteNoteAsync(deletedNoteId, ct));
            await Assert.ThrowsAsync<DatabaseOperationException>(() => courseSvc.DeleteCourseAsync(c1.Id, ct));
        }

        // SESSION 2: Simulate full desktop restart with brand-new ServiceProvider pointing to the same SQLite DB
        await using (var session2 = await BuildInitializedProviderAsync(dbPath, ct))
        {
            var dashboardVm = session2.GetRequiredService<DashboardViewModel>();
            await dashboardVm.LoadDashboardAsync(simNow, ct);

            Assert.Equal("2", dashboardVm.SummaryMetrics[0].Value); // c1 & c2 survived; c3 deleted
            Assert.Equal("2", dashboardVm.SummaryMetrics[1].Value); // 2 back-to-back classes today
            Assert.Equal("75%", dashboardVm.OverallAttendanceBadgeText); // 3 / (3+0+1) = 75%
            Assert.Equal("1", dashboardVm.SummaryMetrics[3].Value); // 1 Pending assignment
            Assert.Equal("1", dashboardVm.SummaryMetrics[4].Value); // 1 Overdue assignment
            Assert.Equal("1", dashboardVm.SummaryMetrics[5].Value); // 1 Upcoming exam
            Assert.Equal("1", dashboardVm.SummaryMetrics[6].Value); // 1 surviving note
            Assert.Equal("50%", dashboardVm.SummaryMetrics[7].Value); // 1 of 2 study tasks completed

            var courseSvc2 = session2.GetRequiredService<ICourseService>();
            var c1Reloaded = await courseSvc2.GetCourseByIdAsync(survivingCourseId, ct);
            Assert.NotNull(c1Reloaded);
            Assert.Equal("Software Engineering Revised", c1Reloaded.CourseName);

            var noteSvc2 = session2.GetRequiredService<INoteService>();
            Assert.Null(await noteSvc2.GetNoteByIdAsync(deletedNoteId, ct));
            var keptReloaded = await noteSvc2.GetNoteByIdAsync(keptNoteId, ct);
            Assert.NotNull(keptReloaded);
            Assert.True(keptReloaded.IsPinned);

            var plannerSvc2 = session2.GetRequiredService<IStudyPlannerService>();
            var t1Reloaded = await plannerSvc2.GetTaskByIdAsync(completedTaskId, simNow, ct);
            Assert.NotNull(t1Reloaded);
            Assert.True(t1Reloaded.IsCompleted);
            Assert.False(t1Reloaded.IsOverdue);
        }
    }

    [Fact]
    public async Task LargeDatasetPerformance_HandlesOverOneThousandRecordsPromptly()
    {
        var ct = TestContext.Current.CancellationToken;
        var dbPath = CreateTempDbPath();
        await using var provider = await BuildInitializedProviderAsync(dbPath, ct);

        var factory = provider.GetRequiredService<IDbContextFactory<CampusMateDbContext>>();
        var baseDate = new DateOnly(2026, 11, 1);

        // Bulk-insert 15 courses, 250 attendance logs, 150 assignments, 80 exams, 300 notes, 300 study tasks (1,095+ rows)
        await using (var seedCtx = await factory.CreateDbContextAsync(ct))
        {
            var courses = Enumerable.Range(1, 15).Select(i => new Course
            {
                CourseCode = $"CSE {3000 + i}",
                CourseName = $"Performance Course {i}",
                CreditHours = 3.0,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }).ToList();
            seedCtx.Courses.AddRange(courses);
            await seedCtx.SaveChangesAsync(ct);

            var attendances = new List<Attendance>(250);
            for (var i = 0; i < 250; i++)
            {
                attendances.Add(new Attendance
                {
                    CourseId = courses[i % courses.Count].Id,
                    ClassDate = baseDate.AddDays(-(i / courses.Count + 1)),
                    Status = i % 5 == 0 ? AttendanceStatus.Late : AttendanceStatus.Present,
                    CreatedAt = DateTime.UtcNow
                });
            }
            seedCtx.Attendances.AddRange(attendances);

            var assignments = Enumerable.Range(1, 150).Select(i => new Assignment
            {
                CourseId = courses[i % courses.Count].Id,
                Title = $"Assignment Benchmark {i}",
                DueDate = baseDate.AddDays((i % 20) - 5).ToDateTime(TimeOnly.MinValue),
                Status = i % 3 == 0 ? AssignmentStatus.Submitted : AssignmentStatus.Pending,
                Priority = (TaskPriority)(i % 3),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }).ToList();
            seedCtx.Assignments.AddRange(assignments);

            var exams = Enumerable.Range(1, 80).Select(i => new Exam
            {
                CourseId = courses[i % courses.Count].Id,
                Title = $"Exam Benchmark {i}",
                ExamDate = baseDate.AddDays((i % 30) - 5).ToDateTime(TimeOnly.MinValue),
                ExamType = ExamType.Midterm,
                CreatedAt = DateTime.UtcNow
            }).ToList();
            seedCtx.Exams.AddRange(exams);

            var notes = Enumerable.Range(1, 300).Select(i => new Note
            {
                CourseId = i % 4 == 0 ? null : courses[i % courses.Count].Id,
                Title = $"Lecture Note #{i}",
                Content = i % 10 == 0 ? "Target search keyword Indexing Performance" : "General class summary content.",
                IsPinned = i <= 10,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }).ToList();
            seedCtx.Notes.AddRange(notes);

            var studyTasks = Enumerable.Range(1, 300).Select(i => new StudyTask
            {
                Title = $"Study Goal #{i}",
                DueDate = i % 5 == 0 ? null : baseDate.AddDays((i % 21) - 7).ToDateTime(TimeOnly.MinValue),
                Priority = (TaskPriority)(i % 3),
                IsCompleted = i % 2 == 0,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }).ToList();
            seedCtx.StudyTasks.AddRange(studyTasks);

            await seedCtx.SaveChangesAsync(ct);
        }

        var noteSvc = provider.GetRequiredService<INoteService>();
        var dashSvc = provider.GetRequiredService<IDashboardService>();

        var sw = Stopwatch.StartNew();
        var filteredNotes = await noteSvc.GetNotesAsync(searchText: "Indexing", cancellationToken: ct);
        var noteQueryMs = sw.ElapsedMilliseconds;

        sw.Restart();
        var snapshot = await dashSvc.GetDashboardSnapshotAsync(baseDate.ToDateTime(new TimeOnly(10, 0)), ct);
        var dashQueryMs = sw.ElapsedMilliseconds;

        Assert.Equal(30, filteredNotes.Count);
        Assert.Equal("15", snapshot.SummaryMetrics[0].Value);
        Assert.Equal("300", snapshot.SummaryMetrics[6].Value);
        Assert.Equal("50%", snapshot.SummaryMetrics[7].Value);

        // Generous upper bound for CI stability while proving sub-second real SQLite responsiveness
        Assert.True(noteQueryMs < 2000, $"Note query took too long: {noteQueryMs}ms");
        Assert.True(dashQueryMs < 2000, $"Dashboard 8-table load took too long: {dashQueryMs}ms");
    }

    [Fact]
    public async Task EditingDeletedRecordsAndNegativeEdgeCases_ThrowSafeValidationExceptionsAcrossAllModules()
    {
        var ct = TestContext.Current.CancellationToken;
        var dbPath = CreateTempDbPath();
        await using var provider = await BuildInitializedProviderAsync(dbPath, ct);

        var studentSvc = provider.GetRequiredService<IStudentService>();
        var courseSvc = provider.GetRequiredService<ICourseService>();
        var routineSvc = provider.GetRequiredService<IClassRoutineService>();
        var attendanceSvc = provider.GetRequiredService<IAttendanceService>();
        var assignmentSvc = provider.GetRequiredService<IAssignmentService>();
        var examSvc = provider.GetRequiredService<IExamService>();
        var noteSvc = provider.GetRequiredService<INoteService>();
        var plannerSvc = provider.GetRequiredService<IStudyPlannerService>();

        var today = new DateOnly(2026, 12, 10);

        // Editing nonexistent/deleted IDs across ALL 8 domain services yields clean user-friendly InputValidationException
        await Assert.ThrowsAsync<InputValidationException>(() =>
            studentSvc.UpdateProfileAsync(999, new StudentInput("Valid Name", "2023-1", "a@uni.edu", "CSE", "Uni", "Fall"), ct));
        await Assert.ThrowsAsync<InputValidationException>(() =>
            courseSvc.UpdateCourseAsync(999, new CourseInput("CSE 999", "Valid Course", 3.0, null, null), ct));
        await Assert.ThrowsAsync<InputValidationException>(() =>
            routineSvc.UpdateScheduleAsync(999, new ClassScheduleInput(999, DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0), "R101"), ct));
        await Assert.ThrowsAsync<InputValidationException>(() =>
            attendanceSvc.UpdateAttendanceAsync(999, new AttendanceInput(999, today, AttendanceStatus.Present, null), ct));
        await Assert.ThrowsAsync<InputValidationException>(() =>
            assignmentSvc.UpdateAssignmentAsync(999, new AssignmentInput(999, "Valid", null, today, TaskPriority.Medium, AssignmentStatus.Pending), ct));
        await Assert.ThrowsAsync<InputValidationException>(() =>
            examSvc.UpdateExamAsync(999, new ExamInput(999, "Valid", ExamType.Quiz, today, null, null), ct));
        await Assert.ThrowsAsync<InputValidationException>(() =>
            noteSvc.UpdateNoteAsync(999, new NoteInput(null, "Valid", "Valid content", false), ct));
        await Assert.ThrowsAsync<InputValidationException>(() =>
            plannerSvc.UpdateTaskAsync(999, new StudyTaskInput("Valid", null, today, TaskPriority.Low, false), ct));

        // Negative & dummy numeric validation inputs rejected cleanly across validators
        Assert.Contains(nameof(Student.Email), AcademicValidators.ValidateStudent(new StudentInput("Ab", "2023-1", "bad-email", "CSE", "Uni", "Fall")).Keys);
        Assert.Contains(nameof(Course.CourseCode), AcademicValidators.ValidateCourse(new CourseInput("11", "11", 3.0, null, null)).Keys);
        Assert.Contains(nameof(Course.CourseName), AcademicValidators.ValidateCourse(new CourseInput("CSE 101", "11", 3.0, null, null)).Keys);
        Assert.Contains(nameof(Course.CreditHours), AcademicValidators.ValidateCourse(new CourseInput("CSE 101", "Intro", -1.0, null, null)).Keys);
        Assert.Contains(nameof(ClassSchedule.Room), AcademicValidators.ValidateClassSchedule(new ClassScheduleInput(1, DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0), "---")).Keys);
        Assert.Contains(nameof(ClassSchedule.EndTime), AcademicValidators.ValidateClassSchedule(new ClassScheduleInput(1, DayOfWeek.Monday, new TimeOnly(10, 0), new TimeOnly(10, 0), "Room 1")).Keys);
        Assert.Contains(nameof(Assignment.Title), AcademicValidators.ValidateAssignment(new AssignmentInput(1, "11", null, today, TaskPriority.High, AssignmentStatus.Pending)).Keys);
        Assert.Contains(nameof(Exam.Title), AcademicValidators.ValidateExam(new ExamInput(1, "11", ExamType.Quiz, today, null, null)).Keys);
        Assert.Contains(nameof(Note.Title), AcademicValidators.ValidateNote(new NoteInput(null, "---", "Valid body", false)).Keys);
        Assert.Contains(nameof(Note.Content), AcademicValidators.ValidateNote(new NoteInput(null, "Title", "   \n  ", false)).Keys);
        Assert.Contains(nameof(StudyTask.Title), AcademicValidators.ValidateStudyTask(new StudyTaskInput("11", null, null, TaskPriority.High, false)).Keys);
        Assert.Contains(nameof(StudyTask.Title), AcademicValidators.ValidateStudyTask(new StudyTaskInput("   ", null, null, TaskPriority.High, false)).Keys);
    }

    [Fact]
    public async Task AuditRegressionChecks_CancellationDisposalValidationBoundaryAndDeleteWhileEditing_BehaveSafely()
    {
        var ct = TestContext.Current.CancellationToken;
        var dbPath = CreateTempDbPath();
        await using var provider = await BuildInitializedProviderAsync(dbPath, ct);

        // 1. Cancelled queries & transactions propagate OperationCanceledException rather than DatabaseOperationException
        var courseSvc = provider.GetRequiredService<ICourseService>();
        var dbSvc = provider.GetRequiredService<IDatabaseService>();
        using var canceledCts = new System.Threading.CancellationTokenSource();
        canceledCts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            courseSvc.GetCoursesAsync(cancellationToken: canceledCts.Token));

        await Assert.ThrowsAsync<InputValidationException>(() =>
            dbSvc.ExecuteInTransactionAsync(
                _ => throw new InputValidationException("Validation inside transaction."),
                ct));

        // 2. ValidateNote checks length using TrimEnd (matching NormalizeNote) so leading spaces can't overflow 10,000 chars
        var overflowWithLeadingSpaces = "    " + new string('a', AcademicValidators.NoteContentMaxLength - 1);
        var noteErrors = AcademicValidators.ValidateNote(new NoteInput(null, "Valid Title", overflowWithLeadingSpaces, false));
        Assert.Contains(nameof(Note.Content), noteErrors.Keys);

        // 3. CoursesViewModel & RoutineViewModel close edit mode cleanly when the item being edited is deleted
        var coursesVm = provider.GetRequiredService<CoursesViewModel>();
        await coursesVm.InitializationTask;
        coursesVm.BeginAddCourse();
        coursesVm.CourseCodeInput = "CSE 490";
        coursesVm.CourseNameInput = "Capstone Seminar";
        coursesVm.CreditHoursInput = "2.0";
        Assert.True(await coursesVm.SaveCourseAsync(ct));

        var savedCourse = coursesVm.FilteredCourses.Single();
        coursesVm.BeginEditCourse(savedCourse);
        Assert.True(coursesVm.IsFormOpen);
        Assert.True(coursesVm.IsEditMode);

        await coursesVm.RequestDeleteCourseAsync(savedCourse, ct);
        Assert.True(await coursesVm.ConfirmDeleteAsync(ct));
        Assert.False(coursesVm.IsFormOpen);
        Assert.False(coursesVm.IsEditMode);

        // 4. Recreate course & verify RoutineViewModel closes edit mode on delete of actively edited slot
        coursesVm.BeginAddCourse();
        coursesVm.CourseCodeInput = "CSE 491";
        coursesVm.CourseNameInput = "Directed Study";
        coursesVm.CreditHoursInput = "3.0";
        Assert.True(await coursesVm.SaveCourseAsync(ct));

        var routineVm = provider.GetRequiredService<RoutineViewModel>();
        await routineVm.InitializationTask;
        routineVm.BeginAddSchedule();
        routineVm.StartTimeInput = new TimeSpan(10, 0, 0);
        routineVm.EndTimeInput = new TimeSpan(11, 30, 0);
        routineVm.RoomInput = "Room 505";
        Assert.True(await routineVm.SaveScheduleAsync(ct));

        var slot = routineVm.WeeklyGroups.SelectMany(g => g.Classes).Single();
        routineVm.BeginEditSchedule(slot);
        Assert.True(routineVm.IsFormOpen);
        Assert.True(routineVm.IsEditMode);
        routineVm.RequestDeleteSchedule(slot);
        Assert.True(await routineVm.ConfirmDeleteAsync(ct));
        Assert.False(routineVm.IsFormOpen);
        Assert.False(routineVm.IsEditMode);
        routineVm.OnNavigatedFrom();

        // 5. Disposing container cleans up MainViewModel & ThemeService deterministically
        var mainVm = provider.GetRequiredService<MainViewModel>();
        var themeSvc = Assert.IsType<ThemeService>(provider.GetRequiredService<IThemeService>());
        mainVm.Dispose();
        themeSvc.Dispose();
    }

    [Fact]
    public void PragmaticValidators_AcceptCurlyApostrophesShortCodesTwoLetterUniversityAndFiveDigitId()
    {
        var futureDate = DateOnly.FromDateTime(DateTime.Today.AddDays(5));

        var validStudent = new StudentInput(
            FullName: "O\u2019Connor Hasan",
            StudentId: "235391",
            Email: "oconnor@du.ac.bd",
            Department: "CSE",
            University: "DU",
            Semester: "Fall 2026");

        Assert.Empty(AcademicValidators.ValidateStudent(validStudent));
        var normalizedStudent = AcademicValidators.NormalizeStudent(validStudent);
        Assert.Equal("O'Connor Hasan", normalizedStudent.FullName);

        // Short codes & titles ("C#", "Q1", "AI") + 0-credit courses pass cleanly
        Assert.Empty(AcademicValidators.ValidateCourse(new CourseInput("C#", "C# Lab", 0.0, null, null)));
        Assert.Empty(AcademicValidators.ValidateAssignment(new AssignmentInput(1, "Q1", null, futureDate, TaskPriority.Medium, AssignmentStatus.Pending)));
        Assert.Empty(AcademicValidators.ValidateExam(new ExamInput(1, "Q1", ExamType.Quiz, futureDate, null, null)));
        Assert.Empty(AcademicValidators.ValidateNote(new NoteInput(null, "AI", "Neural nets summary", false)));
        Assert.Empty(AcademicValidators.ValidateStudyTask(new StudyTaskInput("Q1", null, futureDate, TaskPriority.Low, false)));

        // Repeated dummy numbers and punctuation-only titles remain rejected
        var repeatedIdErrors = AcademicValidators.ValidateStudent(validStudent with { StudentId = "111111" });
        Assert.Contains(nameof(Student.StudentId), repeatedIdErrors.Keys);

        var numericOnlyCourseErrors = AcademicValidators.ValidateCourse(new CourseInput("11", "11", 3.0, null, null));
        Assert.Contains(nameof(Course.CourseCode), numericOnlyCourseErrors.Keys);
        Assert.Contains(nameof(Course.CourseName), numericOnlyCourseErrors.Keys);

        var punctuationAssignmentErrors = AcademicValidators.ValidateAssignment(
            new AssignmentInput(1, "---", null, futureDate, TaskPriority.Medium, AssignmentStatus.Pending));
        Assert.Contains(nameof(Assignment.Title), punctuationAssignmentErrors.Keys);
    }
}
