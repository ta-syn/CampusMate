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
/// ViewModel managing Course CRUD, live search, credit filtering, sorting,
/// validation, and safe foreign-key-aware deletion backed by SQLite.
/// </summary>
public sealed class CoursesViewModel : PageViewModelBase
{
    private readonly ICourseService _courseService;

    private CancellationTokenSource? _loadCts;
    private CancellationTokenSource? _queryCts;
    private int? _editingCourseId;
    private CourseListItem? _pendingDeleteCourse;

    private bool _isLoading;
    private bool _isSaving;
    private bool _isFormOpen;
    private bool _isDeleteConfirmVisible;

    private int _totalCourseCount;
    private double _totalCredits;

    private string _searchText = string.Empty;
    private SelectionOption<CourseCreditFilter> _selectedCreditFilter;
    private SelectionOption<CourseSortOption> _selectedSortOption;

    private string _courseCodeInput = string.Empty;
    private string _courseNameInput = string.Empty;
    private string _creditHoursInput = "3.0";
    private string _instructorNameInput = string.Empty;
    private string _descriptionInput = string.Empty;

    private string? _courseCodeError;
    private string? _courseNameError;
    private string? _creditHoursError;
    private string? _instructorNameError;
    private string? _descriptionError;

    private string? _feedbackMessage;
    private SemanticTone _feedbackTone = SemanticTone.Success;
    private string? _deleteWarningNote;

    public CoursesViewModel(ICourseService courseService)
        : base(
            section: AppSection.Courses,
            title: "Courses",
            subtitle: "Enrolled subjects, credit hours, instructors, search & sorting",
            description:
                "Create, search, filter, sort, update, and safely delete university courses stored in SQLite.")
    {
        ArgumentNullException.ThrowIfNull(courseService);
        _courseService = courseService;

        CreditFilterOptions =
        [
            new(CourseCreditFilter.All, "All Credit Hours"),
            new(CourseCreditFilter.UpToTwo, "Up to 2 Credits"),
            new(CourseCreditFilter.Three, "2.5 – 3.5 Credits"),
            new(CourseCreditFilter.FourOrMore, "4+ Credits")
        ];

        SortOptions =
        [
            new(CourseSortOption.CourseCode, "Sort: Code (A–Z)"),
            new(CourseSortOption.CourseName, "Sort: Name (A–Z)"),
            new(CourseSortOption.CreditHours, "Sort: Credits"),
            new(CourseSortOption.RecentlyAdded, "Sort: Recent")
        ];

        _selectedCreditFilter = CreditFilterOptions[0];
        _selectedSortOption = SortOptions[0];

        FilteredCourses = [];

        RefreshCommand = new AsyncRelayCommand(() => LoadCoursesAsync());
        BeginAddCourseCommand = new RelayCommand(BeginAddCourse, () => !IsLoading && !IsSaving);
        BeginEditCourseCommand = new RelayCommand<CourseListItem>(BeginEditCourse, item => item is not null && !IsSaving);
        CancelFormCommand = new RelayCommand(CancelForm, () => !IsSaving);
        SaveCourseCommand = new AsyncRelayCommand(SaveCourseAsync, () => !IsSaving);
        RequestDeleteCourseCommand = new AsyncRelayCommand<CourseListItem>(RequestDeleteCourseAsync, item => item is not null && !IsSaving);
        CancelDeleteCommand = new RelayCommand(CancelDelete, () => !IsSaving);
        ConfirmDeleteCommand = new AsyncRelayCommand(ConfirmDeleteAsync, () => _pendingDeleteCourse is not null && !IsSaving);
        ClearFiltersCommand = new RelayCommand(ClearFilters, () => HasActiveFilters);
        DismissFeedbackCommand = new RelayCommand(() => FeedbackMessage = null);

        InitializationTask = LoadCoursesAsync();
    }

    public Task InitializationTask { get; }

    public Task PendingQueryTask { get; private set; } = Task.CompletedTask;

    public ObservableCollection<CourseListItem> FilteredCourses { get; }

