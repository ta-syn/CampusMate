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
public sealed class StudyPlannerViewModel : WorkspacePageViewModelBase
{
    private readonly IStudyPlannerService _plannerService;
    private readonly ICourseService? _courseService;
    private readonly IAssignmentService? _assignmentService;
    private readonly IExamService? _examService;
    private readonly IFocusTimerService? _focusTimerService;
    private readonly IAcademicAdvisorService? _advisorService;
    private readonly IAiStudyAssistantService? _aiAssistantService;
    private FocusTimerSnapshot _focusTimer;
    private string _customFocusMinutesInput = "25";
    private bool _isSyllabusImporterOpen;
    private string _syllabusTextInput = string.Empty;
    private SelectionOption<int?>? _selectedSyllabusCourse;

    private DateTime? _simulatedNow;
    private DateOnly _currentWeekStartMonday;
    private DateOnly _selectedDayDate;
    private int? _editingTaskId;
    private StudyTaskListItem? _pendingDeleteItem;
    private IReadOnlyList<StudyTaskListItem> _allLoadedTasks = [];

    private bool _isFormOpen;
    private bool _isDeleteConfirmVisible;

    private string _titleInput = string.Empty;
    private string _descriptionInput = string.Empty;
    private DateTime? _dueDateInput = DateTime.Today;
    private TaskPriority _selectedPriorityInput = TaskPriority.Medium;
    private SelectionOption<int?> _selectedCourseLink;
    private SelectionOption<int?> _selectedAssignmentLink;
    private SelectionOption<int?> _selectedExamLink;
    private string _estimatedMinutesInput = string.Empty;
    private SelectionOption<StudyRecurrenceRule> _selectedRecurrenceOption;
    private bool _editingIsCompleted;

    private string _searchText = string.Empty;
    private SelectionOption<StudyTaskFilterOption> _selectedStatusFilter;
    private SelectionOption<TaskPriority?> _selectedPriorityFilter;
    private SelectionOption<int?> _selectedCourseFilter;
    private SelectionOption<StudyRecurrenceRule?> _selectedRecurrenceFilter;
    private SelectionOption<StudyTaskSortOption> _selectedSortOption;

    private StudyPlannerSummaryMetrics _summary;

    private string? _titleError;
    private string? _descriptionError;
    private string? _dueDateError;
    private string? _priorityError;
    private string? _estimatedMinutesError;

