using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Mail;
using CampusMate.Data;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Centralizes validation and normalization rules for Student Profile and Course inputs
/// so ViewModels (UI feedback) and Services (persistence safety) enforce the exact same rules.
/// </summary>
public static class AcademicValidators
{
    public const int FullNameMaxLength = 120;
    public const int StudentIdMinLength = 3;
    public const int StudentIdMaxLength = 40;
    public const int EmailMaxLength = 160;
    public const int DepartmentMaxLength = 100;
    public const int UniversityMaxLength = 150;
    public const int SemesterMaxLength = 60;

    public const int CourseCodeMaxLength = 24;
    public const int CourseNameMaxLength = 140;
    public const int InstructorNameMaxLength = 120;
    public const int CourseDescriptionMaxLength = 1000;
    public const double MinCreditHours = 0.5;
    public const double MaxCreditHours = 10.0;

    public static IReadOnlyDictionary<string, string> ValidateStudent(StudentInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = new Dictionary<string, string>(StringComparer.Ordinal);

        var fullName = (input.FullName ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(fullName))
        {
            errors[nameof(Student.FullName)] = "Full name is required.";
        }
        else if (fullName.Length < 2)
        {
            errors[nameof(Student.FullName)] = "Full name must be at least 2 characters.";
        }
        else if (fullName.Length > FullNameMaxLength)
        {
            errors[nameof(Student.FullName)] = $"Full name cannot exceed {FullNameMaxLength} characters.";
        }

        var studentId = (input.StudentId ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(studentId))
        {
            errors[nameof(Student.StudentId)] = "Student ID is required.";
        }
        else if (studentId.Length < StudentIdMinLength)
        {
            errors[nameof(Student.StudentId)] = $"Student ID must be at least {StudentIdMinLength} characters.";
        }
        else if (studentId.Length > StudentIdMaxLength)
        {
            errors[nameof(Student.StudentId)] = $"Student ID cannot exceed {StudentIdMaxLength} characters.";
        }
        else if (!studentId.All(IsAllowedIdentifierChar))
        {
            errors[nameof(Student.StudentId)] = "Student ID may only contain letters, digits, '-', '_', '.', or '/'.";
        }

        var email = (input.Email ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(email))
        {
            errors[nameof(Student.Email)] = "Email address is required.";
        }
        else if (email.Length > EmailMaxLength)
        {
            errors[nameof(Student.Email)] = $"Email address cannot exceed {EmailMaxLength} characters.";
        }
        else if (!IsValidEmail(email))
        {
            errors[nameof(Student.Email)] = "Enter a valid email address (for example, name@university.edu).";
        }

        var department = (input.Department ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(department))
        {
            errors[nameof(Student.Department)] = "Department is required.";
        }
        else if (department.Length > DepartmentMaxLength)
        {
            errors[nameof(Student.Department)] = $"Department cannot exceed {DepartmentMaxLength} characters.";
        }

        var university = (input.University ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(university))
        {
            errors[nameof(Student.University)] = "University name is required.";
        }
        else if (university.Length > UniversityMaxLength)
        {
            errors[nameof(Student.University)] = $"University name cannot exceed {UniversityMaxLength} characters.";
        }

        var semester = (input.Semester ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(semester))
        {
            errors[nameof(Student.Semester)] = "Current semester is required.";
        }
        else if (semester.Length > SemesterMaxLength)
        {
            errors[nameof(Student.Semester)] = $"Semester cannot exceed {SemesterMaxLength} characters.";
        }

        return errors;
    }

    public static StudentInput NormalizeStudent(StudentInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return new StudentInput(
            FullName: input.FullName.Trim(),
            StudentId: input.StudentId.Trim(),
            Email: input.Email.Trim(),
            Department: input.Department.Trim(),
            University: input.University.Trim(),
            Semester: input.Semester.Trim());
    }

    public static IReadOnlyDictionary<string, string> ValidateCourseForm(
        string? courseCode,
        string? courseName,
        string? creditHoursText,
        string? instructorName,
        string? description,
        out CourseInput? normalizedCourse)
    {
        var errors = new Dictionary<string, string>(StringComparer.Ordinal);
        double parsedCredits = 0;

        var trimmedCredits = (creditHoursText ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmedCredits))
        {
            errors[nameof(Course.CreditHours)] = "Credit hours value is required.";
        }
        else if (!TryParseCreditHours(trimmedCredits, out parsedCredits))
        {
            errors[nameof(Course.CreditHours)] = "Enter a valid number for credit hours (e.g., 3.0).";
        }

