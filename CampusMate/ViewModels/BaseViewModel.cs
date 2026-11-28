using CommunityToolkit.Mvvm.ComponentModel;

namespace CampusMate.ViewModels;

/// <summary>
/// Common base class for all CampusMate ViewModels.
/// Inherits <see cref="ObservableObject"/> to provide <see cref="System.ComponentModel.INotifyPropertyChanged"/>
/// and helper methods such as <c>SetProperty</c> and <c>OnPropertyChanged</c>.
/// </summary>
public abstract class BaseViewModel : ObservableObject
{
}
