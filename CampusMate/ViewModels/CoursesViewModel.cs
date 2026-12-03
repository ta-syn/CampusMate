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
public sealed class CoursesViewModel : WorkspacePageViewModelBase
{
    private readonly ICourseService _courseService;
    private readonly ISemesterService? _semesterService;
    private readonly IDataExportService? _dataExportService;

    private int? _editingCourseId;
    private CourseListItem? _pendingDeleteCourse;

    private bool _isFormOpen;
    private bool _isSemesterManagerOpen;
    private bool _isDeleteConfirmVisible;

    private int _totalCourseCount;
    private double _totalCredits;
    private string _termGpaDisplay = "N/A";
    private string _termGpaBreakdown = "No graded courses";
    private SemanticTone _termGpaTone = SemanticTone.Neutral;
    private string _cumulativeCgpaDisplay = "N/A";
    private string _cumulativeCgpaBreakdown = "Cumulative CGPA";
    private SemanticTone _cumulativeCgpaTone = SemanticTone.Neutral;

    private string _searchText = string.Empty;
    private SelectionOption<CourseCreditFilter> _selectedCreditFilter;
    private SelectionOption<CourseSortOption> _selectedSortOption;

    private SelectionOption<int?> _selectedCourseSemester;
    private string _courseCodeInput = string.Empty;
    private string _courseNameInput = string.Empty;
    private string _creditHoursInput = "3.0";
    private string _instructorNameInput = string.Empty;
    private string _descriptionInput = string.Empty;
    private string _targetAttendanceInput = string.Empty;
    private string _finalLetterGradeInput = string.Empty;
    private string _finalNumericScoreInput = string.Empty;
    private string _colorHexInput = CourseColorPalette.Presets[0].Hex;

    private string _semesterNameInput = string.Empty;
    private DateTime? _semesterStartDateInput;
    private DateTime? _semesterEndDateInput;
    private bool _semesterSetAsCurrent = true;

    private string? _courseCodeError;
    private string? _courseNameError;
    private string? _creditHoursError;
    private string? _instructorNameError;
    private string? _descriptionError;
    private string? _targetAttendanceError;
    private string? _finalLetterGradeError;
    private string? _finalNumericScoreError;
    private string? _semesterNameError;
    private string? _semesterDateError;

    private string? _deleteWarningNote;

    public CoursesViewModel(
        ICourseService courseService,
        ISemesterService? semesterService = null,
        IDataExportService? dataExportService = null)
        : base(
            section: AppSection.Courses,
            title: "Courses",
            subtitle: "Enrolled subjects, semesters, credit hours & live GPA gradebook",
            description:
                "Create, search, filter, sort courses by semester and track live Term GPA & Cumulative CGPA in SQLite.")
    {
        ArgumentNullException.ThrowIfNull(courseService);
        _courseService = courseService;
        _semesterService = semesterService;
        _dataExportService = dataExportService;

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

        CourseSemesterOptions = [new(null, "Auto / Active Semester")];
        _selectedCourseSemester = CourseSemesterOptions[0];
        Semesters = [];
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

        ToggleSemesterManagerCommand = new RelayCommand(() => IsSemesterManagerOpen = !IsSemesterManagerOpen);
        CreateSemesterCommand = new AsyncRelayCommand(CreateSemesterAsync, () => !IsSaving);
        SetCurrentSemesterCommand = new AsyncRelayCommand<SemesterListItem>(SetCurrentSemesterAsync, s => s is not null && !IsSaving);
        ToggleArchiveSemesterCommand = new AsyncRelayCommand<SemesterListItem>(ToggleArchiveSemesterAsync, s => s is not null && !IsSaving);
        DeleteSemesterCommand = new AsyncRelayCommand<SemesterListItem>(DeleteSemesterAsync, s => s is not null && !IsSaving);
        SelectColorPresetCommand = new RelayCommand<string>(hex =>
        {
            if (!string.IsNullOrWhiteSpace(hex)) ColorHexInput = hex;
        });
        ExportCoursesCsvCommand = new AsyncRelayCommand(() => ExportCoursesCsvAsync(), () => _dataExportService is not null && FilteredCourses.Count > 0);

        InitializationTask = LoadCoursesAsync();
    }

    public Task InitializationTask { get; }

    public Task PendingQueryTask => QueryCoordinator.PendingTask;

    public ObservableCollection<CourseListItem> FilteredCourses { get; }
    public ObservableCollection<SemesterListItem> Semesters { get; }
    public ObservableCollection<SelectionOption<int?>> CourseSemesterOptions { get; }

