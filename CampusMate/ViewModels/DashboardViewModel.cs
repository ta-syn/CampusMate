using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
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
public sealed class DashboardViewModel : WorkspacePageViewModelBase
{
    private readonly IDashboardService _dashboardService;
    private readonly IDatabaseInitializer _databaseInitializer;
    private readonly IStudyPlannerService? _studyPlannerService;
    private readonly IAppPreferencesService? _preferencesService;
    private readonly IAcademicAdvisorService? _advisorService;
    private readonly INavigationService? _navigationService;
    private string _advisorHeadline = "Analyzing academic workload...";
    private SemanticTone _advisorTone = SemanticTone.Primary;
    private string? _advisorFeedbackMessage;

    private string _currentDateLabel = DateTime.Now.ToString("dddd, MMMM d, yyyy");
    private string _studentContextLabel = "Local SQLite Active";
    private string _databaseStatusLine = "Connected (SQLite)";
    private string _lastRefreshedText = "Syncing...";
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

    private string _notesSummarySubtitle = "No study notes saved yet";
    private string _notesSummaryBadgeText = "0 Notes";
    private SemanticTone _notesSummaryBadgeTone = SemanticTone.Neutral;

    private string _studySummarySubtitle = "No study tasks added yet";
    private string _studySummaryBadgeText = "N/A";
    private SemanticTone _studySummaryBadgeTone = SemanticTone.Neutral;
    private double _studyCompletionProgressValue;

    private string _termGpaDisplay = "N/A";
    private string _termGpaBreakdown = "No graded courses yet";
    private SemanticTone _termGpaTone = SemanticTone.Neutral;
    private string _cumulativeCgpaDisplay = "N/A";
    private string _cumulativeCgpaBreakdown = "Cumulative CGPA across terms";
    private SemanticTone _cumulativeCgpaTone = SemanticTone.Neutral;
    private string _activeSemesterDisplay = "Current Term";

    private IReadOnlyList<DeadlineAlertItem> _deadlineReminders = [];

    public DashboardViewModel(
        IAppInfoService appInfoService,
        IDashboardService dashboardService,
        IDatabaseInitializer databaseInitializer,
        IStudyPlannerService? studyPlannerService = null,
        IAppPreferencesService? preferencesService = null,
        IAcademicAdvisorService? advisorService = null,
        INavigationService? navigationService = null)
        : base(
            section: AppSection.Dashboard,
            title: $"Welcome to {appInfoService.ApplicationName}",
            subtitle: appInfoService.Subtitle,
            description:
                "Live academic hub connected to SQLite: Courses, Routine, Attendance, Assignments, Exams, Notes & Study Planner.")
    {
        ArgumentNullException.ThrowIfNull(appInfoService);
        ArgumentNullException.ThrowIfNull(dashboardService);
        ArgumentNullException.ThrowIfNull(databaseInitializer);

        _dashboardService = dashboardService;
        _databaseInitializer = databaseInitializer;
        _studyPlannerService = studyPlannerService;
        _preferencesService = preferencesService;
        _advisorService = advisorService;
        _navigationService = navigationService;

        GreetingHeading = $"Welcome to {appInfoService.ApplicationName}";
        GreetingSubheading = appInfoService.Subtitle;

        SummaryMetrics = [];
        TodaysSchedule = [];
        AttendanceOverview = [];
        EnrolledCourses = [];
        UpcomingAssignments = [];
        UpcomingExams = [];
        RecentNotes = [];
        TodayStudyTasks = [];
        UpcomingStudyTasks = [];
        AttendanceBars = [];
        StudyHeatmapCells = [];
        WorkloadPoints = [];
        StudyHoursShares = [];
        AdvisorSignals = [];
        AdvisorSuggestions = [];

        RefreshCommand = new AsyncRelayCommand(() => LoadDashboardAsync());
        ScheduleAdvisorSuggestionCommand = new AsyncRelayCommand<AdvisorStudySuggestion>(
            ApplyAdvisorSuggestionAsync,
            s => s is not null && _advisorService is not null);
        NavigateToSectionCommand = new RelayCommand<AppSection>(section =>
        {
            if (_navigationService is not null && CurrentPageSectionReady(section))
            {
                _navigationService.NavigateTo(section);
            }
        });
        InitializationTask = LoadDashboardAsync();
    }

    private static bool CurrentPageSectionReady(AppSection section) => Enum.IsDefined(section);

    public Task InitializationTask { get; }

    public string GreetingHeading { get; }
    public string GreetingSubheading { get; }
    public string CurrentDateLabel { get => _currentDateLabel; private set => SetProperty(ref _currentDateLabel, value); }

