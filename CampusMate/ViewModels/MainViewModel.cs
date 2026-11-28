namespace CampusMate.ViewModels;

/// <summary>
/// ViewModel for the initial CampusMate welcome window.
/// </summary>
public partial class MainViewModel : ViewModelBase
{
    public string WindowTitle => "CampusMate";

    public string BadgeText => "PHASE 01  ·  INITIAL FOUNDATION";

    public string Heading => "Welcome to CampusMate";

    public string Subtitle => "Your Personal University Life Manager";

    public string Description =>
        "CampusMate is a desktop workspace built to help university students organize " +
        "their academic profile, courses, class routines, attendance, assignments, exams, " +
        "notes, and study activities.";

    public string FooterNote => "Built with C#, .NET 10 LTS, and Avalonia UI (MVVM)";
}
