using System;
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
/// today's class timetable, course-wise and overall weighted attendance, and honest empty states.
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
                "Live summary of your student profile, enrolled courses, today's schedule, and weighted attendance.",
            plannedPhase: "Phase 06 · Active",
            plannedCapabilities:
            [
                "Assignments & Exam deadlines will connect in Phase 07",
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

    public bool HasClassesToday => TodaysSchedule.Count > 0;
    public bool HasNoClassesToday => !HasClassesToday;
    public bool HasAttendanceOverview => AttendanceOverview.Count > 0;
    public bool HasNoAttendanceData => !HasAttendanceOverview;
    public bool HasEnrolledCourses => EnrolledCourses.Count > 0;
    public bool HasNoEnrolledCourses => !HasEnrolledCourses;

    public ObservableCollection<DashboardMetric> SummaryMetrics { get; }
    public ObservableCollection<ClassScheduleItem> TodaysSchedule { get; }
    public ObservableCollection<CourseAttendanceSummary> AttendanceOverview { get; }
    public ObservableCollection<CourseListItem> EnrolledCourses { get; }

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

            OnPropertyChanged(nameof(HasClassesToday));
            OnPropertyChanged(nameof(HasNoClassesToday));
            OnPropertyChanged(nameof(HasAttendanceOverview));
            OnPropertyChanged(nameof(HasNoAttendanceData));
            OnPropertyChanged(nameof(HasEnrolledCourses));
            OnPropertyChanged(nameof(HasNoEnrolledCourses));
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