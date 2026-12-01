using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Models;
using CampusMate.Services;
using CommunityToolkit.Mvvm.Input;

namespace CampusMate.ViewModels;

/// <summary>
/// ViewModel managing StudyTask CRUD, completion toggle/reopen, Monday-start Weekly Study Planner,
/// Daily date sections, zero-safe completion progress math, and search/filter/sort backed by SQLite.
/// </summary>
public sealed class StudyPlannerViewModel : PageViewModelBase
{
    private readonly IStudyPlannerService _plannerService;

    private CancellationTokenSource? _loadCts;
    private CancellationTokenSource? _queryCts;
    private DateTime? _simulatedNow;
    private DateOnly _currentWeekStartMonday;
    private DateOnly _selectedDayDate;
    private int? _editingTaskId;
    private StudyTaskListItem? _pendingDeleteItem;
    private IReadOnlyList<StudyTaskListItem> _allLoadedTasks = [];

    private bool _isLoading;
    private bool _isSaving;
    private bool _isFormOpen;
    private bool _isDeleteConfirmVisible;

    private string _titleInput = string.Empty;
    private string _descriptionInput = string.Empty;
    private DateTime? _dueDateInput = DateTime.Today;
    private TaskPriority _selectedPriorityInput = TaskPriority.Medium;
    private bool _editingIsCompleted;

    private string _searchText = string.Empty;
    private SelectionOption<StudyTaskFilterOption> _selectedStatusFilter;
    private SelectionOption<TaskPriority?> _selectedPriorityFilter;
    private SelectionOption<StudyTaskSortOption> _selectedSortOption;

    private StudyPlannerSummaryMetrics _summary;

    private string? _titleError;
    private string? _descriptionError;
    private string? _dueDateError;
    private string? _priorityError;

    private string? _feedbackMessage;
    private SemanticTone _feedbackTone = SemanticTone.Success;

    public StudyPlannerViewModel(IStudyPlannerService plannerService)
        : base(
            section: AppSection.StudyPlanner,
            title: "Study Planner",
            subtitle: "Daily study goals, Monday–Sunday weekly board, completion progress & priorities",
            description:
                "Organize daily study targets, navigate across weeks cleanly, and track honest completion rates.")
    {
        ArgumentNullException.ThrowIfNull(plannerService);
        _plannerService = plannerService;

        var today = AcademicDeadlinesCalculator.NormalizeToLocalDate(DateTime.Now);
        _currentWeekStartMonday = ProductivityCalculator.GetMondayOfWeek(today);
        _selectedDayDate = today;

        StatusFilterOptions =
        [
            new(StudyTaskFilterOption.All, "All Tasks"),
            new(StudyTaskFilterOption.Pending, "Pending & Overdue"),
            new(StudyTaskFilterOption.Completed, "Completed Only"),
            new(StudyTaskFilterOption.Overdue, "Overdue Only")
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
            new(StudyTaskSortOption.DueDate, "Sort: Due Date"),
            new(StudyTaskSortOption.Priority, "Sort: Priority"),
            new(StudyTaskSortOption.RecentlyUpdated, "Sort: Recently Updated"),
            new(StudyTaskSortOption.RecentlyCreated, "Sort: Recently Created"),
            new(StudyTaskSortOption.Title, "Sort: Title (A–Z)")
        ];
        _selectedSortOption = SortOptions[0];

        WeeklyDays = [];
        SelectedDayTasks = [];
        TodayTasks = [];
        OverdueAndUpcomingTasks = [];
        FilteredTasks = [];

        _summary = new StudyPlannerSummaryMetrics(
            0, 0, 0, 0, 0, null, "N/A", 0, 0, 0, "N/A", SemanticTone.Neutral);

        RefreshCommand = new AsyncRelayCommand(() => LoadPlannerAsync(_simulatedNow));
        BeginAddTaskCommand = new RelayCommand(BeginAddTask, () => !IsLoading && !IsSaving);
        BeginEditTaskCommand = new RelayCommand<StudyTaskListItem>(BeginEditTask, item => item is not null && !IsSaving);
        CancelFormCommand = new RelayCommand(CancelForm, () => !IsSaving);
        SaveTaskCommand = new AsyncRelayCommand(SaveTaskAsync, () => !IsSaving);
        ClearFormDateCommand = new RelayCommand(() => DueDateInput = null);
        SelectLowPriorityCommand = new RelayCommand(() => SelectedPriorityInput = TaskPriority.Low);
        SelectMediumPriorityCommand = new RelayCommand(() => SelectedPriorityInput = TaskPriority.Medium);
        SelectHighPriorityCommand = new RelayCommand(() => SelectedPriorityInput = TaskPriority.High);
        ToggleCompletionCommand = new AsyncRelayCommand<StudyTaskListItem>(ToggleCompletionAsync, item => item is not null && !IsSaving);
        RequestDeleteTaskCommand = new RelayCommand<StudyTaskListItem>(RequestDeleteTask, item => item is not null && !IsSaving);
        CancelDeleteCommand = new RelayCommand(CancelDelete, () => !IsSaving);
        ConfirmDeleteCommand = new AsyncRelayCommand(ConfirmDeleteAsync, () => _pendingDeleteItem is not null && !IsSaving);
        PreviousWeekCommand = new RelayCommand(MoveToPreviousWeek);
        NextWeekCommand = new RelayCommand(MoveToNextWeek);
        CurrentWeekCommand = new RelayCommand(JumpToCurrentWeek);
        SelectPlannerDayCommand = new RelayCommand<StudyPlannerDayColumn>(SelectPlannerDay);
        ClearFiltersCommand = new RelayCommand(ClearFilters, () => HasActiveFilters);
        DismissFeedbackCommand = new RelayCommand(() => FeedbackMessage = null);

        InitializationTask = LoadPlannerAsync();
    }

