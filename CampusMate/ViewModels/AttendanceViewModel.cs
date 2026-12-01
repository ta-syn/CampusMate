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
public sealed class AttendanceViewModel : PageViewModelBase
{
    private readonly IAttendanceService _attendanceService;
    private readonly ICourseService _courseService;

    private CancellationTokenSource? _loadCts;
    private CancellationTokenSource? _historyQueryCts;
    private CancellationTokenSource? _lookupCts;
    private bool _suppressAutoLookup;
    private bool _userModifiedFormInputs;
    private int? _editingAttendanceId;
    private AttendanceHistoryItem? _pendingDeleteItem;

    private bool _isLoading;
    private bool _isSaving;
    private bool _isExistingRecordLoaded;
    private bool _isDeleteConfirmVisible;

    private SelectionOption<int>? _selectedFormCourse;
    private DateTime? _classDateInput = DateTime.Today;
    private AttendanceStatus _selectedStatusInput = AttendanceStatus.Present;
    private string _remarksInput = string.Empty;

    private SelectionOption<int> _selectedHistoryCourseFilter;
    private SelectionOption<AttendanceStatusFilter> _selectedHistoryStatusFilter;
    private DateTime? _historyDateFilter;
    private string _historySearchText = string.Empty;
    private bool _sortHistoryAscending;

    private OverallAttendanceSummary _overallSummary;

    private string? _courseError;
    private string? _classDateError;
    private string? _statusError;
    private string? _remarksError;

    private string? _feedbackMessage;
    private SemanticTone _feedbackTone = SemanticTone.Success;

    public AttendanceViewModel(
        IAttendanceService attendanceService,
        ICourseService courseService)
        : base(
            section: AppSection.Attendance,
            title: "Attendance",
            subtitle: "Mark class attendance, view history, and track weighted percentages",
            description:
                "Record Present, Absent, or Late attendance per course and date while preventing duplicates.")
    {
        ArgumentNullException.ThrowIfNull(attendanceService);
        ArgumentNullException.ThrowIfNull(courseService);

        _attendanceService = attendanceService;
        _courseService = courseService;

        CourseOptions = [];
        FilterCourseOptions = [new(0, "All Courses")];
        _selectedHistoryCourseFilter = FilterCourseOptions[0];

        StatusFilterOptions =
        [
            new(AttendanceStatusFilter.All, "All Statuses"),
            new(AttendanceStatusFilter.Present, "Present Only"),
            new(AttendanceStatusFilter.Absent, "Absent Only"),
            new(AttendanceStatusFilter.Late, "Late Only")
        ];
        _selectedHistoryStatusFilter = StatusFilterOptions[0];

        CourseSummaries = [];
        AttendanceHistory = [];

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
        SaveAttendanceCommand = new AsyncRelayCommand(SaveAttendanceAsync, () => !IsSaving && HasCourses);
        ResetFormCommand = new RelayCommand(ResetFormToNewEntry, () => !IsSaving);
        BeginEditHistoryCommand = new RelayCommand<AttendanceHistoryItem>(BeginEditHistory, item => item is not null && !IsSaving);
        RequestDeleteHistoryCommand = new RelayCommand<AttendanceHistoryItem>(RequestDeleteHistory, item => item is not null && !IsSaving);
        CancelDeleteCommand = new RelayCommand(CancelDelete, () => !IsSaving);
        ConfirmDeleteCommand = new AsyncRelayCommand(ConfirmDeleteAsync, () => _pendingDeleteItem is not null && !IsSaving);
        ToggleHistorySortCommand = new RelayCommand(() => SortHistoryAscending = !SortHistoryAscending);
        ClearHistoryFiltersCommand = new RelayCommand(ClearHistoryFilters, () => HasActiveHistoryFilters);
        DismissFeedbackCommand = new RelayCommand(() => FeedbackMessage = null);

        InitializationTask = LoadAttendanceAsync();
    }

    public Task InitializationTask { get; }
    public Task PendingHistoryQueryTask { get; private set; } = Task.CompletedTask;

    public ObservableCollection<SelectionOption<int>> CourseOptions { get; }
    public ObservableCollection<SelectionOption<int>> FilterCourseOptions { get; }
    public IReadOnlyList<SelectionOption<AttendanceStatusFilter>> StatusFilterOptions { get; }

