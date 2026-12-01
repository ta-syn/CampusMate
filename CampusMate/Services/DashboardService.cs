using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Aggregates real SQLite data across Student Profile, Courses, Class Routine, and Attendance
/// to populate the live Dashboard without demo data.
/// </summary>
public sealed class DashboardService : IDashboardService
{
    private readonly IStudentService _studentService;
    private readonly ICourseService _courseService;
    private readonly IClassRoutineService _routineService;
    private readonly IAttendanceService _attendanceService;
    private readonly IAssignmentService _assignmentService;
    private readonly IExamService _examService;
    private readonly INoteService _noteService;
    private readonly IStudyPlannerService _studyPlannerService;
    private readonly ISemesterService? _semesterService;

    public DashboardService(
        IStudentService studentService,
        ICourseService courseService,
        IClassRoutineService routineService,
        IAttendanceService attendanceService,
        IAssignmentService assignmentService,
        IExamService examService,
        INoteService noteService,
        IStudyPlannerService studyPlannerService,
        ISemesterService? semesterService = null)
    {
        ArgumentNullException.ThrowIfNull(studentService);
        ArgumentNullException.ThrowIfNull(courseService);
        ArgumentNullException.ThrowIfNull(routineService);
        ArgumentNullException.ThrowIfNull(attendanceService);
        ArgumentNullException.ThrowIfNull(assignmentService);
        ArgumentNullException.ThrowIfNull(examService);
        ArgumentNullException.ThrowIfNull(noteService);
        ArgumentNullException.ThrowIfNull(studyPlannerService);

        _studentService = studentService;
        _courseService = courseService;
        _routineService = routineService;
        _attendanceService = attendanceService;
        _assignmentService = assignmentService;
        _examService = examService;
        _noteService = noteService;
        _studyPlannerService = studyPlannerService;
        _semesterService = semesterService;
    }

