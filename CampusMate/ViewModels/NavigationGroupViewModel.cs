using System.Collections.Generic;

namespace CampusMate.ViewModels;

/// <summary>
/// Groups related sidebar navigation destinations under a readable section heading.
/// </summary>
public sealed class NavigationGroupViewModel
{
    public NavigationGroupViewModel(string groupTitle, IReadOnlyList<NavigationItemViewModel> items)
    {
        GroupTitle = groupTitle;
        Items = items;
    }

    public string GroupTitle { get; }
    public IReadOnlyList<NavigationItemViewModel> Items { get; }
}
