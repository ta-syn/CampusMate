using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Models;
using CampusMate.Services;
using CommunityToolkit.Mvvm.Input;

namespace CampusMate.ViewModels;

/// <summary>
/// ViewModel managing Class Routine CRUD, 7-day weekly grouping, Today's schedule status,
/// and overlap conflict detection backed by SQLite.
/// </summary>
public sealed class RoutineViewModel : WorkspacePageViewModelBase
{
    private readonly IClassRoutineService _routineService;
    private readonly ICourseService _courseService;
    private readonly IDataExportService? _dataExportService;
    private readonly IAssignmentService? _assignmentService;
    private readonly IExamService? _examService;
    private readonly IStudyPlannerService? _studyPlannerService;

    private CancellationTokenSource? _overlapCts;
    private int? _editingScheduleId;
    private ClassScheduleItem? _pendingDeleteItem;

    private bool _isFormOpen;
    private bool _isDeleteConfirmVisible;
    private int _displayModeIndex; // 0 = Grid, 1 = List, 2 = Month
    private DateOnly _calendarMonthAnchor = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateOnly _selectedCalendarDate = DateOnly.FromDateTime(DateTime.Today);
    private MonthlyCalendarDayCell? _selectedCalendarDay;
    private IReadOnlyList<ClassScheduleItem> _cachedAllSchedules = [];
    private IReadOnlyList<AssignmentListItem> _cachedAssignments = [];
    private IReadOnlyList<ExamListItem> _cachedExams = [];
    private IReadOnlyList<StudyTaskListItem> _cachedStudyTasks = [];

    private SelectionOption<int>? _selectedCourseOption;
    private SelectionOption<DayOfWeek> _selectedWeekdayOption;
    private SelectionOption<AttendanceSessionType> _selectedSessionKindOption;
    private TimeSpan? _startTimeInput = new TimeSpan(9, 0, 0);
    private TimeSpan? _endTimeInput = new TimeSpan(10, 30, 0);
    private string _roomInput = string.Empty;

    private string? _courseError;
    private string? _dayError;
    private string? _startTimeError;
    private string? _endTimeError;
    private string? _roomError;
    private string? _overlapPreviewWarning;

    private string _todayHeaderDateLabel = DateTime.Now.ToString("dddd, MMMM d");
    private string _todaySummaryText = "Loading today's schedule...";
    private string _todayBadgeText = "Today";
    private SemanticTone _todayBadgeTone = SemanticTone.Neutral;

    private int _totalWeeklyCount;

    public RoutineViewModel(
        IClassRoutineService routineService,
        ICourseService courseService,
        IDataExportService? dataExportService = null,
        IAssignmentService? assignmentService = null,
        IExamService? examService = null,
        IStudyPlannerService? studyPlannerService = null)
        : base(
            section: AppSection.Routine,
            title: "Class Routine",
            subtitle: "Weekly class timetable, calendar grid, rooms & overlap protection",
            description:
                "Organize weekly lectures, labs, and tutorials with conflict detection and .ics calendar export.")
    {
        ArgumentNullException.ThrowIfNull(routineService);
        ArgumentNullException.ThrowIfNull(courseService);

        _routineService = routineService;
        _courseService = courseService;
        _dataExportService = dataExportService;
        _assignmentService = assignmentService;
        _examService = examService;
        _studyPlannerService = studyPlannerService;

        SessionKindOptions =
        [
            new(AttendanceSessionType.Lecture, "Lecture"),
            new(AttendanceSessionType.Lab, "Lab"),
            new(AttendanceSessionType.Tutorial, "Tutorial"),
            new(AttendanceSessionType.Regular, "Regular")
        ];
        _selectedSessionKindOption = SessionKindOptions[0];

        WeekdayOptions = AttendanceCalculator.UniversityWeekOrder
            .Select(d => new SelectionOption<DayOfWeek>(d, d.ToString()))
            .ToList();
        _selectedWeekdayOption = WeekdayOptions.FirstOrDefault(w => w.Value == DateTime.Now.DayOfWeek) ?? WeekdayOptions[0];

        CourseOptions = [];
        WeeklyGroups = [];
        TodaysClasses = [];
        CalendarDays = [];

        RefreshCommand = new AsyncRelayCommand(() => LoadRoutineAsync());
        BeginAddScheduleCommand = new RelayCommand(BeginAddSchedule, () => !IsLoading && !IsSaving && HasCourses);
        BeginEditScheduleCommand = new RelayCommand<ClassScheduleItem>(BeginEditSchedule, item => item is not null && !IsSaving);
        CancelFormCommand = new RelayCommand(CancelForm, () => !IsSaving);
        SaveScheduleCommand = new AsyncRelayCommand(SaveScheduleAsync, () => !IsSaving);
        RequestDeleteScheduleCommand = new RelayCommand<ClassScheduleItem>(RequestDeleteSchedule, item => item is not null && !IsSaving);
        CancelDeleteCommand = new RelayCommand(CancelDelete, () => !IsSaving);
        ConfirmDeleteCommand = new AsyncRelayCommand(ConfirmDeleteAsync, () => _pendingDeleteItem is not null && !IsSaving);
        SetListViewModeCommand = new RelayCommand(() => SetDisplayMode(1));
        SetGridViewModeCommand = new RelayCommand(() => SetDisplayMode(0));
        SetMonthViewModeCommand = new RelayCommand(() => SetDisplayMode(2));
        PreviousMonthCommand = new RelayCommand(() => StepCalendarMonth(-1));
        CurrentMonthCommand = new RelayCommand(JumpToCurrentMonth);
        NextMonthCommand = new RelayCommand(() => StepCalendarMonth(1));
        SelectCalendarDayCommand = new RelayCommand<MonthlyCalendarDayCell>(SelectCalendarDay);
        ExportIcsCommand = new AsyncRelayCommand(() => ExportCalendarIcsAsync(), () => _dataExportService is not null && TotalWeeklyCount > 0);
        ImportIcsCommand = new AsyncRelayCommand(() => ImportCalendarIcsAsync(), () => _dataExportService is not null && HasCourses && !IsSaving);

        InitializationTask = LoadRoutineAsync();
    }