    public IReadOnlyList<SelectionOption<CourseCreditFilter>> CreditFilterOptions { get; }
    public IReadOnlyList<SelectionOption<CourseSortOption>> SortOptions { get; }

    protected override void OnIsLoadingChanged(bool isLoading)
    {
        NotifyStateComputedProperties();
        BeginAddCourseCommand.NotifyCanExecuteChanged();
    }

    protected override void OnIsSavingChanged(bool isSaving)
    {
        OnPropertyChanged(nameof(SaveButtonLabel));
        BeginAddCourseCommand.NotifyCanExecuteChanged();
        BeginEditCourseCommand.NotifyCanExecuteChanged();
        CancelFormCommand.NotifyCanExecuteChanged();
        SaveCourseCommand.NotifyCanExecuteChanged();
        RequestDeleteCourseCommand.NotifyCanExecuteChanged();
        CancelDeleteCommand.NotifyCanExecuteChanged();
        ConfirmDeleteCommand.NotifyCanExecuteChanged();
        CreateSemesterCommand.NotifyCanExecuteChanged();
        SetCurrentSemesterCommand.NotifyCanExecuteChanged();
        ToggleArchiveSemesterCommand.NotifyCanExecuteChanged();
        DeleteSemesterCommand.NotifyCanExecuteChanged();
    }

    public override void RefreshWorkspaceSection() => RefreshCommand.Execute(null);

    public bool IsSemesterManagerOpen
    {
        get => _isSemesterManagerOpen;
        private set => SetProperty(ref _isSemesterManagerOpen, value);
    }

    public bool HasSemesters => Semesters.Count > 0;
    public bool HasNoSemesters => Semesters.Count == 0;

    public string TermGpaDisplay { get => _termGpaDisplay; private set => SetProperty(ref _termGpaDisplay, value); }
    public string TermGpaBreakdown { get => _termGpaBreakdown; private set => SetProperty(ref _termGpaBreakdown, value); }
    public SemanticTone TermGpaTone { get => _termGpaTone; private set => SetProperty(ref _termGpaTone, value); }
    public string CumulativeCgpaDisplay { get => _cumulativeCgpaDisplay; private set => SetProperty(ref _cumulativeCgpaDisplay, value); }
    public string CumulativeCgpaBreakdown { get => _cumulativeCgpaBreakdown; private set => SetProperty(ref _cumulativeCgpaBreakdown, value); }
    public SemanticTone CumulativeCgpaTone { get => _cumulativeCgpaTone; private set => SetProperty(ref _cumulativeCgpaTone, value); }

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

    public SelectionOption<int?> SelectedCourseSemester
    {
        get => _selectedCourseSemester;
        set { if (value is not null) SetProperty(ref _selectedCourseSemester, value); }
    }

    public string TargetAttendanceInput
    {
        get => _targetAttendanceInput;
        set { if (SetProperty(ref _targetAttendanceInput, value)) TargetAttendanceError = null; }
    }

    public string FinalLetterGradeInput
    {
        get => _finalLetterGradeInput;
        set { if (SetProperty(ref _finalLetterGradeInput, value)) FinalLetterGradeError = null; }
    }

    public string FinalNumericScoreInput
    {
        get => _finalNumericScoreInput;
        set { if (SetProperty(ref _finalNumericScoreInput, value)) FinalNumericScoreError = null; }
    }

