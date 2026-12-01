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
/// ViewModel managing Course Assignments CRUD, calculated Overdue detection, search,
/// status/priority/course filtering, sorting, detail inspection, and in-app deadline alerts.
/// </summary>
public sealed class AssignmentsViewModel : PageViewModelBase
{
    private readonly IAssignmentService _assignmentService;
    private readonly ICourseService _courseService;

    private CancellationTokenSource? _loadCts;
    private CancellationTokenSource? _queryCts;
    private DateTime? _simulatedNow;
    private int? _editingAssignmentId;
    private AssignmentListItem? _pendingDeleteItem;
    private AssignmentListItem? _selectedAssignmentDetail;

    private bool _isLoading;
    private bool _isSaving;
    private bool _isFormOpen;
    private bool _isDeleteConfirmVisible;

    private SelectionOption<int>? _selectedFormCourse;
    private string _titleInput = string.Empty;
    private string _descriptionInput = string.Empty;
    private DateTime? _dueDateInput = DateTime.Today.AddDays(3);
    private TaskPriority _selectedPriorityInput = TaskPriority.Medium;
    private AssignmentStatus _selectedStatusInput = AssignmentStatus.Pending;

    private string _searchText = string.Empty;
    private SelectionOption<int> _selectedCourseFilter;
    private SelectionOption<AssignmentFilterOption> _selectedStatusFilter;
    private SelectionOption<TaskPriority?> _selectedPriorityFilter;
    private SelectionOption<AssignmentSortOption> _selectedSortOption;

    private AssignmentSummaryMetrics _summary;

    private string? _courseError;
    private string? _titleError;
    private string? _descriptionError;
    private string? _dueDateError;
    private string? _priorityError;
    private string? _statusError;

    private string? _feedbackMessage;
    private SemanticTone _feedbackTone = SemanticTone.Success;

