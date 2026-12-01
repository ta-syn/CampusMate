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
/// ViewModel managing Class Routine CRUD, 7-day weekly grouping, Today's schedule status,
/// and overlap conflict detection backed by SQLite.
/// </summary>
public sealed class RoutineViewModel : PageViewModelBase
{
    private readonly IClassRoutineService _routineService;
    private readonly ICourseService _courseService;

    private CancellationTokenSource? _loadCts;
    private CancellationTokenSource? _overlapCts;
    private int? _editingScheduleId;
    private ClassScheduleItem? _pendingDeleteItem;

    private bool _isLoading;
    private bool _isSaving;
    private bool _isFormOpen;
    private bool _isDeleteConfirmVisible;

    private SelectionOption<int>? _selectedCourseOption;
    private SelectionOption<DayOfWeek> _selectedWeekdayOption;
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
    private string? _feedbackMessage;
    private SemanticTone _feedbackTone = SemanticTone.Success;

    public RoutineViewModel(
        IClassRoutineService routineService,
        ICourseService courseService)
        : base(
            section: AppSection.Routine,
            title: "Class Routine",
            subtitle: "Weekly class timetable, rooms, today's classes, and overlap protection",
            description:
                "Organize weekly lectures and labs per course with conflict detection and live Today status.")
    {
        ArgumentNullException.ThrowIfNull(routineService);
        ArgumentNullException.ThrowIfNull(courseService);

        _routineService = routineService;
        _courseService = courseService;

        WeekdayOptions = AttendanceCalculator.UniversityWeekOrder
            .Select(d => new SelectionOption<DayOfWeek>(d, d.ToString()))
            .ToList();
        _selectedWeekdayOption = WeekdayOptions.FirstOrDefault(w => w.Value == DateTime.Now.DayOfWeek) ?? WeekdayOptions[0];

        CourseOptions = [];
        WeeklyGroups = [];
        TodaysClasses = [];

        RefreshCommand = new AsyncRelayCommand(() => LoadRoutineAsync());
        BeginAddScheduleCommand = new RelayCommand(BeginAddSchedule, () => !IsLoading && !IsSaving && HasCourses);
        BeginEditScheduleCommand = new RelayCommand<ClassScheduleItem>(BeginEditSchedule, item => item is not null && !IsSaving);
        CancelFormCommand = new RelayCommand(CancelForm, () => !IsSaving);
        SaveScheduleCommand = new AsyncRelayCommand(SaveScheduleAsync, () => !IsSaving);
        RequestDeleteScheduleCommand = new RelayCommand<ClassScheduleItem>(RequestDeleteSchedule, item => item is not null && !IsSaving);
        CancelDeleteCommand = new RelayCommand(CancelDelete, () => !IsSaving);
        ConfirmDeleteCommand = new AsyncRelayCommand(ConfirmDeleteAsync, () => _pendingDeleteItem is not null && !IsSaving);
        DismissFeedbackCommand = new RelayCommand(() => FeedbackMessage = null);

        InitializationTask = LoadRoutineAsync();
    }

    public Task InitializationTask { get; }

