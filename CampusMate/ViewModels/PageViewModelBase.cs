using System.Collections.Generic;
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
        string sectionTag,
        string description,
        string plannedPhase,
        IReadOnlyList<string> plannedCapabilities)
    {
        Section = section;
        Title = title;
        Subtitle = subtitle;
        SectionTag = sectionTag;
        Description = description;
        PlannedPhase = plannedPhase;
        PlannedCapabilities = plannedCapabilities;
    }

    public AppSection Section { get; }
    public string Title { get; }
    public string Subtitle { get; }
    public string SectionTag { get; }
    public string Description { get; }
    public string PlannedPhase { get; }
    public IReadOnlyList<string> PlannedCapabilities { get; }
}