    public StudyPlannerViewModel(
        IStudyPlannerService plannerService,
        ICourseService? courseService = null,
        IAssignmentService? assignmentService = null,
        IExamService? examService = null,
        IFocusTimerService? focusTimerService = null,
        IAcademicAdvisorService? advisorService = null,
        IAiStudyAssistantService? aiAssistantService = null)
        : base(
            section: AppSection.StudyPlanner,
            title: "Study Planner",
            subtitle: "Daily study goals, Focus Pomodoro timer, smart advisor & syllabus import",
            description:
                "Link study blocks to Courses/Exams, schedule open routine gaps via Risk Advisor, launch Pomodoro sprints, or import syllabus outlines.")
    {
        ArgumentNullException.ThrowIfNull(plannerService);
        _plannerService = plannerService;
        _courseService = courseService;
        _assignmentService = assignmentService;
        _examService = examService;
        _focusTimerService = focusTimerService;
        _advisorService = advisorService;
        _aiAssistantService = aiAssistantService;
        AdvisorSuggestions = [];
        SyllabusDrafts = [];
        _focusTimer = focusTimerService?.CurrentState ?? new FocusTimerSnapshot(
            FocusSessionMode.Focus,
            FocusTimerState.Idle,
            25,
            25 * 60,
            0,
            null,
            null,
            0,
            "25:00",
            "Focus",
            false,
            false,
            false);

        var today = AcademicDeadlinesCalculator.NormalizeToLocalDate(DateTime.Now);
        _currentWeekStartMonday = ProductivityCalculator.GetMondayOfWeek(today);
        _selectedDayDate = today;

        CourseLinkOptions = [new(null, "Independent Task (No Course)")];
        _selectedCourseLink = CourseLinkOptions[0];

        AssignmentLinkOptions = [new(null, "No Linked Assignment")];
        _selectedAssignmentLink = AssignmentLinkOptions[0];

        ExamLinkOptions = [new(null, "No Linked Exam")];
        _selectedExamLink = ExamLinkOptions[0];

        RecurrenceOptions =
        [
            new(StudyRecurrenceRule.None, "One-time Task"),
            new(StudyRecurrenceRule.Daily, "Daily Habit"),
            new(StudyRecurrenceRule.Weekdays, "Weekdays (Mon–Fri)"),
            new(StudyRecurrenceRule.Weekly, "Weekly")
        ];
        _selectedRecurrenceOption = RecurrenceOptions[0];

        FilterCourseOptions =
        [
            new(null, "All Courses"),
            new(0, "Independent Only")
        ];
        _selectedCourseFilter = FilterCourseOptions[0];

        RecurrenceFilterOptions =
        [
            new(null, "All Cadences"),
            new(StudyRecurrenceRule.None, "One-time Only"),
            new(StudyRecurrenceRule.Daily, "Daily Habits"),
            new(StudyRecurrenceRule.Weekdays, "Weekdays Habits"),
            new(StudyRecurrenceRule.Weekly, "Weekly Habits")
        ];
        _selectedRecurrenceFilter = RecurrenceFilterOptions[0];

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
        LogFocusMinutesCommand = new AsyncRelayCommand<StudyTaskListItem>(
            item => LogFocusMinutesAsync(item, 25),
            item => item is not null && !IsSaving);

        StartFocus25Command = new RelayCommand(() => _focusTimerService?.Start(FocusSessionMode.Focus, 25));
        StartShortBreakCommand = new RelayCommand(() => _focusTimerService?.Start(FocusSessionMode.ShortBreak, 5));
        StartLongBreakCommand = new RelayCommand(() => _focusTimerService?.Start(FocusSessionMode.LongBreak, 15));
        StartCustomFocusCommand = new RelayCommand(StartCustomFocus);
        PauseOrResumeFocusCommand = new RelayCommand(PauseOrResumeFocus);
        ResetFocusCommand = new RelayCommand(() => _focusTimerService?.Reset());
        CompleteFocusNowCommand = new AsyncRelayCommand(() =>
            _focusTimerService is not null ? _focusTimerService.CompleteNowAsync() : Task.CompletedTask);
        StartFocusForTaskCommand = new RelayCommand<StudyTaskListItem>(item =>
        {
            if (item is not null)
            {
                _focusTimerService?.Start(FocusSessionMode.Focus, item.EstimatedMinutes is > 0 and <= 120 ? item.EstimatedMinutes.Value : 25, item.Id, item.Title);
            }
        }, item => item is not null && _focusTimerService is not null);
        ApplyAdvisorSuggestionCommand = new AsyncRelayCommand<AdvisorStudySuggestion>(
            ApplyAdvisorSuggestionAsync,
            s => s is not null && _advisorService is not null && !IsSaving);
        ToggleSyllabusImporterCommand = new RelayCommand(() => IsSyllabusImporterOpen = !IsSyllabusImporterOpen);
        ParseSyllabusCommand = new AsyncRelayCommand(() => ParseSyllabusAsync(), () => !IsSaving);
        ImportSelectedDraftsCommand = new AsyncRelayCommand(() => ImportSelectedDraftsAsync(), () => SyllabusDrafts.Any(d => d.IsSelected) && !IsSaving);
        CompleteDueTodayBatchCommand = new AsyncRelayCommand(
            () => CompleteDueTodayBatchAsync(),
            () => CanCompleteDueTodayBatch);
        ClearCompletedTasksCommand = new AsyncRelayCommand(
            () => ClearCompletedTasksAsync(),
            () => CanClearCompletedTasks);

        if (_focusTimerService is not null)
        {
            _focusTimerService.StateChanged += OnFocusTimerStateChanged;
            _focusTimerService.SessionCompleted += OnFocusTimerSessionCompleted;
        }

        InitializationTask = LoadPlannerAsync();
    }

