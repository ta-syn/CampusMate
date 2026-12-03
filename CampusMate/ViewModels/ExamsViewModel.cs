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
/// ViewModel managing Exams CRUD, upcoming vs completed schedule grouping,
/// calendar-day countdowns, search/filtering/sorting, and in-app exam reminders.
/// </summary>
public sealed class ExamsViewModel : WorkspacePageViewModelBase
{
    private readonly IExamService _examService;
    private readonly ICourseService _courseService;

    private DateTime? _simulatedNow;
    private int? _editingExamId;
    private ExamListItem? _pendingDeleteItem;
    private ExamListItem? _selectedExamDetail;

    private bool _isFormOpen;
    private bool _isDeleteConfirmVisible;

    private SelectionOption<int>? _selectedFormCourse;
    private SelectionOption<ExamType> _selectedExamTypeOption;
    private string _titleInput = string.Empty;
    private DateTime? _examDateInput = DateTime.Today.AddDays(7);
    private TimeSpan? _startTimeInput;
    private string _durationMinutesInput = string.Empty;
    private string _locationInput = string.Empty;
    private string _notesInput = string.Empty;
    private string _obtainedMarksInput = string.Empty;
    private string _maxMarksInput = string.Empty;
    private string _weightPercentageInput = string.Empty;

    private string _searchText = string.Empty;
    private SelectionOption<ExamStatusFilter> _selectedStatusFilter;
    private SelectionOption<ExamType?> _selectedExamTypeFilter;
    private SelectionOption<int> _selectedCourseFilter;
    private SelectionOption<ExamSortOption> _selectedSortOption;

    private ExamSummaryMetrics _summary;

    private string? _courseError;
    private string? _examTypeError;
    private string? _titleError;
    private string? _examDateError;
    private string? _locationError;
    private string? _notesError;
    private string? _obtainedMarksError;
    private string? _maxMarksError;
    private string? _weightPercentageError;
    private string? _durationMinutesError;

    public ExamsViewModel(
        IExamService examService,
        ICourseService courseService)
        : base(
            section: AppSection.Exams,
            title: "Exams",
            subtitle: "Quizzes, class tests, midterms, finals, practicals, rooms & countdowns",
            description:
                "Schedule exams per course with calendar countdowns, upcoming lists, and completed history.")
    {
        ArgumentNullException.ThrowIfNull(examService);
        ArgumentNullException.ThrowIfNull(courseService);

        _examService = examService;
        _courseService = courseService;

        CourseOptions = [];
        FilterCourseOptions = [new(0, "All Courses")];
        _selectedCourseFilter = FilterCourseOptions[0];

        ExamTypeOptions =
        [
            new(ExamType.Quiz, "Quiz"),
            new(ExamType.ClassTest, "Class Test"),
            new(ExamType.Midterm, "Midterm"),
            new(ExamType.Final, "Final"),
            new(ExamType.Practical, "Practical"),
            new(ExamType.Presentation, "Presentation"),
            new(ExamType.Other, "Other")
        ];
        _selectedExamTypeOption = ExamTypeOptions[2]; // Midterm default

        ExamTypeFilterOptions =
        [
            new(null, "All Exam Types"),
            new(ExamType.Quiz, "Quiz"),
            new(ExamType.ClassTest, "Class Test"),
            new(ExamType.Midterm, "Midterm"),
            new(ExamType.Final, "Final"),
            new(ExamType.Practical, "Practical"),
            new(ExamType.Presentation, "Presentation"),
            new(ExamType.Other, "Other")
        ];
        _selectedExamTypeFilter = ExamTypeFilterOptions[0];

        StatusFilterOptions =
        [
            new(ExamStatusFilter.All, "All Exams"),
            new(ExamStatusFilter.Upcoming, "Upcoming Only"),
            new(ExamStatusFilter.Completed, "Completed Only")
        ];
        _selectedStatusFilter = StatusFilterOptions[0];

        SortOptions =
        [
            new(ExamSortOption.NearestFirst, "Sort: Nearest First"),
            new(ExamSortOption.LatestFirst, "Sort: Latest First"),
            new(ExamSortOption.RecentlyAdded, "Sort: Recently Added"),
            new(ExamSortOption.Title, "Sort: Title (A–Z)")
        ];
        _selectedSortOption = SortOptions[0];

        UpcomingExams = [];
        CompletedExams = [];
        DeadlineAlerts = [];

        _summary = new ExamSummaryMetrics(
            TotalCount: 0,
            UpcomingCount: 0,
            CompletedCount: 0,
            NextExamSummary: "No exams scheduled",
            NextExam: null);

        RefreshCommand = new AsyncRelayCommand(() => LoadExamsAsync(_simulatedNow));
        BeginAddExamCommand = new RelayCommand(BeginAddExam, () => !IsLoading && !IsSaving && HasCourses);
        BeginEditExamCommand = new RelayCommand<ExamListItem>(BeginEditExam, item => item is not null && !IsSaving);
        ViewDetailsCommand = new RelayCommand<ExamListItem>(ToggleOrShowDetails, item => item is not null);
        CloseDetailsCommand = new RelayCommand(() => SelectedExamDetail = null);
        CancelFormCommand = new RelayCommand(CancelForm, () => !IsSaving);
        SaveExamCommand = new AsyncRelayCommand(SaveExamAsync, () => !IsSaving);
        RequestDeleteExamCommand = new RelayCommand<ExamListItem>(RequestDeleteExam, item => item is not null && !IsSaving);
        CancelDeleteCommand = new RelayCommand(CancelDelete, () => !IsSaving);
        ConfirmDeleteCommand = new AsyncRelayCommand(ConfirmDeleteAsync, () => _pendingDeleteItem is not null && !IsSaving);
        ClearStartTimeCommand = new RelayCommand(() => StartTimeInput = null);
        ClearFiltersCommand = new RelayCommand(ClearFilters, () => HasActiveFilters);

        InitializationTask = LoadExamsAsync();
    }