    public AssignmentsViewModel(
        IAssignmentService assignmentService,
        ICourseService courseService)
        : base(
            section: AppSection.Assignments,
            title: "Assignments",
            subtitle: "Coursework deadlines, priority levels, overdue tracking & submission workflow",
            description:
                "Create, organize, search, filter, and track course assignments backed by SQLite.")
    {
        ArgumentNullException.ThrowIfNull(assignmentService);
        ArgumentNullException.ThrowIfNull(courseService);

        _assignmentService = assignmentService;
        _courseService = courseService;

        CourseOptions = [];
        FilterCourseOptions = [new(0, "All Courses")];
        _selectedCourseFilter = FilterCourseOptions[0];

        StatusFilterOptions =
        [
            new(AssignmentFilterOption.All, "All Statuses"),
            new(AssignmentFilterOption.Pending, "Pending"),
            new(AssignmentFilterOption.InProgress, "In Progress"),
            new(AssignmentFilterOption.Submitted, "Submitted"),
            new(AssignmentFilterOption.Overdue, "Overdue")
        ];
        _selectedStatusFilter = StatusFilterOptions[0];

        PriorityFilterOptions =
        [
            new(null, "All Priorities"),
            new(TaskPriority.High, "High Priority"),
            new(TaskPriority.Medium, "Medium Priority"),
            new(TaskPriority.Low, "Low Priority")
        ];
        _selectedPriorityFilter = PriorityFilterOptions[0];

        SortOptions =
        [
            new(AssignmentSortOption.DueDate, "Sort: Due Date"),
            new(AssignmentSortOption.RecentlyAdded, "Sort: Recently Added"),
            new(AssignmentSortOption.Title, "Sort: Title (A–Z)"),
            new(AssignmentSortOption.Priority, "Sort: Priority"),
            new(AssignmentSortOption.Status, "Sort: Status")
        ];
        _selectedSortOption = SortOptions[0];

        FilteredAssignments = [];
        DeadlineAlerts = [];

        _summary = new AssignmentSummaryMetrics(
            TotalCount: 0,
            PendingCount: 0,
            InProgressCount: 0,
            SubmittedCount: 0,
            OverdueCount: 0,
            NearestDeadlineSummary: "No assignments scheduled",
            NearestAssignment: null);

        RefreshCommand = new AsyncRelayCommand(() => LoadAssignmentsAsync(_simulatedNow));
        BeginAddAssignmentCommand = new RelayCommand(BeginAddAssignment, () => !IsLoading && !IsSaving && HasCourses);
        BeginEditAssignmentCommand = new RelayCommand<AssignmentListItem>(BeginEditAssignment, item => item is not null && !IsSaving);
        ViewDetailsCommand = new RelayCommand<AssignmentListItem>(ToggleOrShowDetails, item => item is not null);
        CloseDetailsCommand = new RelayCommand(() => SelectedAssignmentDetail = null);
        QuickMarkSubmittedCommand = new AsyncRelayCommand<AssignmentListItem>(QuickMarkSubmittedAsync, item => item is not null && !item.IsSubmitted && !IsSaving);
        CancelFormCommand = new RelayCommand(CancelForm, () => !IsSaving);
        SaveAssignmentCommand = new AsyncRelayCommand(SaveAssignmentAsync, () => !IsSaving);
        RequestDeleteAssignmentCommand = new RelayCommand<AssignmentListItem>(RequestDeleteAssignment, item => item is not null && !IsSaving);
        CancelDeleteCommand = new RelayCommand(CancelDelete, () => !IsSaving);
        ConfirmDeleteCommand = new AsyncRelayCommand(ConfirmDeleteAsync, () => _pendingDeleteItem is not null && !IsSaving);
        SelectLowPriorityCommand = new RelayCommand(() => SelectedPriorityInput = TaskPriority.Low);
        SelectMediumPriorityCommand = new RelayCommand(() => SelectedPriorityInput = TaskPriority.Medium);
        SelectHighPriorityCommand = new RelayCommand(() => SelectedPriorityInput = TaskPriority.High);
        SelectPendingStatusCommand = new RelayCommand(() => SelectedStatusInput = AssignmentStatus.Pending);
        SelectInProgressStatusCommand = new RelayCommand(() => SelectedStatusInput = AssignmentStatus.InProgress);
        SelectSubmittedStatusCommand = new RelayCommand(() => SelectedStatusInput = AssignmentStatus.Submitted);
        ClearFiltersCommand = new RelayCommand(ClearFilters, () => HasActiveFilters);
        DismissFeedbackCommand = new RelayCommand(() => FeedbackMessage = null);

        InitializationTask = LoadAssignmentsAsync();
    }

    public Task InitializationTask { get; }
    public Task PendingQueryTask { get; private set; } = Task.CompletedTask;

    public ObservableCollection<SelectionOption<int>> CourseOptions { get; }
    public ObservableCollection<SelectionOption<int>> FilterCourseOptions { get; }
    public IReadOnlyList<SelectionOption<AssignmentFilterOption>> StatusFilterOptions { get; }
    public IReadOnlyList<SelectionOption<TaskPriority?>> PriorityFilterOptions { get; }
    public IReadOnlyList<SelectionOption<AssignmentSortOption>> SortOptions { get; }

    public ObservableCollection<AssignmentListItem> FilteredAssignments { get; }
    public ObservableCollection<DeadlineAlertItem> DeadlineAlerts { get; }

    public AssignmentSummaryMetrics Summary
    {
        get => _summary;
        private set
        {
            if (SetProperty(ref _summary, value))
            {
                OnPropertyChanged(nameof(TotalCountDisplay));
                OnPropertyChanged(nameof(PendingCountDisplay));
                OnPropertyChanged(nameof(InProgressCountDisplay));
                OnPropertyChanged(nameof(SubmittedCountDisplay));
                OnPropertyChanged(nameof(OverdueCountDisplay));
                OnPropertyChanged(nameof(OverdueSummaryTone));
                OnPropertyChanged(nameof(AssignmentCountBadgeText));
                OnPropertyChanged(nameof(NearestDeadlineSummary));
                NotifyStateProperties();
            }
        }
    }

