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
/// ViewModel managing attendance marking (Present/Absent/Late), duplicate course+date detection,
/// editing/deletion, weighted overall &amp; course-wise summaries, and filtered history.
/// </summary>
public sealed class AttendanceViewModel : WorkspacePageViewModelBase
{
    private readonly IAttendanceService _attendanceService;
    private readonly ICourseService _courseService;
    private readonly IAppPreferencesService? _preferencesService;
    private readonly IDataExportService? _dataExportService;

    private CancellationTokenSource? _lookupCts;
    private bool _suppressAutoLookup;
    private bool _userModifiedFormInputs;
    private int? _editingAttendanceId;
    private AttendanceHistoryItem? _pendingDeleteItem;

    private bool _isExistingRecordLoaded;
    private bool _isDeleteConfirmVisible;

    private SelectionOption<int>? _selectedFormCourse;
    private SelectionOption<AttendanceSessionType> _selectedSessionTypeOption;
    private DateTime? _classDateInput = DateTime.Today;
    private AttendanceStatus _selectedStatusInput = AttendanceStatus.Present;
    private string _remarksInput = string.Empty;

    private SelectionOption<int> _selectedHistoryCourseFilter;
    private SelectionOption<AttendanceStatusFilter> _selectedHistoryStatusFilter;
    private DateTime? _historyDateFilter;
    private string _historySearchText = string.Empty;
    private bool _sortHistoryAscending;
    private int _loadedHistoryPage = 1;
    private bool _isLoadingMoreHistory;
    private bool _hasMoreHistoryItems;

    public const int HistoryPageSize = 50;

    private OverallAttendanceSummary _overallSummary;

    private string? _courseError;
    private string? _classDateError;
    private string? _statusError;
    private string? _remarksError;

    public AttendanceViewModel(
        IAttendanceService attendanceService,
        ICourseService courseService,
        IAppPreferencesService? preferencesService = null,
        IDataExportService? dataExportService = null)
        : base(
            section: AppSection.Attendance,
            title: "Attendance",
            subtitle: "Mark class attendance, skip/recovery margins & 1-click daily check-in",
            description:
                "Record Present, Absent, Late, or Excused sessions (Lecture/Lab) and track safe skip margins.")
    {
        ArgumentNullException.ThrowIfNull(attendanceService);
        ArgumentNullException.ThrowIfNull(courseService);

        _attendanceService = attendanceService;
        _courseService = courseService;
        _preferencesService = preferencesService;
        _dataExportService = dataExportService;

        CourseOptions = [];
        SessionTypeOptions =
        [
            new(AttendanceSessionType.Regular, "Regular"),
            new(AttendanceSessionType.Lecture, "Lecture"),
            new(AttendanceSessionType.Lab, "Lab"),
            new(AttendanceSessionType.Tutorial, "Tutorial"),
            new(AttendanceSessionType.Extra, "Extra")
        ];
        _selectedSessionTypeOption = SessionTypeOptions[0];

        FilterCourseOptions = [new(0, "All Courses")];
        _selectedHistoryCourseFilter = FilterCourseOptions[0];

        StatusFilterOptions =
        [
            new(AttendanceStatusFilter.All, "All Statuses"),
            new(AttendanceStatusFilter.Present, "Present Only"),
            new(AttendanceStatusFilter.Absent, "Absent Only"),
            new(AttendanceStatusFilter.Late, "Late Only"),
            new(AttendanceStatusFilter.Excused, "Excused Only")
        ];
        _selectedHistoryStatusFilter = StatusFilterOptions[0];

        CourseSummaries = [];
        AttendanceHistory = [];
        TodaysQuickMarkItems = [];
        AttendanceChartPoints = [];

        _overallSummary = new OverallAttendanceSummary(
            TotalCourses: 0,
            CoursesWithRecords: 0,
            TotalPresent: 0,
            TotalAbsent: 0,
            TotalLate: 0,
            TotalRecordedClasses: 0,
            OverallPercentage: null,
            PercentageDisplay: "N/A",
            BreakdownSummary: "No attendance records recorded yet",
            StatusTone: SemanticTone.Neutral);

        RefreshCommand = new AsyncRelayCommand(() => LoadAttendanceAsync());
        SelectPresentCommand = new RelayCommand(() => SelectedStatusInput = AttendanceStatus.Present);
        SelectAbsentCommand = new RelayCommand(() => SelectedStatusInput = AttendanceStatus.Absent);
        SelectLateCommand = new RelayCommand(() => SelectedStatusInput = AttendanceStatus.Late);
        SelectExcusedCommand = new RelayCommand(() => SelectedStatusInput = AttendanceStatus.Excused);
        SaveAttendanceCommand = new AsyncRelayCommand(SaveAttendanceAsync, () => !IsSaving && HasCourses);
        ResetFormCommand = new RelayCommand(ResetFormToNewEntry, () => !IsSaving);
        BeginEditHistoryCommand = new RelayCommand<AttendanceHistoryItem>(BeginEditHistory, item => item is not null && !IsSaving);
        RequestDeleteHistoryCommand = new RelayCommand<AttendanceHistoryItem>(RequestDeleteHistory, item => item is not null && !IsSaving);
        CancelDeleteCommand = new RelayCommand(CancelDelete, () => !IsSaving);
        ConfirmDeleteCommand = new AsyncRelayCommand(ConfirmDeleteAsync, () => _pendingDeleteItem is not null && !IsSaving);
        ToggleHistorySortCommand = new RelayCommand(() => SortHistoryAscending = !SortHistoryAscending);
        ClearHistoryFiltersCommand = new RelayCommand(ClearHistoryFilters, () => HasActiveHistoryFilters);
        LoadMoreHistoryCommand = new AsyncRelayCommand(() => LoadMoreHistoryAsync(), () => HasMoreHistoryItems && !IsLoading && !IsSaving && !_isLoadingMoreHistory);
        ExportAttendanceCsvCommand = new AsyncRelayCommand(() => ExportAttendanceCsvAsync(), () => _dataExportService is not null && CourseSummaries.Count > 0);

        QuickMarkPresentCommand = new AsyncRelayCommand<QuickMarkScheduleItem>(
            item => QuickMarkAsync(item, AttendanceStatus.Present), item => item is not null && !IsSaving);
        QuickMarkAbsentCommand = new AsyncRelayCommand<QuickMarkScheduleItem>(
            item => QuickMarkAsync(item, AttendanceStatus.Absent), item => item is not null && !IsSaving);
        QuickMarkLateCommand = new AsyncRelayCommand<QuickMarkScheduleItem>(
            item => QuickMarkAsync(item, AttendanceStatus.Late), item => item is not null && !IsSaving);
        QuickMarkExcusedCommand = new AsyncRelayCommand<QuickMarkScheduleItem>(
            item => QuickMarkAsync(item, AttendanceStatus.Excused), item => item is not null && !IsSaving);

        InitializationTask = LoadAttendanceAsync();
    }

