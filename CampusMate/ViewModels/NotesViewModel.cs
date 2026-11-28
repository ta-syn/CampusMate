using CampusMate.Models;

namespace CampusMate.ViewModels;

/// <summary>
/// Initial navigation destination ViewModel for Notes.
/// </summary>
public sealed class NotesViewModel : PageViewModelBase
{
    public NotesViewModel()
        : base(
            section: AppSection.Notes,
            title: "Notes",
            subtitle: "Course lecture notes, summaries, and quick references",
            sectionTag: "NOTES  ·  INITIAL SHELL",
            description:
                "This workspace is reserved for capturing and organizing study notes, lecture " +
                "highlights, and formula sheets by course.",
            plannedPhase: "a future feature module",
            plannedCapabilities:
            [
                "Create, edit, and search lecture notes locally",
                "Tag notes by course and topic",
                "Pin key exam revision summaries"
            ])
    {
    }
}