    public FocusTimerSnapshot FocusTimer => _focusTimer;
    public string CustomFocusMinutesInput
    {
        get => _customFocusMinutesInput;
        set => SetProperty(ref _customFocusMinutesInput, value ?? string.Empty);
    }
    public string FocusPauseResumeLabel => _focusTimer.IsRunning ? "Pause" : _focusTimer.IsPaused ? "Resume" : "Running";
    public string FocusStatusBanner => _focusTimer.IsActive
        ? $"{_focusTimer.ModeLabel} · {_focusTimer.TimeRemainingDisplay}" + (_focusTimer.HasLinkedTask ? $" ({_focusTimer.LinkedTaskTitle})" : string.Empty)
        : $"Ready · {_focusTimer.CompletedFocusSessionsToday} session(s) completed today";

    public IRelayCommand StartFocus25Command { get; }
    public IRelayCommand StartShortBreakCommand { get; }
    public IRelayCommand StartLongBreakCommand { get; }
    public IRelayCommand StartCustomFocusCommand { get; }
    public IRelayCommand PauseOrResumeFocusCommand { get; }
    public IRelayCommand ResetFocusCommand { get; }
    public IAsyncRelayCommand CompleteFocusNowCommand { get; }
    public IRelayCommand<StudyTaskListItem> StartFocusForTaskCommand { get; }
    public ObservableCollection<AdvisorStudySuggestion> AdvisorSuggestions { get; }
    public bool HasAdvisorSuggestions => AdvisorSuggestions.Count > 0;
    public IAsyncRelayCommand<AdvisorStudySuggestion> ApplyAdvisorSuggestionCommand { get; }

    public ObservableCollection<AiSyllabusDraftItem> SyllabusDrafts { get; }
    public bool IsSyllabusImporterOpen
    {
        get => _isSyllabusImporterOpen;
        set => SetProperty(ref _isSyllabusImporterOpen, value);
    }
    public string SyllabusTextInput
    {
        get => _syllabusTextInput;
        set => SetProperty(ref _syllabusTextInput, value ?? string.Empty);
    }
    public SelectionOption<int?>? SelectedSyllabusCourse
    {
        get => _selectedSyllabusCourse ?? CourseLinkOptions.FirstOrDefault();
        set => SetProperty(ref _selectedSyllabusCourse, value);
    }
    public bool HasSyllabusDrafts => SyllabusDrafts.Count > 0;
    public IRelayCommand ToggleSyllabusImporterCommand { get; }
    public IAsyncRelayCommand ParseSyllabusCommand { get; }
    public IAsyncRelayCommand ImportSelectedDraftsCommand { get; }