    public AssignmentListItem? SelectedAssignmentDetail
    {
        get => _selectedAssignmentDetail;
        private set
        {
            if (SetProperty(ref _selectedAssignmentDetail, value))
            {
                OnPropertyChanged(nameof(IsDetailOpen));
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
                BeginAddAssignmentCommand.NotifyCanExecuteChanged();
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
                BeginAddAssignmentCommand.NotifyCanExecuteChanged();
                BeginEditAssignmentCommand.NotifyCanExecuteChanged();
                QuickMarkSubmittedCommand.NotifyCanExecuteChanged();
                CancelFormCommand.NotifyCanExecuteChanged();
                SaveAssignmentCommand.NotifyCanExecuteChanged();
                RequestDeleteAssignmentCommand.NotifyCanExecuteChanged();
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

    public bool IsEditMode => _editingAssignmentId.HasValue;
    public bool IsDetailOpen => SelectedAssignmentDetail is not null;

    public bool IsDeleteConfirmVisible
    {
        get => _isDeleteConfirmVisible;
        private set => SetProperty(ref _isDeleteConfirmVisible, value);
    }

    public bool HasCourses => CourseOptions.Count > 0;
    public bool ShowNoCoursesWarning => !IsLoading && !HasCourses;
    public bool ShowEmptyAssignmentsState => !IsLoading && HasCourses && Summary.TotalCount == 0 && !IsFormOpen;
    public bool ShowNoMatchingResultsState => !IsLoading && HasCourses && Summary.TotalCount > 0 && FilteredAssignments.Count == 0;
    public bool ShowAssignmentsList => !IsLoading && HasCourses && FilteredAssignments.Count > 0;
    public bool ShowDiscoveryBar => !IsLoading && HasCourses;

    public string TotalCountDisplay => Summary.TotalCount.ToString();
    public string PendingCountDisplay => Summary.PendingCount.ToString();
    public string InProgressCountDisplay => Summary.InProgressCount.ToString();
    public string SubmittedCountDisplay => Summary.SubmittedCount.ToString();
    public string OverdueCountDisplay => Summary.OverdueCount.ToString();
    public SemanticTone OverdueSummaryTone => Summary.OverdueCount > 0 ? SemanticTone.Danger : SemanticTone.Success;
    public string NearestDeadlineSummary => Summary.NearestDeadlineSummary;

    public string AssignmentCountBadgeText =>
        Summary.TotalCount == FilteredAssignments.Count
            ? $"{Summary.TotalCount} {(Summary.TotalCount == 1 ? "Assignment" : "Assignments")}"
            : $"Showing {FilteredAssignments.Count} of {Summary.TotalCount}";

    public string FormTitle => IsEditMode ? "Edit Assignment" : "Add New Assignment";
    public string FormModeBadge => IsEditMode ? "Edit Mode" : "Create Mode";
    public string SaveButtonLabel => IsSaving
        ? "Saving..."
        : IsEditMode ? "Save Changes" : "Create Assignment";

    public string DeleteConfirmMessage => _pendingDeleteItem is null
        ? string.Empty
        : $"Delete assignment \"{_pendingDeleteItem.Title}\" for \"{_pendingDeleteItem.CourseCode}\"?";

    public SelectionOption<int>? SelectedFormCourse
    {
        get => _selectedFormCourse;
        set
        {
            if (SetProperty(ref _selectedFormCourse, value))
            {
                CourseError = null;
            }
        }
    }

    public string TitleInput
    {
        get => _titleInput;
        set
        {
            if (SetProperty(ref _titleInput, value))
            {
                TitleError = null;
            }
        }
    }

    public string DescriptionInput
    {
        get => _descriptionInput;
        set
        {
            if (SetProperty(ref _descriptionInput, value))
            {
                DescriptionError = null;
            }
        }
    }

    public DateTime? DueDateInput
    {
        get => _dueDateInput;
        set
        {
            if (SetProperty(ref _dueDateInput, value))
            {
                DueDateError = null;
            }
        }
    }

    public TaskPriority SelectedPriorityInput
    {
        get => _selectedPriorityInput;
        set
        {
            if (SetProperty(ref _selectedPriorityInput, value))
            {
                PriorityError = null;
                OnPropertyChanged(nameof(IsLowPrioritySelected));
                OnPropertyChanged(nameof(IsMediumPrioritySelected));
                OnPropertyChanged(nameof(IsHighPrioritySelected));
            }
        }
    }

    public bool IsLowPrioritySelected => SelectedPriorityInput == TaskPriority.Low;
    public bool IsMediumPrioritySelected => SelectedPriorityInput == TaskPriority.Medium;
    public bool IsHighPrioritySelected => SelectedPriorityInput == TaskPriority.High;

    public AssignmentStatus SelectedStatusInput
    {
        get => _selectedStatusInput;
        set
        {
            if (SetProperty(ref _selectedStatusInput, value))
            {
                StatusError = null;
                OnPropertyChanged(nameof(IsPendingStatusSelected));
                OnPropertyChanged(nameof(IsInProgressStatusSelected));
                OnPropertyChanged(nameof(IsSubmittedStatusSelected));
            }
        }
    }

    public bool IsPendingStatusSelected => SelectedStatusInput == AssignmentStatus.Pending;
    public bool IsInProgressStatusSelected => SelectedStatusInput == AssignmentStatus.InProgress;
    public bool IsSubmittedStatusSelected => SelectedStatusInput == AssignmentStatus.Submitted;

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value ?? string.Empty))
            {
                OnPropertyChanged(nameof(HasActiveFilters));
                ClearFiltersCommand.NotifyCanExecuteChanged();
                TriggerQueryReload();
            }
        }
    }

    public SelectionOption<int> SelectedCourseFilter
    {
        get => _selectedCourseFilter;
        set
        {
            if (value is not null && SetProperty(ref _selectedCourseFilter, value))
            {
                OnPropertyChanged(nameof(HasActiveFilters));
                ClearFiltersCommand.NotifyCanExecuteChanged();
                TriggerQueryReload();
            }
        }
    }

    public SelectionOption<AssignmentFilterOption> SelectedStatusFilter
    {
        get => _selectedStatusFilter;
        set
        {
            if (value is not null && SetProperty(ref _selectedStatusFilter, value))
            {
                OnPropertyChanged(nameof(HasActiveFilters));
                ClearFiltersCommand.NotifyCanExecuteChanged();
                TriggerQueryReload();
            }
        }
    }

    public SelectionOption<TaskPriority?> SelectedPriorityFilter
    {
        get => _selectedPriorityFilter;
        set
        {
            if (value is not null && SetProperty(ref _selectedPriorityFilter, value))
            {
                OnPropertyChanged(nameof(HasActiveFilters));
                ClearFiltersCommand.NotifyCanExecuteChanged();
                TriggerQueryReload();
            }
        }
    }

    public SelectionOption<AssignmentSortOption> SelectedSortOption
    {
        get => _selectedSortOption;
        set
        {
            if (value is not null && SetProperty(ref _selectedSortOption, value))
            {
                TriggerQueryReload();
            }
        }
    }

    public bool HasActiveFilters =>
        !string.IsNullOrWhiteSpace(SearchText) ||
        SelectedCourseFilter.Value > 0 ||
        SelectedStatusFilter.Value != AssignmentFilterOption.All ||
        SelectedPriorityFilter.Value.HasValue;

    public string? CourseError { get => _courseError; private set => SetProperty(ref _courseError, value); }
    public string? TitleError { get => _titleError; private set => SetProperty(ref _titleError, value); }
    public string? DescriptionError { get => _descriptionError; private set => SetProperty(ref _descriptionError, value); }
    public string? DueDateError { get => _dueDateError; private set => SetProperty(ref _dueDateError, value); }
    public string? PriorityError { get => _priorityError; private set => SetProperty(ref _priorityError, value); }
    public string? StatusError { get => _statusError; private set => SetProperty(ref _statusError, value); }

    public string? FeedbackMessage { get => _feedbackMessage; private set => SetProperty(ref _feedbackMessage, value); }
    public SemanticTone FeedbackTone { get => _feedbackTone; private set => SetProperty(ref _feedbackTone, value); }

    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand BeginAddAssignmentCommand { get; }
    public IRelayCommand<AssignmentListItem> BeginEditAssignmentCommand { get; }
    public IRelayCommand<AssignmentListItem> ViewDetailsCommand { get; }
    public IRelayCommand CloseDetailsCommand { get; }
    public IAsyncRelayCommand<AssignmentListItem> QuickMarkSubmittedCommand { get; }
    public IRelayCommand CancelFormCommand { get; }
    public IAsyncRelayCommand SaveAssignmentCommand { get; }
    public IRelayCommand<AssignmentListItem> RequestDeleteAssignmentCommand { get; }
    public IRelayCommand CancelDeleteCommand { get; }
    public IAsyncRelayCommand ConfirmDeleteCommand { get; }
    public IRelayCommand SelectLowPriorityCommand { get; }
    public IRelayCommand SelectMediumPriorityCommand { get; }
    public IRelayCommand SelectHighPriorityCommand { get; }
    public IRelayCommand SelectPendingStatusCommand { get; }
    public IRelayCommand SelectInProgressStatusCommand { get; }
    public IRelayCommand SelectSubmittedStatusCommand { get; }
    public IRelayCommand ClearFiltersCommand { get; }
    public IRelayCommand DismissFeedbackCommand { get; }

    public async Task LoadAssignmentsAsync(DateTime? nowOverride = null, CancellationToken cancellationToken = default)
    {
        var loadCts = new CancellationTokenSource();
        var previous = Interlocked.Exchange(ref _loadCts, loadCts);
        previous?.Cancel();
        previous?.Dispose();

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(loadCts.Token, cancellationToken);
        _simulatedNow = nowOverride;
        IsLoading = true;
        try
        {
            await RefreshCoursesAndDataAsync(linkedCts.Token);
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

    public void BeginAddAssignment()
    {
        if (!HasCourses)
        {
            ShowError("Please add at least one course on the Courses page before creating assignments.");
            return;
        }

        ClearValidationErrors();
        FeedbackMessage = null;
        _editingAssignmentId = null;
        SelectedFormCourse = CourseOptions.FirstOrDefault();
        TitleInput = string.Empty;
        DescriptionInput = string.Empty;
        DueDateInput = (_simulatedNow ?? DateTime.Today).AddDays(3);
        SelectedPriorityInput = TaskPriority.Medium;
        SelectedStatusInput = AssignmentStatus.Pending;
        NotifyFormModeProperties();
        IsFormOpen = true;
    }

    public void BeginEditAssignment(AssignmentListItem? item)
    {
        if (item is null)
        {
            return;
        }

        ClearValidationErrors();
        FeedbackMessage = null;
        _editingAssignmentId = item.Id;
        SelectedFormCourse = CourseOptions.FirstOrDefault(c => c.Value == item.CourseId) ?? CourseOptions.FirstOrDefault();
        TitleInput = item.Title;
        DescriptionInput = item.Description;
        DueDateInput = item.DueDate.ToDateTime(TimeOnly.MinValue);
        SelectedPriorityInput = item.Priority;
        SelectedStatusInput = item.StoredStatus is AssignmentStatus.Pending or AssignmentStatus.InProgress or AssignmentStatus.Submitted
            ? item.StoredStatus
            : item.IsSubmitted ? AssignmentStatus.Submitted : AssignmentStatus.Pending;
        NotifyFormModeProperties();
        IsFormOpen = true;
    }

    public void ToggleOrShowDetails(AssignmentListItem? item)
    {
        if (item is null)
        {
            return;
        }

        SelectedAssignmentDetail = SelectedAssignmentDetail?.Id == item.Id ? null : item;
    }

    public void CancelForm()
    {
        ClearValidationErrors();
        _editingAssignmentId = null;
        NotifyFormModeProperties();
        IsFormOpen = false;
    }

    public async Task<bool> SaveAssignmentAsync(CancellationToken cancellationToken = default)
    {
        if (IsSaving)
        {
            return false;
        }

        ClearValidationErrors();

        if (!DueDateInput.HasValue)
        {
            DueDateError = "Select a due date for this assignment.";
            ShowError("Please select a valid due date before saving.");
            return false;
        }

        var input = new AssignmentInput(
            CourseId: SelectedFormCourse?.Value ?? 0,
            Title: TitleInput,
            Description: DescriptionInput,
            DueDate: DateOnly.FromDateTime(DueDateInput.Value),
            Priority: SelectedPriorityInput,
            Status: SelectedStatusInput);

        var errors = AcademicValidators.ValidateAssignment(input);
        if (errors.Count > 0)
        {
            ApplyFieldErrors(errors);
            ShowError("Please fix the highlighted assignment fields before saving.");
            return false;
        }

        IsSaving = true;
        try
        {
            var editedId = _editingAssignmentId;
            if (_editingAssignmentId is { } editId)
            {
                var updated = await _assignmentService.UpdateAssignmentAsync(editId, input, cancellationToken);
                ShowSuccess($"Updated assignment \"{updated.Title}\".");
            }
            else
            {
                var created = await _assignmentService.CreateAssignmentAsync(input, cancellationToken);
                ShowSuccess($"Created assignment \"{created.Title}\".");
            }

            _editingAssignmentId = null;
            NotifyFormModeProperties();
            IsFormOpen = false;
            await RefreshSummariesAndListAsync(cancellationToken);

            if (editedId.HasValue && SelectedAssignmentDetail?.Id == editedId.Value)
            {
                SelectedAssignmentDetail = await _assignmentService.GetAssignmentByIdAsync(
                    editedId.Value,
                    _simulatedNow,
                    cancellationToken);
            }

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

    public async Task QuickMarkSubmittedAsync(AssignmentListItem? item, CancellationToken cancellationToken = default)
    {
        if (item is null || item.IsSubmitted || IsSaving)
        {
            return;
        }

        IsSaving = true;
        try
        {
            await _assignmentService.UpdateAssignmentStatusAsync(item.Id, AssignmentStatus.Submitted, cancellationToken);
            await RefreshSummariesAndListAsync(cancellationToken);
            if (SelectedAssignmentDetail?.Id == item.Id)
            {
                SelectedAssignmentDetail =
                    await _assignmentService.GetAssignmentByIdAsync(item.Id, _simulatedNow, cancellationToken)
                    ?? FilteredAssignments.FirstOrDefault(a => a.Id == item.Id);
            }

            ShowSuccess($"Marked \"{item.Title}\" as Submitted.");
        }
        catch (InputValidationException ex)
        {
            ShowError(ex.UserMessage);
        }
        catch (DatabaseOperationException ex)
        {
            ShowError(ex.UserMessage);
        }
        finally
        {
            IsSaving = false;
        }
    }

    public override void OnNavigatedFrom()
    {
        var loadCts = Interlocked.Exchange(ref _loadCts, null);
        loadCts?.Cancel();
        loadCts?.Dispose();

        _queryCts?.Cancel();
        _queryCts?.Dispose();
        _queryCts = null;
    }

    public void RequestDeleteAssignment(AssignmentListItem? item)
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
            var deleted = await _assignmentService.DeleteAssignmentAsync(target.Id, cancellationToken);

            if (SelectedAssignmentDetail?.Id == target.Id)
            {
                SelectedAssignmentDetail = null;
            }

            if (_editingAssignmentId == target.Id)
            {
                _editingAssignmentId = null;
                NotifyFormModeProperties();
                IsFormOpen = false;
            }

            _pendingDeleteItem = null;
            IsDeleteConfirmVisible = false;
            await RefreshSummariesAndListAsync(cancellationToken);

            if (deleted)
            {
                ShowSuccess($"Deleted assignment \"{target.Title}\". Parent course \"{target.CourseCode}\" remains intact.");
                return true;
            }

            ShowError($"Assignment \"{target.Title}\" was no longer found in SQLite. List refreshed.");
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

    public void ClearFilters()
    {
        _searchText = string.Empty;
        _selectedCourseFilter = FilterCourseOptions[0];
        _selectedStatusFilter = StatusFilterOptions[0];
        _selectedPriorityFilter = PriorityFilterOptions[0];

        OnPropertyChanged(nameof(SearchText));
        OnPropertyChanged(nameof(SelectedCourseFilter));
        OnPropertyChanged(nameof(SelectedStatusFilter));
        OnPropertyChanged(nameof(SelectedPriorityFilter));
        OnPropertyChanged(nameof(HasActiveFilters));
        ClearFiltersCommand.NotifyCanExecuteChanged();

        TriggerQueryReload();
    }

    private void TriggerQueryReload()
    {
        _queryCts?.Cancel();
        _queryCts?.Dispose();
        _queryCts = new CancellationTokenSource();
        PendingQueryTask = RunFilterQuerySafeAsync(_queryCts.Token);
    }

    private async Task RunFilterQuerySafeAsync(CancellationToken cancellationToken)
    {
        try
        {
            await RefreshFilteredListOnlyAsync(cancellationToken);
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
        var currentCourseFilterId = SelectedCourseFilter.Value;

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

        _selectedCourseFilter = FilterCourseOptions.FirstOrDefault(f => f.Value == currentCourseFilterId)
            ?? FilterCourseOptions[0];
        OnPropertyChanged(nameof(SelectedCourseFilter));

        await RefreshSummariesAndListAsync(cancellationToken);
        BeginAddAssignmentCommand.NotifyCanExecuteChanged();
        NotifyStateProperties();
    }

    private async Task RefreshSummariesAndListAsync(CancellationToken cancellationToken)
    {
        var (summary, allItems) = await _assignmentService.GetAssignmentOverviewAsync(_simulatedNow, cancellationToken);
        Summary = summary;

        var alerts = AcademicDeadlinesCalculator.BuildInAppReminders(allItems, [], maxCount: 4);
        DeadlineAlerts.Clear();
        foreach (var alert in alerts)
        {
            DeadlineAlerts.Add(alert);
        }

        await RefreshFilteredListOnlyAsync(cancellationToken);
    }

    private async Task RefreshFilteredListOnlyAsync(CancellationToken cancellationToken)
    {
        int? courseFilter = SelectedCourseFilter.Value > 0 ? SelectedCourseFilter.Value : null;
        var items = await _assignmentService.GetAssignmentsAsync(
            searchText: SearchText,
            statusFilter: SelectedStatusFilter.Value,
            priorityFilter: SelectedPriorityFilter.Value,
            courseId: courseFilter,
            sortBy: SelectedSortOption.Value,
            currentDateTime: _simulatedNow,
            cancellationToken: cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        FilteredAssignments.Clear();
        foreach (var item in items)
        {
            FilteredAssignments.Add(item);
        }

        OnPropertyChanged(nameof(AssignmentCountBadgeText));
        NotifyStateProperties();
    }

    private void NotifyStateProperties()
    {
        OnPropertyChanged(nameof(HasCourses));
        OnPropertyChanged(nameof(ShowNoCoursesWarning));
        OnPropertyChanged(nameof(ShowEmptyAssignmentsState));
        OnPropertyChanged(nameof(ShowNoMatchingResultsState));
        OnPropertyChanged(nameof(ShowAssignmentsList));
        OnPropertyChanged(nameof(ShowDiscoveryBar));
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
        CourseError = errors.GetValueOrDefault(nameof(Assignment.CourseId));
        TitleError = errors.GetValueOrDefault(nameof(Assignment.Title));
        DescriptionError = errors.GetValueOrDefault(nameof(Assignment.Description));
        DueDateError = errors.GetValueOrDefault(nameof(Assignment.DueDate));
        PriorityError = errors.GetValueOrDefault(nameof(Assignment.Priority));
        StatusError = errors.GetValueOrDefault(nameof(Assignment.Status));
    }

    private void ClearValidationErrors()
    {
        CourseError = null;
        TitleError = null;
        DescriptionError = null;
        DueDateError = null;
        PriorityError = null;
        StatusError = null;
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