    public string ColorHexInput
    {
        get => _colorHexInput;
        set { if (SetProperty(ref _colorHexInput, value ?? string.Empty)) ColorHexError = null; }
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Bound as instance property in Avalonia XAML DataContext.")]
    public IReadOnlyList<(string Name, string Hex)> ColorPresets => CourseColorPalette.Presets;
    public string? ColorHexError { get => _colorHexError; private set => SetProperty(ref _colorHexError, value); }
    private string? _colorHexError;

    private CourseFormSnapshot? _formBaseline;

    protected override bool IsFormDirty =>
        IsFormOpen &&
        _formBaseline is { } baseline &&
        CaptureFormSnapshot() != baseline;

    protected override void DiscardFormChanges() => CancelForm();

    private CourseFormSnapshot CaptureFormSnapshot() => new(
        SelectedCourseSemester.Value,
        CourseCodeInput,
        CourseNameInput,
        CreditHoursInput,
        InstructorNameInput,
        DescriptionInput,
        TargetAttendanceInput,
        FinalLetterGradeInput,
        FinalNumericScoreInput,
        ColorHexInput);

    private readonly record struct CourseFormSnapshot(
        int? SemesterId,
        string Code,
        string Name,
        string Credits,
        string Instructor,
        string Description,
        string TargetAttendance,
        string FinalLetterGrade,
        string FinalNumericScore,
        string ColorHex);

    public string SemesterNameInput
    {
        get => _semesterNameInput;
        set { if (SetProperty(ref _semesterNameInput, value)) SemesterNameError = null; }
    }

    public DateTime? SemesterStartDateInput
    {
        get => _semesterStartDateInput;
        set { if (SetProperty(ref _semesterStartDateInput, value)) SemesterDateError = null; }
    }

    public DateTime? SemesterEndDateInput
    {
        get => _semesterEndDateInput;
        set { if (SetProperty(ref _semesterEndDateInput, value)) SemesterDateError = null; }
    }

    public bool SemesterSetAsCurrent
    {
        get => _semesterSetAsCurrent;
        set => SetProperty(ref _semesterSetAsCurrent, value);
    }

    public string? CourseCodeError { get => _courseCodeError; private set => SetProperty(ref _courseCodeError, value); }
    public string? CourseNameError { get => _courseNameError; private set => SetProperty(ref _courseNameError, value); }
    public string? CreditHoursError { get => _creditHoursError; private set => SetProperty(ref _creditHoursError, value); }
    public string? InstructorNameError { get => _instructorNameError; private set => SetProperty(ref _instructorNameError, value); }
    public string? DescriptionError { get => _descriptionError; private set => SetProperty(ref _descriptionError, value); }
    public string? TargetAttendanceError { get => _targetAttendanceError; private set => SetProperty(ref _targetAttendanceError, value); }
    public string? FinalLetterGradeError { get => _finalLetterGradeError; private set => SetProperty(ref _finalLetterGradeError, value); }
    public string? FinalNumericScoreError { get => _finalNumericScoreError; private set => SetProperty(ref _finalNumericScoreError, value); }
    public string? SemesterNameError { get => _semesterNameError; private set => SetProperty(ref _semesterNameError, value); }
    public string? SemesterDateError { get => _semesterDateError; private set => SetProperty(ref _semesterDateError, value); }

    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand BeginAddCourseCommand { get; }
    public IRelayCommand<CourseListItem> BeginEditCourseCommand { get; }
    public IRelayCommand CancelFormCommand { get; }
    public IAsyncRelayCommand SaveCourseCommand { get; }
    public IAsyncRelayCommand<CourseListItem> RequestDeleteCourseCommand { get; }
    public IRelayCommand CancelDeleteCommand { get; }
    public IAsyncRelayCommand ConfirmDeleteCommand { get; }
    public IRelayCommand ClearFiltersCommand { get; }
    public IRelayCommand ToggleSemesterManagerCommand { get; }
    public IAsyncRelayCommand CreateSemesterCommand { get; }
    public IAsyncRelayCommand<SemesterListItem> SetCurrentSemesterCommand { get; }
    public IAsyncRelayCommand<SemesterListItem> ToggleArchiveSemesterCommand { get; }
    public IAsyncRelayCommand<SemesterListItem> DeleteSemesterCommand { get; }
    public IRelayCommand<string> SelectColorPresetCommand { get; }
    public IAsyncRelayCommand ExportCoursesCsvCommand { get; }

    public Task LoadCoursesAsync(CancellationToken cancellationToken = default) =>
        RunLoadAsync(RefreshCourseCollectionAsync, externalCancellationToken: cancellationToken);

    public override async Task OnNavigatedToAsync(object? parameter = null)
    {
        if (parameter is not int courseId || courseId <= 0)
        {
            return;
        }

        await InitializationTask;
        var match = FilteredCourses.FirstOrDefault(c => c.Id == courseId);
        if (match is not null)
        {
            BeginEditCourse(match);
        }
    }

    public void BeginAddCourse()
    {
        ClearValidationErrors();
        FeedbackMessage = null;
        _editingCourseId = null;
        var defaultSemId = _semesterService?.ActiveWorkspaceSemesterId;
        SelectedCourseSemester = CourseSemesterOptions.FirstOrDefault(o => o.Value == defaultSemId)
            ?? CourseSemesterOptions[0];
        CourseCodeInput = string.Empty;
        CourseNameInput = string.Empty;
        CreditHoursInput = "3.0";
        InstructorNameInput = string.Empty;
        DescriptionInput = string.Empty;
        TargetAttendanceInput = string.Empty;
        FinalLetterGradeInput = string.Empty;
        FinalNumericScoreInput = string.Empty;
        ColorHexInput = CourseColorPalette.Presets[FilteredCourses.Count % CourseColorPalette.Presets.Count].Hex;
        ColorHexError = null;
        _formBaseline = CaptureFormSnapshot();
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
        SelectedCourseSemester = CourseSemesterOptions.FirstOrDefault(o => o.Value == item.SemesterId)
            ?? CourseSemesterOptions[0];
        CourseCodeInput = item.CourseCode;
        CourseNameInput = item.CourseName;
        CreditHoursInput = item.CreditHours.ToString("0.##");
        InstructorNameInput = item.HasInstructor ? item.InstructorDisplay : string.Empty;
        DescriptionInput = item.Description;
        TargetAttendanceInput = item.TargetAttendancePercent?.ToString("0.#") ?? string.Empty;
        FinalLetterGradeInput = item.FinalLetterGrade ?? string.Empty;
        FinalNumericScoreInput = item.FinalNumericScore?.ToString("0.##") ?? string.Empty;
        ColorHexInput = item.ConfiguredColorHex ?? item.ColorHex;
        ColorHexError = null;
        _formBaseline = CaptureFormSnapshot();
        NotifyFormModeProperties();
        IsFormOpen = true;
    }

    public void CancelForm()
    {
        ClearValidationErrors();
        _editingCourseId = null;
        _formBaseline = null;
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
            out var normalizedInput,
            semesterId: SelectedCourseSemester.Value,
            targetAttendanceText: TargetAttendanceInput,
            finalLetterGrade: FinalLetterGradeInput,
            finalNumericScoreText: FinalNumericScoreInput,
            colorHex: ColorHexInput);

        if (errors.Count > 0 || normalizedInput is null)
        {
            ApplyFieldErrors(errors);
            ColorHexError = errors.GetValueOrDefault(nameof(Course.ColorHex));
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
            ColorHexError = ex.FieldErrors.GetValueOrDefault(nameof(Course.ColorHex));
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

    public async Task<bool> ExportCoursesCsvAsync(CancellationToken cancellationToken = default)
    {
        if (_dataExportService is null || FilteredCourses.Count == 0)
        {
            return false;
        }

        try
        {
            var csv = _dataExportService.BuildCoursesCsv(FilteredCourses.ToList());
            var saved = await _dataExportService.ExportTextWithPickerAsync(
                $"campusmate-courses-{DateTime.Now:yyyyMMdd}.csv",
                "Export Courses CSV",
                "csv",
                "CSV Spreadsheet",
                csv,
                cancellationToken);
            if (saved)
            {
                ShowSuccess("Exported courses & gradebook summary to CSV.");
            }

            return saved;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception ex)
        {
            ShowError($"Unable to export courses CSV: {ex.Message}");
            return false;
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

    public async Task<bool> CreateSemesterAsync(CancellationToken cancellationToken = default)
    {
        if (IsSaving || _semesterService is null)
        {
            return false;
        }

        SemesterNameError = null;
        SemesterDateError = null;

        var startDate = SemesterStartDateInput.HasValue ? DateOnly.FromDateTime(SemesterStartDateInput.Value) : (DateOnly?)null;
        var endDate = SemesterEndDateInput.HasValue ? DateOnly.FromDateTime(SemesterEndDateInput.Value) : (DateOnly?)null;
        var input = new SemesterInput(SemesterNameInput, startDate, endDate, SemesterSetAsCurrent, IsArchived: false);

        var errors = AcademicValidators.ValidateSemester(input);
        if (errors.Count > 0)
        {
            SemesterNameError = errors.GetValueOrDefault(nameof(Semester.Name));
            SemesterDateError = errors.GetValueOrDefault(nameof(Semester.EndDate));
            ShowError("Please review the highlighted semester fields.");
            return false;
        }

        IsSaving = true;
        try
        {
            var created = await _semesterService.CreateSemesterAsync(input, cancellationToken);
            SemesterNameInput = string.Empty;
            SemesterStartDateInput = null;
            SemesterEndDateInput = null;
            await RefreshCourseCollectionAsync(cancellationToken);
            ShowSuccess($"Created semester '{created.Name}'.");
            return true;
        }
        catch (InputValidationException ex)
        {
            SemesterNameError = ex.FieldErrors.GetValueOrDefault(nameof(Semester.Name));
            SemesterDateError = ex.FieldErrors.GetValueOrDefault(nameof(Semester.EndDate));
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

    public async Task SetCurrentSemesterAsync(SemesterListItem? semester, CancellationToken cancellationToken = default)
    {
        if (semester is null || IsSaving || _semesterService is null)
        {
            return;
        }

        IsSaving = true;
        try
        {
            await _semesterService.SetCurrentSemesterAsync(semester.Id, cancellationToken);
            await RefreshCourseCollectionAsync(cancellationToken);
            ShowSuccess($"Switched active current semester to '{semester.Name}'.");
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

    public async Task ToggleArchiveSemesterAsync(SemesterListItem? semester, CancellationToken cancellationToken = default)
    {
        if (semester is null || IsSaving || _semesterService is null)
        {
            return;
        }

        IsSaving = true;
        try
        {
            var targetArchived = !semester.IsArchived;
            await _semesterService.SetArchivedAsync(semester.Id, targetArchived, cancellationToken);
            await RefreshCourseCollectionAsync(cancellationToken);
            ShowSuccess(targetArchived
                ? $"Archived semester '{semester.Name}' cleanly."
                : $"Restored semester '{semester.Name}' to active terms.");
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

    public async Task DeleteSemesterAsync(SemesterListItem? semester, CancellationToken cancellationToken = default)
    {
        if (semester is null || IsSaving || _semesterService is null)
        {
            return;
        }

        IsSaving = true;
        try
        {
            await _semesterService.DeleteSemesterAsync(semester.Id, cancellationToken);
            await RefreshCourseCollectionAsync(cancellationToken);
            ShowSuccess($"Removed empty semester '{semester.Name}'.");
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

    private void TriggerFilterReload() =>
        _ = QueryCoordinator.RunAsync(RefreshCourseCollectionAsync, ShowError);

    private async Task RefreshCourseCollectionAsync(CancellationToken cancellationToken)
    {
        if (_semesterService is not null)
        {
            var semList = await _semesterService.GetSemestersAsync(includeArchived: true, cancellationToken);
            Semesters.Clear();
            CourseSemesterOptions.Clear();
            CourseSemesterOptions.Add(new(null, "Auto / Active Semester"));
            foreach (var sem in semList)
            {
                Semesters.Add(sem);
                CourseSemesterOptions.Add(new(sem.Id, sem.IsCurrent ? $"{sem.Name} (Current)" : sem.Name));
            }

            SelectedCourseSemester = CourseSemesterOptions.FirstOrDefault(o => o.Value == SelectedCourseSemester.Value)
                ?? CourseSemesterOptions[0];
            OnPropertyChanged(nameof(HasSemesters));
            OnPropertyChanged(nameof(HasNoSemesters));
        }

        var isUnfiltered = string.IsNullOrWhiteSpace(SearchText) && SelectedCreditFilter.Value == CourseCreditFilter.All;
        var (filtered, termGpa, cumulativeCgpa) = await _courseService.GetCourseGradebookAsync(
            searchText: SearchText,
            creditFilter: SelectedCreditFilter.Value,
            sortBy: SelectedSortOption.Value,
            cancellationToken: cancellationToken);

        IReadOnlyList<Course> allCourses = isUnfiltered
            ? filtered.Select(ci => ci.SourceCourse).ToList()
            : await _courseService.GetCoursesAsync(cancellationToken: cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        TotalCourseCount = allCourses.Count;
        TotalCredits = allCourses.Sum(c => c.CreditHours);
        TermGpaDisplay = termGpa.GpaDisplay;
        TermGpaBreakdown = termGpa.BreakdownSummary;
        TermGpaTone = termGpa.Tone;
        CumulativeCgpaDisplay = cumulativeCgpa.GpaDisplay;
        CumulativeCgpaBreakdown = cumulativeCgpa.BreakdownSummary;
        CumulativeCgpaTone = cumulativeCgpa.Tone;

        FilteredCourses.Clear();
        foreach (var item in filtered)
        {
            FilteredCourses.Add(item);
        }

        NotifyStateComputedProperties();
    }

    private void NotifyStateComputedProperties()
    {
        OnPropertyChanged(nameof(ShowEmptyCoursesState));
        OnPropertyChanged(nameof(ShowNoMatchingResultsState));
        OnPropertyChanged(nameof(ShowCourseList));
        OnPropertyChanged(nameof(CourseCountBadgeText));
        ExportCoursesCsvCommand.NotifyCanExecuteChanged();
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
        TargetAttendanceError = errors.GetValueOrDefault(nameof(Course.TargetAttendancePercent));
        FinalLetterGradeError = errors.GetValueOrDefault(nameof(Course.FinalLetterGrade));
        FinalNumericScoreError = errors.GetValueOrDefault(nameof(Course.FinalNumericScore));
    }

    private void ClearValidationErrors()
    {
        CourseCodeError = null;
        CourseNameError = null;
        CreditHoursError = null;
        InstructorNameError = null;
        DescriptionError = null;
        TargetAttendanceError = null;
        FinalLetterGradeError = null;
        FinalNumericScoreError = null;
    }
}