    public ObservableCollection<CourseAttendanceSummary> CourseSummaries { get; }
    public ObservableCollection<AttendanceHistoryItem> AttendanceHistory { get; }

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

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (SetProperty(ref _isLoading, value))
            {
                NotifyStateProperties();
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
                SaveAttendanceCommand.NotifyCanExecuteChanged();
                ResetFormCommand.NotifyCanExecuteChanged();
                BeginEditHistoryCommand.NotifyCanExecuteChanged();
                RequestDeleteHistoryCommand.NotifyCanExecuteChanged();
                CancelDeleteCommand.NotifyCanExecuteChanged();
                ConfirmDeleteCommand.NotifyCanExecuteChanged();
            }
        }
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
            }
        }
    }

    public bool IsPresentSelected => SelectedStatusInput == AttendanceStatus.Present;
    public bool IsAbsentSelected => SelectedStatusInput == AttendanceStatus.Absent;
    public bool IsLateSelected => SelectedStatusInput == AttendanceStatus.Late;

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

    public string? FeedbackMessage { get => _feedbackMessage; private set => SetProperty(ref _feedbackMessage, value); }
    public SemanticTone FeedbackTone { get => _feedbackTone; private set => SetProperty(ref _feedbackTone, value); }

    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand SelectPresentCommand { get; }
    public IRelayCommand SelectAbsentCommand { get; }
    public IRelayCommand SelectLateCommand { get; }
    public IAsyncRelayCommand SaveAttendanceCommand { get; }
    public IRelayCommand ResetFormCommand { get; }
    public IRelayCommand<AttendanceHistoryItem> BeginEditHistoryCommand { get; }
    public IRelayCommand<AttendanceHistoryItem> RequestDeleteHistoryCommand { get; }
    public IRelayCommand CancelDeleteCommand { get; }
    public IAsyncRelayCommand ConfirmDeleteCommand { get; }
    public IRelayCommand ToggleHistorySortCommand { get; }
    public IRelayCommand ClearHistoryFiltersCommand { get; }
    public IRelayCommand DismissFeedbackCommand { get; }

    public async Task LoadAttendanceAsync(CancellationToken cancellationToken = default)
    {
        var loadCts = new CancellationTokenSource();
        var previous = Interlocked.Exchange(ref _loadCts, loadCts);
        previous?.Cancel();
        previous?.Dispose();

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(loadCts.Token, cancellationToken);
        IsLoading = true;
        try
        {
            await RefreshCoursesAndDataAsync(linkedCts.Token);
            await CheckExistingRecordForFormAsync(linkedCts.Token);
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
            Remarks: RemarksInput);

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
            ClassDateInput = item.ClassDate.ToDateTime(TimeOnly.MinValue);
            SelectedStatusInput = item.Status is AttendanceStatus.Present or AttendanceStatus.Absent or AttendanceStatus.Late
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
        var loadCts = Interlocked.Exchange(ref _loadCts, null);
        loadCts?.Cancel();
        loadCts?.Dispose();

        _historyQueryCts?.Cancel();
        _historyQueryCts?.Dispose();
        _historyQueryCts = null;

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
                        SelectedStatusInput = existing.Status is AttendanceStatus.Present or AttendanceStatus.Absent or AttendanceStatus.Late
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
        catch
        {
            // Keep current editable state cleanly without interrupting typing.
        }
    }

    private void TriggerExistingRecordLookup()
    {
        CancelPendingRecordLookup();
        _lookupCts = new CancellationTokenSource();
        _ = CheckExistingRecordForFormAsync(_lookupCts.Token);
    }

    private void CancelPendingRecordLookup()
    {
        _lookupCts?.Cancel();
        _lookupCts?.Dispose();
        _lookupCts = null;
    }

    private void TriggerHistoryReload()
    {
        _historyQueryCts?.Cancel();
        _historyQueryCts?.Dispose();
        _historyQueryCts = new CancellationTokenSource();
        PendingHistoryQueryTask = RunHistoryReloadSafeAsync(_historyQueryCts.Token);
    }

    private async Task RunHistoryReloadSafeAsync(CancellationToken cancellationToken)
    {
        try
        {
            await RefreshHistoryOnlyAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Superseded by newer filter input.
        }
        catch (DatabaseOperationException ex)
        {
            ShowError(ex.UserMessage);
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

    private async Task RefreshSummariesAndHistoryAsync(CancellationToken cancellationToken)
    {
        var (coursesSummary, overallSummary) = await _attendanceService.GetAttendanceSummariesAsync(cancellationToken);

        CourseSummaries.Clear();
        foreach (var summary in coursesSummary)
        {
            CourseSummaries.Add(summary);
        }

        OverallSummary = overallSummary;
        await RefreshHistoryOnlyAsync(cancellationToken);
    }

    private async Task RefreshHistoryOnlyAsync(CancellationToken cancellationToken)
    {
        int? courseFilter = SelectedHistoryCourseFilter.Value > 0 ? SelectedHistoryCourseFilter.Value : null;
        DateOnly? dateFilter = HistoryDateFilter.HasValue
            ? DateOnly.FromDateTime(HistoryDateFilter.Value)
            : null;

        var rows = await _attendanceService.GetAttendanceHistoryAsync(
            courseId: courseFilter,
            statusFilter: SelectedHistoryStatusFilter.Value,
            dateFilter: dateFilter,
            searchText: HistorySearchText,
            sortAscending: SortHistoryAscending,
            cancellationToken: cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        AttendanceHistory.Clear();
        foreach (var row in rows)
        {
            AttendanceHistory.Add(row);
        }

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