using CampusMate.Models;

namespace CampusMate.ViewModels;

/// <summary>
/// Initial navigation destination ViewModel for Class Routine.
/// </summary>
public sealed class RoutineViewModel : PageViewModelBase
{
    public RoutineViewModel()
        : base(
            section: AppSection.Routine,
            title: "Class Routine",
            subtitle: "Weekly class timetable, rooms, and lab schedules",
            sectionTag: "CLASS ROUTINE  ·  INITIAL SHELL",
            description:
                "This workspace is reserved for your weekly lecture and lab timetable so you " +
                "can check class timings and room numbers at a glance.",
            plannedPhase: "a future feature module",
            plannedCapabilities:
            [
                "Day-by-day weekly lecture and lab schedule",
                "Room numbers, building names, and time slots",
                "Conflict awareness for overlapping class periods"
            ])
    {
    }
}
