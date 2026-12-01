using System;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Aggregates active-semester schedules, attendance, deadlines, exams, and study tasks to produce
/// zero-latency offline risk insights and schedule suggested study blocks cleanly into SQLite.
/// </summary>
public sealed class AcademicAdvisorService : IAcademicAdvisorService
{
    private readonly IClassRoutineService _routineService;
    private readonly IAttendanceService _attendanceService;
    private readonly IAssignmentService _assignmentService;
    private readonly IExamService _examService;
    private readonly IStudyPlannerService _studyPlannerService;

    public AcademicAdvisorService(
        IClassRoutineService routineService,
        IAttendanceService attendanceService,
        IAssignmentService assignmentService,
        IExamService examService,
        IStudyPlannerService studyPlannerService)
    {
        ArgumentNullException.ThrowIfNull(routineService);
        ArgumentNullException.ThrowIfNull(attendanceService);
        ArgumentNullException.ThrowIfNull(assignmentService);
        ArgumentNullException.ThrowIfNull(examService);
        ArgumentNullException.ThrowIfNull(studyPlannerService);

        _routineService = routineService;
        _attendanceService = attendanceService;
        _assignmentService = assignmentService;
        _examService = examService;
        _studyPlannerService = studyPlannerService;
    }

    public async Task<AcademicAdvisorSnapshot> AnalyzeWorkspaceAsync(
        DateOnly? todayLocalOverride = null,
        CancellationToken cancellationToken = default)
    {
        var refTime = todayLocalOverride?.ToDateTime(new TimeOnly(9, 0));

        var schedulesTask = _routineService.GetAllSchedulesAsync(cancellationToken);
        var attendanceTask = _attendanceService.GetAttendanceSummariesAsync(cancellationToken);
        var assignmentsTask = _assignmentService.GetAssignmentOverviewAsync(refTime, cancellationToken);
        var examsTask = _examService.GetExamOverviewAsync(refTime, cancellationToken);
        var plannerTask = _studyPlannerService.GetPlannerOverviewAsync(currentDateTime: refTime, cancellationToken: cancellationToken);

        await Task.WhenAll(schedulesTask, attendanceTask, assignmentsTask, examsTask, plannerTask)
            .ConfigureAwait(false);

        return AcademicAdvisorCalculator.Analyze(
            schedulesTask.Result,
            attendanceTask.Result.Courses,
            assignmentsTask.Result.AllItems,
            examsTask.Result.AllItems,
            plannerTask.Result.AllTasks,
            todayLocalOverride);
    }

    public Task<StudyTask> ApplySuggestionAsync(
        AdvisorStudySuggestion suggestion,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(suggestion);

        var input = new StudyTaskInput(
            Title: suggestion.DraftTitle,
            Description: $"{suggestion.ReasonSummary} · Recommended window: {suggestion.ScheduleBadge}",
            DueDate: suggestion.RecommendedDate,
            Priority: suggestion.ExamId.HasValue ? TaskPriority.High : TaskPriority.Medium,
            IsCompleted: false,
            CourseId: suggestion.CourseId,
            AssignmentId: suggestion.AssignmentId,
            ExamId: suggestion.ExamId,
            EstimatedMinutes: suggestion.EstimatedMinutes,
            RecurrenceRule: StudyRecurrenceRule.None);

        return _studyPlannerService.CreateTaskAsync(input, cancellationToken);
    }
}
