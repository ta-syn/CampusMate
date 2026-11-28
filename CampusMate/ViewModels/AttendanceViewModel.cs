using CampusMate.Models;

namespace CampusMate.ViewModels;

/// <summary>
/// Initial navigation destination ViewModel for Attendance.
/// </summary>
public sealed class AttendanceViewModel : PageViewModelBase
{
    public AttendanceViewModel()
        : base(
            section: AppSection.Attendance,
            title: "Attendance",
            subtitle: "Per-course attendance records and threshold alerts",
            sectionTag: "ATTENDANCE  ·  INITIAL SHELL",
            description:
                "This workspace is reserved for logging attended and missed classes so you can " +
                "stay safely above university minimum attendance requirements.",
            plannedPhase: "a future feature module",
            plannedCapabilities:
            [
                "Record present, absent, or excused class sessions",
                "Calculate attendance percentage per course automatically",
                "Highlight courses approaching minimum attendance thresholds"
            ])
    {
    }
}