    public string StudentContextLabel { get => _studentContextLabel; private set => SetProperty(ref _studentContextLabel, value); }
    public string DatabaseStatusLine { get => _databaseStatusLine; private set => SetProperty(ref _databaseStatusLine, value); }
    public string LastRefreshedText { get => _lastRefreshedText; private set => SetProperty(ref _lastRefreshedText, value); }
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

    public string NotesSummarySubtitle { get => _notesSummarySubtitle; private set => SetProperty(ref _notesSummarySubtitle, value); }
    public string NotesSummaryBadgeText { get => _notesSummaryBadgeText; private set => SetProperty(ref _notesSummaryBadgeText, value); }
    public SemanticTone NotesSummaryBadgeTone { get => _notesSummaryBadgeTone; private set => SetProperty(ref _notesSummaryBadgeTone, value); }

    public string StudySummarySubtitle { get => _studySummarySubtitle; private set => SetProperty(ref _studySummarySubtitle, value); }
    public string StudySummaryBadgeText { get => _studySummaryBadgeText; private set => SetProperty(ref _studySummaryBadgeText, value); }
    public SemanticTone StudySummaryBadgeTone { get => _studySummaryBadgeTone; private set => SetProperty(ref _studySummaryBadgeTone, value); }
    public double StudyCompletionProgressValue { get => _studyCompletionProgressValue; private set => SetProperty(ref _studyCompletionProgressValue, value); }

    public string TermGpaDisplay { get => _termGpaDisplay; private set => SetProperty(ref _termGpaDisplay, value); }
    public string TermGpaBreakdown { get => _termGpaBreakdown; private set => SetProperty(ref _termGpaBreakdown, value); }
    public SemanticTone TermGpaTone { get => _termGpaTone; private set => SetProperty(ref _termGpaTone, value); }
    public string CumulativeCgpaDisplay { get => _cumulativeCgpaDisplay; private set => SetProperty(ref _cumulativeCgpaDisplay, value); }
    public string CumulativeCgpaBreakdown { get => _cumulativeCgpaBreakdown; private set => SetProperty(ref _cumulativeCgpaBreakdown, value); }
    public SemanticTone CumulativeCgpaTone { get => _cumulativeCgpaTone; private set => SetProperty(ref _cumulativeCgpaTone, value); }
    public string ActiveSemesterDisplay { get => _activeSemesterDisplay; private set => SetProperty(ref _activeSemesterDisplay, value); }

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
    public bool ShowFirstRunChecklist => !IsLoading && !HasEnrolledCourses;

    public IRelayCommand<AppSection> NavigateToSectionCommand { get; }

    protected override void OnIsLoadingChanged(bool isLoading)
    {
        base.OnIsLoadingChanged(isLoading);
        OnPropertyChanged(nameof(ShowFirstRunChecklist));
    }
    public bool HasUpcomingAssignments => UpcomingAssignments.Count > 0;
    public bool HasNoUpcomingAssignments => !HasUpcomingAssignments;
    public bool HasUpcomingExams => UpcomingExams.Count > 0;
    public bool HasNoUpcomingExams => !HasUpcomingExams;
    public bool HasRecentNotes => RecentNotes.Count > 0;
    public bool HasNoRecentNotes => !HasRecentNotes;
    public bool HasStudyOverviewTasks => TodayStudyTasks.Count > 0 || UpcomingStudyTasks.Count > 0;
    public bool HasNoStudyOverviewTasks => !HasStudyOverviewTasks;

    public ObservableCollection<DashboardMetric> SummaryMetrics { get; }
    public ObservableCollection<ClassScheduleItem> TodaysSchedule { get; }
    public ObservableCollection<CourseAttendanceSummary> AttendanceOverview { get; }
    public ObservableCollection<CourseListItem> EnrolledCourses { get; }
    public ObservableCollection<AssignmentListItem> UpcomingAssignments { get; }
    public ObservableCollection<ExamListItem> UpcomingExams { get; }
    public ObservableCollection<NoteListItem> RecentNotes { get; }
    public ObservableCollection<StudyTaskListItem> TodayStudyTasks { get; }
    public ObservableCollection<StudyTaskListItem> UpcomingStudyTasks { get; }
    public ObservableCollection<AttendanceBarPoint> AttendanceBars { get; }
    public ObservableCollection<StudyHeatmapCell> StudyHeatmapCells { get; }
    public ObservableCollection<WorkloadDayPoint> WorkloadPoints { get; }
    public ObservableCollection<CourseStudySharePoint> StudyHoursShares { get; }
    public ObservableCollection<AdvisorRiskSignal> AdvisorSignals { get; }
    public ObservableCollection<AdvisorStudySuggestion> AdvisorSuggestions { get; }