        var candidate = new CourseInput(
            CourseCode: courseCode ?? string.Empty,
            CourseName: courseName ?? string.Empty,
            CreditHours: parsedCredits,
            InstructorName: instructorName,
            Description: description);

        var entityErrors = ValidateCourse(candidate, skipCreditRangeCheck: errors.ContainsKey(nameof(Course.CreditHours)));
        foreach (var pair in entityErrors)
        {
            errors[pair.Key] = pair.Value;
        }

        if (errors.Count == 0)
        {
            normalizedCourse = NormalizeCourse(candidate);
        }
        else
        {
            normalizedCourse = null;
        }

        return errors;
    }

    public static IReadOnlyDictionary<string, string> ValidateCourse(
        CourseInput input,
        bool skipCreditRangeCheck = false)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = new Dictionary<string, string>(StringComparer.Ordinal);

        var code = (input.CourseCode ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(code))
        {
            errors[nameof(Course.CourseCode)] = "Course code is required.";
        }
        else if (code.Length > CourseCodeMaxLength)
        {
            errors[nameof(Course.CourseCode)] = $"Course code cannot exceed {CourseCodeMaxLength} characters.";
        }

        var name = (input.CourseName ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(name))
        {
            errors[nameof(Course.CourseName)] = "Course name is required.";
        }
        else if (name.Length > CourseNameMaxLength)
        {
            errors[nameof(Course.CourseName)] = $"Course name cannot exceed {CourseNameMaxLength} characters.";
        }

        if (!skipCreditRangeCheck)
        {
            if (!double.IsFinite(input.CreditHours) ||
                input.CreditHours <= 0 ||
                input.CreditHours > MaxCreditHours)
            {
                errors[nameof(Course.CreditHours)] =
                    $"Credit hours must be greater than 0 and at most {MaxCreditHours:0.#}.";
            }
        }

        var instructor = input.InstructorName?.Trim();
        if (!string.IsNullOrEmpty(instructor) && instructor.Length > InstructorNameMaxLength)
        {
            errors[nameof(Course.InstructorName)] =
                $"Instructor name cannot exceed {InstructorNameMaxLength} characters.";
        }

        var description = input.Description?.Trim();
        if (!string.IsNullOrEmpty(description) && description.Length > CourseDescriptionMaxLength)
        {
            errors[nameof(Course.Description)] =
                $"Description cannot exceed {CourseDescriptionMaxLength} characters.";
        }

        return errors;
    }

    public static CourseInput NormalizeCourse(CourseInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var trimmedInstructor = input.InstructorName?.Trim();
        var trimmedDescription = input.Description?.Trim();

        return new CourseInput(
            CourseCode: input.CourseCode.Trim(),
            CourseName: input.CourseName.Trim(),
            CreditHours: Math.Round(input.CreditHours, 2),
            InstructorName: string.IsNullOrEmpty(trimmedInstructor) ? null : trimmedInstructor,
            Description: string.IsNullOrEmpty(trimmedDescription) ? null : trimmedDescription);
    }

    public static bool TryParseCreditHours(string text, out double value)
    {
        if (double.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value))
        {
            return true;
        }

        return double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value);
    }

    private static bool IsAllowedIdentifierChar(char ch) =>
        char.IsLetterOrDigit(ch) || ch is '-' or '_' or '.' or '/';

    private static bool IsValidEmail(string email)
    {
        if (email.Any(char.IsWhiteSpace))
        {
            return false;
        }

        var atIndex = email.IndexOf('@');
        if (atIndex <= 0 || atIndex != email.LastIndexOf('@'))
        {
            return false;
        }

        var domain = email[(atIndex + 1)..];
        var dotIndex = domain.IndexOf('.');
        if (dotIndex <= 0 || dotIndex == domain.Length - 1 || domain.EndsWith('.'))
        {
            return false;
        }

        return MailAddress.TryCreate(email, out var parsed) &&
               string.Equals(parsed.Address, email, StringComparison.OrdinalIgnoreCase);
    }
}