using CampusMate.Models;

namespace CampusMate.ViewModels;

/// <summary>
/// Initial navigation destination ViewModel for Exams.
/// </summary>
public sealed class ExamsViewModel : PageViewModelBase
{
    public ExamsViewModel()
        : base(
            section: AppSection.Exams,
            title: "Exams",
            subtitle: "Quizzes, midterms, finals, and syllabus readiness",
            sectionTag: "EXAMS  ·  INITIAL SHELL",
            description:
                "This workspace is reserved for upcoming exam dates, seat/room details, and " +
                "topic-by-topic preparation checklists.",
            plannedPhase: "a future feature module",
            plannedCapabilities:
            [
                "Manage quizzes, midterms, lab finals, and final exams",
                "Display countdowns, exam rooms, and syllabus topics",
                "Track revision progress ahead of exam dates"
            ])
    {
    }
}
