using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CampusMate.ViewModels;

/// <summary>
/// Common base class for all CampusMate ViewModels.
/// Inherits <see cref="ObservableObject"/> to provide <see cref="System.ComponentModel.INotifyPropertyChanged"/>
/// and helper methods such as <c>SetProperty</c> and <c>OnPropertyChanged</c>.
/// </summary>
public abstract class BaseViewModel : ObservableObject
{
    /// <summary>
    /// Indicates whether the active ViewModel has uncommitted editor changes that should be warned/confirmed before leaving.
    /// </summary>
    public virtual bool HasPendingUnsavedChanges => false;

    /// <summary>
    /// Gives an active page an opportunity to prompt before discarding unsaved edits.
    /// Returns false when a confirmation dialog was opened and will invoke <paramref name="continueNavigation"/> on confirm.
    /// </summary>
    public virtual bool TryLeavePage(Action continueNavigation) => true;

    /// <summary>
    /// Lifecycle hook invoked by NavigationService when navigating to this ViewModel (with an optional deep-link target parameter).
    /// </summary>
    public virtual Task OnNavigatedToAsync(object? parameter = null) => Task.CompletedTask;

    /// <summary>
    /// Lifecycle hook invoked by NavigationService when another page replaces this ViewModel,
    /// releasing transient event subscriptions and query cancellation tokens without holding root-DI IDisposable references.
    /// </summary>
    public virtual void OnNavigatedFrom()
    {
    }
}
