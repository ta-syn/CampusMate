using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Models;
using CampusMate.Services;
using CommunityToolkit.Mvvm.Input;

namespace CampusMate.ViewModels;

/// <summary>
/// Live SQLite-backed Dashboard ViewModel displaying real student identity, course counts,
/// today's class timetable, weighted attendance, upcoming assignments/overdue alerts,
/// upcoming exams countdowns, and honest empty states.
/// </summary>
public sealed class DashboardViewModel : PageViewModelBase
{
    private readonly IDashboardService _dashboardService;
    private readonly IDatabaseInitializer _databaseInitializer;

    private bool _isLoading;
    private string _currentDateLabel = DateTime.Now.ToString("dddd, MMMM d, yyyy");
    private string _studentContextLabel = "Local SQLite Active";
    private string _databaseStatusLine = "Connected (SQLite)";
    private string _todayScheduleSubtitle = "Loading today's classes...";
    private string _todayScheduleBadgeText = "Loading";
    private SemanticTone _todayScheduleBadgeTone = SemanticTone.Neutral;

    private string _overallAttendanceBadgeText = "N/A";
    private SemanticTone _overallAttendanceBadgeTone = SemanticTone.Neutral;
    private string _overallAttendanceCaption = "No attendance records logged yet";

    private string _assignmentSummarySubtitle = "No assignments scheduled";
    private string _assignmentSummaryBadgeText = "0 Active";
    private SemanticTone _assignmentSummaryBadgeTone = SemanticTone.Neutral;

    private string _examSummarySubtitle = "No exams scheduled";
    private string _examSummaryBadgeText = "0 Upcoming";
    private SemanticTone _examSummaryBadgeTone = SemanticTone.Neutral;

    private IReadOnlyList<DeadlineAlertItem> _deadlineReminders = [];

    public DashboardViewModel(
        IAppInfoService appInfoService,
        IDashboardService dashboardService,
        IDatabaseInitializer databaseInitializer)
        : base(
            section: AppSection.Dashboard,
            title: $"Welcome to {appInfoService.ApplicationName}",
            subtitle: appInfoService.Subtitle,
            sectionTag: "LIVE SQLITE OVERVIEW",
            description:
                "Live summary of student profile, enrolled courses, today's routine, attendance, assignments, and exams.",
            plannedPhase: "Phase 07 · Active",
            plannedCapabilities:
            [
                "Notes & Study Planner aggregations arrive in Phase 08"
            ])
    {
        ArgumentNullException.ThrowIfNull(appInfoService);
        ArgumentNullException.ThrowIfNull(dashboardService);
        ArgumentNullException.ThrowIfNull(databaseInitializer);

        _dashboardService = dashboardService;
        _databaseInitializer = databaseInitializer;

        GreetingHeading = $"Welcome to {appInfoService.ApplicationName}";
        GreetingSubheading = appInfoService.Subtitle;

        SummaryMetrics = [];
        TodaysSchedule = [];
        AttendanceOverview = [];
        EnrolledCourses = [];
        UpcomingAssignments = [];
        UpcomingExams = [];

        RefreshCommand = new AsyncRelayCommand(() => LoadDashboardAsync());
        InitializationTask = LoadDashboardAsync();
    }

    public Task InitializationTask { get; }

    public string GreetingHeading { get; }
    public string GreetingSubheading { get; }
    public string CurrentDateLabel { get => _currentDateLabel; private set => SetProperty(ref _currentDateLabel, value); }

    public bool IsLoading
    {
        get => _isLoading;
        private set => SetProperty(ref _isLoading, value);
    }

    public string StudentContextLabel { get => _studentContextLabel; private set => SetProperty(ref _studentContextLabel, value); }
    public string DatabaseStatusLine { get => _databaseStatusLine; private set => SetProperty(ref _databaseStatusLine, value); }
    public string TodayScheduleSubtitle { get => _todayScheduleSubtitle; private set => SetProperty(ref _todayScheduleSubtitle, value); }
    public string TodayScheduleBadgeText { get => _todayScheduleBadgeText; private set => SetProperty(ref _todayScheduleBadgeText, value); }
    public SemanticTone TodayScheduleBadgeTone { get => _todayScheduleBadgeTone; private set => SetProperty(ref _todayScheduleBadgeTone, value); }

    public string OverallAttendanceBadgeText { get => _overallAttendanceBadgeText; private set => SetProperty(ref _overallAttendanceBadgeText, value); }
    public SemanticTone OverallAttendanceBadgeTone { get => _overallAttendanceBadgeTone; private set => SetProperty(ref _overallAttendanceBadgeTone, value); }
    public string OverallAttendanceCaption { get => _overallAttendanceCaption; private set => SetProperty(ref _overallAttendanceCaption, value); }

    public string AssignmentSummarySubtitle { get => _assignmentSummarySubtitle; private set => SetProperty(ref _assignmentSummarySubtitle, value); }
    public string AssignmentSummaryBadgeText { get => _assignmentSummaryBadgeText; private set => SetProperty(ref _assignmentSummaryBadgeText, value); }
    public SemanticTone AssignmentSummaryBadgeTone { get => _assignmentSummaryBadgeTone; private set => SetProperty(ref _assignmentSummaryBadgeTone, value); }

    public string ExamSummarySubtitle { get => _examSummarySubtitle; private set => SetProperty(ref _examSummarySubtitle, value); }
    public string ExamSummaryBadgeText { get => _examSummaryBadgeText; private set => SetProperty(ref _examSummaryBadgeText, value); }
    public SemanticTone ExamSummaryBadgeTone { get => _examSummaryBadgeTone; private set => SetProperty(ref _examSummaryBadgeTone, value); }

