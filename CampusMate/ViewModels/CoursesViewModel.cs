using CampusMate.Models;

namespace CampusMate.ViewModels;

/// <summary>
/// Initial navigation destination ViewModel for Courses.
/// </summary>
public sealed class CoursesViewModel : PageViewModelBase
{
    public CoursesViewModel()
        : base(
            section: AppSection.Courses,
            title: "Courses",
            subtitle: "Enrolled subjects, credit hours, and instructor details",
            sectionTag: "COURSES  ·  INITIAL SHELL",
            description:
                "This workspace will organize all courses for the active semester, acting as " +
                "the shared reference for routines, attendance, assignments, exams, and notes.",
            plannedPhase: "a future feature module",
            plannedCapabilities:
            [
                "Add, edit, and organize enrolled courses by semester",
                "Track course codes, credit hours, and instructor contacts",
                "Link assignments, exams, and notes to each course"
            ])
    {
    }
}
