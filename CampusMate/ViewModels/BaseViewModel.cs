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
    /// Lifecycle hook invoked by NavigationService when another page replaces this ViewModel,
    /// releasing transient event subscriptions and query cancellation tokens without holding root-DI IDisposable references.
    /// </summary>
    public virtual void OnNavigatedFrom()
    {
    }
}
