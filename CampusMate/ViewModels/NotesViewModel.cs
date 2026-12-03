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
/// ViewModel managing Note CRUD, optional Course association, SQLite-backed pinning,
/// text search, sorting, reading drawer, and unsaved-change protection.
/// </summary>
public sealed class NotesViewModel : WorkspacePageViewModelBase
{
    private readonly INoteService _noteService;
    private readonly ICourseService _courseService;
    private readonly IDataExportService? _dataExportService;
    private readonly IAiStudyAssistantService? _aiAssistantService;
    private bool _isFlashcardsOpen;

    private int? _editingNoteId;
    private NoteListItem? _pendingDeleteItem;
    private NoteListItem? _selectedNoteReader;

    private string _originalTitle = string.Empty;
    private string _originalContent = string.Empty;
    private string _originalTags = string.Empty;
    private int? _originalCourseId;
    private bool _originalIsPinned;
    private Action? _pendingDiscardAction;

    private bool _isEditorOpen;
    private bool _isDeleteConfirmVisible;
    private bool _isMarkdownPreviewOpen = true;

    private SelectionOption<int?> _selectedEditorCourse;
    private string _titleInput = string.Empty;
    private string _contentInput = string.Empty;
    private string _tagsInput = string.Empty;
    private bool _isPinnedInput;

    private string _searchText = string.Empty;
    private SelectionOption<int?> _selectedCourseFilter;
    private SelectionOption<string?> _selectedTagFilter;
    private NotePinFilter _selectedPinFilter = NotePinFilter.All;
    private SelectionOption<NoteSortOption> _selectedSortOption;
    private int _loadedNotesPage = 1;
    private bool _isLoadingMoreNotes;
    private bool _hasMoreNotes;

    public const int NotesPageSize = 50;

    private NoteSummaryMetrics _summary;

    private string? _courseError;
    private string? _titleError;
    private string? _contentError;
    private string? _tagsError;