    public Task InitializationTask { get; }
    public Task PendingQueryTask => QueryCoordinator.PendingTask;

    public ObservableCollection<SelectionOption<int>> CourseOptions { get; }
    public ObservableCollection<SelectionOption<int>> FilterCourseOptions { get; }
    public IReadOnlyList<SelectionOption<ExamType>> ExamTypeOptions { get; }
    public IReadOnlyList<SelectionOption<ExamType?>> ExamTypeFilterOptions { get; }
    public IReadOnlyList<SelectionOption<ExamStatusFilter>> StatusFilterOptions { get; }
    public IReadOnlyList<SelectionOption<ExamSortOption>> SortOptions { get; }

    public ObservableCollection<ExamListItem> UpcomingExams { get; }
    public ObservableCollection<ExamListItem> CompletedExams { get; }
    public ObservableCollection<DeadlineAlertItem> DeadlineAlerts { get; }

    public ExamSummaryMetrics Summary
    {
        get => _summary;
        private set
        {
            if (SetProperty(ref _summary, value))
            {
                OnPropertyChanged(nameof(TotalCountDisplay));
                OnPropertyChanged(nameof(UpcomingCountDisplay));
                OnPropertyChanged(nameof(CompletedCountDisplay));
                OnPropertyChanged(nameof(NextExamCountdownDisplay));
                OnPropertyChanged(nameof(NextExamCaptionDisplay));
                OnPropertyChanged(nameof(NextExamTone));
                OnPropertyChanged(nameof(ExamCountBadgeText));
                NotifyStateProperties();
            }
        }
    }

    public ExamListItem? SelectedExamDetail
    {
        get => _selectedExamDetail;
        private set
        {
            if (SetProperty(ref _selectedExamDetail, value))
            {
                OnPropertyChanged(nameof(IsDetailOpen));
            }
        }
    }

    protected override void OnIsLoadingChanged(bool isLoading)
    {
        NotifyStateProperties();
        BeginAddExamCommand.NotifyCanExecuteChanged();
    }