    public async Task<bool> ApplyAdvisorSuggestionAsync(AdvisorStudySuggestion? suggestion, CancellationToken cancellationToken = default)
    {
        if (suggestion is null || _advisorService is null || IsSaving)
        {
            return false;
        }

        IsSaving = true;
        try
        {
            await _advisorService.ApplySuggestionAsync(suggestion, cancellationToken);
            ShowSuccess($"Scheduled \"{suggestion.DraftTitle}\" for {suggestion.ScheduleBadge}.");
            await LoadPlannerAsync(_simulatedNow, cancellationToken);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (InputValidationException ex)
        {
            ShowError(ex.UserMessage);
            return false;
        }
        catch (Exception ex)
        {
            ShowError($"Unable to schedule study suggestion: {ex.Message}");
            return false;
        }
        finally
        {
            IsSaving = false;
        }
    }

    public async Task ParseSyllabusAsync(CancellationToken cancellationToken = default)
    {
        if (_aiAssistantService is null || IsSaving)
        {
            return;
        }

        IsSaving = true;
        try
        {
            var items = await _aiAssistantService.ParseSyllabusToDraftsAsync(
                SyllabusTextInput,
                AcademicDeadlinesCalculator.NormalizeToLocalDate(_simulatedNow ?? DateTime.Now),
                useOfflineHeuristicFallback: true,
                cancellationToken);

            SyllabusDrafts.Clear();
            foreach (var d in items)
            {
                SyllabusDrafts.Add(d);
            }

            OnPropertyChanged(nameof(HasSyllabusDrafts));
            ImportSelectedDraftsCommand.NotifyCanExecuteChanged();
            ShowSuccess(items.Count > 0
                ? $"Extracted {items.Count} study drafts — uncheck any unwanted items, then click Import Selected."
                : "No actionable syllabus lines found. Try bulleted milestones or dates (YYYY-MM-DD).");
        }
        catch (InputValidationException ex)
        {
            ShowError(ex.UserMessage);
        }
        finally
        {
            IsSaving = false;
        }
    }

    public async Task<int> ImportSelectedDraftsAsync(CancellationToken cancellationToken = default)
    {
        if (IsSaving)
        {
            return 0;
        }

        var selected = SyllabusDrafts.Where(d => d.IsSelected).ToList();
        if (selected.Count == 0)
        {
            return 0;
        }

        IsSaving = true;
        try
        {
            var courseId = SelectedSyllabusCourse?.Value;
            var imported = 0;
            foreach (var item in selected)
            {
                if (item.Kind == AiDraftKind.Assignment && _assignmentService is not null && courseId is > 0)
                {
                    await _assignmentService.CreateAssignmentAsync(new AssignmentInput(
                        courseId.Value,
                        item.Title,
                        item.Notes,
                        item.SuggestedDate ?? DateOnly.FromDateTime(DateTime.Today).AddDays(7),
                        TaskPriority.Medium,
                        AssignmentStatus.Pending), cancellationToken);
                    imported++;
                }
                else
                {
                    await _plannerService.CreateTaskAsync(new StudyTaskInput(
                        item.Title,
                        item.Notes,
                        item.SuggestedDate,
                        TaskPriority.Medium,
                        false,
                        CourseId: courseId,
                        EstimatedMinutes: item.EstimatedMinutes), cancellationToken);
                    imported++;
                }
            }

            SyllabusDrafts.Clear();
            SyllabusTextInput = string.Empty;
            IsSyllabusImporterOpen = false;
            OnPropertyChanged(nameof(HasSyllabusDrafts));
            ImportSelectedDraftsCommand.NotifyCanExecuteChanged();
            await LoadPlannerAsync(_simulatedNow, cancellationToken);
            ShowSuccess($"Imported {imported} syllabus items cleanly into SQLite.");
            return imported;
        }
        catch (OperationCanceledException)
        {
            return 0;
        }
        catch (InputValidationException ex)
        {
            ShowError(ex.UserMessage);
            return 0;
        }
        catch (Exception ex)
        {
            ShowError($"Unable to import syllabus drafts: {ex.Message}");
            return 0;
        }
        finally
        {
            IsSaving = false;
        }
    }

    private void StartCustomFocus()
    {
        var mins = int.TryParse(CustomFocusMinutesInput.Trim(), out var parsed) ? Math.Clamp(parsed, 1, 180) : 25;
        CustomFocusMinutesInput = mins.ToString();
        _focusTimerService?.Start(FocusSessionMode.Custom, mins);
    }

    private void PauseOrResumeFocus()
    {
        if (_focusTimerService is null) return;
        if (_focusTimerService.CurrentState.IsRunning) _focusTimerService.Pause();
        else if (_focusTimerService.CurrentState.IsPaused) _focusTimerService.Resume();
    }

    private void OnFocusTimerStateChanged(FocusTimerSnapshot snapshot)
    {
        _focusTimer = snapshot;
        OnPropertyChanged(nameof(FocusTimer));
        OnPropertyChanged(nameof(FocusPauseResumeLabel));
        OnPropertyChanged(nameof(FocusStatusBanner));
    }

    private void OnFocusTimerSessionCompleted(FocusTimerSnapshot snapshot, int minutesCompleted)
    {
        ShowSuccess(snapshot.HasLinkedTask
            ? $"Focus session complete! Logged {minutesCompleted}m to \"{snapshot.LinkedTaskTitle}\"."
            : $"Focus session complete ({minutesCompleted}m).");
        _ = LoadPlannerAsync(_simulatedNow);
    }

    public override void OnNavigatedFrom()
    {
        base.OnNavigatedFrom();
        if (_focusTimerService is not null)
        {
            _focusTimerService.StateChanged -= OnFocusTimerStateChanged;
            _focusTimerService.SessionCompleted -= OnFocusTimerSessionCompleted;
        }
    }

    public ObservableCollection<SelectionOption<int?>> CourseLinkOptions { get; }
    public ObservableCollection<SelectionOption<int?>> AssignmentLinkOptions { get; }
    public ObservableCollection<SelectionOption<int?>> ExamLinkOptions { get; }
    public IReadOnlyList<SelectionOption<StudyRecurrenceRule>> RecurrenceOptions { get; }
    public ObservableCollection<SelectionOption<int?>> FilterCourseOptions { get; }
    public IReadOnlyList<SelectionOption<StudyRecurrenceRule?>> RecurrenceFilterOptions { get; }

    public IAsyncRelayCommand<StudyTaskListItem> LogFocusMinutesCommand { get; }

    public override void RefreshWorkspaceSection() => RefreshCommand.Execute(null);

    public Task InitializationTask { get; }
    public Task PendingQueryTask => QueryCoordinator.PendingTask;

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

    protected override void OnIsLoadingChanged(bool isLoading)
    {
        NotifyStateProperties();
        BeginAddTaskCommand.NotifyCanExecuteChanged();
    }

    protected override void OnIsSavingChanged(bool isSaving)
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
        LogFocusMinutesCommand.NotifyCanExecuteChanged();
        ApplyAdvisorSuggestionCommand.NotifyCanExecuteChanged();
        ParseSyllabusCommand.NotifyCanExecuteChanged();
        ImportSelectedDraftsCommand.NotifyCanExecuteChanged();
        CompleteDueTodayBatchCommand.NotifyCanExecuteChanged();
        ClearCompletedTasksCommand.NotifyCanExecuteChanged();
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

    private StudyTaskFormSnapshot? _formBaseline;

    protected override bool IsFormDirty =>
        IsFormOpen &&
        _formBaseline is { } baseline &&
        CaptureFormSnapshot() != baseline;

    protected override void DiscardFormChanges() => CancelForm();

    private StudyTaskFormSnapshot CaptureFormSnapshot() => new(
        TitleInput,
        DescriptionInput,
        DueDateInput,
        SelectedPriorityInput,
        SelectedCourseLink.Value,
        SelectedAssignmentLink.Value,
        SelectedExamLink.Value,
        EstimatedMinutesInput,
        SelectedRecurrenceOption.Value);

    private readonly record struct StudyTaskFormSnapshot(
        string Title,
        string Description,
        DateTime? DueDate,
        TaskPriority Priority,
        int? CourseId,
        int? AssignmentId,
        int? ExamId,
        string EstimatedMinutes,
        StudyRecurrenceRule RecurrenceRule);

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

    public SelectionOption<int?> SelectedCourseLink
    {
        get => _selectedCourseLink;
        set { if (value is not null) SetProperty(ref _selectedCourseLink, value); }
    }

    public SelectionOption<int?> SelectedAssignmentLink
    {
        get => _selectedAssignmentLink;
        set { if (value is not null) SetProperty(ref _selectedAssignmentLink, value); }
    }

    public SelectionOption<int?> SelectedExamLink
    {
        get => _selectedExamLink;
        set { if (value is not null) SetProperty(ref _selectedExamLink, value); }
    }

    public string EstimatedMinutesInput
    {
        get => _estimatedMinutesInput;
        set { if (SetProperty(ref _estimatedMinutesInput, value ?? string.Empty)) EstimatedMinutesError = null; }
    }

    public SelectionOption<StudyRecurrenceRule> SelectedRecurrenceOption
    {
        get => _selectedRecurrenceOption;
        set { if (value is not null) SetProperty(ref _selectedRecurrenceOption, value); }
    }

    public string? EstimatedMinutesError
    {
        get => _estimatedMinutesError;
        private set => SetProperty(ref _estimatedMinutesError, value);
    }

    public SelectionOption<int?> SelectedCourseFilter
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

    public SelectionOption<StudyRecurrenceRule?> SelectedRecurrenceFilter
    {
        get => _selectedRecurrenceFilter;
        set
        {
            if (value is not null && SetProperty(ref _selectedRecurrenceFilter, value))
            {
                OnPropertyChanged(nameof(HasActiveFilters));
                ClearFiltersCommand.NotifyCanExecuteChanged();
                TriggerQueryReload();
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
        SelectedPriorityFilter.Value.HasValue ||
        SelectedCourseFilter.Value.HasValue ||
        SelectedRecurrenceFilter.Value.HasValue;

    public string? TitleError { get => _titleError; private set => SetProperty(ref _titleError, value); }
    public string? DescriptionError { get => _descriptionError; private set => SetProperty(ref _descriptionError, value); }
    public string? DueDateError { get => _dueDateError; private set => SetProperty(ref _dueDateError, value); }
    public string? PriorityError { get => _priorityError; private set => SetProperty(ref _priorityError, value); }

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
    public IAsyncRelayCommand CompleteDueTodayBatchCommand { get; }
    public IAsyncRelayCommand ClearCompletedTasksCommand { get; }

    public int PendingDueTodayCount => TodayTasks.Count(t => !t.IsCompleted);
    public bool CanCompleteDueTodayBatch => PendingDueTodayCount > 0 && !IsSaving;
    public int CompletedTasksCount => _allLoadedTasks.Count(t => t.IsCompleted);
    public bool CanClearCompletedTasks => CompletedTasksCount > 0 && !IsSaving;

    public Task LoadPlannerAsync(DateTime? nowOverride = null, CancellationToken cancellationToken = default)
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

        return RunLoadAsync(RefreshAllPlannerDataAsync, externalCancellationToken: cancellationToken);
    }

    public override async Task OnNavigatedToAsync(object? parameter = null)
    {
        if (parameter is not int taskId || taskId <= 0)
        {
            return;
        }

        await InitializationTask;
        var match = _allLoadedTasks.FirstOrDefault(t => t.Id == taskId)
            ?? await _plannerService.GetTaskByIdAsync(taskId, _simulatedNow);
        if (match is not null)
        {
            BeginEditTask(match);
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
        SelectedCourseLink = CourseLinkOptions[0];
        SelectedAssignmentLink = AssignmentLinkOptions[0];
        SelectedExamLink = ExamLinkOptions[0];
        EstimatedMinutesInput = string.Empty;
        SelectedRecurrenceOption = RecurrenceOptions[0];
        _formBaseline = CaptureFormSnapshot();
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
        SelectedCourseLink = CourseLinkOptions.FirstOrDefault(o => o.Value == item.CourseId) ?? CourseLinkOptions[0];
        SelectedAssignmentLink = AssignmentLinkOptions.FirstOrDefault(o => o.Value == item.AssignmentId) ?? AssignmentLinkOptions[0];
        SelectedExamLink = ExamLinkOptions.FirstOrDefault(o => o.Value == item.ExamId) ?? ExamLinkOptions[0];
        EstimatedMinutesInput = item.EstimatedMinutes?.ToString() ?? string.Empty;
        SelectedRecurrenceOption = RecurrenceOptions.FirstOrDefault(o => o.Value == item.RecurrenceRule) ?? RecurrenceOptions[0];
        _formBaseline = CaptureFormSnapshot();
        NotifyFormModeProperties();
        IsFormOpen = true;
    }

    public void CancelForm()
    {
        ClearValidationErrors();
        _editingTaskId = null;
        _editingIsCompleted = false;
        _formBaseline = null;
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

        int? parsedMinutes = null;
        var trimmedMinutes = (EstimatedMinutesInput ?? string.Empty).Trim();
        if (!string.IsNullOrEmpty(trimmedMinutes))
        {
            if (!int.TryParse(trimmedMinutes, out var rawMinutes))
            {
                EstimatedMinutesError = "Enter whole minutes (e.g., 45).";
                ShowError("Please review the estimated study minutes field.");
                return false;
            }

            parsedMinutes = rawMinutes;
        }

        var input = new StudyTaskInput(
            Title: TitleInput,
            Description: DescriptionInput,
            DueDate: dueDateOnly,
            Priority: SelectedPriorityInput,
            IsCompleted: _editingTaskId.HasValue && _editingIsCompleted,
            CourseId: SelectedCourseLink.Value,
            AssignmentId: SelectedAssignmentLink.Value,
            ExamId: SelectedExamLink.Value,
            EstimatedMinutes: parsedMinutes,
            RecurrenceRule: SelectedRecurrenceOption.Value);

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
            NotifyBatchActionStates();
        }
    }

    public async Task<int> CompleteDueTodayBatchAsync(CancellationToken cancellationToken = default)
    {
        if (IsSaving)
        {
            return 0;
        }

        IsSaving = true;
        NotifyBatchActionStates();
        try
        {
            var todayLocal = AcademicDeadlinesCalculator.NormalizeToLocalDate(_simulatedNow ?? DateTime.Now);
            var completedCount = await _plannerService.CompleteDueTasksBatchAsync(todayLocal, cancellationToken);
            await RefreshAllPlannerDataAsync(cancellationToken);

            if (completedCount > 0)
            {
                ShowSuccess($"Completed {completedCount} overdue/due-today study task{(completedCount == 1 ? string.Empty : "s")} transactionally.");
            }
            else
            {
                ShowSuccess("No overdue or today tasks required completion.");
            }

            return completedCount;
        }
        catch (DatabaseOperationException ex)
        {
            ShowError(ex.UserMessage);
            return 0;
        }
        finally
        {
            IsSaving = false;
            NotifyBatchActionStates();
        }
    }

    public async Task<int> ClearCompletedTasksAsync(CancellationToken cancellationToken = default)
    {
        if (IsSaving)
        {
            return 0;
        }

        IsSaving = true;
        NotifyBatchActionStates();
        try
        {
            var removedCount = await _plannerService.ClearCompletedTasksAsync(cancellationToken);
            if (removedCount > 0 && _editingTaskId.HasValue && _editingIsCompleted)
            {
                _editingTaskId = null;
                _editingIsCompleted = false;
                NotifyFormModeProperties();
                IsFormOpen = false;
            }

            await RefreshAllPlannerDataAsync(cancellationToken);
            if (removedCount > 0)
            {
                ShowSuccess($"Cleared {removedCount} completed study task{(removedCount == 1 ? string.Empty : "s")} from SQLite.");
            }
            else
            {
                ShowSuccess("No completed study tasks were found to clear.");
            }

            return removedCount;
        }
        catch (DatabaseOperationException ex)
        {
            ShowError(ex.UserMessage);
            return 0;
        }
        finally
        {
            IsSaving = false;
            NotifyBatchActionStates();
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
        _selectedCourseFilter = FilterCourseOptions[0];
        _selectedRecurrenceFilter = RecurrenceFilterOptions[0];

        OnPropertyChanged(nameof(SearchText));
        OnPropertyChanged(nameof(SelectedStatusFilter));
        OnPropertyChanged(nameof(SelectedPriorityFilter));
        OnPropertyChanged(nameof(SelectedCourseFilter));
        OnPropertyChanged(nameof(SelectedRecurrenceFilter));
        OnPropertyChanged(nameof(HasActiveFilters));
        ClearFiltersCommand.NotifyCanExecuteChanged();

        TriggerQueryReload();
    }

    public async Task LogFocusMinutesAsync(
        StudyTaskListItem? item,
        int minutes = 25,
        CancellationToken cancellationToken = default)
    {
        if (item is null || IsSaving)
        {
            return;
        }

        IsSaving = true;
        try
        {
            await _plannerService.LogStudyMinutesAsync(item.Id, minutes, cancellationToken);
            await RefreshAllPlannerDataAsync(cancellationToken);
            ShowSuccess($"Logged +{minutes}m study focus on \"{item.Title}\".");
        }
        catch (Exception ex) when (ex is InputValidationException or DatabaseOperationException)
        {
            ShowError(ex is InputValidationException iv ? iv.UserMessage : ((DatabaseOperationException)ex).UserMessage);
        }
        finally
        {
            IsSaving = false;
        }
    }

    private void TriggerQueryReload(bool resetPage = true)
    {
        if (resetPage)
        {
            ResetToFirstPage();
        }

        _ = QueryCoordinator.RunAsync(RefreshFilteredListOnlyAsync, ShowError);
    }

    protected override void OnPageChanged() => TriggerQueryReload(resetPage: false);

    private async Task RefreshAllPlannerDataAsync(CancellationToken cancellationToken)
    {
        if (_courseService is not null)
        {
            var courses = await _courseService.GetCoursesAsync(cancellationToken: cancellationToken);
            var curLinkId = SelectedCourseLink.Value;
            var curFilterId = SelectedCourseFilter.Value;

            CourseLinkOptions.Clear();
            CourseLinkOptions.Add(new(null, "Independent Task (No Course)"));
            FilterCourseOptions.Clear();
            FilterCourseOptions.Add(new(null, "All Courses"));
            FilterCourseOptions.Add(new(0, "Independent Only"));

            foreach (var c in courses)
            {
                var label = $"{c.CourseCode} — {c.CourseName}";
                CourseLinkOptions.Add(new(c.Id, label));
                FilterCourseOptions.Add(new(c.Id, label));
            }

            SelectedCourseLink = CourseLinkOptions.FirstOrDefault(o => o.Value == curLinkId) ?? CourseLinkOptions[0];
            SelectedCourseFilter = FilterCourseOptions.FirstOrDefault(o => o.Value == curFilterId) ?? FilterCourseOptions[0];
        }

        if (_assignmentService is not null)
        {
            var assignments = await _assignmentService.GetAssignmentsAsync(cancellationToken: cancellationToken);
            var curAId = SelectedAssignmentLink.Value;
            AssignmentLinkOptions.Clear();
            AssignmentLinkOptions.Add(new(null, "No Linked Assignment"));
            foreach (var a in assignments)
            {
                AssignmentLinkOptions.Add(new(a.Id, $"{a.CourseCode} · {a.Title}"));
            }

            SelectedAssignmentLink = AssignmentLinkOptions.FirstOrDefault(o => o.Value == curAId) ?? AssignmentLinkOptions[0];
        }

        if (_examService is not null)
        {
            var exams = await _examService.GetExamsAsync(cancellationToken: cancellationToken);
            var curEId = SelectedExamLink.Value;
            ExamLinkOptions.Clear();
            ExamLinkOptions.Add(new(null, "No Linked Exam"));
            foreach (var exItem in exams)
            {
                ExamLinkOptions.Add(new(exItem.Id, $"{exItem.CourseCode} · {exItem.Title}"));
            }

            SelectedExamLink = ExamLinkOptions.FirstOrDefault(o => o.Value == curEId) ?? ExamLinkOptions[0];
        }

        var (_, allTasks) = await _plannerService.GetPlannerOverviewAsync(
            _currentWeekStartMonday,
            _simulatedNow,
            cancellationToken);

        _allLoadedTasks = allTasks;
        SelectedSyllabusCourse ??= CourseLinkOptions.FirstOrDefault();

        if (_advisorService is not null)
        {
            var advisorSnapshot = await _advisorService.AnalyzeWorkspaceAsync(
                AcademicDeadlinesCalculator.NormalizeToLocalDate(_simulatedNow ?? DateTime.Now),
                cancellationToken);
            AdvisorSuggestions.Clear();
            foreach (var suggestion in advisorSnapshot.StudySuggestions)
            {
                AdvisorSuggestions.Add(suggestion);
            }
            OnPropertyChanged(nameof(HasAdvisorSuggestions));
        }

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
        NotifyBatchActionStates();
    }

    private void NotifyBatchActionStates()
    {
        OnPropertyChanged(nameof(PendingDueTodayCount));
        OnPropertyChanged(nameof(CanCompleteDueTodayBatch));
        OnPropertyChanged(nameof(CompletedTasksCount));
        OnPropertyChanged(nameof(CanClearCompletedTasks));
        CompleteDueTodayBatchCommand.NotifyCanExecuteChanged();
        ClearCompletedTasksCommand.NotifyCanExecuteChanged();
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
        var page = await _plannerService.GetTasksPageAsync(
            pageNumber: CurrentPage,
            pageSize: 30,
            searchText: SearchText,
            statusFilter: SelectedStatusFilter.Value,
            priorityFilter: SelectedPriorityFilter.Value,
            courseFilter: SelectedCourseFilter.Value,
            recurrenceFilter: SelectedRecurrenceFilter.Value,
            sortBy: SelectedSortOption.Value,
            currentDateTime: _simulatedNow,
            cancellationToken: cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        FilteredTasks.Clear();
        foreach (var row in page.Items)
        {
            FilteredTasks.Add(row);
        }

        ApplyPageMetadata(page);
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
        EstimatedMinutesError = errors.GetValueOrDefault(nameof(StudyTask.EstimatedMinutes));
    }

    private void ClearValidationErrors()
    {
        TitleError = null;
        DescriptionError = null;
        DueDateError = null;
        PriorityError = null;
        EstimatedMinutesError = null;
    }
}