    public IReadOnlyList<DeadlineAlertItem> DeadlineReminders
    {
        get => _deadlineReminders;
        private set => SetProperty(ref _deadlineReminders, value);
    }

    public bool HasClassesToday => TodaysSchedule.Count > 0;
    public bool HasNoClassesToday => !HasClassesToday;
    public bool HasAttendanceOverview => AttendanceOverview.Count > 0;
    public bool HasNoAttendanceData => !HasAttendanceOverview;
    public bool HasEnrolledCourses => EnrolledCourses.Count > 0;
    public bool HasNoEnrolledCourses => !HasEnrolledCourses;
    public bool HasUpcomingAssignments => UpcomingAssignments.Count > 0;
    public bool HasNoUpcomingAssignments => !HasUpcomingAssignments;
    public bool HasUpcomingExams => UpcomingExams.Count > 0;
    public bool HasNoUpcomingExams => !HasUpcomingExams;

    public ObservableCollection<DashboardMetric> SummaryMetrics { get; }
    public ObservableCollection<ClassScheduleItem> TodaysSchedule { get; }
    public ObservableCollection<CourseAttendanceSummary> AttendanceOverview { get; }
    public ObservableCollection<CourseListItem> EnrolledCourses { get; }
    public ObservableCollection<AssignmentListItem> UpcomingAssignments { get; }
    public ObservableCollection<ExamListItem> UpcomingExams { get; }

    public IAsyncRelayCommand RefreshCommand { get; }

    public async Task LoadDashboardAsync(DateTime? nowOverride = null, CancellationToken cancellationToken = default)
    {
        IsLoading = true;
        try
        {
            CurrentDateLabel = (nowOverride ?? DateTime.Now).ToString("dddd, MMMM d, yyyy");
            var snapshot = await _dashboardService.GetDashboardSnapshotAsync(nowOverride, cancellationToken);

            StudentContextLabel = snapshot.ActiveStudentName is null
                ? "Student profile not configured yet"
                : $"{snapshot.ActiveStudentName} · {snapshot.ActiveStudentContext}";

            DatabaseStatusLine = _databaseInitializer.LastStatus?.StatusMessage ?? "SQLite Connected";

            SummaryMetrics.Clear();
            foreach (var metric in snapshot.SummaryMetrics)
            {
                SummaryMetrics.Add(metric);
            }

            TodaysSchedule.Clear();
            foreach (var item in snapshot.TodaysSchedule)
            {
                TodaysSchedule.Add(item);
            }

            TodayScheduleSubtitle = snapshot.TodayScheduleSubtitle;
            TodayScheduleBadgeText = snapshot.TodayScheduleBadgeText;
            TodayScheduleBadgeTone = snapshot.TodayScheduleBadgeTone;

            AttendanceOverview.Clear();
            foreach (var summary in snapshot.CourseAttendanceOverview)
            {
                AttendanceOverview.Add(summary);
            }

            OverallAttendanceBadgeText = snapshot.OverallAttendance.PercentageDisplay;
            OverallAttendanceBadgeTone = snapshot.OverallAttendance.StatusTone;
            OverallAttendanceCaption = snapshot.OverallAttendance.BreakdownSummary;

            EnrolledCourses.Clear();
            foreach (var course in snapshot.EnrolledCourses)
            {
                EnrolledCourses.Add(new CourseListItem(course));
            }

            UpcomingAssignments.Clear();
            foreach (var assignment in snapshot.UpcomingAssignments)
            {
                UpcomingAssignments.Add(assignment);
            }

            var aSummary = snapshot.AssignmentSummary;
            var activeCount = aSummary.PendingCount + aSummary.InProgressCount;
            AssignmentSummarySubtitle = aSummary.TotalCount == 0
                ? "No assignments added yet"
                : $"{aSummary.TotalCount} total · {aSummary.PendingCount} pending · {aSummary.InProgressCount} in progress · {aSummary.SubmittedCount} submitted";
            AssignmentSummaryBadgeText = aSummary.OverdueCount > 0
                ? $"{aSummary.OverdueCount} Overdue"
                : $"{activeCount} Active";
            AssignmentSummaryBadgeTone = aSummary.OverdueCount > 0
                ? SemanticTone.Danger
                : activeCount > 0 ? SemanticTone.Primary : SemanticTone.Success;

            UpcomingExams.Clear();
            foreach (var exam in snapshot.UpcomingExams)
            {
                UpcomingExams.Add(exam);
            }

            var eSummary = snapshot.ExamSummary;
            ExamSummarySubtitle = eSummary.NextExamSummary;
            ExamSummaryBadgeText = eSummary.NextExam?.CountdownLabel ?? "None";
            ExamSummaryBadgeTone = eSummary.NextExam?.CountdownTone ?? SemanticTone.Neutral;

            DeadlineReminders = snapshot.DeadlineReminders;

            OnPropertyChanged(nameof(HasClassesToday));
            OnPropertyChanged(nameof(HasNoClassesToday));
            OnPropertyChanged(nameof(HasAttendanceOverview));
            OnPropertyChanged(nameof(HasNoAttendanceData));
            OnPropertyChanged(nameof(HasEnrolledCourses));
            OnPropertyChanged(nameof(HasNoEnrolledCourses));
            OnPropertyChanged(nameof(HasUpcomingAssignments));
            OnPropertyChanged(nameof(HasNoUpcomingAssignments));
            OnPropertyChanged(nameof(HasUpcomingExams));
            OnPropertyChanged(nameof(HasNoUpcomingExams));
        }
        catch (DatabaseOperationException ex)
        {
            DatabaseStatusLine = ex.UserMessage;
        }
        finally
        {
            IsLoading = false;
        }
    }
}