    public IReadOnlyList<SelectionOption<CourseCreditFilter>> CreditFilterOptions { get; }
    public IReadOnlyList<SelectionOption<CourseSortOption>> SortOptions { get; }

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (SetProperty(ref _isLoading, value))
            {
                NotifyStateComputedProperties();
                BeginAddCourseCommand.NotifyCanExecuteChanged();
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
                BeginAddCourseCommand.NotifyCanExecuteChanged();
                BeginEditCourseCommand.NotifyCanExecuteChanged();
                CancelFormCommand.NotifyCanExecuteChanged();
                SaveCourseCommand.NotifyCanExecuteChanged();
                RequestDeleteCourseCommand.NotifyCanExecuteChanged();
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
                NotifyStateComputedProperties();
            }
        }
    }

    public bool IsEditMode => _editingCourseId.HasValue;

    public bool IsDeleteConfirmVisible
    {
        get => _isDeleteConfirmVisible;
        private set => SetProperty(ref _isDeleteConfirmVisible, value);
    }

    public int TotalCourseCount
    {
        get => _totalCourseCount;
        private set
        {
            if (SetProperty(ref _totalCourseCount, value))
            {
                NotifyStateComputedProperties();
            }
        }
    }

    public double TotalCredits
    {
        get => _totalCredits;
        private set
        {
            if (SetProperty(ref _totalCredits, value))
            {
                OnPropertyChanged(nameof(TotalCreditsSummary));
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
                TriggerFilterReload();
            }
        }
    }

    public SelectionOption<CourseCreditFilter> SelectedCreditFilter
    {
        get => _selectedCreditFilter;
        set
        {
            if (value is not null && SetProperty(ref _selectedCreditFilter, value))
            {
                OnPropertyChanged(nameof(HasActiveFilters));
                ClearFiltersCommand.NotifyCanExecuteChanged();
                TriggerFilterReload();
            }
        }
    }

    public SelectionOption<CourseSortOption> SelectedSortOption
    {
        get => _selectedSortOption;
        set
        {
            if (value is not null && SetProperty(ref _selectedSortOption, value))
            {
                OnPropertyChanged(nameof(HasActiveFilters));
                ClearFiltersCommand.NotifyCanExecuteChanged();
                TriggerFilterReload();
            }
        }
    }

    public bool HasActiveFilters =>
        !string.IsNullOrWhiteSpace(SearchText) ||
        SelectedCreditFilter.Value != CourseCreditFilter.All;

    public bool ShowEmptyCoursesState => !IsLoading && TotalCourseCount == 0 && !IsFormOpen;
    public bool ShowNoMatchingResultsState => !IsLoading && TotalCourseCount > 0 && FilteredCourses.Count == 0;
    public bool ShowCourseList => !IsLoading && FilteredCourses.Count > 0;

    public string CourseCountBadgeText =>
        TotalCourseCount == FilteredCourses.Count
            ? $"{TotalCourseCount} {(TotalCourseCount == 1 ? "Course" : "Courses")}"
            : $"Showing {FilteredCourses.Count} of {TotalCourseCount} Courses";

    public string TotalCreditsSummary => $"{TotalCredits:0.#} Total Credits";

    public string FormTitle => IsEditMode ? "Edit Course" : "Add New Course";
    public string FormModeBadge => IsEditMode ? "Edit Mode" : "Create Mode";
    public string SaveButtonLabel => IsSaving
        ? "Saving..."
        : IsEditMode ? "Save Changes" : "Add Course";

    public string DeleteConfirmMessage => _pendingDeleteCourse is null
        ? string.Empty
        : $"Are you sure you want to delete \"{_pendingDeleteCourse.CourseCode} — {_pendingDeleteCourse.CourseName}\"?";

    public string? DeleteWarningNote
    {
        get => _deleteWarningNote;
        private set => SetProperty(ref _deleteWarningNote, value);
    }

    public string CourseCodeInput
    {
        get => _courseCodeInput;
        set { if (SetProperty(ref _courseCodeInput, value)) CourseCodeError = null; }
    }

    public string CourseNameInput
    {
        get => _courseNameInput;
        set { if (SetProperty(ref _courseNameInput, value)) CourseNameError = null; }
    }

    public string CreditHoursInput
    {
        get => _creditHoursInput;
        set { if (SetProperty(ref _creditHoursInput, value)) CreditHoursError = null; }
    }

    public string InstructorNameInput
    {
        get => _instructorNameInput;
        set { if (SetProperty(ref _instructorNameInput, value)) InstructorNameError = null; }
    }

    public string DescriptionInput
    {
        get => _descriptionInput;
        set { if (SetProperty(ref _descriptionInput, value)) DescriptionError = null; }
    }

    public string? CourseCodeError { get => _courseCodeError; private set => SetProperty(ref _courseCodeError, value); }
    public string? CourseNameError { get => _courseNameError; private set => SetProperty(ref _courseNameError, value); }
    public string? CreditHoursError { get => _creditHoursError; private set => SetProperty(ref _creditHoursError, value); }
    public string? InstructorNameError { get => _instructorNameError; private set => SetProperty(ref _instructorNameError, value); }
    public string? DescriptionError { get => _descriptionError; private set => SetProperty(ref _descriptionError, value); }

    public string? FeedbackMessage { get => _feedbackMessage; private set => SetProperty(ref _feedbackMessage, value); }
    public SemanticTone FeedbackTone { get => _feedbackTone; private set => SetProperty(ref _feedbackTone, value); }

    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand BeginAddCourseCommand { get; }
    public IRelayCommand<CourseListItem> BeginEditCourseCommand { get; }
    public IRelayCommand CancelFormCommand { get; }
    public IAsyncRelayCommand SaveCourseCommand { get; }
    public IAsyncRelayCommand<CourseListItem> RequestDeleteCourseCommand { get; }
    public IRelayCommand CancelDeleteCommand { get; }
    public IAsyncRelayCommand ConfirmDeleteCommand { get; }
    public IRelayCommand ClearFiltersCommand { get; }
    public IRelayCommand DismissFeedbackCommand { get; }

    public async Task LoadCoursesAsync(CancellationToken cancellationToken = default)
    {
        var loadCts = new CancellationTokenSource();
        var previous = Interlocked.Exchange(ref _loadCts, loadCts);
        previous?.Cancel();
        previous?.Dispose();

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(loadCts.Token, cancellationToken);
        IsLoading = true;
        try
        {
            await RefreshCourseCollectionAsync(linkedCts.Token);
        }
        catch (OperationCanceledException) when (loadCts.IsCancellationRequested || cancellationToken.IsCancellationRequested)
        {
            // Expected when a newer query or refresh supersedes an older one.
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

    public void BeginAddCourse()
    {
        ClearValidationErrors();
        FeedbackMessage = null;
        _editingCourseId = null;
        CourseCodeInput = string.Empty;
        CourseNameInput = string.Empty;
        CreditHoursInput = "3.0";
        InstructorNameInput = string.Empty;
        DescriptionInput = string.Empty;
        NotifyFormModeProperties();
        IsFormOpen = true;
    }

    public void BeginEditCourse(CourseListItem? item)
    {
        if (item is null)
        {
            return;
        }

        ClearValidationErrors();
        FeedbackMessage = null;
        _editingCourseId = item.Id;
        CourseCodeInput = item.CourseCode;
        CourseNameInput = item.CourseName;
        CreditHoursInput = item.CreditHours.ToString("0.##");
        InstructorNameInput = item.HasInstructor ? item.InstructorDisplay : string.Empty;
        DescriptionInput = item.Description;
        NotifyFormModeProperties();
        IsFormOpen = true;
    }

    public void CancelForm()
    {
        ClearValidationErrors();
        _editingCourseId = null;
        NotifyFormModeProperties();
        IsFormOpen = false;
    }

    public void ClearFilters()
    {
        _searchText = string.Empty;
        _selectedCreditFilter = CreditFilterOptions[0];
        _selectedSortOption = SortOptions[0];

        OnPropertyChanged(nameof(SearchText));
        OnPropertyChanged(nameof(SelectedCreditFilter));
        OnPropertyChanged(nameof(SelectedSortOption));
        OnPropertyChanged(nameof(HasActiveFilters));
        ClearFiltersCommand.NotifyCanExecuteChanged();

        TriggerFilterReload();
    }

    public async Task<bool> SaveCourseAsync(CancellationToken cancellationToken = default)
    {
        if (IsSaving)
        {
            return false;
        }

        ClearValidationErrors();

        var errors = AcademicValidators.ValidateCourseForm(
            CourseCodeInput,
            CourseNameInput,
            CreditHoursInput,
            InstructorNameInput,
            DescriptionInput,
            out var normalizedInput);

        if (errors.Count > 0 || normalizedInput is null)
        {
            ApplyFieldErrors(errors);
            ShowError("Please fix the highlighted course fields before saving.");
            return false;
        }

        IsSaving = true;
        try
        {
            Course saved;
            if (_editingCourseId is { } editId)
            {
                saved = await _courseService.UpdateCourseAsync(editId, normalizedInput, cancellationToken);
                ShowSuccess($"Course '{saved.CourseCode} — {saved.CourseName}' updated.");
            }
            else
            {
                saved = await _courseService.CreateCourseAsync(normalizedInput, cancellationToken);
                ShowSuccess($"Course '{saved.CourseCode} — {saved.CourseName}' added.");
            }

            _editingCourseId = null;
            NotifyFormModeProperties();
            IsFormOpen = false;
            await RefreshCourseCollectionAsync(cancellationToken);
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

    public async Task RequestDeleteCourseAsync(CourseListItem? item, CancellationToken cancellationToken = default)
    {
        if (item is null || IsSaving)
        {
            return;
        }

        _pendingDeleteCourse = item;
        ConfirmDeleteCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(DeleteConfirmMessage));

        try
        {
            var relatedCount = await _courseService.GetRestrictedRelatedRecordCountAsync(item.Id, cancellationToken);
            DeleteWarningNote = relatedCount > 0
                ? $"Warning: This course currently has {relatedCount} linked academic record(s) (routine/attendance/assignments/exams). " +
                  "Deletion is protected and will not destroy related records."
                : "Deleting this course removes it permanently from your local course list (any course notes will be kept unlinked).";
        }
        catch (DatabaseOperationException)
        {
            DeleteWarningNote = "Linked academic records are protected by database foreign-key constraints.";
        }

        IsDeleteConfirmVisible = true;
    }

    public void CancelDelete()
    {
        _pendingDeleteCourse = null;
        ConfirmDeleteCommand.NotifyCanExecuteChanged();
        IsDeleteConfirmVisible = false;
    }

    public async Task<bool> ConfirmDeleteAsync(CancellationToken cancellationToken = default)
    {
        if (_pendingDeleteCourse is null || IsSaving)
        {
            return false;
        }

        IsSaving = true;
        try
        {
            var target = _pendingDeleteCourse;
            var deleted = await _courseService.DeleteCourseAsync(target.Id, cancellationToken);

            if (_editingCourseId == target.Id)
            {
                _editingCourseId = null;
                NotifyFormModeProperties();
                IsFormOpen = false;
            }

            _pendingDeleteCourse = null;
            IsDeleteConfirmVisible = false;
            await RefreshCourseCollectionAsync(cancellationToken);

            if (deleted)
            {
                ShowSuccess($"Course '{target.CourseCode} — {target.CourseName}' deleted.");
                return true;
            }

            ShowError($"Course '{target.CourseCode}' was no longer found in SQLite. Course list refreshed.");
            return false;
        }
        catch (DatabaseOperationException ex)
        {
            _pendingDeleteCourse = null;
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

    public override void OnNavigatedFrom()
    {
        var loadCts = Interlocked.Exchange(ref _loadCts, null);
        loadCts?.Cancel();
        loadCts?.Dispose();

        _queryCts?.Cancel();
        _queryCts?.Dispose();
        _queryCts = null;
    }

    private void TriggerFilterReload()
    {
        _queryCts?.Cancel();
        _queryCts?.Dispose();
        _queryCts = new CancellationTokenSource();
        PendingQueryTask = RunFilterReloadSafeAsync(_queryCts.Token);
    }

    private async Task RunFilterReloadSafeAsync(CancellationToken cancellationToken)
    {
        try
        {
            await RefreshCourseCollectionAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Superseded by a newer search/filter change.
        }
        catch (DatabaseOperationException ex)
        {
            ShowError(ex.UserMessage);
        }
    }

    private async Task RefreshCourseCollectionAsync(CancellationToken cancellationToken)
    {
        var isUnfiltered = string.IsNullOrWhiteSpace(SearchText) && SelectedCreditFilter.Value == CourseCreditFilter.All;
        IReadOnlyList<Course> filtered;
        IReadOnlyList<Course> allCourses;

        if (isUnfiltered)
        {
            filtered = await _courseService.GetCoursesAsync(
                sortBy: SelectedSortOption.Value,
                cancellationToken: cancellationToken);
            allCourses = filtered;
        }
        else
        {
            allCourses = await _courseService.GetCoursesAsync(cancellationToken: cancellationToken);
            filtered = await _courseService.GetCoursesAsync(
                searchText: SearchText,
                creditFilter: SelectedCreditFilter.Value,
                sortBy: SelectedSortOption.Value,
                cancellationToken: cancellationToken);
        }

        cancellationToken.ThrowIfCancellationRequested();

        TotalCourseCount = allCourses.Count;
        TotalCredits = allCourses.Sum(c => c.CreditHours);

        FilteredCourses.Clear();
        foreach (var course in filtered)
        {
            FilteredCourses.Add(new CourseListItem(course));
        }

        NotifyStateComputedProperties();
    }

    private void NotifyStateComputedProperties()
    {
        OnPropertyChanged(nameof(ShowEmptyCoursesState));
        OnPropertyChanged(nameof(ShowNoMatchingResultsState));
        OnPropertyChanged(nameof(ShowCourseList));
        OnPropertyChanged(nameof(CourseCountBadgeText));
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
        CourseCodeError = errors.GetValueOrDefault(nameof(Course.CourseCode));
        CourseNameError = errors.GetValueOrDefault(nameof(Course.CourseName));
        CreditHoursError = errors.GetValueOrDefault(nameof(Course.CreditHours));
        InstructorNameError = errors.GetValueOrDefault(nameof(Course.InstructorName));
        DescriptionError = errors.GetValueOrDefault(nameof(Course.Description));
    }

    private void ClearValidationErrors()
    {
        CourseCodeError = null;
        CourseNameError = null;
        CreditHoursError = null;
        InstructorNameError = null;
        DescriptionError = null;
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