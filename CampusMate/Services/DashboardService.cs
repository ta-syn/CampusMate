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

    public DashboardService(
        IStudentService studentService,
        ICourseService courseService,
        IClassRoutineService routineService,
        IAttendanceService attendanceService)
    {
        ArgumentNullException.ThrowIfNull(studentService);
        ArgumentNullException.ThrowIfNull(courseService);
        ArgumentNullException.ThrowIfNull(routineService);
        ArgumentNullException.ThrowIfNull(attendanceService);

        _studentService = studentService;
        _courseService = courseService;
        _routineService = routineService;
        _attendanceService = attendanceService;
    }

    public async Task<DashboardSummarySnapshot> GetDashboardSnapshotAsync(
        DateTime? currentDateTime = null,
        CancellationToken cancellationToken = default)
    {
        var now = currentDateTime ?? DateTime.Now;

        var student = await _studentService.GetActiveProfileAsync(cancellationToken);
        var courses = await _courseService.GetCoursesAsync(cancellationToken: cancellationToken);
        var weeklyRoutine = await _routineService.GetWeeklyRoutineAsync(now, cancellationToken);
        IReadOnlyList<ClassScheduleItem> todaysClasses =
            weeklyRoutine.FirstOrDefault(day => day.IsToday)?.Classes ?? [];
        var (courseAttendance, overallAttendance) = await _attendanceService.GetAttendanceSummariesAsync(cancellationToken);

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
                "Recorded Sessions",
                overallAttendance.TotalRecordedClasses.ToString(),
                totalWeeklySlots == 0
                    ? "Weekly timetable not set yet"
                    : $"{totalWeeklySlots} weekly class slot(s) configured",
                "IconInfo",
                totalWeeklySlots == 0 && overallAttendance.TotalRecordedClasses == 0
                    ? SemanticTone.Neutral
                    : SemanticTone.Success)
        };

        var studentContext = student is null
            ? null
            : $"{student.StudentId} · {student.Department} · {student.Semester}";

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
            EnrolledCourses: courses);
    }
}