    public Task InitializationTask { get; }
    public Task PendingHistoryQueryTask => QueryCoordinator.PendingTask;

    public ObservableCollection<SelectionOption<int>> CourseOptions { get; }
    public IReadOnlyList<SelectionOption<AttendanceSessionType>> SessionTypeOptions { get; }
    public ObservableCollection<SelectionOption<int>> FilterCourseOptions { get; }
    public IReadOnlyList<SelectionOption<AttendanceStatusFilter>> StatusFilterOptions { get; }

    public ObservableCollection<CourseAttendanceSummary> CourseSummaries { get; }
    public ObservableCollection<AttendanceHistoryItem> AttendanceHistory { get; }
    public ObservableCollection<QuickMarkScheduleItem> TodaysQuickMarkItems { get; }
    public ObservableCollection<AttendanceBarPoint> AttendanceChartPoints { get; }
    public IAsyncRelayCommand ExportAttendanceCsvCommand { get; }

    public bool HasTodaysQuickMarkItems => TodaysQuickMarkItems.Count > 0;
    public string TargetThresholdDisplay =>
        $"Target: {(_preferencesService?.LoadTargetAttendancePercent() ?? 75.0):0.#}% min · Late weight: {(_preferencesService?.LoadLateAttendanceWeight() ?? 0.0) * 100:0}%";

    public override void RefreshWorkspaceSection() => RefreshCommand.Execute(null);

    public OverallAttendanceSummary OverallSummary
    {
        get => _overallSummary;
        private set
        {
            if (SetProperty(ref _overallSummary, value))
            {
                OnPropertyChanged(nameof(OverallPercentageDisplay));
                OnPropertyChanged(nameof(OverallBreakdownDisplay));
                OnPropertyChanged(nameof(OverallStatusTone));
                OnPropertyChanged(nameof(OverallProgressValue));
                OnPropertyChanged(nameof(HasAnyAttendanceRecords));
                OnPropertyChanged(nameof(IsOverallAttendanceGood));
                OnPropertyChanged(nameof(IsOverallAttendanceWarning));
                OnPropertyChanged(nameof(IsOverallAttendanceDanger));
            }
        }
    }

    protected override void OnIsLoadingChanged(bool isLoading)
    {
        NotifyStateProperties();
        LoadMoreHistoryCommand.NotifyCanExecuteChanged();
    }