    public NotesViewModel(
        INoteService noteService,
        ICourseService courseService,
        IDataExportService? dataExportService = null,
        IAiStudyAssistantService? aiAssistantService = null)
        : base(
            section: AppSection.Notes,
            title: "Notes",
            subtitle: "Markdown lecture notes, #tags, live preview, AI flashcards & search",
            description:
                "Capture rich Markdown notes (up to 100k chars), organize with #tags, generate active-recall flashcards, and export .md.")
    {
        ArgumentNullException.ThrowIfNull(noteService);
        ArgumentNullException.ThrowIfNull(courseService);

        _noteService = noteService;
        _courseService = courseService;
        _dataExportService = dataExportService;
        _aiAssistantService = aiAssistantService;
        GeneratedFlashcards = [];

        EditorCourseOptions = [new(null, "Independent Note (No Course)")];
        _selectedEditorCourse = EditorCourseOptions[0];

        FilterCourseOptions =
        [
            new(null, "All Courses"),
            new(0, "Independent Notes (No Course)")
        ];
        _selectedCourseFilter = FilterCourseOptions[0];

        TagFilterOptions = [new(null, "All Tags")];
        _selectedTagFilter = TagFilterOptions[0];

        SortOptions =
        [
            new(NoteSortOption.RecentlyUpdated, "Sort: Recently Updated"),
            new(NoteSortOption.RecentlyCreated, "Sort: Recently Created"),
            new(NoteSortOption.OldestFirst, "Sort: Oldest First"),
            new(NoteSortOption.TitleAsc, "Sort: Title (A–Z)"),
            new(NoteSortOption.TitleDesc, "Sort: Title (Z–A)")
        ];
        _selectedSortOption = SortOptions[0];

        PinnedNotes = [];
        FilteredNotes = [];

        _summary = new NoteSummaryMetrics(0, 0, 0, 0, [], []);

        RefreshCommand = new AsyncRelayCommand(() => LoadNotesAsync());
        BeginCreateNoteCommand = new RelayCommand(BeginCreateNote, () => !IsLoading && !IsSaving);
        ReadNoteCommand = new RelayCommand<NoteListItem>(ToggleOrShowReader, item => item is not null);
        CloseReaderCommand = new RelayCommand(() => SelectedNoteReader = null);
        BeginEditNoteCommand = new RelayCommand<NoteListItem>(BeginEditNote, item => item is not null && !IsSaving);
        TogglePinCommand = new AsyncRelayCommand<NoteListItem>(TogglePinAsync, item => item is not null && !IsSaving);
        ToggleEditorPinCommand = new RelayCommand(() => IsPinnedInput = !IsPinnedInput, () => !IsSaving);
        SaveNoteCommand = new AsyncRelayCommand(SaveNoteAsync, () => !IsSaving);
        CancelEditorCommand = new RelayCommand(RequestCancelEditor, () => !IsSaving);
        ConfirmDiscardCommand = new RelayCommand(ConfirmDiscardChanges);
        CancelDiscardCommand = new RelayCommand(() => { _pendingDiscardAction = null; IsDiscardConfirmVisible = false; });
        RequestDeleteNoteCommand = new RelayCommand<NoteListItem>(RequestDeleteNote, item => item is not null && !IsSaving);
        CancelDeleteCommand = new RelayCommand(CancelDelete, () => !IsSaving);
        ConfirmDeleteCommand = new AsyncRelayCommand(ConfirmDeleteAsync, () => _pendingDeleteItem is not null && !IsSaving);
        ShowAllNotesFilterCommand = new RelayCommand(() => SelectedPinFilter = NotePinFilter.All);
        ShowPinnedNotesFilterCommand = new RelayCommand(() => SelectedPinFilter = NotePinFilter.PinnedOnly);
        ShowUnpinnedNotesFilterCommand = new RelayCommand(() => SelectedPinFilter = NotePinFilter.UnpinnedOnly);
        ClearFiltersCommand = new RelayCommand(ClearFilters, () => HasActiveFilters);
        LoadMoreNotesCommand = new AsyncRelayCommand(() => LoadMoreNotesAsync(), () => HasMoreNotes && !IsLoading && !IsSaving && !_isLoadingMoreNotes);
        ToggleMarkdownPreviewCommand = new RelayCommand(() => IsMarkdownPreviewOpen = !IsMarkdownPreviewOpen);
        ExportNoteMarkdownCommand = new AsyncRelayCommand<NoteListItem>(
            ExportNoteMarkdownAsync,
            item => item is not null && _dataExportService is not null);
        GenerateFlashcardsCommand = new AsyncRelayCommand<NoteListItem>(
            GenerateFlashcardsAsync,
            item => item is not null && _aiAssistantService is not null && !IsSaving);
        CloseFlashcardsCommand = new RelayCommand(() => IsFlashcardsOpen = false);

        InitializationTask = LoadNotesAsync();
    }

    public Task InitializationTask { get; }
    public Task PendingQueryTask => QueryCoordinator.PendingTask;
    public override bool HasPendingUnsavedChanges => HasUnsavedChanges;
    public override void RefreshWorkspaceSection() => RefreshCommand.Execute(null);

    public ObservableCollection<SelectionOption<int?>> EditorCourseOptions { get; }
    public ObservableCollection<SelectionOption<int?>> FilterCourseOptions { get; }
    public ObservableCollection<SelectionOption<string?>> TagFilterOptions { get; }
    public IReadOnlyList<SelectionOption<NoteSortOption>> SortOptions { get; }

    public ObservableCollection<NoteListItem> PinnedNotes { get; }
    public ObservableCollection<NoteListItem> FilteredNotes { get; }

    public NoteSummaryMetrics Summary
    {
        get => _summary;
        private set
        {
            if (SetProperty(ref _summary, value))
            {
                OnPropertyChanged(nameof(TotalCountDisplay));
                OnPropertyChanged(nameof(PinnedCountDisplay));
                OnPropertyChanged(nameof(CourseLinkedCountDisplay));
                OnPropertyChanged(nameof(IndependentCountDisplay));
                OnPropertyChanged(nameof(NoteCountBadgeText));
                NotifyStateProperties();
            }
        }
    }

    public NoteListItem? SelectedNoteReader
    {
        get => _selectedNoteReader;
        private set
        {
            if (SetProperty(ref _selectedNoteReader, value))
            {
                OnPropertyChanged(nameof(IsReaderOpen));
            }
        }
    }

    protected override void OnIsLoadingChanged(bool isLoading)
    {
        NotifyStateProperties();
        BeginCreateNoteCommand.NotifyCanExecuteChanged();
        LoadMoreNotesCommand.NotifyCanExecuteChanged();
    }