    public Task InitializationTask { get; }

    public ObservableCollection<SelectionOption<int>> CourseOptions { get; }
    public IReadOnlyList<SelectionOption<DayOfWeek>> WeekdayOptions { get; }
    public IReadOnlyList<SelectionOption<AttendanceSessionType>> SessionKindOptions { get; }
    public ObservableCollection<WeekdayScheduleGroup> WeeklyGroups { get; }
    public ObservableCollection<ClassScheduleItem> TodaysClasses { get; }
    public ObservableCollection<MonthlyCalendarDayCell> CalendarDays { get; }

    public MonthlyCalendarDayCell? SelectedCalendarDay
    {
        get => _selectedCalendarDay;
        private set => SetProperty(ref _selectedCalendarDay, value);
    }

    public string MonthTitleDisplay => _calendarMonthAnchor.ToString("MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);

    public bool IsTimeGridMode
    {
        get => _displayModeIndex == 0;
        set => SetDisplayMode(value ? 0 : 1);
    }

    public bool IsGridModeSelected => _displayModeIndex == 0;
    public bool IsListModeSelected => _displayModeIndex == 1;
    public bool IsMonthModeSelected => _displayModeIndex == 2;

    public bool ShowTimeGridView => ShowRoutineContent && _displayModeIndex == 0;
    public bool ShowWeeklyListView => ShowRoutineContent && _displayModeIndex == 1;
    public bool ShowMonthView => ShowRoutineContent && _displayModeIndex == 2;

    public SelectionOption<AttendanceSessionType> SelectedSessionKindOption
    {
        get => _selectedSessionKindOption;
        set { if (value is not null) SetProperty(ref _selectedSessionKindOption, value); }
    }

    public IRelayCommand SetListViewModeCommand { get; }
    public IRelayCommand SetGridViewModeCommand { get; }
    public IRelayCommand SetMonthViewModeCommand { get; }
    public IRelayCommand PreviousMonthCommand { get; }
    public IRelayCommand CurrentMonthCommand { get; }
    public IRelayCommand NextMonthCommand { get; }
    public IRelayCommand<MonthlyCalendarDayCell> SelectCalendarDayCommand { get; }
    public IAsyncRelayCommand ExportIcsCommand { get; }
    public IAsyncRelayCommand ImportIcsCommand { get; }

    protected override void OnIsLoadingChanged(bool isLoading)
    {
        NotifyStateProperties();
        BeginAddScheduleCommand.NotifyCanExecuteChanged();
        ImportIcsCommand.NotifyCanExecuteChanged();
    }

    protected override void OnIsSavingChanged(bool isSaving)
    {
        OnPropertyChanged(nameof(SaveButtonLabel));
        BeginAddScheduleCommand.NotifyCanExecuteChanged();
        ImportIcsCommand.NotifyCanExecuteChanged();
        BeginEditScheduleCommand.NotifyCanExecuteChanged();
        CancelFormCommand.NotifyCanExecuteChanged();
        SaveScheduleCommand.NotifyCanExecuteChanged();
        RequestDeleteScheduleCommand.NotifyCanExecuteChanged();
        CancelDeleteCommand.NotifyCanExecuteChanged();
        ConfirmDeleteCommand.NotifyCanExecuteChanged();
    }

    public bool IsFormOpen
    {
        get => _isFormOpen;
        private set
        {
            if (SetProperty(ref _isFormOpen, value))
            {
                NotifyStateProperties();
            }
        }
    }

    public bool IsEditMode => _editingScheduleId.HasValue;

    private RoutineFormSnapshot? _formBaseline;

    protected override bool IsFormDirty =>
        IsFormOpen &&
        _formBaseline is { } baseline &&
        CaptureFormSnapshot() != baseline;

    protected override void DiscardFormChanges() => CancelForm();

    private RoutineFormSnapshot CaptureFormSnapshot() => new(
        SelectedCourseOption?.Value,
        SelectedWeekdayOption?.Value,
        SelectedSessionKindOption?.Value,
        StartTimeInput,
        EndTimeInput,
        RoomInput);

    private readonly record struct RoutineFormSnapshot(
        int? CourseId,
        DayOfWeek? Day,
        AttendanceSessionType? SessionKind,
        TimeSpan? StartTime,
        TimeSpan? EndTime,
        string Room);

    public bool IsDeleteConfirmVisible
    {
        get => _isDeleteConfirmVisible;
        private set => SetProperty(ref _isDeleteConfirmVisible, value);
    }

    public bool HasCourses => CourseOptions.Count > 0;
    public bool ShowNoCoursesWarning => !IsLoading && !HasCourses;
    public bool ShowEmptyRoutineState => !IsLoading && HasCourses && _totalWeeklyCount == 0 && !IsFormOpen && _displayModeIndex != 2;
    public bool ShowRoutineContent => !IsLoading && HasCourses && (_totalWeeklyCount > 0 || IsFormOpen || _displayModeIndex == 2);
    public bool HasClassesToday => TodaysClasses.Count > 0;
    public bool HasNoClassesToday => !HasClassesToday;

    public int TotalWeeklyCount
    {
        get => _totalWeeklyCount;
        private set
        {
            if (SetProperty(ref _totalWeeklyCount, value))
            {
                OnPropertyChanged(nameof(ScheduleCountBadgeText));
                NotifyStateProperties();
            }
        }
    }

    public string ScheduleCountBadgeText =>
        _totalWeeklyCount == 1 ? "1 Class Slot" : $"{_totalWeeklyCount} Class Slots";

    public string TodayHeaderDateLabel { get => _todayHeaderDateLabel; private set => SetProperty(ref _todayHeaderDateLabel, value); }

    public string TodaySummaryText { get => _todaySummaryText; private set => SetProperty(ref _todaySummaryText, value); }
    public string TodayBadgeText { get => _todayBadgeText; private set => SetProperty(ref _todayBadgeText, value); }
    public SemanticTone TodayBadgeTone { get => _todayBadgeTone; private set => SetProperty(ref _todayBadgeTone, value); }

    public string FormTitle => IsEditMode ? "Edit Class Schedule" : "Add Class Schedule";
    public string FormModeBadge => IsEditMode ? "Edit Mode" : "Create Mode";
    public string SaveButtonLabel => IsSaving
        ? "Saving..."
        : IsEditMode ? "Save Changes" : "Add Schedule";

    public string DeleteConfirmMessage => _pendingDeleteItem is null
        ? string.Empty
        : $"Delete the {_pendingDeleteItem.DayTitle} ({_pendingDeleteItem.TimeRangeDisplay}) schedule for \"{_pendingDeleteItem.CourseCode} — {_pendingDeleteItem.CourseName}\"?";

    public SelectionOption<int>? SelectedCourseOption
    {
        get => _selectedCourseOption;
        set
        {
            if (SetProperty(ref _selectedCourseOption, value))
            {
                CourseError = null;
            }
        }
    }

    public SelectionOption<DayOfWeek> SelectedWeekdayOption
    {
        get => _selectedWeekdayOption;
        set
        {
            if (value is not null && SetProperty(ref _selectedWeekdayOption, value))
            {
                DayError = null;
                TriggerOverlapPreviewCheck();
            }
        }
    }

    public TimeSpan? StartTimeInput
    {
        get => _startTimeInput;
        set
        {
            if (SetProperty(ref _startTimeInput, value))
            {
                StartTimeError = null;
                EndTimeError = null;
                TriggerOverlapPreviewCheck();
            }
        }
    }

    public TimeSpan? EndTimeInput
    {
        get => _endTimeInput;
        set
        {
            if (SetProperty(ref _endTimeInput, value))
            {
                EndTimeError = null;
                TriggerOverlapPreviewCheck();
            }
        }
    }

    public string RoomInput
    {
        get => _roomInput;
        set
        {
            if (SetProperty(ref _roomInput, value))
            {
                RoomError = null;
            }
        }
    }

    public string? CourseError { get => _courseError; private set => SetProperty(ref _courseError, value); }
    public string? DayError { get => _dayError; private set => SetProperty(ref _dayError, value); }
    public string? StartTimeError { get => _startTimeError; private set => SetProperty(ref _startTimeError, value); }
    public string? EndTimeError { get => _endTimeError; private set => SetProperty(ref _endTimeError, value); }
    public string? RoomError { get => _roomError; private set => SetProperty(ref _roomError, value); }
    public string? OverlapPreviewWarning { get => _overlapPreviewWarning; private set => SetProperty(ref _overlapPreviewWarning, value); }

    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand BeginAddScheduleCommand { get; }
    public IRelayCommand<ClassScheduleItem> BeginEditScheduleCommand { get; }
    public IRelayCommand CancelFormCommand { get; }
    public IAsyncRelayCommand SaveScheduleCommand { get; }
    public IRelayCommand<ClassScheduleItem> RequestDeleteScheduleCommand { get; }
    public IRelayCommand CancelDeleteCommand { get; }
    public IAsyncRelayCommand ConfirmDeleteCommand { get; }

    public override void RefreshWorkspaceSection() => RefreshCommand.Execute(null);

    public Task LoadRoutineAsync(DateTime? nowOverride = null, CancellationToken cancellationToken = default) =>
        RunLoadAsync(linkedToken => RefreshDataInternalAsync(nowOverride, linkedToken), externalCancellationToken: cancellationToken);

    public override async Task OnNavigatedToAsync(object? parameter = null)
    {
        if (parameter is not int scheduleId || scheduleId <= 0)
        {
            return;
        }

        await InitializationTask;
        var match = WeeklyGroups
            .SelectMany(g => g.Classes)
            .FirstOrDefault(c => c.Id == scheduleId);
        if (match is not null)
        {
            BeginEditSchedule(match);
        }
    }

    public void BeginAddSchedule()
    {
        if (!HasCourses)
        {
            ShowError("Please add at least one course on the Courses page before scheduling classes.");
            return;
        }

        ClearValidationErrors();
        FeedbackMessage = null;
        _editingScheduleId = null;
        SelectedCourseOption = CourseOptions.FirstOrDefault();
        SelectedWeekdayOption = WeekdayOptions.FirstOrDefault(w => w.Value == DateTime.Now.DayOfWeek) ?? WeekdayOptions[0];
        SelectedSessionKindOption = SessionKindOptions[0];
        StartTimeInput = new TimeSpan(9, 0, 0);
        EndTimeInput = new TimeSpan(10, 30, 0);
        RoomInput = string.Empty;
        _formBaseline = CaptureFormSnapshot();
        NotifyFormModeProperties();
        IsFormOpen = true;
        TriggerOverlapPreviewCheck();
    }

    public void BeginEditSchedule(ClassScheduleItem? item)
    {
        if (item is null)
        {
            return;
        }

        ClearValidationErrors();
        FeedbackMessage = null;
        _editingScheduleId = item.Id;
        SelectedCourseOption = CourseOptions.FirstOrDefault(c => c.Value == item.CourseId) ?? CourseOptions.FirstOrDefault();
        SelectedWeekdayOption = WeekdayOptions.FirstOrDefault(w => w.Value == item.DayOfWeek) ?? WeekdayOptions[0];
        SelectedSessionKindOption = SessionKindOptions.FirstOrDefault(s => s.Value == item.SessionKind) ?? SessionKindOptions[0];
        StartTimeInput = item.StartTime.ToTimeSpan();
        EndTimeInput = item.EndTime.ToTimeSpan();
        RoomInput = item.Room;
        _formBaseline = CaptureFormSnapshot();
        NotifyFormModeProperties();
        IsFormOpen = true;
        TriggerOverlapPreviewCheck();
    }

    public void CancelForm()
    {
        CancelPendingOverlapCheck();
        ClearValidationErrors();
        OverlapPreviewWarning = null;
        _editingScheduleId = null;
        _formBaseline = null;
        NotifyFormModeProperties();
        IsFormOpen = false;
    }

    public async Task<bool> SaveScheduleAsync(CancellationToken cancellationToken = default)
    {
        if (IsSaving)
        {
            return false;
        }

        ClearValidationErrors();

        var errors = AcademicValidators.ValidateClassScheduleForm(
            SelectedCourseOption?.Value,
            SelectedWeekdayOption.Value,
            StartTimeInput,
            EndTimeInput,
            RoomInput,
            out var normalizedInput,
            sessionKind: SelectedSessionKindOption.Value);

        if (errors.Count > 0 || normalizedInput is null)
        {
            ApplyFieldErrors(errors);
            ShowError("Please fix the highlighted schedule fields before saving.");
            return false;
        }

        IsSaving = true;
        try
        {
            if (_editingScheduleId is { } editId)
            {
                await _routineService.UpdateScheduleAsync(editId, normalizedInput, cancellationToken);
                ShowSuccess($"Updated {normalizedInput.DayOfWeek} schedule ({ClassScheduleItem.FormatTime(normalizedInput.StartTime)} – {ClassScheduleItem.FormatTime(normalizedInput.EndTime)}).");
            }
            else
            {
                await _routineService.CreateScheduleAsync(normalizedInput, cancellationToken);
                ShowSuccess($"Added {normalizedInput.DayOfWeek} schedule ({ClassScheduleItem.FormatTime(normalizedInput.StartTime)} – {ClassScheduleItem.FormatTime(normalizedInput.EndTime)}).");
            }

            _editingScheduleId = null;
            OverlapPreviewWarning = null;
            NotifyFormModeProperties();
            IsFormOpen = false;
            await RefreshDataInternalAsync(null, cancellationToken);
            return true;
        }
        catch (InputValidationException ex)
        {
            ApplyFieldErrors(ex.FieldErrors);
            ShowError(ex.UserMessage);
            return false;
        }
        catch (DatabaseOperationException ex)
        {
            ShowError(ex.UserMessage);
            return false;
        }
        finally
        {
            IsSaving = false;
        }
    }

    public void RequestDeleteSchedule(ClassScheduleItem? item)
    {
        if (item is null || IsSaving)
        {
            return;
        }

        _pendingDeleteItem = item;
        ConfirmDeleteCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(DeleteConfirmMessage));
        IsDeleteConfirmVisible = true;
    }