    protected override void OnIsSavingChanged(bool isSaving)
    {
        OnPropertyChanged(nameof(SaveButtonLabel));
        SaveAttendanceCommand.NotifyCanExecuteChanged();
        ResetFormCommand.NotifyCanExecuteChanged();
        BeginEditHistoryCommand.NotifyCanExecuteChanged();
        RequestDeleteHistoryCommand.NotifyCanExecuteChanged();
        CancelDeleteCommand.NotifyCanExecuteChanged();
        ConfirmDeleteCommand.NotifyCanExecuteChanged();
        LoadMoreHistoryCommand.NotifyCanExecuteChanged();
        QuickMarkPresentCommand.NotifyCanExecuteChanged();
        QuickMarkAbsentCommand.NotifyCanExecuteChanged();
        QuickMarkLateCommand.NotifyCanExecuteChanged();
        QuickMarkExcusedCommand.NotifyCanExecuteChanged();
    }

    public bool IsExistingRecordLoaded
    {
        get => _isExistingRecordLoaded;
        private set
        {
            if (SetProperty(ref _isExistingRecordLoaded, value))
            {
                OnPropertyChanged(nameof(FormTitle));
                OnPropertyChanged(nameof(FormModeBadge));
                OnPropertyChanged(nameof(SaveButtonLabel));
            }
        }
    }

    public bool IsDeleteConfirmVisible
    {
        get => _isDeleteConfirmVisible;
        private set => SetProperty(ref _isDeleteConfirmVisible, value);
    }

    public bool HasCourses => CourseOptions.Count > 0;
    public bool ShowNoCoursesWarning => !IsLoading && !HasCourses;
    public bool ShowAttendanceWorkspace => !IsLoading && HasCourses;
    public bool HasAnyAttendanceRecords => OverallSummary.TotalRecordedClasses > 0;
    public bool HasHistoryItems => AttendanceHistory.Count > 0;
    public bool ShowEmptyHistoryState => !IsLoading && HasCourses && !HasHistoryItems && !HasActiveHistoryFilters;
    public bool ShowNoMatchingHistoryState => !IsLoading && HasCourses && !HasHistoryItems && HasActiveHistoryFilters;

    public string OverallPercentageDisplay => OverallSummary.PercentageDisplay;
    public string OverallBreakdownDisplay => OverallSummary.BreakdownSummary;
    public SemanticTone OverallStatusTone => OverallSummary.StatusTone;
    public double OverallProgressValue => OverallSummary.OverallPercentage ?? 0;
    public bool IsOverallAttendanceGood => OverallStatusTone == SemanticTone.Success;
    public bool IsOverallAttendanceWarning => OverallStatusTone == SemanticTone.Warning;
    public bool IsOverallAttendanceDanger => OverallStatusTone == SemanticTone.Danger;

    public string FormTitle => IsExistingRecordLoaded ? "Update Attendance Record" : "Mark Class Attendance";
    public string FormModeBadge => IsExistingRecordLoaded ? "Update Mode" : "New Entry";
    public string SaveButtonLabel => IsSaving
        ? "Saving..."
        : IsExistingRecordLoaded ? "Update Attendance" : "Save Attendance";

    public string HistorySortButtonLabel => SortHistoryAscending ? "Date: Oldest First" : "Date: Newest First";

    public string DeleteConfirmMessage => _pendingDeleteItem is null
        ? string.Empty
        : $"Delete the {_pendingDeleteItem.StatusLabel} attendance record for \"{_pendingDeleteItem.CourseCode}\" on {_pendingDeleteItem.DateDisplay}?";

    public SelectionOption<int>? SelectedFormCourse
    {
        get => _selectedFormCourse;
        set
        {
            if (SetProperty(ref _selectedFormCourse, value))
            {
                CourseError = null;
                if (!_suppressAutoLookup)
                {
                    _userModifiedFormInputs = false;
                    TriggerExistingRecordLookup();
                }
            }
        }
    }

    public DateTime? ClassDateInput
    {
        get => _classDateInput;
        set
        {
            if (SetProperty(ref _classDateInput, value))
            {
                ClassDateError = null;
                if (!_suppressAutoLookup)
                {
                    _userModifiedFormInputs = false;
                    TriggerExistingRecordLookup();
                }
            }
        }
    }

    public AttendanceStatus SelectedStatusInput
    {
        get => _selectedStatusInput;
        set
        {
            if (SetProperty(ref _selectedStatusInput, value))
            {
                if (!_suppressAutoLookup)
                {
                    _userModifiedFormInputs = true;
                }

                StatusError = null;
                OnPropertyChanged(nameof(IsPresentSelected));
                OnPropertyChanged(nameof(IsAbsentSelected));
                OnPropertyChanged(nameof(IsLateSelected));
                OnPropertyChanged(nameof(IsExcusedSelected));
            }
        }
    }