    protected override void OnIsSavingChanged(bool isSaving)
    {
        OnPropertyChanged(nameof(SaveButtonLabel));
        BeginCreateNoteCommand.NotifyCanExecuteChanged();
        BeginEditNoteCommand.NotifyCanExecuteChanged();
        TogglePinCommand.NotifyCanExecuteChanged();
        ToggleEditorPinCommand.NotifyCanExecuteChanged();
        SaveNoteCommand.NotifyCanExecuteChanged();
        CancelEditorCommand.NotifyCanExecuteChanged();
        RequestDeleteNoteCommand.NotifyCanExecuteChanged();
        CancelDeleteCommand.NotifyCanExecuteChanged();
        ConfirmDeleteCommand.NotifyCanExecuteChanged();
        LoadMoreNotesCommand.NotifyCanExecuteChanged();
        GenerateFlashcardsCommand.NotifyCanExecuteChanged();
    }

    public bool IsEditorOpen
    {
        get => _isEditorOpen;
        private set
        {
            if (SetProperty(ref _isEditorOpen, value))
            {
                NotifyStateProperties();
            }
        }
    }

    public bool IsEditMode => _editingNoteId.HasValue;
    public bool IsReaderOpen => SelectedNoteReader is not null;

    public bool IsDeleteConfirmVisible
    {
        get => _isDeleteConfirmVisible;
        private set => SetProperty(ref _isDeleteConfirmVisible, value);
    }

    public bool HasUnsavedChanges =>
        IsEditorOpen &&
        (!string.Equals(TitleInput, _originalTitle, StringComparison.Ordinal) ||
         !string.Equals(ContentInput, _originalContent, StringComparison.Ordinal) ||
         !string.Equals(TagsInput, _originalTags, StringComparison.Ordinal) ||
         SelectedEditorCourse.Value != _originalCourseId ||
         IsPinnedInput != _originalIsPinned);

    public bool IsMarkdownPreviewOpen
    {
        get => _isMarkdownPreviewOpen;
        set
        {
            if (SetProperty(ref _isMarkdownPreviewOpen, value))
            {
                OnPropertyChanged(nameof(MarkdownPreviewToggleLabel));
            }
        }
    }

    public string MarkdownPreviewToggleLabel => IsMarkdownPreviewOpen ? "Hide Preview" : "Live Markdown";

    public bool ShowEmptyNotesState => !IsLoading && Summary.TotalCount == 0 && !IsEditorOpen;
    public bool ShowNoPinnedNotesState => !IsLoading && Summary.TotalCount > 0 && SelectedPinFilter == NotePinFilter.PinnedOnly && FilteredNotes.Count == 0;
    public bool ShowNoMatchingResultsState => !IsLoading && Summary.TotalCount > 0 && !ShowNoPinnedNotesState && FilteredNotes.Count == 0;
    public bool ShowPinnedShowcase => !IsLoading && SelectedPinFilter == NotePinFilter.All && !HasActiveFilters && PinnedNotes.Count > 0;
    public bool ShowNotesList => !IsLoading && FilteredNotes.Count > 0;
    public bool ShowDiscoveryBar => !IsLoading;

    public string TotalCountDisplay => Summary.TotalCount.ToString();
    public string PinnedCountDisplay => Summary.PinnedCount.ToString();
    public string CourseLinkedCountDisplay => Summary.CourseLinkedCount.ToString();
    public string IndependentCountDisplay => Summary.IndependentCount.ToString();

    public string NoteCountBadgeText =>
        Summary.TotalCount == FilteredNotes.Count
            ? $"{Summary.TotalCount} {(Summary.TotalCount == 1 ? "Note" : "Notes")}"
            : $"Showing {FilteredNotes.Count} of {Summary.TotalCount}";

    public string EditorTitle => IsEditMode ? "Edit Study Note" : "Create New Note";
    public string EditorModeBadge => IsEditMode ? "Edit Mode" : "New Note";
    public string EditorPinButtonLabel => IsPinnedInput ? "Pinned to Top" : "Pin This Note";
    public string SaveButtonLabel => IsSaving
        ? "Saving..."
        : IsEditMode ? "Save Changes" : "Save Note";

    public string DeleteConfirmMessage => _pendingDeleteItem is null
        ? string.Empty
        : $"Delete note \"{_pendingDeleteItem.Title}\" ({_pendingDeleteItem.CourseCode})?";

