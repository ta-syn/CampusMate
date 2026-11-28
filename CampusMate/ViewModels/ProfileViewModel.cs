using CampusMate.Models;

namespace CampusMate.ViewModels;

/// <summary>
/// Initial navigation destination ViewModel for Student Profile.
/// </summary>
public sealed class ProfileViewModel : PageViewModelBase
{
    public ProfileViewModel()
        : base(
            section: AppSection.Profile,
            title: "Student Profile",
            subtitle: "Personal details, university ID, and academic standing",
            sectionTag: "STUDENT PROFILE  ·  INITIAL SHELL",
            description:
                "This workspace is reserved for managing your university profile, department, " +
                "current semester, and personal academic goals.",
            plannedPhase: "a future feature module",
            plannedCapabilities:
            [
                "Student name, university ID, department, and semester details",
                "Academic advisor and emergency contact info",
                "Local persistence via SQLite & Entity Framework Core"
            ])
    {
    }
}
