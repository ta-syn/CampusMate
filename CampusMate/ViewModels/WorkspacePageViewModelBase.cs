using System;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Models;
using CommunityToolkit.Mvvm.Input;

namespace CampusMate.ViewModels;

/// <summary>
/// Shared workspace ViewModel foundation eliminating duplicated loading/saving state,
/// banner feedback, linked page-load cancellation, and filter-query coordination across feature modules.
/// </summary>
public abstract class WorkspacePageViewModelBase : PageViewModelBase
{
    private CancellationTokenSource? _loadCts;
    private bool _isLoading;
    private bool _isSaving;
    private string? _feedbackMessage;
    private SemanticTone _feedbackTone = SemanticTone.Success;
    private int _currentPage = 1;
    private int _totalPages = 1;
    private int _totalFilteredCount;
    private string _pageSummary = "Page 1 of 1";
    private bool _isDiscardConfirmVisible;
    private Action? _pendingDiscardNavigation;

    protected WorkspacePageViewModelBase(
        AppSection section,
        string title,
        string subtitle,
        string description)
        : base(section, title, subtitle, description)
    {
        DismissFeedbackCommand = new RelayCommand(ClearFeedback);
        PreviousPageCommand = new RelayCommand(MoveToPreviousPage, () => HasPreviousPage && !IsLoading);
        NextPageCommand = new RelayCommand(MoveToNextPage, () => HasNextPage && !IsLoading);
        ConfirmDiscardChangesCommand = new RelayCommand(ConfirmDiscardChanges);
        CancelDiscardChangesCommand = new RelayCommand(CancelDiscardChanges);
    }

    protected FilterableQueryCoordinator QueryCoordinator { get; } = new();

    public bool IsLoading
    {
        get => _isLoading;
        protected set
        {
            if (SetProperty(ref _isLoading, value))
            {
                OnIsLoadingChanged(value);
            }
        }
    }

    public bool IsSaving
    {
        get => _isSaving;
        protected set
        {
            if (SetProperty(ref _isSaving, value))
            {
                OnIsSavingChanged(value);
            }
        }
    }

    public string? FeedbackMessage
    {
        get => _feedbackMessage;
        protected set => SetProperty(ref _feedbackMessage, value);
    }

    public SemanticTone FeedbackTone
    {
        get => _feedbackTone;
        protected set => SetProperty(ref _feedbackTone, value);
    }

    public IRelayCommand DismissFeedbackCommand { get; }
    public IRelayCommand PreviousPageCommand { get; }
    public IRelayCommand NextPageCommand { get; }
    public IRelayCommand ConfirmDiscardChangesCommand { get; }
    public IRelayCommand CancelDiscardChangesCommand { get; }

    public bool IsDiscardConfirmVisible
    {
        get => _isDiscardConfirmVisible;
        protected set => SetProperty(ref _isDiscardConfirmVisible, value);
    }

    protected virtual bool IsFormDirty => false;

    protected virtual void DiscardFormChanges()
    {
    }

    public override bool TryLeavePage(Action continueNavigation)
    {
        ArgumentNullException.ThrowIfNull(continueNavigation);
        if (!IsFormDirty)
        {
            return true;
        }

        _pendingDiscardNavigation = continueNavigation;
        IsDiscardConfirmVisible = true;
        return false;
    }

    private void ConfirmDiscardChanges()
    {
        var action = _pendingDiscardNavigation;
        _pendingDiscardNavigation = null;
        IsDiscardConfirmVisible = false;
        DiscardFormChanges();
        action?.Invoke();
    }

    private void CancelDiscardChanges()
    {
        _pendingDiscardNavigation = null;
        IsDiscardConfirmVisible = false;
    }

    public int CurrentPage
    {
        get => _currentPage;
        protected set => SetProperty(ref _currentPage, Math.Max(1, value));
    }

    public int TotalPages
    {
        get => _totalPages;
        protected set => SetProperty(ref _totalPages, Math.Max(1, value));
    }