    public void CancelDelete()
    {
        _pendingDeleteItem = null;
        ConfirmDeleteCommand.NotifyCanExecuteChanged();
        IsDeleteConfirmVisible = false;
    }

    public async Task<bool> ConfirmDeleteAsync(CancellationToken cancellationToken = default)
    {
        if (_pendingDeleteItem is null || IsSaving)
        {
            return false;
        }

        IsSaving = true;
        try
        {
            var target = _pendingDeleteItem;
            var deleted = await _routineService.DeleteScheduleAsync(target.Id, cancellationToken);

            if (_editingScheduleId == target.Id)
            {
                CancelPendingOverlapCheck();
                _editingScheduleId = null;
                OverlapPreviewWarning = null;
                NotifyFormModeProperties();
                IsFormOpen = false;
            }

            _pendingDeleteItem = null;
            IsDeleteConfirmVisible = false;
            await RefreshDataInternalAsync(null, cancellationToken);

            if (deleted)
            {
                ShowSuccess($"Removed {target.CourseCode} ({target.DayTitle} · {target.TimeRangeDisplay}) from routine.");
                return true;
            }

            ShowError($"Schedule for {target.CourseCode} was no longer found in SQLite. Routine refreshed.");
            return false;
        }
        catch (DatabaseOperationException ex)
        {
            _pendingDeleteItem = null;
            IsDeleteConfirmVisible = false;
            ShowError(ex.UserMessage);
            return false;
        }
        finally
        {
            ConfirmDeleteCommand.NotifyCanExecuteChanged();
            IsSaving = false;
        }
    }