    public SelectionOption<int?> SelectedEditorCourse
    {
        get => _selectedEditorCourse;
        set
        {
            if (value is not null && SetProperty(ref _selectedEditorCourse, value))
            {
                CourseError = null;
                OnPropertyChanged(nameof(HasUnsavedChanges));
            }
        }
    }

    public string TitleInput
    {
        get => _titleInput;
        set
        {
            if (SetProperty(ref _titleInput, value ?? string.Empty))
            {
                TitleError = null;
                OnPropertyChanged(nameof(HasUnsavedChanges));
            }
        }
    }

    public string ContentInput
    {
        get => _contentInput;
        set
        {
            if (SetProperty(ref _contentInput, value ?? string.Empty))
            {
                ContentError = null;
                OnPropertyChanged(nameof(HasUnsavedChanges));
            }
        }
    }

    public string TagsInput
    {
        get => _tagsInput;
        set
        {
            if (SetProperty(ref _tagsInput, value ?? string.Empty))
            {
                TagsError = null;
                OnPropertyChanged(nameof(HasUnsavedChanges));
            }
        }
    }

    public SelectionOption<string?> SelectedTagFilter
    {
        get => _selectedTagFilter;
        set
        {
            if (value is not null && SetProperty(ref _selectedTagFilter, value))
            {
                OnPropertyChanged(nameof(HasActiveFilters));
                ClearFiltersCommand.NotifyCanExecuteChanged();
                TriggerQueryReload();
            }
        }
    }

