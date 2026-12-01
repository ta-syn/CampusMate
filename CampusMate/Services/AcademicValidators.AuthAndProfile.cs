using System;
using System.Collections.Generic;
using System.Linq;
using CampusMate.Models;

namespace CampusMate.Services;

public static partial class AcademicValidators
{
    public static IReadOnlyDictionary<string, string> ValidateStudent(StudentInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = new Dictionary<string, string>(StringComparer.Ordinal);

        var fullName = NormalizeTypography(input.FullName);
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
        else if (!IsValidPersonName(fullName))
        {
            errors[nameof(Student.FullName)] = "Enter a real full name using letters (no numbers or dummy symbols).";
        }

        var studentId = NormalizeTypography(input.StudentId);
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
        else if (!IsValidStudentIdentifier(studentId))
        {
            errors[nameof(Student.StudentId)] =
                "Enter a valid Student ID (e.g., 23-53919-3 or 2023-1-60-001). Dummy or repeated digits are not allowed.";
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
            errors[nameof(Student.Email)] =
                "Enter a valid email address with a real domain (for example, 23-53919-3@student.aiub.edu).";
        }

        var department = NormalizeTypography(input.Department);
        if (string.IsNullOrEmpty(department))
        {
            errors[nameof(Student.Department)] = "Department is required.";
        }
        else if (department.Length > DepartmentMaxLength)
        {
            errors[nameof(Student.Department)] = $"Department cannot exceed {DepartmentMaxLength} characters.";
        }
        else if (!IsValidAcademicLabel(department, minLength: 2, minLetters: 2))
        {
            errors[nameof(Student.Department)] =
                "Enter a valid department name (e.g., CSE or Computer Science & Engineering).";
        }

        var university = NormalizeTypography(input.University);
        if (string.IsNullOrEmpty(university))
        {
            errors[nameof(Student.University)] = "University name is required.";
        }
        else if (university.Length > UniversityMaxLength)
        {
            errors[nameof(Student.University)] = $"University name cannot exceed {UniversityMaxLength} characters.";
        }
        else if (!IsValidAcademicLabel(university, minLength: 2, minLetters: 2))
        {
            errors[nameof(Student.University)] =
                "Enter a valid university name (e.g., American International University-Bangladesh or DU).";
        }

        var semester = NormalizeTypography(input.Semester);
        if (string.IsNullOrEmpty(semester))
        {
            errors[nameof(Student.Semester)] = "Current semester is required.";
        }
        else if (semester.Length > SemesterMaxLength)
        {
            errors[nameof(Student.Semester)] = $"Semester cannot exceed {SemesterMaxLength} characters.";
        }
        else if (!IsValidAcademicLabel(semester, minLength: 3, minLetters: 2))
        {
            errors[nameof(Student.Semester)] = "Enter a valid semester name (e.g., Fall 2026 or 6th Semester).";
        }

        return errors;
    }

    public static StudentInput NormalizeStudent(StudentInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return new StudentInput(
            FullName: NormalizeTypography(input.FullName),
            StudentId: NormalizeTypography(input.StudentId),
            Email: input.Email.Trim(),
            Department: NormalizeTypography(input.Department),
            University: NormalizeTypography(input.University),
            Semester: NormalizeTypography(input.Semester));
    }

    public static IReadOnlyDictionary<string, string> ValidatePasswordPair(
        string? password,
        string? confirmPassword,
        string passwordKey = "Password",
        string confirmKey = "ConfirmPassword")
    {
        var errors = new Dictionary<string, string>(StringComparer.Ordinal);
        var rawPassword = password ?? string.Empty;

        if (string.IsNullOrWhiteSpace(rawPassword))
        {
            errors[passwordKey] = "Password is required.";
        }
        else if (rawPassword.Length < PasswordMinLength)
        {
            errors[passwordKey] = $"Password must be at least {PasswordMinLength} characters.";
        }
        else if (rawPassword.Length > PasswordMaxLength)
        {
            errors[passwordKey] = $"Password cannot exceed {PasswordMaxLength} characters.";
        }
        else if (!rawPassword.Any(char.IsLetter) ||
                 !rawPassword.Any(char.IsDigit) ||
                 rawPassword.Distinct().Count() < 2)
        {
            errors[passwordKey] =
                "Password must include both letters and numbers without repeating a single character.";
        }

        if (!string.Equals(rawPassword, confirmPassword ?? string.Empty, StringComparison.Ordinal))
        {
            errors[confirmKey] = "Passwords do not match.";
        }

        return errors;
    }

    public static IReadOnlyDictionary<string, string> ValidateRegistration(RegisterStudentInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var studentErrors = ValidateStudent(new StudentInput(
            input.FullName,
            input.StudentId,
            input.Email,
            input.Department,
            input.University,
            input.Semester));

        var errors = new Dictionary<string, string>(studentErrors, StringComparer.Ordinal);
        foreach (var pair in ValidatePasswordPair(input.Password, input.ConfirmPassword))
        {
            errors[pair.Key] = pair.Value;
        }

        return errors;
    }

    public static IReadOnlyDictionary<string, string> ValidateLogin(string? identifier, string? password)
    {
        var errors = new Dictionary<string, string>(StringComparer.Ordinal);

        if (string.IsNullOrWhiteSpace(identifier))
        {
            errors["LoginIdentifier"] = "Enter your Student ID or email address.";
        }

        if (string.IsNullOrEmpty(password))
        {
            errors["LoginPassword"] = "Enter your account password.";
        }

        return errors;
    }
}