    private async Task RefreshDataInternalAsync(DateTime? nowOverride, CancellationToken cancellationToken)
    {
        TodayHeaderDateLabel = (nowOverride ?? DateTime.Now).ToString("dddd, MMMM d");
        var courses = await _courseService.GetCoursesAsync(cancellationToken: cancellationToken);
        var selectedCourseId = SelectedCourseOption?.Value;

        CourseOptions.Clear();
        foreach (var c in courses)
        {
            CourseOptions.Add(new SelectionOption<int>(c.Id, $"{c.CourseCode} — {c.CourseName}"));
        }

        if (selectedCourseId.HasValue)
        {
            SelectedCourseOption = CourseOptions.FirstOrDefault(o => o.Value == selectedCourseId.Value);
        }

        SelectedCourseOption ??= CourseOptions.FirstOrDefault();

        var weekly = await _routineService.GetWeeklyRoutineAsync(nowOverride, cancellationToken);
        var todayList = await _routineService.GetTodaysSchedulesAsync(nowOverride, cancellationToken);
        var assignList = _assignmentService is not null
            ? (await _assignmentService.GetAssignmentOverviewAsync(nowOverride, cancellationToken)).AllItems
            : [];
        var examList = _examService is not null
            ? (await _examService.GetExamOverviewAsync(nowOverride, cancellationToken)).AllItems
            : [];
        var studyList = _studyPlannerService is not null
            ? (await _studyPlannerService.GetPlannerOverviewAsync(currentDateTime: nowOverride, cancellationToken: cancellationToken)).AllTasks
            : [];

        WeeklyGroups.Clear();
        var total = 0;
        var flatSchedules = new List<ClassScheduleItem>();
        foreach (var day in weekly)
        {
            WeeklyGroups.Add(day);
            total += day.Classes.Count;
            flatSchedules.AddRange(day.Classes);
        }

        _cachedAllSchedules = flatSchedules;
        _cachedAssignments = assignList;
        _cachedExams = examList;
        _cachedStudyTasks = studyList;

        TodaysClasses.Clear();
        foreach (var item in todayList)
        {
            TodaysClasses.Add(item);
        }

        UpdateTodayBanner(todayList);
        TotalWeeklyCount = total;
        RebuildMonthlyCalendar();
        BeginAddScheduleCommand.NotifyCanExecuteChanged();
        ExportIcsCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(ShowTimeGridView));
        OnPropertyChanged(nameof(ShowWeeklyListView));
        OnPropertyChanged(nameof(ShowMonthView));
    }

    private void SetDisplayMode(int modeIndex)
    {
        if (_displayModeIndex == modeIndex)
        {
            return;
        }

        _displayModeIndex = modeIndex;
        OnPropertyChanged(nameof(IsTimeGridMode));
        OnPropertyChanged(nameof(IsGridModeSelected));
        OnPropertyChanged(nameof(IsListModeSelected));
        OnPropertyChanged(nameof(IsMonthModeSelected));
        NotifyStateProperties();
        OnPropertyChanged(nameof(ShowTimeGridView));
        OnPropertyChanged(nameof(ShowWeeklyListView));
        OnPropertyChanged(nameof(ShowMonthView));
    }

    private void StepCalendarMonth(int deltaMonths)
    {
        _calendarMonthAnchor = _calendarMonthAnchor.AddMonths(deltaMonths);
        _selectedCalendarDate = new DateOnly(_calendarMonthAnchor.Year, _calendarMonthAnchor.Month, 1);
        OnPropertyChanged(nameof(MonthTitleDisplay));
        RebuildMonthlyCalendar();
    }

    private void JumpToCurrentMonth()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        _calendarMonthAnchor = new DateOnly(today.Year, today.Month, 1);
        _selectedCalendarDate = today;
        OnPropertyChanged(nameof(MonthTitleDisplay));
        RebuildMonthlyCalendar();
    }

    private void SelectCalendarDay(MonthlyCalendarDayCell? cell)
    {
        if (cell is null)
        {
            return;
        }

        _selectedCalendarDate = cell.Date;
        if (cell.Date.Year != _calendarMonthAnchor.Year || cell.Date.Month != _calendarMonthAnchor.Month)
        {
            _calendarMonthAnchor = new DateOnly(cell.Date.Year, cell.Date.Month, 1);
            OnPropertyChanged(nameof(MonthTitleDisplay));
        }

        RebuildMonthlyCalendar();
    }

    private void RebuildMonthlyCalendar()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var cells = ProductivityCalculator.BuildMonthlyCalendarGrid(
            _calendarMonthAnchor,
            today,
            _selectedCalendarDate,
            _cachedAllSchedules,
            _cachedAssignments,
            _cachedExams,
            _cachedStudyTasks);

        CalendarDays.Clear();
        foreach (var cell in cells)
        {
            CalendarDays.Add(cell);
        }

        SelectedCalendarDay = cells.FirstOrDefault(c => c.IsSelected) ?? cells.FirstOrDefault(c => c.IsToday);
    }

    public async Task<bool> ExportCalendarIcsAsync(CancellationToken cancellationToken = default)
    {
        if (_dataExportService is null || WeeklyGroups.Count == 0)
        {
            return false;
        }

        try
        {
            var schedules = WeeklyGroups.SelectMany(g => g.Classes).ToList();
            var assignments = _assignmentService is not null
                ? (await _assignmentService.GetAssignmentOverviewAsync(cancellationToken: cancellationToken)).AllItems
                : null;
            var exams = _examService is not null
                ? (await _examService.GetExamOverviewAsync(cancellationToken: cancellationToken)).AllItems
                : null;

            var ics = IcsCalendarSerializer.SerializeAcademicCalendar(schedules, assignments, exams);
            var saved = await _dataExportService.ExportTextWithPickerAsync(
                $"campusmate-schedule-{DateTime.Now:yyyyMMdd}.ics",
                "Export Academic Calendar (.ics)",
                "ics",
                "iCalendar File",
                ics,
                cancellationToken);
            if (saved)
            {
                ShowSuccess("Exported weekly schedule & upcoming deadlines to iCalendar (.ics).");
            }

            return saved;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception ex)
        {
            ShowError($"Unable to export calendar (.ics): {ex.Message}");
            return false;
        }
    }

    public async Task<int> ImportCalendarIcsAsync(
        string? sourceFilePath = null,
        CancellationToken cancellationToken = default)
    {
        if (IsSaving || !HasCourses)
        {
            return 0;
        }

        var targetPath = sourceFilePath;
        if (string.IsNullOrWhiteSpace(targetPath))
        {
            if (_dataExportService is null)
            {
                ShowError("File open dialog is unavailable right now.");
                return 0;
            }

            targetPath = await _dataExportService.PickOpenFilePathAsync(
                "Import Academic Calendar (.ics)",
                "ics",
                "iCalendar File",
                cancellationToken);
            if (string.IsNullOrWhiteSpace(targetPath))
            {
                return 0;
            }
        }

        if (!File.Exists(targetPath))
        {
            ShowError("The selected calendar (.ics) file could not be found.");
            return 0;
        }

        var fileInfo = new FileInfo(targetPath);
        if (fileInfo.Length > 2 * 1024 * 1024)
        {
            ShowError("Calendar file exceeds the 2 MB safety limit.");
            return 0;
        }

        IsSaving = true;
        try
        {
            var icsContent = await File.ReadAllTextAsync(targetPath, cancellationToken);
            var parsedEvents = IcsCalendarSerializer.ParseIcsSchedules(icsContent);
            if (parsedEvents.Count == 0)
            {
                ShowError("No valid recurring or timed class events were found inside the selected .ics file.");
                return 0;
            }

            var importedCount = 0;
            var skippedCount = 0;

            foreach (var ev in parsedEvents.Take(50))
            {
                var matchedCourse = !string.IsNullOrWhiteSpace(ev.CourseCodeHint)
                    ? CourseOptions.FirstOrDefault(c =>
                        c.Label.Contains(ev.CourseCodeHint, StringComparison.OrdinalIgnoreCase))
                    : null;

                var courseOption = matchedCourse ?? CourseOptions[0];
                try
                {
                    await _routineService.CreateScheduleAsync(
                        new ClassScheduleInput(
                            CourseId: courseOption.Value,
                            DayOfWeek: ev.DayOfWeek,
                            StartTime: ev.StartTime,
                            EndTime: ev.EndTime,
                            Room: ev.Room,
                            SessionKind: ev.SessionKind),
                        cancellationToken);
                    importedCount++;
                }
                catch (InputValidationException)
                {
                    // Overlap or duplicate slot skipped cleanly without aborting remaining valid events.
                    skippedCount++;
                }
            }

            await LoadRoutineAsync(cancellationToken: cancellationToken);

            if (importedCount > 0)
            {
                var skipNote = skippedCount > 0 ? $" ({skippedCount} duplicate/conflicting slot(s) skipped)" : string.Empty;
                ShowSuccess($"Imported {importedCount} class schedule slot(s) from .ics{skipNote}.");
            }
            else
            {
                ShowError("All calendar events conflicted with existing class slots or failed validation.");
            }

            return importedCount;
        }
        catch (OperationCanceledException)
        {
            return 0;
        }
        catch (Exception ex)
        {
            ShowError($"Unable to import calendar (.ics): {ex.Message}");
            return 0;
        }
        finally
        {
            IsSaving = false;
        }
    }

    private void UpdateTodayBanner(IReadOnlyList<ClassScheduleItem> todayList)
    {
        if (todayList.Count == 0)
        {
            TodaySummaryText = "No classes scheduled for today.";
            TodayBadgeText = "No Classes";
            TodayBadgeTone = SemanticTone.Neutral;
            return;
        }

        var running = todayList.FirstOrDefault(c => c.TodayStatus == ScheduleTimeStatus.InProgress);
        if (running is not null)
        {
            TodaySummaryText = $"In Progress now: {running.CourseCode} — {running.CourseName} in {running.Room}.";
            TodayBadgeText = "Running Now";
            TodayBadgeTone = SemanticTone.Success;
            return;
        }

        var next = todayList.FirstOrDefault(c => c.TodayStatus == ScheduleTimeStatus.Upcoming);
        if (next is not null)
        {
            TodaySummaryText = $"Next class: {next.CourseCode} at {ClassScheduleItem.FormatTime(next.StartTime)} ({next.Room}).";
            TodayBadgeText = $"{todayList.Count(c => c.TodayStatus == ScheduleTimeStatus.Upcoming)} Upcoming";
            TodayBadgeTone = SemanticTone.Primary;
            return;
        }

        TodaySummaryText = $"All {todayList.Count} class(es) scheduled today have already finished.";
        TodayBadgeText = "Completed";
        TodayBadgeTone = SemanticTone.Success;
    }

    public override void OnNavigatedFrom()
    {
        base.OnNavigatedFrom();
        CancelPendingOverlapCheck();
    }

    private void CancelPendingOverlapCheck()
    {
        var current = Interlocked.Exchange(ref _overlapCts, null);
        current?.Cancel();
    }

    private void TriggerOverlapPreviewCheck()
    {
        CancelPendingOverlapCheck();
        var nextCts = new CancellationTokenSource();
        _overlapCts = nextCts;
        _ = CheckOverlapPreviewWithDisposalAsync(nextCts);
    }

    private async Task CheckOverlapPreviewWithDisposalAsync(CancellationTokenSource cts)
    {
        try
        {
            await CheckOverlapPreviewSafeAsync(cts.Token);
        }
        finally
        {
            Interlocked.CompareExchange(ref _overlapCts, null, cts);
            cts.Dispose();
        }
    }

    private async Task CheckOverlapPreviewSafeAsync(CancellationToken cancellationToken)
    {
        if (!IsFormOpen || !StartTimeInput.HasValue || !EndTimeInput.HasValue)
        {
            OverlapPreviewWarning = null;
            return;
        }

        var start = new TimeOnly(StartTimeInput.Value.Hours, StartTimeInput.Value.Minutes);
        var end = new TimeOnly(EndTimeInput.Value.Hours, EndTimeInput.Value.Minutes);
        if (end <= start)
        {
            OverlapPreviewWarning = null;
            return;
        }

        try
        {
            var day = SelectedWeekdayOption.Value;
            var conflicts = await _routineService.FindConflictsAsync(
                day,
                start,
                end,
                _editingScheduleId,
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            if (conflicts.Count > 0)
            {
                var first = conflicts[0];
                OverlapPreviewWarning =
                    $"Conflict detected on {day}: overlaps with {first.CourseCode} ({first.TimeRangeDisplay}).";
            }
            else
            {
                OverlapPreviewWarning = null;
            }
        }
        catch (OperationCanceledException)
        {
            // Superseded by newer schedule field selection.
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceWarning($"RoutineViewModel.CheckOverlapPreviewSafeAsync failed: {ex.Message}");
            OverlapPreviewWarning = null;
        }
    }

    private void NotifyStateProperties()
    {
        OnPropertyChanged(nameof(HasCourses));
        OnPropertyChanged(nameof(ShowNoCoursesWarning));
        OnPropertyChanged(nameof(ShowEmptyRoutineState));
        OnPropertyChanged(nameof(ShowRoutineContent));
        OnPropertyChanged(nameof(ShowTimeGridView));
        OnPropertyChanged(nameof(ShowWeeklyListView));
        OnPropertyChanged(nameof(ShowMonthView));
        OnPropertyChanged(nameof(HasClassesToday));
        OnPropertyChanged(nameof(HasNoClassesToday));
    }

    private void NotifyFormModeProperties()
    {
        OnPropertyChanged(nameof(IsEditMode));
        OnPropertyChanged(nameof(FormTitle));
        OnPropertyChanged(nameof(FormModeBadge));
        OnPropertyChanged(nameof(SaveButtonLabel));
    }

    private void ApplyFieldErrors(IReadOnlyDictionary<string, string> errors)
    {
        CourseError = errors.GetValueOrDefault(nameof(ClassSchedule.CourseId));
        DayError = errors.GetValueOrDefault(nameof(ClassSchedule.DayOfWeek));
        StartTimeError = errors.GetValueOrDefault(nameof(ClassSchedule.StartTime));
        EndTimeError = errors.GetValueOrDefault(nameof(ClassSchedule.EndTime));
        RoomError = errors.GetValueOrDefault(nameof(ClassSchedule.Room));
    }

    private void ClearValidationErrors()
    {
        CourseError = null;
        DayError = null;
        StartTimeError = null;
        EndTimeError = null;
        RoomError = null;
    }
}
