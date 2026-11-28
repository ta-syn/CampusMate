using System.Collections.Generic;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Provides clearly marked demonstration data for the Phase 03 Dashboard preview.
/// Designed to be replaced cleanly by SQLite-backed services in Phase 04.
/// </summary>
public interface IDashboardPreviewService
{
    IReadOnlyList<DashboardMetric> GetSummaryMetrics();
    IReadOnlyList<ScheduleItem> GetTodaysSchedule();
    IReadOnlyList<TaskItem> GetUpcomingTasks();
    IReadOnlyList<AttendancePreviewItem> GetAttendanceOverview();
    IReadOnlyList<ActivityItem> GetRecentActivity();
}
