using CampusMate.Models;

namespace CampusMate.Models;

/// <summary>
/// UI-friendly projection wrapping a persisted <see cref="Course"/> entity with formatted display labels.
/// </summary>
public sealed record CourseListItem
{
    public CourseListItem(Course course)
    {
        SourceCourse = course;
        Id = course.Id;
        CourseCode = course.CourseCode;
        CourseName = course.CourseName;
        CreditHours = course.CreditHours;
        CreditHoursLabel = $"{course.CreditHours:0.#} Credits";
        HasInstructor = !string.IsNullOrWhiteSpace(course.InstructorName);
        InstructorDisplay = HasInstructor ? course.InstructorName! : "Instructor not assigned";
        HasDescription = !string.IsNullOrWhiteSpace(course.Description);
        Description = course.Description ?? string.Empty;
        TimestampsSummary =
            $"Added {course.CreatedAt.ToLocalTime():MMM d, yyyy}  ·  " +
            $"Updated {course.UpdatedAt.ToLocalTime():MMM d, yyyy h:mm tt}";
    }

    public Course SourceCourse { get; }
    public int Id { get; }
    public string CourseCode { get; }
    public string CourseName { get; }
    public double CreditHours { get; }
    public string CreditHoursLabel { get; }
    public bool HasInstructor { get; }
    public string InstructorDisplay { get; }
    public bool HasDescription { get; }
    public string Description { get; }
    public string TimestampsSummary { get; }
}

/// <summary>
/// Reusable option wrapper pairing an enum value with a readable ComboBox display label.
/// </summary>
public sealed record SelectionOption<T>(T Value, string Label)
{
    public override string ToString() => Label;
}