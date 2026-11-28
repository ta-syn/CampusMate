using CampusMate.Models;

namespace CampusMate.ViewModels;

/// <summary>
/// Initial navigation destination ViewModel for Study Planner.
/// </summary>
public sealed class StudyPlannerViewModel : PageViewModelBase
{
    public StudyPlannerViewModel()
        : base(
            section: AppSection.StudyPlanner,
            title: "Study Planner",
            subtitle: "Focused study sessions, daily goals, and time blocks",
            sectionTag: "STUDY PLANNER  ·  INITIAL SHELL",
            description:
                "This workspace is reserved for planning focused study sessions around your " +
                "classes, assignments, and upcoming exam dates.",
            plannedPhase: "a future feature module",
            plannedCapabilities:
            [
                "Schedule daily study blocks linked to courses or exams",
                "Track completed study goals and focus streaks",
                "Balance workload across the week"
            ])
    {
    }
}