    public bool HasAttendanceChart => AttendanceBars.Count > 0;
    public bool HasWorkloadChart => WorkloadPoints.Any(p => p.TotalItems > 0);
    public bool HasStudyHoursChart => StudyHoursShares.Count > 0;
    public bool HasAdvisorSignals => AdvisorSignals.Count > 0;
    public bool HasAdvisorSuggestions => AdvisorSuggestions.Count > 0;
    public string AdvisorHeadline { get => _advisorHeadline; private set => SetProperty(ref _advisorHeadline, value); }
    public SemanticTone AdvisorTone { get => _advisorTone; private set => SetProperty(ref _advisorTone, value); }
    public string? AdvisorFeedbackMessage
    {
        get => _advisorFeedbackMessage;
        private set
        {
            if (SetProperty(ref _advisorFeedbackMessage, value))
            {
                OnPropertyChanged(nameof(HasAdvisorFeedback));
            }
        }
    }
    public bool HasAdvisorFeedback => !string.IsNullOrWhiteSpace(_advisorFeedbackMessage);
    public IAsyncRelayCommand<AdvisorStudySuggestion> ScheduleAdvisorSuggestionCommand { get; }

    public IAsyncRelayCommand RefreshCommand { get; }

    public override void RefreshWorkspaceSection() => RefreshCommand.Execute(null);

