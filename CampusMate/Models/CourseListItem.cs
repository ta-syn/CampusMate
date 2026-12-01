namespace CampusMate.Models;

/// <summary>
/// UI-friendly projection wrapping a persisted <see cref="Course"/> entity with formatted display labels.
/// </summary>
public sealed record CourseListItem
{
    public CourseListItem(Course course, CourseGradeProjection? gradeProjection = null)
    {
        SourceCourse = course;
        Id = course.Id;
        SemesterId = course.SemesterId;
        SemesterName = course.Semester?.Name;
        HasSemester = !string.IsNullOrWhiteSpace(SemesterName);
        CourseCode = course.CourseCode;
        CourseName = course.CourseName;
        CreditHours = course.CreditHours;
        CreditHoursLabel = $"{course.CreditHours:0.#} Credits";
        HasInstructor = !string.IsNullOrWhiteSpace(course.InstructorName);
        InstructorDisplay = HasInstructor ? course.InstructorName! : "Instructor not assigned";
        HasDescription = !string.IsNullOrWhiteSpace(course.Description);
        Description = course.Description ?? string.Empty;
        TargetAttendancePercent = course.TargetAttendancePercent;
        FinalLetterGrade = course.FinalLetterGrade;
        FinalNumericScore = course.FinalNumericScore;
        ConfiguredColorHex = course.ColorHex;
        ColorHex = CourseColorPalette.Resolve(course.ColorHex, course.CourseCode);
        GradeProjection = gradeProjection;
        HasGradeProjection = gradeProjection is not null && !string.IsNullOrWhiteSpace(gradeProjection.LetterGrade);
        GradeBadgeText = gradeProjection?.GradeDisplay ?? "Ungraded";
        GradeBadgeTone = gradeProjection?.GradeTone ?? SemanticTone.Neutral;
        GradeAdvice = gradeProjection?.TargetAdvice ?? "Record scored assignments or exams to track grade.";
        TimestampsSummary =
            $"Added {course.CreatedAt.ToLocalTime():MMM d, yyyy}  ·  " +
            $"Updated {course.UpdatedAt.ToLocalTime():MMM d, yyyy h:mm tt}";
    }

    public Course SourceCourse { get; }
    public int Id { get; }
    public int? SemesterId { get; }
    public string? SemesterName { get; }
    public bool HasSemester { get; }
    public string CourseCode { get; }
    public string CourseName { get; }
    public double CreditHours { get; }
    public string CreditHoursLabel { get; }
    public bool HasInstructor { get; }
    public string InstructorDisplay { get; }
    public bool HasDescription { get; }
    public string Description { get; }
    public double? TargetAttendancePercent { get; }
    public string? FinalLetterGrade { get; }
    public double? FinalNumericScore { get; }
    public string? ConfiguredColorHex { get; }
    public string ColorHex { get; }
    public CourseGradeProjection? GradeProjection { get; }
    public bool HasGradeProjection { get; }
    public string GradeBadgeText { get; }
    public SemanticTone GradeBadgeTone { get; }
    public string GradeAdvice { get; }
    public string TimestampsSummary { get; }
}

/// <summary>
/// Reusable option wrapper pairing an enum value with a readable ComboBox display label.
/// </summary>
public sealed record SelectionOption<T>(T Value, string Label)
{
    public override string ToString() => Label;
}
