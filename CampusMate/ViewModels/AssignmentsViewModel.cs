using CampusMate.Models;

namespace CampusMate.ViewModels;

/// <summary>
/// Initial navigation destination ViewModel for Assignments.
/// </summary>
public sealed class AssignmentsViewModel : PageViewModelBase
{
    public AssignmentsViewModel()
        : base(
            section: AppSection.Assignments,
            title: "Assignments",
            subtitle: "Coursework deadlines, priorities, and submission status",
            sectionTag: "ASSIGNMENTS  ·  INITIAL SHELL",
            description:
                "This workspace is reserved for tracking homework, lab reports, and project " +
                "deliverables by course, priority, and due date.",
            plannedPhase: "a future feature module",
            plannedCapabilities:
            [
                "Create assignments linked to courses with due dates",
                "Track status (Pending, In Progress, Submitted)",
                "Filter upcoming and overdue deadlines"
            ])
    {
    }
}