    public async Task<DashboardSummarySnapshot> GetDashboardSnapshotAsync(
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default)
    {
        var now = currentDateTime ?? DateTime.Now;
        var todayLocal = AcademicDeadlinesCalculator.NormalizeToLocalDate(now);
        var weekStartMonday = ProductivityCalculator.GetMondayOfWeek(todayLocal);

        var studentTask = _studentService.GetActiveIdentitySummaryAsync(cancellationToken);
        var gradebookTask = _courseService.GetCourseGradebookAsync(cancellationToken: cancellationToken);
        var routineTask = _routineService.GetWeeklyRoutineAsync(now, cancellationToken);
        var attendanceTask = _attendanceService.GetAttendanceSummariesAsync(cancellationToken);
        var assignmentTask = _assignmentService.GetAssignmentOverviewAsync(now, cancellationToken);
        var examTask = _examService.GetExamOverviewAsync(now, cancellationToken);
        var noteSummaryTask = _noteService.GetNotesDashboardSummaryAsync(cancellationToken);
        var studyTask = _studyPlannerService.GetPlannerOverviewAsync(weekStartMonday, now, cancellationToken);
        var activeSemesterTask = _semesterService is not null && _semesterService.ActiveWorkspaceSemesterId is { } activeId
            ? _semesterService.GetSemesterByIdAsync(activeId, cancellationToken)
            : Task.FromResult<Semester?>(null);

        await Task.WhenAll(
            studentTask,
            gradebookTask,
            routineTask,
            attendanceTask,
            assignmentTask,
            examTask,
            noteSummaryTask,
            studyTask,
            activeSemesterTask);

        var student = studentTask.Result;
        var (courseItems, termGpa, cumulativeCgpa) = gradebookTask.Result;
        var courses = courseItems.Select(ci => ci.SourceCourse).ToList();
        var activeSemesterName = activeSemesterTask.Result?.Name ?? student?.Semester;
        var weeklyRoutine = routineTask.Result;
        IReadOnlyList<ClassScheduleItem> todaysClasses =
            weeklyRoutine.FirstOrDefault(day => day.IsToday)?.Classes ?? [];
        var (courseAttendance, overallAttendance) = attendanceTask.Result;
        var (assignmentSummary, allAssignments) = assignmentTask.Result;
        var (examSummary, allExams) = examTask.Result;
        var noteSummary = noteSummaryTask.Result;
        var (studySummary, allStudyTasks) = studyTask.Result;

        var totalCredits = courses.Sum(c => c.CreditHours);
        var totalWeeklySlots = weeklyRoutine.Sum(d => d.Classes.Count);

        var runningClass = todaysClasses.FirstOrDefault(c => c.TodayStatus == ScheduleTimeStatus.InProgress);
        var nextClass = todaysClasses.FirstOrDefault(c => c.TodayStatus == ScheduleTimeStatus.Upcoming);

        string todayCaption;
        string todayBadgeText;
        SemanticTone todayBadgeTone;

        if (todaysClasses.Count == 0)
        {
            todayCaption = "No classes scheduled today";
            todayBadgeText = "Free Day";
            todayBadgeTone = SemanticTone.Neutral;
        }
        else if (runningClass is not null)
        {
            todayCaption = $"In Progress: {runningClass.CourseCode} ({runningClass.Room})";
            todayBadgeText = "1 Running";
            todayBadgeTone = SemanticTone.Success;
        }
        else if (nextClass is not null)
        {
            todayCaption = $"Next: {nextClass.CourseCode} at {ClassScheduleItem.FormatTime(nextClass.StartTime)}";
            todayBadgeText = $"{todaysClasses.Count(c => c.TodayStatus == ScheduleTimeStatus.Upcoming)} Upcoming";
            todayBadgeTone = SemanticTone.Primary;
        }
        else
        {
            todayCaption = "All today's classes have finished";
            todayBadgeText = "Completed";
            todayBadgeTone = SemanticTone.Success;
        }

        var upcomingAssignments = allAssignments
            .Where(a => !a.IsSubmitted)
            .OrderBy(a => a.DueDate)
            .ThenByDescending(a => a.Priority)
            .Take(5)
            .ToList();

        var upcomingExams = allExams
            .Where(e => e.IsUpcoming)
            .OrderBy(e => e.ExamDate)
            .ThenBy(e => e.Title, StringComparer.OrdinalIgnoreCase)
            .Take(5)
            .ToList();

        var reminders = AcademicDeadlinesCalculator.BuildInAppReminders(allAssignments, allExams, maxCount: 6);
        var activeAssignmentsCount = assignmentSummary.PendingCount + assignmentSummary.InProgressCount;

        var todayStudyTasks = allStudyTasks
            .Where(t => t.DueDate == todayLocal)
            .OrderBy(t => t.IsCompleted)
            .ThenByDescending(t => t.Priority)
            .ToList();

        var upcomingStudyTasks = allStudyTasks
            .Where(t => !t.IsCompleted)
            .OrderBy(t => t.DueDate ?? DateOnly.MaxValue)
            .ThenByDescending(t => t.Priority)
            .Take(5)
            .ToList();

        var metrics = new List<DashboardMetric>
        {
            new(
                "Enrolled Courses",
                courses.Count.ToString(),
                courses.Count == 0 ? "Add courses in Courses module" : $"{totalCredits:0.#} total credit hours",
                "IconCourses",
                SemanticTone.Primary),
            new(
                "Today's Classes",
                todaysClasses.Count.ToString(),
                todayCaption,
                "IconRoutine",
                SemanticTone.Accent),
            new(
                "Overall Attendance",
                overallAttendance.PercentageDisplay,
                overallAttendance.BreakdownSummary,
                "IconAttendance",
                overallAttendance.TotalRecordedClasses == 0 ? SemanticTone.Neutral : overallAttendance.StatusTone),
            new(
                "Pending Assignments",
                activeAssignmentsCount.ToString(),
                assignmentSummary.TotalCount == 0
                    ? "No assignments scheduled yet"
                    : assignmentSummary.NearestDeadlineSummary,
                "IconAssignments",
                activeAssignmentsCount == 0 ? SemanticTone.Success : SemanticTone.Primary),
            new(
                "Overdue Assignments",
                assignmentSummary.OverdueCount.ToString(),
                assignmentSummary.TotalCount == 0
                    ? "No deadlines tracked yet"
                    : $"{assignmentSummary.SubmittedCount} submitted of {assignmentSummary.TotalCount} total",
                "IconWarning",
                assignmentSummary.OverdueCount > 0 ? SemanticTone.Danger : SemanticTone.Success),
            new(
                "Upcoming Exams",
                examSummary.UpcomingCount.ToString(),
                examSummary.NextExamSummary,
                "IconExams",
                examSummary.UpcomingCount == 0
                    ? SemanticTone.Neutral
                    : (examSummary.NextExam?.DaysUntilExam <= 1 ? SemanticTone.Warning : SemanticTone.Accent)),
            new(
                "Study Notes",
                noteSummary.TotalCount.ToString(),
                noteSummary.TotalCount == 0
                    ? "Capture lecture & formula notes"
                    : $"{noteSummary.PinnedCount} pinned · {noteSummary.CourseLinkedCount} course notes",
                "IconNotes",
                noteSummary.PinnedCount > 0 ? SemanticTone.Accent : SemanticTone.Primary),
            new(
                "Study Progress",
                studySummary.CompletionPercentageDisplay,
                studySummary.TotalCount == 0
                    ? "No study tasks added yet"
                    : $"{studySummary.CompletedCount}/{studySummary.TotalCount} done · {studySummary.OverdueCount} overdue",
                "IconStudyPlanner",
                studySummary.CompletionTone)
        };

        var studentContext = student is null
            ? null
            : $"{student.StudentId} · {student.Department} · {activeSemesterName ?? student.Semester}";

        return new DashboardSummarySnapshot(
            ActiveStudentName: student?.FullName,
            ActiveStudentContext: studentContext,
            ActiveCourseCount: courses.Count,
            TotalCredits: totalCredits,
            WeeklyScheduleCount: totalWeeklySlots,
            SummaryMetrics: metrics,
            TodaysSchedule: todaysClasses,
            TodayScheduleSubtitle: $"{now:dddd, MMMM d} · {todayCaption}",
            TodayScheduleBadgeText: todayBadgeText,
            TodayScheduleBadgeTone: todayBadgeTone,
            CourseAttendanceOverview: courseAttendance,
            OverallAttendance: overallAttendance,
            EnrolledCourses: courses,
            AssignmentSummary: assignmentSummary,
            UpcomingAssignments: upcomingAssignments,
            ExamSummary: examSummary,
            UpcomingExams: upcomingExams,
            DeadlineReminders: reminders,
            NoteSummary: noteSummary,
            StudySummary: studySummary,
            TodayStudyTasks: todayStudyTasks,
            UpcomingStudyTasks: upcomingStudyTasks,
            TermGpa: termGpa,
            CumulativeCgpa: cumulativeCgpa,
            ActiveSemesterName: activeSemesterName);
    }
}
