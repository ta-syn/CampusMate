using CampusMate.Models;

namespace CampusMate.ViewModels;

/// <summary>
/// Shared base ViewModel for top-level navigation destination pages.
/// Keeps common shell metadata consistent across sections without duplication.
/// </summary>
public abstract class PageViewModelBase : BaseViewModel
{
    protected PageViewModelBase(
        AppSection section,
        string title,
        string subtitle,
        string description)
    {
        Section = section;
        Title = title;
        Subtitle = subtitle;
        Description = description;
    }

    public AppSection Section { get; }
    public string Title { get; }
    public string Subtitle { get; }
    public string Description { get; }
}