    public int TotalFilteredCount
    {
        get => _totalFilteredCount;
        protected set => SetProperty(ref _totalFilteredCount, Math.Max(0, value));
    }

    public string PageSummary
    {
        get => _pageSummary;
        protected set => SetProperty(ref _pageSummary, value);
    }

    public bool HasPreviousPage => CurrentPage > 1;
    public bool HasNextPage => CurrentPage < TotalPages;
    public bool IsMultiPage => TotalPages > 1;

    protected void ResetToFirstPage()
    {
        if (CurrentPage != 1)
        {
            CurrentPage = 1;
            NotifyPaginationProperties();
        }
    }

    protected void ApplyPageMetadata<T>(PagedResult<T> page)
    {
        ArgumentNullException.ThrowIfNull(page);
        CurrentPage = page.PageNumber;
        TotalPages = page.TotalPages;
        TotalFilteredCount = page.TotalCount;
        PageSummary = page.PageSummary;
        NotifyPaginationProperties();
    }

    protected virtual void OnPageChanged()
    {
    }

    private void MoveToPreviousPage()
    {
        if (!HasPreviousPage)
        {
            return;
        }

        CurrentPage--;
        NotifyPaginationProperties();
        OnPageChanged();
    }

    private void MoveToNextPage()
    {
        if (!HasNextPage)
        {
            return;
        }

        CurrentPage++;
        NotifyPaginationProperties();
        OnPageChanged();
    }

    private void NotifyPaginationProperties()
    {
        OnPropertyChanged(nameof(HasPreviousPage));
        OnPropertyChanged(nameof(HasNextPage));
        OnPropertyChanged(nameof(IsMultiPage));
        PreviousPageCommand.NotifyCanExecuteChanged();
        NextPageCommand.NotifyCanExecuteChanged();
    }

    protected virtual void OnIsLoadingChanged(bool isLoading)
    {
        PreviousPageCommand.NotifyCanExecuteChanged();
        NextPageCommand.NotifyCanExecuteChanged();
    }

    protected virtual void OnIsSavingChanged(bool isSaving)
    {
    }

    protected void ClearFeedback() => FeedbackMessage = null;

    protected void ShowSuccess(string message)
    {
        FeedbackTone = SemanticTone.Success;
        FeedbackMessage = message;
    }

    protected void ShowError(string message)
    {
        FeedbackTone = SemanticTone.Danger;
        FeedbackMessage = message;
    }

    /// <summary>
    /// Executes an initial/refresh load cleanly with superseding cancellation protection
    /// so overlapping refreshes never reset <see cref="IsLoading"/> prematurely.
    /// </summary>
    protected async Task RunLoadAsync(
        Func<CancellationToken, Task> loadWork,
        Action<DatabaseOperationException>? onDatabaseError = null,
        CancellationToken externalCancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(loadWork);

        var loadCts = new CancellationTokenSource();
        var previous = Interlocked.Exchange(ref _loadCts, loadCts);
        previous?.Cancel();
        previous?.Dispose();

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(loadCts.Token, externalCancellationToken);
        IsLoading = true;
        try
        {
            await loadWork(linkedCts.Token);
        }
        catch (OperationCanceledException) when (loadCts.IsCancellationRequested || externalCancellationToken.IsCancellationRequested)
        {
            // Superseded by a newer refresh request or navigation away.
        }
        catch (DatabaseOperationException ex)
        {
            if (onDatabaseError is not null)
            {
                onDatabaseError(ex);
            }
            else
            {
                ShowError(ex.UserMessage);
            }
        }
        finally
        {
            if (ReferenceEquals(Interlocked.CompareExchange(ref _loadCts, null, loadCts), loadCts) || _loadCts is null)
            {
                IsLoading = false;
            }

            loadCts.Dispose();
        }
    }

    public virtual void RefreshWorkspaceSection()
    {
    }

    public override void OnNavigatedFrom()
    {
        var loadCts = Interlocked.Exchange(ref _loadCts, null);
        loadCts?.Cancel();
        loadCts?.Dispose();
        QueryCoordinator.Cancel();
    }
}