    public SelectionOption<AttendanceSessionType> SelectedSessionTypeOption
    {
        get => _selectedSessionTypeOption;
        set
        {
            if (value is not null && SetProperty(ref _selectedSessionTypeOption, value) && !_suppressAutoLookup)
            {
                _userModifiedFormInputs = false;
                TriggerExistingRecordLookup();
            }
        }
    }

    public bool IsPresentSelected => SelectedStatusInput == AttendanceStatus.Present;
    public bool IsAbsentSelected => SelectedStatusInput == AttendanceStatus.Absent;
    public bool IsLateSelected => SelectedStatusInput == AttendanceStatus.Late;
    public bool IsExcusedSelected => SelectedStatusInput == AttendanceStatus.Excused;

    public string RemarksInput
    {
        get => _remarksInput;
        set
        {
            if (SetProperty(ref _remarksInput, value))
            {
                if (!_suppressAutoLookup)
                {
                    _userModifiedFormInputs = true;
                }

                RemarksError = null;
            }
        }
    }

    public SelectionOption<int> SelectedHistoryCourseFilter
    {
        get => _selectedHistoryCourseFilter;
        set
        {
            if (value is not null && SetProperty(ref _selectedHistoryCourseFilter, value))
            {
                OnPropertyChanged(nameof(HasActiveHistoryFilters));
                ClearHistoryFiltersCommand.NotifyCanExecuteChanged();
                TriggerHistoryReload();
            }
        }
    }

    public SelectionOption<AttendanceStatusFilter> SelectedHistoryStatusFilter
    {
        get => _selectedHistoryStatusFilter;
        set
        {
            if (value is not null && SetProperty(ref _selectedHistoryStatusFilter, value))
            {
                OnPropertyChanged(nameof(HasActiveHistoryFilters));
                ClearHistoryFiltersCommand.NotifyCanExecuteChanged();
                TriggerHistoryReload();
            }
        }
    }

    public DateTime? HistoryDateFilter
    {
        get => _historyDateFilter;
        set
        {
            if (SetProperty(ref _historyDateFilter, value))
            {
                OnPropertyChanged(nameof(HasActiveHistoryFilters));
                ClearHistoryFiltersCommand.NotifyCanExecuteChanged();
                TriggerHistoryReload();
            }
        }
    }

    public string HistorySearchText
    {
        get => _historySearchText;
        set
        {
            if (SetProperty(ref _historySearchText, value ?? string.Empty))
            {
                OnPropertyChanged(nameof(HasActiveHistoryFilters));
                ClearHistoryFiltersCommand.NotifyCanExecuteChanged();
                TriggerHistoryReload();
            }
        }
    }

    public bool SortHistoryAscending
    {
        get => _sortHistoryAscending;
        set
        {
            if (SetProperty(ref _sortHistoryAscending, value))
            {
                OnPropertyChanged(nameof(HistorySortButtonLabel));
                TriggerHistoryReload();
            }
        }
    }

    public bool HasActiveHistoryFilters =>
        SelectedHistoryCourseFilter.Value > 0 ||
        SelectedHistoryStatusFilter.Value != AttendanceStatusFilter.All ||
        HistoryDateFilter.HasValue ||
        !string.IsNullOrWhiteSpace(HistorySearchText);

    public string? CourseError { get => _courseError; private set => SetProperty(ref _courseError, value); }
    public string? ClassDateError { get => _classDateError; private set => SetProperty(ref _classDateError, value); }
    public string? StatusError { get => _statusError; private set => SetProperty(ref _statusError, value); }
    public string? RemarksError { get => _remarksError; private set => SetProperty(ref _remarksError, value); }