    public bool IsPinnedInput
    {
        get => _isPinnedInput;
        set
        {
            if (SetProperty(ref _isPinnedInput, value))
            {
                OnPropertyChanged(nameof(EditorPinButtonLabel));
                OnPropertyChanged(nameof(HasUnsavedChanges));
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

    public NotePinFilter SelectedPinFilter
    {
        get => _selectedPinFilter;
        set
        {
            if (SetProperty(ref _selectedPinFilter, value))
            {
                OnPropertyChanged(nameof(IsAllPinFilterSelected));
                OnPropertyChanged(nameof(IsPinnedFilterSelected));
                OnPropertyChanged(nameof(IsUnpinnedFilterSelected));
                OnPropertyChanged(nameof(HasActiveFilters));
                ClearFiltersCommand.NotifyCanExecuteChanged();
                TriggerQueryReload();
            }
        }
    }

    public bool IsAllPinFilterSelected => SelectedPinFilter == NotePinFilter.All;
    public bool IsPinnedFilterSelected => SelectedPinFilter == NotePinFilter.PinnedOnly;
    public bool IsUnpinnedFilterSelected => SelectedPinFilter == NotePinFilter.UnpinnedOnly;

    public SelectionOption<NoteSortOption> SelectedSortOption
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
        SelectedCourseFilter.Value.HasValue ||
        !string.IsNullOrWhiteSpace(SelectedTagFilter.Value) ||
        SelectedPinFilter != NotePinFilter.All;

    public string? CourseError { get => _courseError; private set => SetProperty(ref _courseError, value); }
    public string? TitleError { get => _titleError; private set => SetProperty(ref _titleError, value); }
    public string? ContentError { get => _contentError; private set => SetProperty(ref _contentError, value); }
    public string? TagsError { get => _tagsError; private set => SetProperty(ref _tagsError, value); }
    public IRelayCommand ToggleMarkdownPreviewCommand { get; }
    public IAsyncRelayCommand<NoteListItem> ExportNoteMarkdownCommand { get; }
    public ObservableCollection<AiFlashcardItem> GeneratedFlashcards { get; }
    public bool IsFlashcardsOpen
    {
        get => _isFlashcardsOpen;
        set => SetProperty(ref _isFlashcardsOpen, value);
    }
    public IAsyncRelayCommand<NoteListItem> GenerateFlashcardsCommand { get; }
    public IRelayCommand CloseFlashcardsCommand { get; }

    public async Task GenerateFlashcardsAsync(NoteListItem? note, CancellationToken cancellationToken = default)
    {
        if (note is null || _aiAssistantService is null || IsSaving)
        {
            return;
        }

        IsSaving = true;
        try
        {
            var cards = await _aiAssistantService.GenerateFlashcardsAsync(
                note.Title,
                note.Content,
                useOfflineHeuristicFallback: true,
                cancellationToken);

            GeneratedFlashcards.Clear();
            foreach (var card in cards)
            {
                GeneratedFlashcards.Add(card);
            }

            IsFlashcardsOpen = GeneratedFlashcards.Count > 0;
            ShowSuccess(GeneratedFlashcards.Count > 0
                ? $"Generated {GeneratedFlashcards.Count} active-recall flashcards for \"{note.Title}\"."
                : "Add headings, bullet points, or checklists to generate flashcards from this note.");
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

    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand BeginCreateNoteCommand { get; }
    public IRelayCommand<NoteListItem> ReadNoteCommand { get; }
    public IRelayCommand CloseReaderCommand { get; }
    public IRelayCommand<NoteListItem> BeginEditNoteCommand { get; }
    public IAsyncRelayCommand<NoteListItem> TogglePinCommand { get; }
    public IRelayCommand ToggleEditorPinCommand { get; }
    public IAsyncRelayCommand SaveNoteCommand { get; }
    public IRelayCommand CancelEditorCommand { get; }
    public IRelayCommand ConfirmDiscardCommand { get; }
    public IRelayCommand CancelDiscardCommand { get; }
    public IRelayCommand<NoteListItem> RequestDeleteNoteCommand { get; }
    public IRelayCommand CancelDeleteCommand { get; }
    public IAsyncRelayCommand ConfirmDeleteCommand { get; }
    public IRelayCommand ShowAllNotesFilterCommand { get; }
    public IRelayCommand ShowPinnedNotesFilterCommand { get; }
    public IRelayCommand ShowUnpinnedNotesFilterCommand { get; }
    public bool HasMoreNotes
    {
        get => _hasMoreNotes;
        private set
        {
            if (SetProperty(ref _hasMoreNotes, value))
            {
                LoadMoreNotesCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public IAsyncRelayCommand LoadMoreNotesCommand { get; }
    public IRelayCommand ClearFiltersCommand { get; }

    public Task LoadNotesAsync(CancellationToken cancellationToken = default) =>
        RunLoadAsync(RefreshCoursesAndDataAsync, externalCancellationToken: cancellationToken);

    public override async Task OnNavigatedToAsync(object? parameter = null)
    {
        if (parameter is not int noteId || noteId <= 0)
        {
            return;
        }

        await InitializationTask;
        var match = FilteredNotes.FirstOrDefault(n => n.Id == noteId)
            ?? PinnedNotes.FirstOrDefault(n => n.Id == noteId)
            ?? await _noteService.GetNoteByIdAsync(noteId);
        if (match is not null)
        {
            SelectedNoteReader = match;
        }
    }

    public override bool TryLeavePage(Action continueNavigation)
    {
        ArgumentNullException.ThrowIfNull(continueNavigation);
        if (!HasUnsavedChanges)
        {
            return true;
        }

        _pendingDiscardAction = () =>
        {
            CloseEditorInternal();
            continueNavigation();
        };
        IsDiscardConfirmVisible = true;
        return false;
    }

    public void BeginCreateNote()
    {
        if (HasUnsavedChanges)
        {
            _pendingDiscardAction = OpenCreateEditorInternal;
            IsDiscardConfirmVisible = true;
            return;
        }

        OpenCreateEditorInternal();
    }

    public void BeginEditNote(NoteListItem? item)
    {
        if (item is null)
        {
            return;
        }

        if (HasUnsavedChanges)
        {
            _pendingDiscardAction = () => OpenEditEditorInternal(item);
            IsDiscardConfirmVisible = true;
            return;
        }

        OpenEditEditorInternal(item);
    }

    public void ToggleOrShowReader(NoteListItem? item)
    {
        if (item is null)
        {
            return;
        }

        SelectedNoteReader = SelectedNoteReader?.Id == item.Id ? null : item;
    }

    public void RequestCancelEditor()
    {
        if (HasUnsavedChanges)
        {
            _pendingDiscardAction = CloseEditorInternal;
            IsDiscardConfirmVisible = true;
            return;
        }

        CloseEditorInternal();
    }

    public void ConfirmDiscardChanges()
    {
        IsDiscardConfirmVisible = false;
        var action = _pendingDiscardAction;
        _pendingDiscardAction = null;
        action?.Invoke();
    }

    public async Task<bool> SaveNoteAsync(CancellationToken cancellationToken = default)
    {
        if (IsSaving)
        {
            return false;
        }

        ClearValidationErrors();

        var input = new NoteInput(
            CourseId: SelectedEditorCourse.Value,
            Title: TitleInput,
            Content: ContentInput,
            IsPinned: IsPinnedInput,
            Tags: TagsInput);

        var errors = AcademicValidators.ValidateNote(input);
        if (errors.Count > 0)
        {
            ApplyFieldErrors(errors);
            ShowError("Please complete the required note title and meaningful content before saving.");
            return false;
        }

        IsSaving = true;
        try
        {
            var editedId = _editingNoteId;
            Note saved;
            if (_editingNoteId is { } editId)
            {
                saved = await _noteService.UpdateNoteAsync(editId, input, cancellationToken);
                ShowSuccess($"Updated note \"{saved.Title}\".");
            }
            else
            {
                saved = await _noteService.CreateNoteAsync(input, cancellationToken);
                ShowSuccess($"Saved note \"{saved.Title}\".");
            }

            CloseEditorInternal();
            await RefreshSummariesAndListAsync(cancellationToken);

            if (editedId.HasValue && SelectedNoteReader?.Id == editedId.Value)
            {
                SelectedNoteReader = await _noteService.GetNoteByIdAsync(editedId.Value, cancellationToken);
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

    public async Task TogglePinAsync(NoteListItem? item, CancellationToken cancellationToken = default)
    {
        if (item is null || IsSaving)
        {
            return;
        }

        IsSaving = true;
        try
        {
            var updated = await _noteService.SetNotePinnedAsync(item.Id, !item.IsPinned, cancellationToken);
            await RefreshSummariesAndListAsync(cancellationToken);

            if (SelectedNoteReader?.Id == item.Id)
            {
                SelectedNoteReader = await _noteService.GetNoteByIdAsync(item.Id, cancellationToken);
            }

            ShowSuccess(updated.IsPinned
                ? $"Pinned \"{updated.Title}\" prominently."
                : $"Unpinned \"{updated.Title}\".");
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

    public void RequestDeleteNote(NoteListItem? item)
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
            var deleted = await _noteService.DeleteNoteAsync(target.Id, cancellationToken);

            if (SelectedNoteReader?.Id == target.Id)
            {
                SelectedNoteReader = null;
            }

            if (_editingNoteId == target.Id)
            {
                CloseEditorInternal();
            }

            _pendingDeleteItem = null;
            IsDeleteConfirmVisible = false;
            await RefreshSummariesAndListAsync(cancellationToken);

            if (deleted)
            {
                ShowSuccess($"Deleted note \"{target.Title}\". Linked courses remain untouched.");
                return true;
            }

            ShowError($"Note \"{target.Title}\" was no longer found in SQLite. Notes refreshed.");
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
        _selectedTagFilter = TagFilterOptions[0];
        _selectedPinFilter = NotePinFilter.All;

        OnPropertyChanged(nameof(SearchText));
        OnPropertyChanged(nameof(SelectedCourseFilter));
        OnPropertyChanged(nameof(SelectedTagFilter));
        OnPropertyChanged(nameof(SelectedPinFilter));
        OnPropertyChanged(nameof(IsAllPinFilterSelected));
        OnPropertyChanged(nameof(IsPinnedFilterSelected));
        OnPropertyChanged(nameof(IsUnpinnedFilterSelected));
        OnPropertyChanged(nameof(HasActiveFilters));
        ClearFiltersCommand.NotifyCanExecuteChanged();

        TriggerQueryReload();
    }

    private void OpenCreateEditorInternal()
    {
        ClearValidationErrors();
        FeedbackMessage = null;
        _editingNoteId = null;

        var defaultCourse = SelectedCourseFilter.Value is > 0
            ? EditorCourseOptions.FirstOrDefault(o => o.Value == SelectedCourseFilter.Value) ?? EditorCourseOptions[0]
            : EditorCourseOptions[0];

        _originalCourseId = defaultCourse.Value;
        _originalTitle = string.Empty;
        _originalContent = string.Empty;
        _originalTags = string.Empty;
        _originalIsPinned = false;

        SelectedEditorCourse = defaultCourse;
        TitleInput = string.Empty;
        ContentInput = string.Empty;
        TagsInput = string.Empty;
        IsPinnedInput = false;
        NotifyEditorModeProperties();
        IsEditorOpen = true;
        OnPropertyChanged(nameof(HasUnsavedChanges));
    }

    private void OpenEditEditorInternal(NoteListItem item)
    {
        ClearValidationErrors();
        FeedbackMessage = null;
        _editingNoteId = item.Id;

        var targetCourse = EditorCourseOptions.FirstOrDefault(o => o.Value == item.CourseId) ?? EditorCourseOptions[0];

        _originalCourseId = targetCourse.Value;
        _originalTitle = item.Title;
        _originalContent = item.Content;
        _originalTags = item.Tags;
        _originalIsPinned = item.IsPinned;

        SelectedEditorCourse = targetCourse;
        TitleInput = item.Title;
        ContentInput = item.Content;
        TagsInput = item.Tags;
        IsPinnedInput = item.IsPinned;
        NotifyEditorModeProperties();
        IsEditorOpen = true;
        OnPropertyChanged(nameof(HasUnsavedChanges));
    }

    private void CloseEditorInternal()
    {
        ClearValidationErrors();
        _editingNoteId = null;
        _originalTitle = string.Empty;
        _originalContent = string.Empty;
        _originalTags = string.Empty;
        _originalCourseId = null;
        _originalIsPinned = false;
        NotifyEditorModeProperties();
        IsEditorOpen = false;
        OnPropertyChanged(nameof(HasUnsavedChanges));
    }

    private void TriggerQueryReload(bool resetPage = true)
    {
        if (resetPage)
        {
            ResetToFirstPage();
        }

        _loadedNotesPage = CurrentPage;
        _ = QueryCoordinator.RunAsync(RefreshFilteredListOnlyAsync, ShowError);
    }

    protected override void OnPageChanged() => TriggerQueryReload(resetPage: false);

    public async Task LoadMoreNotesAsync(CancellationToken cancellationToken = default)
    {
        if (!HasMoreNotes || IsLoading || IsSaving || _isLoadingMoreNotes)
        {
            return;
        }

        _isLoadingMoreNotes = true;
        LoadMoreNotesCommand.NotifyCanExecuteChanged();
        try
        {
            var nextPage = _loadedNotesPage + 1;
            var page = await _noteService.GetNotesPageAsync(
                pageNumber: nextPage,
                pageSize: NotesPageSize,
                searchText: SearchText,
                courseFilter: SelectedCourseFilter.Value,
                pinFilter: SelectedPinFilter,
                sortBy: SelectedSortOption.Value,
                tagFilter: SelectedTagFilter.Value,
                cancellationToken: cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            foreach (var note in page.Items)
            {
                if (FilteredNotes.All(existing => existing.Id != note.Id))
                {
                    FilteredNotes.Add(note);
                }
            }

            _loadedNotesPage = page.PageNumber;
            HasMoreNotes = page.HasNextPage;
            OnPropertyChanged(nameof(NoteCountBadgeText));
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
            _isLoadingMoreNotes = false;
            LoadMoreNotesCommand.NotifyCanExecuteChanged();
        }
    }

    private async Task RefreshCoursesAndDataAsync(CancellationToken cancellationToken)
    {
        var courses = await _courseService.GetCoursesAsync(cancellationToken: cancellationToken);
        var currentEditorCourseId = SelectedEditorCourse.Value;
        var currentFilterCourseId = SelectedCourseFilter.Value;

        EditorCourseOptions.Clear();
        EditorCourseOptions.Add(new(null, "Independent Note (No Course)"));
        foreach (var c in courses)
        {
            EditorCourseOptions.Add(new(c.Id, $"{c.CourseCode} — {c.CourseName}"));
        }

        _selectedEditorCourse = EditorCourseOptions.FirstOrDefault(o => o.Value == currentEditorCourseId)
            ?? EditorCourseOptions[0];
        OnPropertyChanged(nameof(SelectedEditorCourse));

        FilterCourseOptions.Clear();
        FilterCourseOptions.Add(new(null, "All Courses"));
        FilterCourseOptions.Add(new(0, "Independent Notes (No Course)"));
        foreach (var c in courses)
        {
            FilterCourseOptions.Add(new(c.Id, $"{c.CourseCode} — {c.CourseName}"));
        }

        _selectedCourseFilter = FilterCourseOptions.FirstOrDefault(f => f.Value == currentFilterCourseId)
            ?? FilterCourseOptions[0];
        OnPropertyChanged(nameof(SelectedCourseFilter));

        await RefreshSummariesAndListAsync(cancellationToken);
    }

    private async Task RefreshSummariesAndListAsync(CancellationToken cancellationToken)
    {
        var (summary, allNotes) = await _noteService.GetNotesOverviewAsync(cancellationToken);
        Summary = summary;

        var currentTag = SelectedTagFilter.Value;
        var distinctTags = allNotes
            .SelectMany(n => n.TagList)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(t => t, StringComparer.OrdinalIgnoreCase)
            .ToList();

        TagFilterOptions.Clear();
        TagFilterOptions.Add(new(null, "All Tags"));
        foreach (var tag in distinctTags)
        {
            TagFilterOptions.Add(new(tag, tag));
        }

        _selectedTagFilter = TagFilterOptions.FirstOrDefault(t => string.Equals(t.Value, currentTag, StringComparison.OrdinalIgnoreCase))
            ?? TagFilterOptions[0];
        OnPropertyChanged(nameof(SelectedTagFilter));

        PinnedNotes.Clear();
        foreach (var pinned in summary.PinnedNotes)
        {
            PinnedNotes.Add(pinned);
        }

        await RefreshFilteredListOnlyAsync(cancellationToken);
    }

    private async Task RefreshFilteredListOnlyAsync(CancellationToken cancellationToken)
    {
        var page = await _noteService.GetNotesPageAsync(
            pageNumber: CurrentPage,
            pageSize: NotesPageSize,
            searchText: SearchText,
            courseFilter: SelectedCourseFilter.Value,
            pinFilter: SelectedPinFilter,
            sortBy: SelectedSortOption.Value,
            tagFilter: SelectedTagFilter.Value,
            cancellationToken: cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        FilteredNotes.Clear();
        foreach (var note in page.Items)
        {
            FilteredNotes.Add(note);
        }

        ApplyPageMetadata(page);
        _loadedNotesPage = page.PageNumber;
        HasMoreNotes = page.HasNextPage;
        OnPropertyChanged(nameof(NoteCountBadgeText));
        NotifyStateProperties();
    }

    private void NotifyStateProperties()
    {
        OnPropertyChanged(nameof(ShowEmptyNotesState));
        OnPropertyChanged(nameof(ShowNoPinnedNotesState));
        OnPropertyChanged(nameof(ShowNoMatchingResultsState));
        OnPropertyChanged(nameof(ShowPinnedShowcase));
        OnPropertyChanged(nameof(ShowNotesList));
        OnPropertyChanged(nameof(ShowDiscoveryBar));
    }

    private void NotifyEditorModeProperties()
    {
        OnPropertyChanged(nameof(IsEditMode));
        OnPropertyChanged(nameof(EditorTitle));
        OnPropertyChanged(nameof(EditorModeBadge));
        OnPropertyChanged(nameof(SaveButtonLabel));
    }

    private void ApplyFieldErrors(IReadOnlyDictionary<string, string> errors)
    {
        CourseError = errors.GetValueOrDefault(nameof(Note.CourseId));
        TitleError = errors.GetValueOrDefault(nameof(Note.Title));
        ContentError = errors.GetValueOrDefault(nameof(Note.Content));
        TagsError = errors.GetValueOrDefault(nameof(Note.Tags));
    }

    private void ClearValidationErrors()
    {
        CourseError = null;
        TitleError = null;
        ContentError = null;
        TagsError = null;
    }

    public async Task<bool> ExportNoteMarkdownAsync(NoteListItem? item, CancellationToken cancellationToken = default)
    {
        if (item is null || _dataExportService is null)
        {
            return false;
        }

        var safeTitle = new string(item.Title.Select(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_' ? ch : '-').ToArray()).Trim('-');
        if (string.IsNullOrWhiteSpace(safeTitle))
        {
            safeTitle = "study-note";
        }

        try
        {
            var md = _dataExportService.BuildNoteMarkdown(item);
            var saved = await _dataExportService.ExportTextWithPickerAsync(
                $"{safeTitle}.md",
                "Export Markdown Note",
                "md",
                "Markdown Document",
                md,
                cancellationToken);
            if (saved)
            {
                ShowSuccess($"Exported \"{item.Title}\" as Markdown (.md).");
            }

            return saved;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception ex)
        {
            ShowError($"Unable to export note as Markdown: {ex.Message}");
            return false;
        }
    }
}
