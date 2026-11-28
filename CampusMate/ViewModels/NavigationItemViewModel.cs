using CampusMate.Models;

namespace CampusMate.ViewModels;

/// <summary>
/// Represents a single clickable navigation destination in the application sidebar.
/// </summary>
public sealed class NavigationItemViewModel : BaseViewModel
{
    private bool _isSelected;

    public NavigationItemViewModel(
        AppSection section,
        string title,
        string iconKey,
        string subtitle)
    {
        Section = section;
        Title = title;
        IconKey = iconKey;
        Subtitle = subtitle;
    }

    public AppSection Section { get; }
    public string Title { get; }
    public string IconKey { get; }
    public string Subtitle { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}