    protected override void OnIsSavingChanged(bool isSaving)
    {
        OnPropertyChanged(nameof(SaveButtonLabel));
        BeginAddExamCommand.NotifyCanExecuteChanged();
        BeginEditExamCommand.NotifyCanExecuteChanged();
        CancelFormCommand.NotifyCanExecuteChanged();
        SaveExamCommand.NotifyCanExecuteChanged();
        RequestDeleteExamCommand.NotifyCanExecuteChanged();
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

    public bool IsEditMode => _editingExamId.HasValue;
    public bool IsDetailOpen => SelectedExamDetail is not null;

    public bool IsDeleteConfirmVisible
    {
        get => _isDeleteConfirmVisible;
        private set => SetProperty(ref _isDeleteConfirmVisible, value);
    }

    public bool HasCourses => CourseOptions.Count > 0;
    public bool ShowNoCoursesWarning => !IsLoading && !HasCourses;
    public bool ShowDiscoveryBar => !IsLoading && HasCourses;
    public bool ShowEmptyExamsState => !IsLoading && HasCourses && Summary.TotalCount == 0 && !IsFormOpen;
    public int VisibleExamCount => UpcomingExams.Count + CompletedExams.Count;
    public bool ShowNoMatchingResultsState => !IsLoading && HasCourses && Summary.TotalCount > 0 && VisibleExamCount == 0;
    public bool ShowUpcomingSection => !IsLoading && HasCourses && SelectedStatusFilter.Value != ExamStatusFilter.Completed && UpcomingExams.Count > 0;
    public bool ShowCompletedSection => !IsLoading && HasCourses && SelectedStatusFilter.Value != ExamStatusFilter.Upcoming && CompletedExams.Count > 0;

    public string TotalCountDisplay => Summary.TotalCount.ToString();
    public string UpcomingCountDisplay => Summary.UpcomingCount.ToString();
    public string CompletedCountDisplay => Summary.CompletedCount.ToString();
    public string NextExamCountdownDisplay => Summary.NextExam?.CountdownLabel ?? "None";
    public string NextExamCaptionDisplay => Summary.NextExam is null
        ? "No upcoming exams scheduled"
        : $"{Summary.NextExam.CourseCode} · {Summary.NextExam.Title}";
    public SemanticTone NextExamTone => Summary.NextExam?.CountdownTone ?? SemanticTone.Neutral;

    public string ExamCountBadgeText =>
        Summary.TotalCount == VisibleExamCount
            ? $"{Summary.TotalCount} {(Summary.TotalCount == 1 ? "Exam" : "Exams")}"
            : $"Showing {VisibleExamCount} of {Summary.TotalCount}";

    public string FormTitle => IsEditMode ? "Edit Exam" : "Schedule New Exam";
    public string FormModeBadge => IsEditMode ? "Edit Mode" : "Create Mode";
    public string SaveButtonLabel => IsSaving
        ? "Saving..."
        : IsEditMode ? "Save Changes" : "Save Exam";

    private ExamFormSnapshot? _formBaseline;

    protected override bool IsFormDirty =>
        IsFormOpen &&
        _formBaseline is { } baseline &&
        CaptureFormSnapshot() != baseline;

    protected override void DiscardFormChanges() => CancelForm();

    private ExamFormSnapshot CaptureFormSnapshot() => new(
        SelectedFormCourse?.Value,
        SelectedExamTypeOption.Value,
        TitleInput,
        ExamDateInput,
        StartTimeInput,
        DurationMinutesInput,
        LocationInput,
        NotesInput,
        ObtainedMarksInput,
        MaxMarksInput,
        WeightPercentageInput);

    private readonly record struct ExamFormSnapshot(
        int? CourseId,
        ExamType ExamType,
        string Title,
        DateTime? ExamDate,
        TimeSpan? StartTime,
        string DurationMinutes,
        string Location,
        string Notes,
        string ObtainedMarks,
        string MaxMarks,
        string WeightPercentage);

    public string DeleteConfirmMessage => _pendingDeleteItem is null
        ? string.Empty
        : $"Delete exam \"{_pendingDeleteItem.Title}\" ({_pendingDeleteItem.ExamTypeLabel}) for \"{_pendingDeleteItem.CourseCode}\"?";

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

    public SelectionOption<ExamType> SelectedExamTypeOption
    {
        get => _selectedExamTypeOption;
        set
        {
            if (value is not null && SetProperty(ref _selectedExamTypeOption, value))
            {
                ExamTypeError = null;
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

    public TimeSpan? StartTimeInput
    {
        get => _startTimeInput;
        set
        {
            if (SetProperty(ref _startTimeInput, value))
            {
                OnPropertyChanged(nameof(HasStartTimeInput));
            }
        }
    }

    public bool HasStartTimeInput => _startTimeInput.HasValue;

    public string DurationMinutesInput
    {
        get => _durationMinutesInput;
        set
        {
            if (SetProperty(ref _durationMinutesInput, value ?? string.Empty))
            {
                DurationMinutesError = null;
            }
        }
    }

    public string? DurationMinutesError { get => _durationMinutesError; private set => SetProperty(ref _durationMinutesError, value); }
    public IRelayCommand ClearStartTimeCommand { get; }

    public string ObtainedMarksInput
    {
        get => _obtainedMarksInput;
        set { if (SetProperty(ref _obtainedMarksInput, value)) ObtainedMarksError = null; }
    }

    public string MaxMarksInput
    {
        get => _maxMarksInput;
        set { if (SetProperty(ref _maxMarksInput, value)) MaxMarksError = null; }
    }

    public string WeightPercentageInput
    {
        get => _weightPercentageInput;
        set { if (SetProperty(ref _weightPercentageInput, value)) WeightPercentageError = null; }
    }

    public string? ObtainedMarksError { get => _obtainedMarksError; private set => SetProperty(ref _obtainedMarksError, value); }
    public string? MaxMarksError { get => _maxMarksError; private set => SetProperty(ref _maxMarksError, value); }
    public string? WeightPercentageError { get => _weightPercentageError; private set => SetProperty(ref _weightPercentageError, value); }

    public override void RefreshWorkspaceSection() => RefreshCommand.Execute(null);

    public DateTime? ExamDateInput
    {
        get => _examDateInput;
        set
        {
            if (SetProperty(ref _examDateInput, value))
            {
                ExamDateError = null;
            }
        }
    }

    public string LocationInput
    {
        get => _locationInput;
        set
        {
            if (SetProperty(ref _locationInput, value))
            {
                LocationError = null;
            }
        }
    }

    public string NotesInput
    {
        get => _notesInput;
        set
        {
            if (SetProperty(ref _notesInput, value))
            {
                NotesError = null;
            }
        }
    }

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

    public SelectionOption<ExamStatusFilter> SelectedStatusFilter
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

    public SelectionOption<ExamType?> SelectedExamTypeFilter
    {
        get => _selectedExamTypeFilter;
        set
        {
            if (value is not null && SetProperty(ref _selectedExamTypeFilter, value))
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

    public SelectionOption<ExamSortOption> SelectedSortOption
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
        SelectedStatusFilter.Value != ExamStatusFilter.All ||
        SelectedExamTypeFilter.Value.HasValue ||
        SelectedCourseFilter.Value > 0;

    public string? CourseError { get => _courseError; private set => SetProperty(ref _courseError, value); }
    public string? ExamTypeError { get => _examTypeError; private set => SetProperty(ref _examTypeError, value); }
    public string? TitleError { get => _titleError; private set => SetProperty(ref _titleError, value); }
    public string? ExamDateError { get => _examDateError; private set => SetProperty(ref _examDateError, value); }
    public string? LocationError { get => _locationError; private set => SetProperty(ref _locationError, value); }
    public string? NotesError { get => _notesError; private set => SetProperty(ref _notesError, value); }

    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand BeginAddExamCommand { get; }
    public IRelayCommand<ExamListItem> BeginEditExamCommand { get; }
    public IRelayCommand<ExamListItem> ViewDetailsCommand { get; }
    public IRelayCommand CloseDetailsCommand { get; }
    public IRelayCommand CancelFormCommand { get; }
    public IAsyncRelayCommand SaveExamCommand { get; }
    public IRelayCommand<ExamListItem> RequestDeleteExamCommand { get; }
    public IRelayCommand CancelDeleteCommand { get; }
    public IAsyncRelayCommand ConfirmDeleteCommand { get; }
    public IRelayCommand ClearFiltersCommand { get; }

    public Task LoadExamsAsync(DateTime? nowOverride = null, CancellationToken cancellationToken = default)
    {
        _simulatedNow = nowOverride;
        return RunLoadAsync(RefreshCoursesAndDataAsync, externalCancellationToken: cancellationToken);
    }

    public override async Task OnNavigatedToAsync(object? parameter = null)
    {
        if (parameter is not int examId || examId <= 0)
        {
            return;
        }

        await InitializationTask;
        var match = UpcomingExams.FirstOrDefault(e => e.Id == examId)
            ?? CompletedExams.FirstOrDefault(e => e.Id == examId)
            ?? await _examService.GetExamByIdAsync(examId, _simulatedNow);
        if (match is not null)
        {
            SelectedExamDetail = match;
        }
    }

    public void BeginAddExam()
    {
        if (!HasCourses)
        {
            ShowError("Please add at least one course on the Courses page before scheduling exams.");
            return;
        }

        ClearValidationErrors();
        FeedbackMessage = null;
        _editingExamId = null;
        SelectedFormCourse = CourseOptions.FirstOrDefault();
        SelectedExamTypeOption = ExamTypeOptions[2];
        TitleInput = string.Empty;
        ExamDateInput = (_simulatedNow ?? DateTime.Today).AddDays(7);
        StartTimeInput = null;
        DurationMinutesInput = string.Empty;
        DurationMinutesError = null;
        LocationInput = string.Empty;
        NotesInput = string.Empty;
        ObtainedMarksInput = string.Empty;
        MaxMarksInput = string.Empty;
        WeightPercentageInput = string.Empty;
        _formBaseline = CaptureFormSnapshot();
        NotifyFormModeProperties();
        IsFormOpen = true;
    }

    public void BeginEditExam(ExamListItem? item)
    {
        if (item is null)
        {
            return;
        }

        ClearValidationErrors();
        FeedbackMessage = null;
        _editingExamId = item.Id;
        SelectedFormCourse = CourseOptions.FirstOrDefault(c => c.Value == item.CourseId) ?? CourseOptions.FirstOrDefault();
        SelectedExamTypeOption = ExamTypeOptions.FirstOrDefault(t => t.Value == item.ExamType)
            ?? ExamTypeOptions.FirstOrDefault(t => t.Value == ExamType.Practical && item.ExamType == ExamType.LabTest)
            ?? ExamTypeOptions[^1];
        TitleInput = item.Title;
        ExamDateInput = item.ExamDate.ToDateTime(TimeOnly.MinValue);
        StartTimeInput = item.StartTime?.ToTimeSpan();
        DurationMinutesInput = item.DurationMinutes?.ToString() ?? string.Empty;
        DurationMinutesError = null;
        LocationInput = item.Location;
        NotesInput = item.Notes;
        ObtainedMarksInput = item.ObtainedMarks?.ToString("0.##") ?? string.Empty;
        MaxMarksInput = item.MaxMarks?.ToString("0.##") ?? string.Empty;
        WeightPercentageInput = item.WeightPercentage?.ToString("0.##") ?? string.Empty;
        _formBaseline = CaptureFormSnapshot();
        NotifyFormModeProperties();
        IsFormOpen = true;
    }

    public void ToggleOrShowDetails(ExamListItem? item)
    {
        if (item is null)
        {
            return;
        }

        SelectedExamDetail = SelectedExamDetail?.Id == item.Id ? null : item;
    }

    public void CancelForm()
    {
        ClearValidationErrors();
        _editingExamId = null;
        _formBaseline = null;
        NotifyFormModeProperties();
        IsFormOpen = false;
    }

    public async Task<bool> SaveExamAsync(CancellationToken cancellationToken = default)
    {
        if (IsSaving)
        {
            return false;
        }

        ClearValidationErrors();

        if (!ExamDateInput.HasValue)
        {
            ExamDateError = "Select a valid calendar exam date.";
            ShowError("Please select an exam date before saving.");
            return false;
        }

        DurationMinutesError = null;
        int? parsedDuration = null;
        var trimmedDuration = (DurationMinutesInput ?? string.Empty).Trim();
        if (!string.IsNullOrEmpty(trimmedDuration))
        {
            if (!int.TryParse(trimmedDuration, out var rawDuration))
            {
                DurationMinutesError = "Enter whole minutes (e.g., 90).";
                ShowError("Please review the exam duration minutes field.");
                return false;
            }

            parsedDuration = rawDuration;
        }

        var parseErrors = AcademicValidators.ParseAssessmentScoreInputs(
            ObtainedMarksInput,
            MaxMarksInput,
            WeightPercentageInput,
            out var obtainedMarks,
            out var maxMarks,
            out var weightPercentage);

        var input = new ExamInput(
            CourseId: SelectedFormCourse?.Value ?? 0,
            Title: TitleInput,
            ExamType: SelectedExamTypeOption.Value,
            ExamDate: DateOnly.FromDateTime(ExamDateInput.Value),
            Location: LocationInput,
            Notes: NotesInput,
            ObtainedMarks: obtainedMarks,
            MaxMarks: maxMarks,
            WeightPercentage: weightPercentage,
            StartTime: StartTimeInput.HasValue ? TimeOnly.FromTimeSpan(StartTimeInput.Value) : null,
            DurationMinutes: parsedDuration);

        var errors = new Dictionary<string, string>(AcademicValidators.ValidateExam(input), StringComparer.Ordinal);
        foreach (var pair in parseErrors)
        {
            errors[pair.Key] = pair.Value;
        }

        if (errors.Count > 0)
        {
            ApplyFieldErrors(errors);
            DurationMinutesError = errors.GetValueOrDefault(nameof(Exam.DurationMinutes));
            ShowError("Please fix the highlighted exam fields before saving.");
            return false;
        }

        IsSaving = true;
        try
        {
            var editedId = _editingExamId;
            if (_editingExamId is { } editId)
            {
                var updated = await _examService.UpdateExamAsync(editId, input, cancellationToken);
                ShowSuccess($"Updated exam \"{updated.Title}\".");
            }
            else
            {
                var created = await _examService.CreateExamAsync(input, cancellationToken);
                ShowSuccess($"Scheduled exam \"{created.Title}\".");
            }

            _editingExamId = null;
            NotifyFormModeProperties();
            IsFormOpen = false;
            await RefreshSummariesAndListsAsync(cancellationToken);

            if (editedId.HasValue && SelectedExamDetail?.Id == editedId.Value)
            {
                SelectedExamDetail = await _examService.GetExamByIdAsync(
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

    public void RequestDeleteExam(ExamListItem? item)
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
            var deleted = await _examService.DeleteExamAsync(target.Id, cancellationToken);

            if (SelectedExamDetail?.Id == target.Id)
            {
                SelectedExamDetail = null;
            }

            if (_editingExamId == target.Id)
            {
                _editingExamId = null;
                NotifyFormModeProperties();
                IsFormOpen = false;
            }

            _pendingDeleteItem = null;
            IsDeleteConfirmVisible = false;
            await RefreshSummariesAndListsAsync(cancellationToken);

            if (deleted)
            {
                ShowSuccess($"Deleted exam \"{target.Title}\". Parent course \"{target.CourseCode}\" remains intact.");
                return true;
            }

            ShowError($"Exam \"{target.Title}\" was no longer found in SQLite. Exam schedule refreshed.");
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
        _selectedStatusFilter = StatusFilterOptions[0];
        _selectedExamTypeFilter = ExamTypeFilterOptions[0];
        _selectedCourseFilter = FilterCourseOptions[0];

        OnPropertyChanged(nameof(SearchText));
        OnPropertyChanged(nameof(SelectedStatusFilter));
        OnPropertyChanged(nameof(SelectedExamTypeFilter));
        OnPropertyChanged(nameof(SelectedCourseFilter));
        OnPropertyChanged(nameof(HasActiveFilters));
        ClearFiltersCommand.NotifyCanExecuteChanged();

        TriggerQueryReload();
    }

    private void TriggerQueryReload(bool resetPage = true)
    {
        if (resetPage)
        {
            ResetToFirstPage();
        }

        _ = QueryCoordinator.RunAsync(RefreshFilteredListsOnlyAsync, ShowError);
    }

    protected override void OnPageChanged() => TriggerQueryReload(resetPage: false);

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

        await RefreshSummariesAndListsAsync(cancellationToken);
        BeginAddExamCommand.NotifyCanExecuteChanged();
        NotifyStateProperties();
    }

    private async Task RefreshSummariesAndListsAsync(CancellationToken cancellationToken)
    {
        var (summary, allItems) = await _examService.GetExamOverviewAsync(_simulatedNow, cancellationToken);
        Summary = summary;

        var alerts = AcademicDeadlinesCalculator.BuildInAppReminders([], allItems, maxCount: 4);
        DeadlineAlerts.Clear();
        foreach (var alert in alerts)
        {
            DeadlineAlerts.Add(alert);
        }

        await RefreshFilteredListsOnlyAsync(cancellationToken);
    }

    private async Task RefreshFilteredListsOnlyAsync(CancellationToken cancellationToken)
    {
        int? courseFilter = SelectedCourseFilter.Value > 0 ? SelectedCourseFilter.Value : null;
        var page = await _examService.GetExamsPageAsync(
            pageNumber: CurrentPage,
            pageSize: 30,
            searchText: SearchText,
            statusFilter: SelectedStatusFilter.Value,
            examTypeFilter: SelectedExamTypeFilter.Value,
            courseId: courseFilter,
            sortBy: SelectedSortOption.Value,
            currentDateTime: _simulatedNow,
            cancellationToken: cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        UpcomingExams.Clear();
        CompletedExams.Clear();

        foreach (var item in page.Items)
        {
            if (item.IsUpcoming)
            {
                UpcomingExams.Add(item);
            }
            else
            {
                CompletedExams.Add(item);
            }
        }

        ApplyPageMetadata(page);
        OnPropertyChanged(nameof(VisibleExamCount));
        OnPropertyChanged(nameof(ExamCountBadgeText));
        NotifyStateProperties();
    }

    private void NotifyStateProperties()
    {
        OnPropertyChanged(nameof(HasCourses));
        OnPropertyChanged(nameof(ShowNoCoursesWarning));
        OnPropertyChanged(nameof(ShowDiscoveryBar));
        OnPropertyChanged(nameof(ShowEmptyExamsState));
        OnPropertyChanged(nameof(ShowNoMatchingResultsState));
        OnPropertyChanged(nameof(ShowUpcomingSection));
        OnPropertyChanged(nameof(ShowCompletedSection));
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
        CourseError = errors.GetValueOrDefault(nameof(Exam.CourseId));
        ExamTypeError = errors.GetValueOrDefault(nameof(Exam.ExamType));
        TitleError = errors.GetValueOrDefault(nameof(Exam.Title));
        ExamDateError = errors.GetValueOrDefault(nameof(Exam.ExamDate));
        LocationError = errors.GetValueOrDefault(nameof(Exam.Location));
        NotesError = errors.GetValueOrDefault(nameof(Exam.Notes));
        ObtainedMarksError = errors.GetValueOrDefault("ObtainedMarks");
        MaxMarksError = errors.GetValueOrDefault("MaxMarks");
        WeightPercentageError = errors.GetValueOrDefault("WeightPercentage");
    }

    private void ClearValidationErrors()
    {
        CourseError = null;
        ExamTypeError = null;
        TitleError = null;
        ExamDateError = null;
        LocationError = null;
        NotesError = null;
        ObtainedMarksError = null;
        MaxMarksError = null;
        WeightPercentageError = null;
    }
}