    public ObservableCollection<SelectionOption<int>> CourseOptions { get; }
    public IReadOnlyList<SelectionOption<DayOfWeek>> WeekdayOptions { get; }
    public ObservableCollection<WeekdayScheduleGroup> WeeklyGroups { get; }
    public ObservableCollection<ClassScheduleItem> TodaysClasses { get; }

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (SetProperty(ref _isLoading, value))
            {
                NotifyStateProperties();
                BeginAddScheduleCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public bool IsSaving
    {
        get => _isSaving;
        private set
        {
            if (SetProperty(ref _isSaving, value))
            {
                OnPropertyChanged(nameof(SaveButtonLabel));
                BeginAddScheduleCommand.NotifyCanExecuteChanged();
                BeginEditScheduleCommand.NotifyCanExecuteChanged();
                CancelFormCommand.NotifyCanExecuteChanged();
                SaveScheduleCommand.NotifyCanExecuteChanged();
                RequestDeleteScheduleCommand.NotifyCanExecuteChanged();
                CancelDeleteCommand.NotifyCanExecuteChanged();
                ConfirmDeleteCommand.NotifyCanExecuteChanged();
            }
        }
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

    public bool IsDeleteConfirmVisible
    {
        get => _isDeleteConfirmVisible;
        private set => SetProperty(ref _isDeleteConfirmVisible, value);
    }

    public bool HasCourses => CourseOptions.Count > 0;
    public bool ShowNoCoursesWarning => !IsLoading && !HasCourses;
    public bool ShowEmptyRoutineState => !IsLoading && HasCourses && _totalWeeklyCount == 0 && !IsFormOpen;
    public bool ShowRoutineContent => !IsLoading && HasCourses && (_totalWeeklyCount > 0 || IsFormOpen);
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

    public string? FeedbackMessage { get => _feedbackMessage; private set => SetProperty(ref _feedbackMessage, value); }
    public SemanticTone FeedbackTone { get => _feedbackTone; private set => SetProperty(ref _feedbackTone, value); }

    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand BeginAddScheduleCommand { get; }
    public IRelayCommand<ClassScheduleItem> BeginEditScheduleCommand { get; }
    public IRelayCommand CancelFormCommand { get; }
    public IAsyncRelayCommand SaveScheduleCommand { get; }
    public IRelayCommand<ClassScheduleItem> RequestDeleteScheduleCommand { get; }
    public IRelayCommand CancelDeleteCommand { get; }
    public IAsyncRelayCommand ConfirmDeleteCommand { get; }
    public IRelayCommand DismissFeedbackCommand { get; }

    public async Task LoadRoutineAsync(DateTime? nowOverride = null, CancellationToken cancellationToken = default)
    {
        var loadCts = new CancellationTokenSource();
        var previous = Interlocked.Exchange(ref _loadCts, loadCts);
        previous?.Cancel();
        previous?.Dispose();

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(loadCts.Token, cancellationToken);
        IsLoading = true;
        try
        {
            await RefreshDataInternalAsync(nowOverride, linkedCts.Token);
        }
        catch (OperationCanceledException) when (loadCts.IsCancellationRequested || cancellationToken.IsCancellationRequested)
        {
            // Superseded by a newer refresh or navigation away.
        }
        catch (DatabaseOperationException ex)
        {
            ShowError(ex.UserMessage);
        }
        finally
        {
            if (ReferenceEquals(_loadCts, loadCts) || _loadCts is null)
            {
                IsLoading = false;
            }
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
        StartTimeInput = new TimeSpan(9, 0, 0);
        EndTimeInput = new TimeSpan(10, 30, 0);
        RoomInput = string.Empty;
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
        StartTimeInput = item.StartTime.ToTimeSpan();
        EndTimeInput = item.EndTime.ToTimeSpan();
        RoomInput = item.Room;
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
            out var normalizedInput);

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

        WeeklyGroups.Clear();
        var total = 0;
        foreach (var day in weekly)
        {
            WeeklyGroups.Add(day);
            total += day.Classes.Count;
        }

        TodaysClasses.Clear();
        foreach (var item in todayList)
        {
            TodaysClasses.Add(item);
        }

        UpdateTodayBanner(todayList);
        TotalWeeklyCount = total;
        BeginAddScheduleCommand.NotifyCanExecuteChanged();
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
        var loadCts = Interlocked.Exchange(ref _loadCts, null);
        loadCts?.Cancel();
        loadCts?.Dispose();

        CancelPendingOverlapCheck();
    }

    private void CancelPendingOverlapCheck()
    {
        _overlapCts?.Cancel();
        _overlapCts?.Dispose();
        _overlapCts = null;
    }

    private void TriggerOverlapPreviewCheck()
    {
        CancelPendingOverlapCheck();
        _overlapCts = new CancellationTokenSource();
        _ = CheckOverlapPreviewSafeAsync(_overlapCts.Token);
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
        catch
        {
            OverlapPreviewWarning = null;
        }
    }

    private void NotifyStateProperties()
    {
        OnPropertyChanged(nameof(HasCourses));
        OnPropertyChanged(nameof(ShowNoCoursesWarning));
        OnPropertyChanged(nameof(ShowEmptyRoutineState));
        OnPropertyChanged(nameof(ShowRoutineContent));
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

    private void ShowSuccess(string message)
    {
        FeedbackTone = SemanticTone.Success;
        FeedbackMessage = message;
    }

    private void ShowError(string message)
    {
        FeedbackTone = SemanticTone.Danger;
        FeedbackMessage = message;
    }
}