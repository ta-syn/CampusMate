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

    protected WorkspacePageViewModelBase(
        AppSection section,
        string title,
        string subtitle,
        string description)
        : base(section, title, subtitle, description)
    {
        DismissFeedbackCommand = new RelayCommand(ClearFeedback);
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

    protected virtual void OnIsLoadingChanged(bool isLoading)
    {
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
