using System;
using System.Collections.Generic;
using CampusMate.Models;
using CampusMate.Services;

namespace CampusMate.ViewModels;

/// <summary>
/// Dashboard ViewModel displaying the welcome greeting alongside clearly labeled
/// sample demonstration data from <see cref="IDashboardPreviewService"/>.
/// </summary>
public sealed class DashboardViewModel : PageViewModelBase
{
    public DashboardViewModel(
        IAppInfoService appInfoService,
        IDashboardPreviewService previewService)
        : base(
            section: AppSection.Dashboard,
            title: $"Welcome to {appInfoService.ApplicationName}",
            subtitle: appInfoService.Subtitle,
            sectionTag: "DEMO PREVIEW · SAMPLE DATA",
            description:
                "Your structured academic overview is ready. Cards below use sample preview data " +
                "and will connect directly to SQLite in Phase 04.",
            plannedPhase: "Master Prompt 04",
            plannedCapabilities:
            [
                "Live course, routine, attendance, and deadline queries from SQLite",
                "Interactive quick-log actions for attendance and study sessions"
            ])
    {
        ArgumentNullException.ThrowIfNull(previewService);

        GreetingHeading = $"Welcome to {appInfoService.ApplicationName}";
        GreetingSubheading = appInfoService.Subtitle;
        CurrentDateLabel = DateTime.Now.ToString("dddd, MMMM d, yyyy");

        SummaryMetrics = previewService.GetSummaryMetrics();
        TodaysSchedule = previewService.GetTodaysSchedule();
        UpcomingTasks = previewService.GetUpcomingTasks();
        AttendanceOverview = previewService.GetAttendanceOverview();
        RecentActivity = previewService.GetRecentActivity();
    }

    public string GreetingHeading { get; }
    public string GreetingSubheading { get; }
    public string CurrentDateLabel { get; }

    public IReadOnlyList<DashboardMetric> SummaryMetrics { get; }
    public IReadOnlyList<ScheduleItem> TodaysSchedule { get; }
    public IReadOnlyList<TaskItem> UpcomingTasks { get; }
    public IReadOnlyList<AttendancePreviewItem> AttendanceOverview { get; }
    public IReadOnlyList<ActivityItem> RecentActivity { get; }
}
