using System;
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
/// Phase III verification suite covering Multi-Semester isolation, Gradebook/GPA/CGPA calculations,
/// Attendance skip/recovery predictions, Lecture+Lab sessions, Excused status, 1-click Quick-Mark,
/// and Linked/Recurring Study Tasks.
/// </summary>
public sealed class AcademicIntelligencePhaseThreeTests : IDisposable
{
    private readonly string _tempDbPath;
    private readonly ServiceProvider _provider;

    public AcademicIntelligencePhaseThreeTests()
    {
        _tempDbPath = Path.Combine(
            Path.GetTempPath(),
            "CampusMateTests",
            $"phase3_ai_{Guid.NewGuid():N}.db");

        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, _tempDbPath);
        _provider = services.BuildServiceProvider();
        _provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync().GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        _provider.Dispose();
        var dir = Path.GetDirectoryName(_tempDbPath);
        if (dir is not null && Directory.Exists(dir))
        {
            foreach (var file in Directory.GetFiles(dir, $"{Path.GetFileName(_tempDbPath)}*"))
            {
                try { File.Delete(file); } catch { /* ignore temp cleanup races */ }
            }
        }
    }

    [Fact]
    public async Task SemesterService_MultiTermIsolationAndArchiving_WorksEndToEnd()
    {
        var ct = TestContext.Current.CancellationToken;
        var semesterSvc = _provider.GetRequiredService<ISemesterService>();
        var courseSvc = _provider.GetRequiredService<ICourseService>();
        var assignmentSvc = _provider.GetRequiredService<IAssignmentService>();

        var fall = await semesterSvc.CreateSemesterAsync(
            new SemesterInput("Fall 2026", new DateOnly(2026, 9, 1), new DateOnly(2026, 12, 20), IsCurrent: true), ct);
        var spring = await semesterSvc.CreateSemesterAsync(
            new SemesterInput("Spring 2027", new DateOnly(2027, 1, 15), new DateOnly(2027, 5, 10), IsCurrent: false), ct);

        // Same course code allowed across distinct semesters, blocked within same semester
        var cFall = await courseSvc.CreateCourseAsync(
            new CourseInput("CSE 4999", "Thesis Fall", 3.0, null, null, SemesterId: fall.Id), ct);
        var cSpring = await courseSvc.CreateCourseAsync(
            new CourseInput("CSE 4999", "Thesis Spring", 3.0, null, null, SemesterId: spring.Id), ct);

        await Assert.ThrowsAsync<InputValidationException>(() =>
            courseSvc.CreateCourseAsync(
                new CourseInput("cse 4999", "Duplicate Fall", 3.0, null, null, SemesterId: fall.Id), ct));

        await assignmentSvc.CreateAssignmentAsync(new AssignmentInput(
            cFall.Id, "Fall Milestone", null, new DateOnly(2026, 11, 20), TaskPriority.High, AssignmentStatus.Pending), ct);
        await assignmentSvc.CreateAssignmentAsync(new AssignmentInput(
            cSpring.Id, "Spring Proposal", null, new DateOnly(2027, 2, 10), TaskPriority.Medium, AssignmentStatus.Pending), ct);

        // Switching workspace filter cleanly isolates courses & assignments by term
        semesterSvc.SetWorkspaceSemesterFilter(fall.Id);
        var fallCourses = await courseSvc.GetCoursesAsync(cancellationToken: ct);
        Assert.Single(fallCourses);
        Assert.Equal("Thesis Fall", fallCourses[0].CourseName);
        Assert.Single(await assignmentSvc.GetAssignmentsAsync(cancellationToken: ct));

        semesterSvc.SetWorkspaceSemesterFilter(spring.Id);
        var springCourses = await courseSvc.GetCoursesAsync(cancellationToken: ct);
        Assert.Single(springCourses);
        Assert.Equal("Thesis Spring", springCourses[0].CourseName);

        // All-semesters view (null) sees both
        semesterSvc.SetWorkspaceSemesterFilter(null);
        Assert.Equal(2, (await courseSvc.GetCoursesAsync(cancellationToken: ct)).Count);

        // Non-empty semester cannot be deleted; archiving preserves courses safely
        await Assert.ThrowsAsync<DatabaseOperationException>(() => semesterSvc.DeleteSemesterAsync(fall.Id, ct));
        var archived = await semesterSvc.SetArchivedAsync(fall.Id, true, ct);
        Assert.True(archived.IsArchived);
        Assert.False(archived.IsCurrent);

        var semList = await semesterSvc.GetSemestersAsync(includeArchived: true, ct);
        Assert.Equal(2, semList.Count);
        Assert.Contains(semList, s => s.Id == fall.Id && s.CourseCount == 1);
    }

    [Fact]
    public async Task GradebookAndGpaCalculator_ComputesWeightedGpaCgpaZeroCreditAndTargetAdvice()
    {
        var ct = TestContext.Current.CancellationToken;
        var semesterSvc = _provider.GetRequiredService<ISemesterService>();
        var courseSvc = _provider.GetRequiredService<ICourseService>();
        var assignmentSvc = _provider.GetRequiredService<IAssignmentService>();
        var examSvc = _provider.GetRequiredService<IExamService>();

        var pastTerm = await semesterSvc.CreateSemesterAsync(new SemesterInput("Summer 2026", IsCurrent: false), ct);
        var currentTerm = await semesterSvc.CreateSemesterAsync(new SemesterInput("Fall 2026", IsCurrent: true), ct);

        // Past term course with manual transcript override: 3.0 cr, A (3.75 on AIUB 4.0)
        await courseSvc.CreateCourseAsync(
            new CourseInput("ENG 2001", "Technical Writing", 3.0, null, null, SemesterId: pastTerm.Id, FinalLetterGrade: "A"), ct);

        // Current term: CSE 3101 (3.0 cr) -> 60% weight graded so far, 51% earned => 85% projected (A = 3.75)
        var cse = await courseSvc.CreateCourseAsync(
            new CourseInput("CSE 3101", "Software Eng", 3.0, null, null, SemesterId: currentTerm.Id), ct);
        await assignmentSvc.CreateAssignmentAsync(new AssignmentInput(
            cse.Id, "Project Phase 1", null, new DateOnly(2026, 11, 15), TaskPriority.High, AssignmentStatus.Submitted,
            ObtainedMarks: 18, MaxMarks: 20, WeightPercentage: 20), ct);
        await examSvc.CreateExamAsync(new ExamInput(
            cse.Id, "Midterm", ExamType.Midterm, new DateOnly(2026, 11, 18), null, null,
            ObtainedMarks: 33, MaxMarks: 40, WeightPercentage: 40), ct);

        // 0-credit seminar with score should display grade badge but stay excluded from GPA denominator
        var seminar = await courseSvc.CreateCourseAsync(
            new CourseInput("GEN 0100", "Ethics Lab", 0.0, null, null, SemesterId: currentTerm.Id), ct);
        await assignmentSvc.CreateAssignmentAsync(new AssignmentInput(
            seminar.Id, "Reflection", null, new DateOnly(2026, 11, 16), TaskPriority.Low, AssignmentStatus.Submitted,
            ObtainedMarks: 50, MaxMarks: 100, WeightPercentage: 100), ct);

        // Ungraded course excluded honestly
        await courseSvc.CreateCourseAsync(
            new CourseInput("MAT 3101", "Linear Algebra", 3.0, null, null, SemesterId: currentTerm.Id), ct);

        semesterSvc.SetWorkspaceSemesterFilter(currentTerm.Id);
        var (items, termGpa, cumulativeCgpa) = await courseSvc.GetCourseGradebookAsync(
            semesterId: currentTerm.Id,
            gradeScaleOverride: GradeScalePreset.Aiub40,
            cancellationToken: ct);

        var cseItem = items.Single(i => i.Id == cse.Id);
        Assert.NotNull(cseItem.GradeProjection);
        Assert.Equal("A", cseItem.GradeProjection!.LetterGrade);
        Assert.Equal(85.0, cseItem.GradeProjection.ProjectedPercentage);
        Assert.Contains("97.5%", cseItem.GradeAdvice); // Need 97.5% on remaining 40% to hit 90 (A+)
        Assert.Equal("3.75", termGpa.GpaDisplay);
        Assert.Equal(3.0, termGpa.GradedCredits);
        Assert.Equal("3.75", cumulativeCgpa.GpaDisplay);
        Assert.Equal(6.0, cumulativeCgpa.GradedCredits);

        var seminarItem = items.Single(i => i.Id == seminar.Id);
        Assert.True(seminarItem.GradeProjection!.IsExcludedFromGpa);
    }

    [Fact]
    public async Task AttendancePredictor_SupportsExcusedMultiSessionAndQuickMark()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseSvc = _provider.GetRequiredService<ICourseService>();
        var routineSvc = _provider.GetRequiredService<IClassRoutineService>();
        var attendanceSvc = _provider.GetRequiredService<IAttendanceService>();

        var course = await courseSvc.CreateCourseAsync(
            new CourseInput("CSE 4010", "Operating Systems", 3.0, null, null, TargetAttendancePercent: 80.0), ct);

        var d = new DateOnly(2026, 11, 20);
        // Same date allows Lecture + Lab separately, while duplicate Lecture throws
        await attendanceSvc.CreateAttendanceAsync(
            new AttendanceInput(course.Id, d, AttendanceStatus.Present, "Morning theory", AttendanceSessionType.Lecture), ct);
        await attendanceSvc.CreateAttendanceAsync(
            new AttendanceInput(course.Id, d, AttendanceStatus.Excused, "Medical letter", AttendanceSessionType.Lab), ct);

        await Assert.ThrowsAsync<DatabaseOperationException>(() =>
            attendanceSvc.CreateAttendanceAsync(
                new AttendanceInput(course.Id, d, AttendanceStatus.Absent, null, AttendanceSessionType.Lecture), ct));

        // 1 Present, 1 Excused => Excused excluded from denominator => 1/1 = 100%, target 80%
        var (summaries, overall) = await attendanceSvc.GetAttendanceSummariesAsync(ct);
        var summary = Assert.Single(summaries);
        Assert.Equal(100.0, summary.AttendancePercentage);
        Assert.Equal(1, summary.ExcusedCount);
        Assert.Equal(1, overall.TotalExcused);

        // Add 3 Absences => 1/4 = 25%, need ceil((0.8*4 - 1) / 0.2) = 11 consecutive classes for 80%
        await attendanceSvc.CreateAttendanceAsync(new AttendanceInput(course.Id, d.AddDays(1), AttendanceStatus.Absent, null), ct);
        await attendanceSvc.CreateAttendanceAsync(new AttendanceInput(course.Id, d.AddDays(2), AttendanceStatus.Absent, null), ct);
        await attendanceSvc.CreateAttendanceAsync(new AttendanceInput(course.Id, d.AddDays(3), AttendanceStatus.Absent, null), ct);

        var (afterAbsences, _) = await attendanceSvc.GetAttendanceSummariesAsync(ct);
        Assert.Equal(25.0, afterAbsences[0].AttendancePercentage);
        Assert.Equal(11, afterAbsences[0].ClassesNeededToRecover);
        Assert.Contains("11", afterAbsences[0].MarginAdvice);

        // Safe skip math check: 9/10 at 80% -> floor(9/0.8 - 10) = 1 safe skip
        var (_, _, safeAdvice, safeTone) = (0, 0, "", SemanticTone.Neutral);
        var margin = AttendanceCalculator.CalculateMarginAdvice(9, 10, 80.0);
        safeAdvice = margin.Advice;
        safeTone = margin.Tone;
        Assert.Equal(1, margin.SafeSkipsRemaining);
        Assert.Equal(SemanticTone.Success, safeTone);
        Assert.Contains("miss 1 more", safeAdvice);

        // Today Quick-Mark populates Lecture + Lab from ClassSchedules and updates cleanly
        var friday = new DateTime(2026, 11, 27, 9, 0, 0);
        await routineSvc.CreateScheduleAsync(new ClassScheduleInput(
            course.Id, DayOfWeek.Friday, new TimeOnly(10, 0), new TimeOnly(11, 30), "Room 201"), ct);
        await routineSvc.CreateScheduleAsync(new ClassScheduleInput(
            course.Id, DayOfWeek.Friday, new TimeOnly(14, 0), new TimeOnly(16, 0), "Lab 02"), ct);

        var quickItems = await attendanceSvc.GetTodaysQuickMarkItemsAsync(friday, ct);
        Assert.Equal(2, quickItems.Count);
        Assert.Equal(AttendanceSessionType.Lecture, quickItems[0].SuggestedSessionType);
        Assert.Equal(AttendanceSessionType.Lab, quickItems[1].SuggestedSessionType);

        await attendanceSvc.QuickMarkAttendanceAsync(
            course.Id, DateOnly.FromDateTime(friday), AttendanceStatus.Present, quickItems[0].SuggestedSessionType, "Quick", ct);
        await attendanceSvc.QuickMarkAttendanceAsync(
            course.Id, DateOnly.FromDateTime(friday), AttendanceStatus.Late, quickItems[0].SuggestedSessionType, "Updated quick", ct);

        var refreshedQuick = await attendanceSvc.GetTodaysQuickMarkItemsAsync(friday, ct);
        Assert.Equal(AttendanceStatus.Late, refreshedQuick[0].LoggedStatus);
    }

    [Fact]
    public async Task StudyPlannerService_LinksCourseExamAssignment_LogsMinutes_AndSpawnsRecurringHabits()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseSvc = _provider.GetRequiredService<ICourseService>();
        var examSvc = _provider.GetRequiredService<IExamService>();
        var plannerSvc = _provider.GetRequiredService<IStudyPlannerService>();

        var course = await courseSvc.CreateCourseAsync(
            new CourseInput("CSE 3205", "Database Systems", 3.0, null, null), ct);
        var exam = await examSvc.CreateExamAsync(new ExamInput(
            course.Id, "Final Exam", ExamType.Final, new DateOnly(2026, 12, 15), "Hall A", null), ct);

        var startDate = new DateOnly(2026, 12, 4); // Friday
        var task = await plannerSvc.CreateTaskAsync(new StudyTaskInput(
            Title: "Practice B+ Trees",
            Description: "Solve 3 past papers",
            DueDate: startDate,
            Priority: TaskPriority.High,
            IsCompleted: false,
            CourseId: null, // Should auto-resolve CourseId from ExamId!
            AssignmentId: null,
            ExamId: exam.Id,
            EstimatedMinutes: 50,
            RecurrenceRule: StudyRecurrenceRule.Weekdays), ct);

        Assert.Equal(course.Id, task.CourseId);
        Assert.Equal(exam.Id, task.ExamId);

        // Log focus minutes
        var logged = await plannerSvc.LogStudyMinutesAsync(task.Id, 25, ct);
        Assert.Equal(25, logged.LoggedFocusMinutes);

        var filtered = await plannerSvc.GetTasksAsync(
            searchText: null,
            statusFilter: StudyTaskFilterOption.All,
            priorityFilter: null,
            courseFilter: course.Id,
            recurrenceFilter: StudyRecurrenceRule.Weekdays,
            cancellationToken: ct);
        var item = Assert.Single(filtered);
        Assert.Contains("CSE 3205", item.LinkedTargetLabel);
        Assert.Equal("25m / 50m", item.DurationDisplay);
        Assert.Equal("Weekdays", item.RecurrenceLabel);

        // Completing a Friday Weekdays habit schedules next occurrence cleanly on Monday (skipping Sat/Sun)
        await plannerSvc.SetTaskCompletionAsync(task.Id, true, ct);
        var allAfterDone = await plannerSvc.GetTasksAsync(cancellationToken: ct);
        Assert.Equal(2, allAfterDone.Count);
        var nextTask = Assert.Single(allAfterDone, t => !t.IsCompleted);
        Assert.Equal(new DateOnly(2026, 12, 7), nextTask.DueDate); // Monday!
        Assert.Equal(StudyRecurrenceRule.Weekdays, nextTask.RecurrenceRule);

        // Deleting linked Exam preserves the StudyTask (SetNull)
        await examSvc.DeleteExamAsync(exam.Id, ct);
        var loadedAfterExamDelete = await plannerSvc.GetTaskByIdAsync(nextTask.Id, cancellationToken: ct);
        Assert.NotNull(loadedAfterExamDelete);
        Assert.Null(loadedAfterExamDelete.ExamId);
        Assert.Equal(course.Id, loadedAfterExamDelete.CourseId);
    }

    [Fact]
    public void SettingsViewModel_PersistsAcademicGradingAndAttendancePreferences()
    {
        var settingsVm = _provider.GetRequiredService<SettingsViewModel>();
        settingsVm.SelectedGradeScale = settingsVm.GradeScaleOptions.First(o => o.Value == GradeScalePreset.UgcBangladesh40);
        settingsVm.SelectedTargetAttendance = settingsVm.TargetAttendanceOptions.First(o => Math.Abs(o.Value - 85.0) < 0.1);
        settingsVm.SelectedLateAttendanceWeight = settingsVm.LateAttendanceWeightOptions.First(o => Math.Abs(o.Value - 0.5) < 0.05);

        var prefs = _provider.GetRequiredService<IAppPreferencesService>();
        Assert.Equal(GradeScalePreset.UgcBangladesh40, prefs.LoadGradeScalePreset());
        Assert.Equal(85.0, prefs.LoadTargetAttendancePercent());
        Assert.Equal(0.5, prefs.LoadLateAttendanceWeight());
    }
}
