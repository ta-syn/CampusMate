using CampusMate.Models;
using CampusMate.Services;

namespace CampusMate.ViewModels;

/// <summary>
/// Initial landing ViewModel for the Dashboard shell (full dashboard arrives in Master Prompt 03).
/// </summary>
public sealed class DashboardViewModel : PageViewModelBase
{
    public DashboardViewModel(IAppInfoService appInfoService)
        : base(
            section: AppSection.Dashboard,
            title: $"Welcome to {appInfoService.ApplicationName}",
            subtitle: appInfoService.Subtitle,
            sectionTag: "DASHBOARD  ·  NAVIGATION SHELL READY",
            description:
                "CampusMate's MVVM architecture, Dependency Injection container, and sidebar " +
                "navigation shell are now active. Use the sidebar on the left to switch across " +
                "every planned academic module.",
            plannedPhase: "Master Prompt 03",
            plannedCapabilities:
            [
                "Today's class schedule & upcoming deadlines overview",
                "Attendance summary & quick academic KPIs",
                "Recent notes and active study focus cards"
            ])
    {
    }
}