    public bool HasMoreHistoryItems
    {
        get => _hasMoreHistoryItems;
        private set
        {
            if (SetProperty(ref _hasMoreHistoryItems, value))
            {
                LoadMoreHistoryCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public IAsyncRelayCommand LoadMoreHistoryCommand { get; }

    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand SelectPresentCommand { get; }
    public IRelayCommand SelectAbsentCommand { get; }
    public IRelayCommand SelectLateCommand { get; }
    public IRelayCommand SelectExcusedCommand { get; }
    public IAsyncRelayCommand SaveAttendanceCommand { get; }
    public IRelayCommand ResetFormCommand { get; }
    public IRelayCommand<AttendanceHistoryItem> BeginEditHistoryCommand { get; }
    public IRelayCommand<AttendanceHistoryItem> RequestDeleteHistoryCommand { get; }
    public IRelayCommand CancelDeleteCommand { get; }
    public IAsyncRelayCommand ConfirmDeleteCommand { get; }
    public IRelayCommand ToggleHistorySortCommand { get; }
    public IRelayCommand ClearHistoryFiltersCommand { get; }
    public IAsyncRelayCommand<QuickMarkScheduleItem> QuickMarkPresentCommand { get; }
    public IAsyncRelayCommand<QuickMarkScheduleItem> QuickMarkAbsentCommand { get; }
    public IAsyncRelayCommand<QuickMarkScheduleItem> QuickMarkLateCommand { get; }
    public IAsyncRelayCommand<QuickMarkScheduleItem> QuickMarkExcusedCommand { get; }

    public Task LoadAttendanceAsync(CancellationToken cancellationToken = default) =>
        RunLoadAsync(async linkedToken =>
        {
            await RefreshCoursesAndDataAsync(linkedToken);
            await CheckExistingRecordForFormAsync(linkedToken);
        }, externalCancellationToken: cancellationToken);

    public override async Task OnNavigatedToAsync(object? parameter = null)
    {
        if (parameter is not int attendanceId || attendanceId <= 0)
        {
            return;
        }

        await InitializationTask;
        var match = AttendanceHistory.FirstOrDefault(a => a.Id == attendanceId)
            ?? await _attendanceService.GetAttendanceByIdAsync(attendanceId);
        if (match is not null)
        {
            BeginEditHistory(match);
        }
    }

    public async Task<bool> SaveAttendanceAsync(CancellationToken cancellationToken = default)
    {
        if (IsSaving)
        {
            return false;
        }

        ClearValidationErrors();

        if (!ClassDateInput.HasValue)
        {
            ClassDateError = "Select a valid class date.";
            ShowError("Please select a class date before saving.");
            return false;
        }

        var dateOnly = DateOnly.FromDateTime(ClassDateInput.Value);
        var input = new AttendanceInput(
            CourseId: SelectedFormCourse?.Value ?? 0,
            ClassDate: dateOnly,
            Status: SelectedStatusInput,
            Remarks: RemarksInput,
            SessionType: SelectedSessionTypeOption.Value);

        var validationErrors = AcademicValidators.ValidateAttendance(input);
        if (validationErrors.Count > 0)
        {
            ApplyFieldErrors(validationErrors);
            ShowError("Please review the highlighted attendance fields before saving.");
            return false;
        }

        IsSaving = true;
        try
        {
            Attendance saved;
            if (_editingAttendanceId is { } existingId)
            {
                saved = await _attendanceService.UpdateAttendanceAsync(existingId, input, cancellationToken);
                ShowSuccess($"Updated attendance for {SelectedFormCourse?.Label ?? "course"} on {saved.ClassDate:MMM d, yyyy} ({saved.Status}).");
            }
            else
            {
                saved = await _attendanceService.CreateAttendanceAsync(input, cancellationToken);
                _editingAttendanceId = saved.Id;
                IsExistingRecordLoaded = true;
                ShowSuccess($"Saved {saved.Status} attendance for {SelectedFormCourse?.Label ?? "course"} on {saved.ClassDate:MMM d, yyyy}.");
            }

            _userModifiedFormInputs = false;
            await RefreshSummariesAndHistoryAsync(cancellationToken);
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
            // If another operation inserted for this course+date in the meantime, surface clearly
            ShowError(ex.UserMessage);
            if (ex.ErrorKind == DatabaseErrorKind.DuplicateRecord)
            {
                await CheckExistingRecordForFormAsync(cancellationToken);
            }

            return false;
        }
        finally
        {
            IsSaving = false;
        }
    }

    public void BeginEditHistory(AttendanceHistoryItem? item)
    {
        if (item is null)
        {
            return;
        }

        CancelPendingRecordLookup();
        ClearValidationErrors();
        FeedbackMessage = null;

        _suppressAutoLookup = true;
        try
        {
            _editingAttendanceId = item.Id;
            SelectedFormCourse = CourseOptions.FirstOrDefault(c => c.Value == item.CourseId) ?? SelectedFormCourse;
            SelectedSessionTypeOption = SessionTypeOptions.FirstOrDefault(s => s.Value == item.SessionType)
                ?? SessionTypeOptions[0];
            ClassDateInput = item.ClassDate.ToDateTime(TimeOnly.MinValue);
            SelectedStatusInput = item.Status is AttendanceStatus.Present or AttendanceStatus.Absent or AttendanceStatus.Late or AttendanceStatus.Excused
                ? item.Status
                : AttendanceStatus.Present;
            RemarksInput = item.Remarks;
            IsExistingRecordLoaded = true;
            _userModifiedFormInputs = false;
        }
        finally
        {
            _suppressAutoLookup = false;
        }
    }

    public void ResetFormToNewEntry()
    {
        ClearValidationErrors();
        FeedbackMessage = null;
        _editingAttendanceId = null;
        IsExistingRecordLoaded = false;
        _suppressAutoLookup = true;
        try
        {
            SelectedStatusInput = AttendanceStatus.Present;
            RemarksInput = string.Empty;
        }
        finally
        {
            _suppressAutoLookup = false;
        }

        _userModifiedFormInputs = false;
        TriggerExistingRecordLookup();
    }

    public override void OnNavigatedFrom()
    {
        base.OnNavigatedFrom();
        CancelPendingRecordLookup();
    }

    public void RequestDeleteHistory(AttendanceHistoryItem? item)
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
            var deleted = await _attendanceService.DeleteAttendanceAsync(target.Id, cancellationToken);

            if (_editingAttendanceId == target.Id)
            {
                _editingAttendanceId = null;
                IsExistingRecordLoaded = false;
                RemarksInput = string.Empty;
            }

            _pendingDeleteItem = null;
            IsDeleteConfirmVisible = false;
            await RefreshSummariesAndHistoryAsync(cancellationToken);

            if (deleted)
            {
                ShowSuccess($"Deleted attendance record for {target.CourseCode} ({target.DateDisplay}).");
                return true;
            }

            ShowError($"Attendance entry for {target.CourseCode} ({target.DateDisplay}) was no longer found in SQLite. History refreshed.");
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

    public void ClearHistoryFilters()
    {
        _selectedHistoryCourseFilter = FilterCourseOptions[0];
        _selectedHistoryStatusFilter = StatusFilterOptions[0];
        _historyDateFilter = null;
        _historySearchText = string.Empty;

        OnPropertyChanged(nameof(SelectedHistoryCourseFilter));
        OnPropertyChanged(nameof(SelectedHistoryStatusFilter));
        OnPropertyChanged(nameof(HistoryDateFilter));
        OnPropertyChanged(nameof(HistorySearchText));
        OnPropertyChanged(nameof(HasActiveHistoryFilters));
        ClearHistoryFiltersCommand.NotifyCanExecuteChanged();

        TriggerHistoryReload();
    }

    public async Task CheckExistingRecordForFormAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedFormCourse is null || !ClassDateInput.HasValue)
        {
            return;
        }

        var courseId = SelectedFormCourse.Value;
        var dateOnly = DateOnly.FromDateTime(ClassDateInput.Value);

        try
        {
            var existing = await _attendanceService.GetAttendanceForCourseAndDateAsync(
                courseId,
                dateOnly,
                SelectedSessionTypeOption.Value,
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            if (existing is not null)
            {
                _editingAttendanceId = existing.Id;
                IsExistingRecordLoaded = true;

                // Do not clobber status/remarks the user already started editing before the async lookup completed.
                if (!_userModifiedFormInputs)
                {
                    _suppressAutoLookup = true;
                    try
                    {
                        SelectedStatusInput = existing.Status is AttendanceStatus.Present or AttendanceStatus.Absent or AttendanceStatus.Late or AttendanceStatus.Excused
                            ? existing.Status
                            : AttendanceStatus.Present;
                        RemarksInput = existing.Remarks ?? string.Empty;
                    }
                    finally
                    {
                        _suppressAutoLookup = false;
                    }
                }
            }
            else
            {
                _editingAttendanceId = null;
                IsExistingRecordLoaded = false;
            }
        }
        catch (OperationCanceledException)
        {
            // Superseded by newer course/date selection or navigation away.
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceWarning($"AttendanceViewModel.CheckExistingRecordForFormAsync failed: {ex.Message}");
            // Keep current editable state cleanly without interrupting typing.
        }
    }

    private void TriggerExistingRecordLookup()
    {
        CancelPendingRecordLookup();
        var nextCts = new CancellationTokenSource();
        _lookupCts = nextCts;
        _ = CheckExistingRecordWithDisposalAsync(nextCts);
    }

    private async Task CheckExistingRecordWithDisposalAsync(CancellationTokenSource cts)
    {
        try
        {
            await CheckExistingRecordForFormAsync(cts.Token);
        }
        finally
        {
            Interlocked.CompareExchange(ref _lookupCts, null, cts);
            cts.Dispose();
        }
    }

    private void CancelPendingRecordLookup()
    {
        var current = Interlocked.Exchange(ref _lookupCts, null);
        current?.Cancel();
    }

    private void TriggerHistoryReload(bool resetPage = true)
    {
        if (resetPage)
        {
            ResetToFirstPage();
        }

        _loadedHistoryPage = CurrentPage;
        _ = QueryCoordinator.RunAsync(RefreshHistoryOnlyAsync, ShowError);
    }

    protected override void OnPageChanged() => TriggerHistoryReload(resetPage: false);

    public async Task LoadMoreHistoryAsync(CancellationToken cancellationToken = default)
    {
        if (!HasMoreHistoryItems || IsLoading || IsSaving || _isLoadingMoreHistory)
        {
            return;
        }

        _isLoadingMoreHistory = true;
        LoadMoreHistoryCommand.NotifyCanExecuteChanged();
        try
        {
            var nextPage = _loadedHistoryPage + 1;
            int? courseFilter = SelectedHistoryCourseFilter.Value > 0 ? SelectedHistoryCourseFilter.Value : null;
            DateOnly? dateFilter = HistoryDateFilter.HasValue
                ? DateOnly.FromDateTime(HistoryDateFilter.Value)
                : null;

            var page = await _attendanceService.GetAttendanceHistoryPageAsync(
                pageNumber: nextPage,
                pageSize: HistoryPageSize,
                courseId: courseFilter,
                statusFilter: SelectedHistoryStatusFilter.Value,
                dateFilter: dateFilter,
                searchText: HistorySearchText,
                sortAscending: SortHistoryAscending,
                cancellationToken: cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            foreach (var row in page.Items)
            {
                if (AttendanceHistory.All(existing => existing.Id != row.Id))
                {
                    AttendanceHistory.Add(row);
                }
            }

            _loadedHistoryPage = page.PageNumber;
            HasMoreHistoryItems = page.HasNextPage;
            NotifyStateProperties();
        }
        catch (OperationCanceledException)
        {
            // Ignore explicit cancellation.
        }
        catch (DatabaseOperationException ex)
        {
            ShowError(ex.UserMessage);
        }
        finally
        {
            _isLoadingMoreHistory = false;
            LoadMoreHistoryCommand.NotifyCanExecuteChanged();
        }
    }

    private async Task RefreshCoursesAndDataAsync(CancellationToken cancellationToken)
    {
        var courses = await _courseService.GetCoursesAsync(cancellationToken: cancellationToken);
        var currentFormCourseId = SelectedFormCourse?.Value;
        var currentFilterCourseId = SelectedHistoryCourseFilter.Value;

        _suppressAutoLookup = true;
        try
        {
            CourseOptions.Clear();
            foreach (var c in courses)
            {
                CourseOptions.Add(new SelectionOption<int>(c.Id, $"{c.CourseCode} — {c.CourseName}"));
            }

            SelectedFormCourse = currentFormCourseId.HasValue
                ? CourseOptions.FirstOrDefault(o => o.Value == currentFormCourseId.Value) ?? CourseOptions.FirstOrDefault()
                : CourseOptions.FirstOrDefault();

            FilterCourseOptions.Clear();
            FilterCourseOptions.Add(new(0, "All Courses"));
            foreach (var c in courses)
            {
                FilterCourseOptions.Add(new(c.Id, $"{c.CourseCode} — {c.CourseName}"));
            }

            SelectedHistoryCourseFilter = FilterCourseOptions.FirstOrDefault(f => f.Value == currentFilterCourseId)
                ?? FilterCourseOptions[0];
        }
        finally
        {
            _suppressAutoLookup = false;
        }

        await RefreshSummariesAndHistoryAsync(cancellationToken);
        SaveAttendanceCommand.NotifyCanExecuteChanged();
        NotifyStateProperties();
    }

    public async Task<bool> QuickMarkAsync(
        QuickMarkScheduleItem? item,
        AttendanceStatus status,
        CancellationToken cancellationToken = default)
    {
        if (item is null || IsSaving)
        {
            return false;
        }

        IsSaving = true;
        try
        {
            var todayDate = DateOnly.FromDateTime(DateTime.Today);
            await _attendanceService.QuickMarkAttendanceAsync(
                item.CourseId,
                todayDate,
                status,
                item.SuggestedSessionType,
                remarks: $"Quick-marked ({item.TimeRangeDisplay})",
                cancellationToken: cancellationToken);

            await RefreshSummariesAndHistoryAsync(cancellationToken);
            ShowSuccess($"Marked {item.CourseCode} ({item.SuggestedSessionType}) as {status} for today.");
            return true;
        }
        catch (Exception ex) when (ex is InputValidationException or DatabaseOperationException)
        {
            ShowError(ex is InputValidationException iv ? iv.UserMessage : ((DatabaseOperationException)ex).UserMessage);
            return false;
        }
        finally
        {
            IsSaving = false;
        }
    }

    private async Task RefreshSummariesAndHistoryAsync(CancellationToken cancellationToken)
    {
        var summariesTask = _attendanceService.GetAttendanceSummariesAsync(cancellationToken);
        var quickMarkTask = _attendanceService.GetTodaysQuickMarkItemsAsync(DateTime.Now, cancellationToken);

        await Task.WhenAll(summariesTask, quickMarkTask);
        var (coursesSummary, overallSummary) = summariesTask.Result;
        var quickMarks = quickMarkTask.Result;

        CourseSummaries.Clear();
        foreach (var summary in coursesSummary)
        {
            CourseSummaries.Add(summary);
        }

        var courses = await _courseService.GetCoursesAsync(cancellationToken: cancellationToken);
        var courseMap = courses.ToDictionary(c => c.Id);
        var bars = DashboardAnalyticsCalculator.BuildAttendanceBars(
            coursesSummary,
            courseMap,
            _preferencesService?.LoadTargetAttendancePercent() ?? 75.0);
        AttendanceChartPoints.Clear();
        foreach (var bar in bars)
        {
            AttendanceChartPoints.Add(bar);
        }

        ExportAttendanceCsvCommand.NotifyCanExecuteChanged();

        TodaysQuickMarkItems.Clear();
        foreach (var q in quickMarks)
        {
            TodaysQuickMarkItems.Add(q);
        }

        OverallSummary = overallSummary;
        OnPropertyChanged(nameof(HasTodaysQuickMarkItems));
        OnPropertyChanged(nameof(TargetThresholdDisplay));
        await RefreshHistoryOnlyAsync(cancellationToken);
    }

    public async Task<bool> ExportAttendanceCsvAsync(CancellationToken cancellationToken = default)
    {
        if (_dataExportService is null || CourseSummaries.Count == 0)
        {
            return false;
        }

        try
        {
            var csv = _dataExportService.BuildAttendanceCsv(CourseSummaries.ToList());
            var saved = await _dataExportService.ExportTextWithPickerAsync(
                $"campusmate-attendance-{DateTime.Now:yyyyMMdd}.csv",
                "Export Attendance Summary CSV",
                "csv",
                "CSV Spreadsheet",
                csv,
                cancellationToken);
            if (saved)
            {
                ShowSuccess("Exported course attendance report to CSV.");
            }

            return saved;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception ex)
        {
            ShowError($"Unable to export attendance CSV: {ex.Message}");
            return false;
        }
    }

    private async Task RefreshHistoryOnlyAsync(CancellationToken cancellationToken)
    {
        int? courseFilter = SelectedHistoryCourseFilter.Value > 0 ? SelectedHistoryCourseFilter.Value : null;
        DateOnly? dateFilter = HistoryDateFilter.HasValue
            ? DateOnly.FromDateTime(HistoryDateFilter.Value)
            : null;

        var page = await _attendanceService.GetAttendanceHistoryPageAsync(
            pageNumber: CurrentPage,
            pageSize: HistoryPageSize,
            courseId: courseFilter,
            statusFilter: SelectedHistoryStatusFilter.Value,
            dateFilter: dateFilter,
            searchText: HistorySearchText,
            sortAscending: SortHistoryAscending,
            cancellationToken: cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        AttendanceHistory.Clear();
        foreach (var row in page.Items)
        {
            AttendanceHistory.Add(row);
        }

        ApplyPageMetadata(page);
        _loadedHistoryPage = page.PageNumber;
        HasMoreHistoryItems = page.HasNextPage;
        NotifyStateProperties();
    }

    private void NotifyStateProperties()
    {
        OnPropertyChanged(nameof(HasCourses));
        OnPropertyChanged(nameof(ShowNoCoursesWarning));
        OnPropertyChanged(nameof(ShowAttendanceWorkspace));
        OnPropertyChanged(nameof(HasHistoryItems));
        OnPropertyChanged(nameof(ShowEmptyHistoryState));
        OnPropertyChanged(nameof(ShowNoMatchingHistoryState));
    }

    private void ApplyFieldErrors(IReadOnlyDictionary<string, string> errors)
    {
        CourseError = errors.GetValueOrDefault(nameof(Attendance.CourseId));
        ClassDateError = errors.GetValueOrDefault(nameof(Attendance.ClassDate));
        StatusError = errors.GetValueOrDefault(nameof(Attendance.Status));
        RemarksError = errors.GetValueOrDefault(nameof(Attendance.Remarks));
    }

    private void ClearValidationErrors()
    {
        CourseError = null;
        ClassDateError = null;
        StatusError = null;
        RemarksError = null;
    }
}