    public Task InitializationTask { get; }
    public Task PendingQueryTask { get; private set; } = Task.CompletedTask;

    public IReadOnlyList<SelectionOption<StudyTaskFilterOption>> StatusFilterOptions { get; }
    public IReadOnlyList<SelectionOption<TaskPriority?>> PriorityFilterOptions { get; }
    public IReadOnlyList<SelectionOption<StudyTaskSortOption>> SortOptions { get; }

    public ObservableCollection<StudyPlannerDayColumn> WeeklyDays { get; }
    public ObservableCollection<StudyTaskListItem> SelectedDayTasks { get; }
    public ObservableCollection<StudyTaskListItem> TodayTasks { get; }
    public ObservableCollection<StudyTaskListItem> OverdueAndUpcomingTasks { get; }
    public ObservableCollection<StudyTaskListItem> FilteredTasks { get; }

    public StudyPlannerSummaryMetrics Summary
    {
        get => _summary;
        private set
        {
            if (SetProperty(ref _summary, value))
            {
                OnPropertyChanged(nameof(TotalCountDisplay));
                OnPropertyChanged(nameof(PendingCountDisplay));
                OnPropertyChanged(nameof(CompletedCountDisplay));
                OnPropertyChanged(nameof(OverdueCountDisplay));
                OnPropertyChanged(nameof(CompletionPercentageDisplay));
                OnPropertyChanged(nameof(CompletionProgressValue));
                OnPropertyChanged(nameof(CompletionTone));
                OnPropertyChanged(nameof(WeeklyProgressSummary));
                OnPropertyChanged(nameof(TaskCountBadgeText));
                OnPropertyChanged(nameof(OverdueTone));
                NotifyStateProperties();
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
                BeginAddTaskCommand.NotifyCanExecuteChanged();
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
                BeginAddTaskCommand.NotifyCanExecuteChanged();
                BeginEditTaskCommand.NotifyCanExecuteChanged();
                CancelFormCommand.NotifyCanExecuteChanged();
                SaveTaskCommand.NotifyCanExecuteChanged();
                ToggleCompletionCommand.NotifyCanExecuteChanged();
                RequestDeleteTaskCommand.NotifyCanExecuteChanged();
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

    public bool IsEditMode => _editingTaskId.HasValue;

    public bool IsDeleteConfirmVisible
    {
        get => _isDeleteConfirmVisible;
        private set => SetProperty(ref _isDeleteConfirmVisible, value);
    }

    public DateOnly CurrentWeekStartMonday => _currentWeekStartMonday;
    public DateOnly SelectedDayDate => _selectedDayDate;

    public string WeekRangeDisplay
    {
        get
        {
            var end = _currentWeekStartMonday.AddDays(6);
            return $"{_currentWeekStartMonday.ToString("MMM d", CultureInfo.InvariantCulture)} – {end.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)} (Mon–Sun)";
        }
    }

    public string SelectedDayLabel => _selectedDayDate.ToString("dddd, MMM d, yyyy", CultureInfo.InvariantCulture);

    public bool ShowEmptyPlannerState => !IsLoading && Summary.TotalCount == 0 && !IsFormOpen;
    public bool ShowNoMatchingResultsState => !IsLoading && Summary.TotalCount > 0 && FilteredTasks.Count == 0;
    public bool ShowTasksList => !IsLoading && FilteredTasks.Count > 0;
    public bool ShowWorkspaceSections => !IsLoading;
    public bool HasSelectedDayTasks => SelectedDayTasks.Count > 0;
    public bool HasNoSelectedDayTasks => !HasSelectedDayTasks;
    public bool HasTodayTasks => TodayTasks.Count > 0;
    public bool HasNoTodayTasks => !HasTodayTasks;
    public bool HasOverdueOrUpcomingTasks => OverdueAndUpcomingTasks.Count > 0;
    public bool HasNoOverdueOrUpcomingTasks => !HasOverdueOrUpcomingTasks;

    public string TotalCountDisplay => Summary.TotalCount.ToString();
    public string PendingCountDisplay => Summary.PendingCount.ToString();
    public string CompletedCountDisplay => Summary.CompletedCount.ToString();
    public string OverdueCountDisplay => Summary.OverdueCount.ToString();
    public string CompletionPercentageDisplay => Summary.CompletionPercentageDisplay;
    public double CompletionProgressValue => Summary.CompletionProgressValue;
    public SemanticTone CompletionTone => Summary.CompletionTone;
    public SemanticTone OverdueTone => Summary.OverdueCount > 0 ? SemanticTone.Danger : SemanticTone.Success;

    public string WeeklyProgressSummary => Summary.WeeklyTotalCount == 0
        ? "No tasks due in this Mon–Sun week"
        : $"This week: {Summary.WeeklyCompletedCount} of {Summary.WeeklyTotalCount} completed ({Summary.WeeklyPercentageDisplay})";

    public string TaskCountBadgeText =>
        Summary.TotalCount == FilteredTasks.Count
            ? $"{Summary.TotalCount} {(Summary.TotalCount == 1 ? "Task" : "Tasks")}"
            : $"Showing {FilteredTasks.Count} of {Summary.TotalCount}";

    public string FormTitle => IsEditMode ? "Edit Study Task" : "Add Study Task";
    public string FormModeBadge => IsEditMode ? "Edit Mode" : "New Task";
    public string SaveButtonLabel => IsSaving
        ? "Saving..."
        : IsEditMode ? "Save Changes" : "Save Study Task";

    public string DeleteConfirmMessage => _pendingDeleteItem is null
        ? string.Empty
        : $"Delete study task \"{_pendingDeleteItem.Title}\"?";

    public string TitleInput
    {
        get => _titleInput;
        set
        {
            if (SetProperty(ref _titleInput, value ?? string.Empty))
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
            if (SetProperty(ref _descriptionInput, value ?? string.Empty))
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

    public SelectionOption<StudyTaskFilterOption> SelectedStatusFilter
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

    public SelectionOption<StudyTaskSortOption> SelectedSortOption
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
        SelectedStatusFilter.Value != StudyTaskFilterOption.All ||
        SelectedPriorityFilter.Value.HasValue;

    public string? TitleError { get => _titleError; private set => SetProperty(ref _titleError, value); }
    public string? DescriptionError { get => _descriptionError; private set => SetProperty(ref _descriptionError, value); }
    public string? DueDateError { get => _dueDateError; private set => SetProperty(ref _dueDateError, value); }
    public string? PriorityError { get => _priorityError; private set => SetProperty(ref _priorityError, value); }

    public string? FeedbackMessage { get => _feedbackMessage; private set => SetProperty(ref _feedbackMessage, value); }
    public SemanticTone FeedbackTone { get => _feedbackTone; private set => SetProperty(ref _feedbackTone, value); }

    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand BeginAddTaskCommand { get; }
    public IRelayCommand<StudyTaskListItem> BeginEditTaskCommand { get; }
    public IRelayCommand CancelFormCommand { get; }
    public IAsyncRelayCommand SaveTaskCommand { get; }
    public IRelayCommand ClearFormDateCommand { get; }
    public IRelayCommand SelectLowPriorityCommand { get; }
    public IRelayCommand SelectMediumPriorityCommand { get; }
    public IRelayCommand SelectHighPriorityCommand { get; }
    public IAsyncRelayCommand<StudyTaskListItem> ToggleCompletionCommand { get; }
    public IRelayCommand<StudyTaskListItem> RequestDeleteTaskCommand { get; }
    public IRelayCommand CancelDeleteCommand { get; }
    public IAsyncRelayCommand ConfirmDeleteCommand { get; }
    public IRelayCommand PreviousWeekCommand { get; }
    public IRelayCommand NextWeekCommand { get; }
    public IRelayCommand CurrentWeekCommand { get; }
    public IRelayCommand<StudyPlannerDayColumn> SelectPlannerDayCommand { get; }
    public IRelayCommand ClearFiltersCommand { get; }
    public IRelayCommand DismissFeedbackCommand { get; }

    public async Task LoadPlannerAsync(DateTime? nowOverride = null, CancellationToken cancellationToken = default)
    {
        _simulatedNow = nowOverride;
        if (nowOverride.HasValue)
        {
            var simToday = AcademicDeadlinesCalculator.NormalizeToLocalDate(nowOverride.Value);
            _currentWeekStartMonday = ProductivityCalculator.GetMondayOfWeek(simToday);
            _selectedDayDate = simToday;
            OnPropertyChanged(nameof(WeekRangeDisplay));
            OnPropertyChanged(nameof(SelectedDayLabel));
        }

        var loadCts = new CancellationTokenSource();
        var previous = Interlocked.Exchange(ref _loadCts, loadCts);
        previous?.Cancel();
        previous?.Dispose();

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(loadCts.Token, cancellationToken);
        IsLoading = true;
        try
        {
            await RefreshAllPlannerDataAsync(linkedCts.Token);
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

    public void BeginAddTask()
    {
        ClearValidationErrors();
        FeedbackMessage = null;
        _editingTaskId = null;
        _editingIsCompleted = false;
        TitleInput = string.Empty;
        DescriptionInput = string.Empty;
        DueDateInput = _selectedDayDate.ToDateTime(TimeOnly.MinValue);
        SelectedPriorityInput = TaskPriority.Medium;
        NotifyFormModeProperties();
        IsFormOpen = true;
    }

    public void BeginEditTask(StudyTaskListItem? item)
    {
        if (item is null)
        {
            return;
        }

        ClearValidationErrors();
        FeedbackMessage = null;
        _editingTaskId = item.Id;
        _editingIsCompleted = item.IsCompleted;
        TitleInput = item.Title;
        DescriptionInput = item.Description;
        DueDateInput = item.DueDate?.ToDateTime(TimeOnly.MinValue);
        SelectedPriorityInput = item.Priority;
        NotifyFormModeProperties();
        IsFormOpen = true;
    }

    public void CancelForm()
    {
        ClearValidationErrors();
        _editingTaskId = null;
        _editingIsCompleted = false;
        NotifyFormModeProperties();
        IsFormOpen = false;
    }

    public async Task<bool> SaveTaskAsync(CancellationToken cancellationToken = default)
    {
        if (IsSaving)
        {
            return false;
        }

        ClearValidationErrors();

        DateOnly? dueDateOnly = DueDateInput.HasValue
            ? DateOnly.FromDateTime(DueDateInput.Value)
            : null;

        var input = new StudyTaskInput(
            Title: TitleInput,
            Description: DescriptionInput,
            DueDate: dueDateOnly,
            Priority: SelectedPriorityInput,
            IsCompleted: _editingTaskId.HasValue && _editingIsCompleted);

        var errors = AcademicValidators.ValidateStudyTask(input);
        if (errors.Count > 0)
        {
            ApplyFieldErrors(errors);
            ShowError("Please review the highlighted study task fields before saving.");
            return false;
        }

        IsSaving = true;
        try
        {
            if (_editingTaskId is { } editId)
            {
                var updated = await _plannerService.UpdateTaskAsync(editId, input, cancellationToken);
                ShowSuccess($"Updated study task \"{updated.Title}\".");
            }
            else
            {
                var created = await _plannerService.CreateTaskAsync(input, cancellationToken);
                ShowSuccess($"Added study task \"{created.Title}\".");
            }

            _editingTaskId = null;
            _editingIsCompleted = false;
            NotifyFormModeProperties();
            IsFormOpen = false;
            await RefreshAllPlannerDataAsync(cancellationToken);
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

    public async Task ToggleCompletionAsync(StudyTaskListItem? item, CancellationToken cancellationToken = default)
    {
        if (item is null || IsSaving)
        {
            return;
        }

        IsSaving = true;
        try
        {
            var nextCompleted = !item.IsCompleted;
            await _plannerService.SetTaskCompletionAsync(item.Id, nextCompleted, cancellationToken);
            await RefreshAllPlannerDataAsync(cancellationToken);
            ShowSuccess(nextCompleted
                ? $"Completed study task \"{item.Title}\"."
                : $"Reopened study task \"{item.Title}\".");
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

    public void RequestDeleteTask(StudyTaskListItem? item)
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
            var deleted = await _plannerService.DeleteTaskAsync(target.Id, cancellationToken);

            if (_editingTaskId == target.Id)
            {
                _editingTaskId = null;
                _editingIsCompleted = false;
                NotifyFormModeProperties();
                IsFormOpen = false;
            }

            _pendingDeleteItem = null;
            IsDeleteConfirmVisible = false;
            await RefreshAllPlannerDataAsync(cancellationToken);

            if (deleted)
            {
                ShowSuccess($"Deleted study task \"{target.Title}\".");
                return true;
            }

            ShowError($"Study task \"{target.Title}\" was no longer found in SQLite. Planner refreshed.");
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

    public void MoveToPreviousWeek()
    {
        _currentWeekStartMonday = _currentWeekStartMonday.AddDays(-7);
        _selectedDayDate = _currentWeekStartMonday;
        RebuildWeeklyBoardAndSummary();
    }

    public void MoveToNextWeek()
    {
        _currentWeekStartMonday = _currentWeekStartMonday.AddDays(7);
        _selectedDayDate = _currentWeekStartMonday;
        RebuildWeeklyBoardAndSummary();
    }

    public void JumpToCurrentWeek()
    {
        var todayLocal = AcademicDeadlinesCalculator.NormalizeToLocalDate(_simulatedNow ?? DateTime.Now);
        _currentWeekStartMonday = ProductivityCalculator.GetMondayOfWeek(todayLocal);
        _selectedDayDate = todayLocal;
        RebuildWeeklyBoardAndSummary();
    }

    public void SelectPlannerDay(StudyPlannerDayColumn? dayColumn)
    {
        if (dayColumn is null)
        {
            return;
        }

        _selectedDayDate = dayColumn.Date;
        RebuildWeeklyBoardAndSummary();
    }

    /// <summary>
    /// Steps the selected calendar day by <paramref name="offsetDays"/> (e.g., Left/Right arrows),
    /// automatically advancing or rewinding the displayed Monday–Sunday week when crossing boundaries.
    /// </summary>
    public void StepSelectedDay(int offsetDays)
    {
        var target = _selectedDayDate.AddDays(offsetDays);
        _selectedDayDate = target;
        _currentWeekStartMonday = ProductivityCalculator.GetMondayOfWeek(target);
        RebuildWeeklyBoardAndSummary();
    }

    /// <summary>
    /// Jumps the selected day cleanly to Monday (Home) or Sunday (End) of the active displayed week.
    /// </summary>
    public void SelectWeekBoundaryDay(bool endOfWeek)
    {
        _selectedDayDate = endOfWeek ? _currentWeekStartMonday.AddDays(6) : _currentWeekStartMonday;
        RebuildWeeklyBoardAndSummary();
    }

    public void ClearFilters()
    {
        _searchText = string.Empty;
        _selectedStatusFilter = StatusFilterOptions[0];
        _selectedPriorityFilter = PriorityFilterOptions[0];

        OnPropertyChanged(nameof(SearchText));
        OnPropertyChanged(nameof(SelectedStatusFilter));
        OnPropertyChanged(nameof(SelectedPriorityFilter));
        OnPropertyChanged(nameof(HasActiveFilters));
        ClearFiltersCommand.NotifyCanExecuteChanged();

        TriggerQueryReload();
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
            // Superseded by newer input.
        }
        catch (DatabaseOperationException ex)
        {
            ShowError(ex.UserMessage);
        }
    }

    private async Task RefreshAllPlannerDataAsync(CancellationToken cancellationToken)
    {
        var (_, allTasks) = await _plannerService.GetPlannerOverviewAsync(
            _currentWeekStartMonday,
            _simulatedNow,
            cancellationToken);

        _allLoadedTasks = allTasks;
        RebuildDailySections();
        RebuildWeeklyBoardAndSummary();
        await RefreshFilteredListOnlyAsync(cancellationToken);
    }

    private void RebuildDailySections()
    {
        var todayLocal = AcademicDeadlinesCalculator.NormalizeToLocalDate(_simulatedNow ?? DateTime.Now);

        TodayTasks.Clear();
        foreach (var task in _allLoadedTasks
            .Where(t => t.DueDate == todayLocal)
            .OrderBy(t => t.IsCompleted)
            .ThenByDescending(t => t.Priority))
        {
            TodayTasks.Add(task);
        }

        OverdueAndUpcomingTasks.Clear();
        foreach (var task in _allLoadedTasks
            .Where(t => !t.IsCompleted && t.DueDate.HasValue && t.DueDate.Value != todayLocal)
            .OrderBy(t => t.DueDate!.Value)
            .ThenByDescending(t => t.Priority))
        {
            OverdueAndUpcomingTasks.Add(task);
        }

        OnPropertyChanged(nameof(HasTodayTasks));
        OnPropertyChanged(nameof(HasNoTodayTasks));
        OnPropertyChanged(nameof(HasOverdueOrUpcomingTasks));
        OnPropertyChanged(nameof(HasNoOverdueOrUpcomingTasks));
    }

    private void RebuildWeeklyBoardAndSummary()
    {
        var todayLocal = AcademicDeadlinesCalculator.NormalizeToLocalDate(_simulatedNow ?? DateTime.Now);

        Summary = ProductivityCalculator.SummarizeStudyTasks(
            _allLoadedTasks,
            _currentWeekStartMonday,
            todayLocal);

        var days = ProductivityCalculator.BuildWeeklyPlannerDays(
            _currentWeekStartMonday,
            _allLoadedTasks,
            _selectedDayDate,
            todayLocal);

        WeeklyDays.Clear();
        foreach (var day in days)
        {
            WeeklyDays.Add(day);
        }

        SelectedDayTasks.Clear();
        var activeColumn = days.FirstOrDefault(d => d.Date == _selectedDayDate);
        if (activeColumn is not null)
        {
            foreach (var task in activeColumn.Tasks)
            {
                SelectedDayTasks.Add(task);
            }
        }

        OnPropertyChanged(nameof(WeekRangeDisplay));
        OnPropertyChanged(nameof(SelectedDayLabel));
        OnPropertyChanged(nameof(HasSelectedDayTasks));
        OnPropertyChanged(nameof(HasNoSelectedDayTasks));
    }

    private async Task RefreshFilteredListOnlyAsync(CancellationToken cancellationToken)
    {
        var rows = await _plannerService.GetTasksAsync(
            searchText: SearchText,
            statusFilter: SelectedStatusFilter.Value,
            priorityFilter: SelectedPriorityFilter.Value,
            sortBy: SelectedSortOption.Value,
            currentDateTime: _simulatedNow,
            cancellationToken: cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        FilteredTasks.Clear();
        foreach (var row in rows)
        {
            FilteredTasks.Add(row);
        }

        OnPropertyChanged(nameof(TaskCountBadgeText));
        NotifyStateProperties();
    }

    private void NotifyStateProperties()
    {
        OnPropertyChanged(nameof(ShowEmptyPlannerState));
        OnPropertyChanged(nameof(ShowNoMatchingResultsState));
        OnPropertyChanged(nameof(ShowTasksList));
        OnPropertyChanged(nameof(ShowWorkspaceSections));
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
        TitleError = errors.GetValueOrDefault(nameof(StudyTask.Title));
        DescriptionError = errors.GetValueOrDefault(nameof(StudyTask.Description));
        DueDateError = errors.GetValueOrDefault(nameof(StudyTask.DueDate));
        PriorityError = errors.GetValueOrDefault(nameof(StudyTask.Priority));
    }

    private void ClearValidationErrors()
    {
        TitleError = null;
        DescriptionError = null;
        DueDateError = null;
        PriorityError = null;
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