    public async Task LoadDashboardAsync(DateTime? nowOverride = null, CancellationToken cancellationToken = default)
    {
        await RunLoadAsync(async linkedToken =>
        {
            var currentTimestamp = nowOverride ?? DateTime.Now;
            CurrentDateLabel = currentTimestamp.ToString("dddd, MMMM d, yyyy");
            var snapshot = await _dashboardService.GetDashboardSnapshotAsync(nowOverride, linkedToken);

            StudentContextLabel = snapshot.ActiveStudentName is null
                ? "Student profile not configured yet"
                : $"{snapshot.ActiveStudentName} · {snapshot.ActiveStudentContext}";

            DatabaseStatusLine = _databaseInitializer.LastStatus?.StatusMessage ?? "SQLite Connected";
            LastRefreshedText = $"Synced · {currentTimestamp:h:mm:ss tt}";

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

            RecentNotes.Clear();
            foreach (var note in snapshot.NoteSummary.RecentNotes)
            {
                RecentNotes.Add(note);
            }

            var nSummary = snapshot.NoteSummary;
            NotesSummarySubtitle = nSummary.TotalCount == 0
                ? "No study notes created yet"
                : $"{nSummary.TotalCount} total · {nSummary.PinnedCount} pinned · {nSummary.CourseLinkedCount} course · {nSummary.IndependentCount} independent";
            NotesSummaryBadgeText = nSummary.PinnedCount > 0
                ? $"{nSummary.PinnedCount} Pinned"
                : $"{nSummary.TotalCount} Notes";
            NotesSummaryBadgeTone = nSummary.PinnedCount > 0 ? SemanticTone.Warning : SemanticTone.Primary;

            TodayStudyTasks.Clear();
            foreach (var todayTask in snapshot.TodayStudyTasks)
            {
                TodayStudyTasks.Add(todayTask);
            }

            UpcomingStudyTasks.Clear();
            foreach (var upTask in snapshot.UpcomingStudyTasks)
            {
                UpcomingStudyTasks.Add(upTask);
            }

            var sSummary = snapshot.StudySummary;
            StudyCompletionProgressValue = sSummary.CompletionProgressValue;
            StudySummarySubtitle = sSummary.TotalCount == 0
                ? "No study tasks added yet"
                : $"{sSummary.CompletedCount}/{sSummary.TotalCount} completed · {sSummary.PendingCount} active · {sSummary.OverdueCount} overdue";
            StudySummaryBadgeText = sSummary.CompletionPercentageDisplay;
            StudySummaryBadgeTone = sSummary.CompletionTone;

            ActiveSemesterDisplay = string.IsNullOrWhiteSpace(snapshot.ActiveSemesterName)
                ? "All Semesters"
                : snapshot.ActiveSemesterName!;
            if (snapshot.TermGpa is { } termGpa)
            {
                TermGpaDisplay = termGpa.GpaDisplay;
                TermGpaBreakdown = termGpa.BreakdownSummary;
                TermGpaTone = termGpa.Tone;
            }

            if (snapshot.CumulativeCgpa is { } cgpa)
            {
                CumulativeCgpaDisplay = cgpa.GpaDisplay;
                CumulativeCgpaBreakdown = cgpa.BreakdownSummary;
                CumulativeCgpaTone = cgpa.Tone;
            }

            var todayLocal = AcademicDeadlinesCalculator.NormalizeToLocalDate(currentTimestamp);
            var coursesById = new Dictionary<int, Course>();
            foreach (var c in snapshot.EnrolledCourses)
            {
                coursesById[c.Id] = c;
            }

            var targetPct = _preferencesService?.LoadTargetAttendancePercent() ?? 75.0;
            var bars = DashboardAnalyticsCalculator.BuildAttendanceBars(snapshot.CourseAttendanceOverview, coursesById, targetPct);
            AttendanceBars.Clear();
            foreach (var bar in bars)
            {
                AttendanceBars.Add(bar);
            }

            IReadOnlyList<StudyTaskListItem> heatmapSourceTasks = _studyPlannerService is not null
                ? (await _studyPlannerService.GetPlannerOverviewAsync(currentDateTime: nowOverride, cancellationToken: linkedToken)).AllTasks
                : snapshot.TodayStudyTasks.Concat(snapshot.UpcomingStudyTasks).ToList();

            var heatmap = DashboardAnalyticsCalculator.BuildStudyHeatmap(heatmapSourceTasks, todayLocal, weeks: 52);
            StudyHeatmapCells.Clear();
            foreach (var cell in heatmap)
            {
                StudyHeatmapCells.Add(cell);
            }

            var shares = DashboardAnalyticsCalculator.BuildStudyHoursDistribution(heatmapSourceTasks, coursesById);
            StudyHoursShares.Clear();
            foreach (var share in shares)
            {
                StudyHoursShares.Add(share);
            }

            var workload = DashboardAnalyticsCalculator.BuildUpcomingWorkload(
                snapshot.UpcomingAssignments,
                snapshot.UpcomingExams,
                heatmapSourceTasks,
                todayLocal,
                days: 14);
            WorkloadPoints.Clear();
            foreach (var wp in workload)
            {
                WorkloadPoints.Add(wp);
            }

            OnPropertyChanged(nameof(HasAttendanceChart));
            OnPropertyChanged(nameof(HasWorkloadChart));
            OnPropertyChanged(nameof(HasStudyHoursChart));

            var advisorSnapshot = _advisorService is not null
                ? await _advisorService.AnalyzeWorkspaceAsync(todayLocal, linkedToken)
                : AcademicAdvisorCalculator.Analyze(
                    snapshot.TodaysSchedule,
                    snapshot.CourseAttendanceOverview,
                    snapshot.UpcomingAssignments,
                    snapshot.UpcomingExams,
                    heatmapSourceTasks,
                    todayLocal);

            AdvisorSignals.Clear();
            foreach (var sig in advisorSnapshot.RiskSignals)
            {
                AdvisorSignals.Add(sig);
            }

            AdvisorSuggestions.Clear();
            foreach (var sug in advisorSnapshot.StudySuggestions)
            {
                AdvisorSuggestions.Add(sug);
            }

            AdvisorHeadline = advisorSnapshot.HeadlineSummary;
            AdvisorTone = advisorSnapshot.HeadlineTone;
            OnPropertyChanged(nameof(HasAdvisorSignals));
            OnPropertyChanged(nameof(HasAdvisorSuggestions));

            OnPropertyChanged(nameof(HasClassesToday));
            OnPropertyChanged(nameof(HasNoClassesToday));
            OnPropertyChanged(nameof(HasAttendanceOverview));
            OnPropertyChanged(nameof(HasNoAttendanceData));
            OnPropertyChanged(nameof(HasEnrolledCourses));
            OnPropertyChanged(nameof(HasNoEnrolledCourses));
            OnPropertyChanged(nameof(ShowFirstRunChecklist));
            OnPropertyChanged(nameof(HasUpcomingAssignments));
            OnPropertyChanged(nameof(HasNoUpcomingAssignments));
            OnPropertyChanged(nameof(HasUpcomingExams));
            OnPropertyChanged(nameof(HasNoUpcomingExams));
            OnPropertyChanged(nameof(HasRecentNotes));
            OnPropertyChanged(nameof(HasNoRecentNotes));
            OnPropertyChanged(nameof(HasStudyOverviewTasks));
            OnPropertyChanged(nameof(HasNoStudyOverviewTasks));
        },
        onDatabaseError: ex => DatabaseStatusLine = ex.UserMessage,
        externalCancellationToken: cancellationToken);
    }

    public async Task<bool> ApplyAdvisorSuggestionAsync(AdvisorStudySuggestion? suggestion, CancellationToken cancellationToken = default)
    {
        if (suggestion is null || _advisorService is null)
        {
            return false;
        }

        try
        {
            await _advisorService.ApplySuggestionAsync(suggestion, cancellationToken);
            AdvisorFeedbackMessage = $"Scheduled \"{suggestion.DraftTitle}\" ({suggestion.ScheduleBadge}) in Study Planner.";
            await LoadDashboardAsync(cancellationToken: cancellationToken);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (InputValidationException ex)
        {
            AdvisorFeedbackMessage = ex.UserMessage;
            return false;
        }
        catch (Exception ex)
        {
            AdvisorFeedbackMessage = $"Unable to schedule study suggestion: {ex.Message}";
            return false;
        }
    }
}
