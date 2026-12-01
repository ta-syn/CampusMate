using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Mail;

namespace CampusMate.Services;

/// <summary>
/// Centralizes validation and normalization rules across Student Profile, Authentication, Course,
/// Class Routine, Attendance, Assignment, Exam, Note, and Study Task inputs so ViewModels (UI feedback)
/// and Services (persistence safety) enforce the exact same rules.
/// </summary>
public static partial class AcademicValidators
{
    public const int FullNameMaxLength = 120;
    public const int StudentIdMinLength = 5;
    public const int StudentIdMaxLength = 40;
    public const int EmailMaxLength = 160;
    public const int DepartmentMaxLength = 100;
    public const int UniversityMaxLength = 150;
    public const int SemesterMaxLength = 60;
    public const int PasswordMinLength = 6;
    public const int PasswordMaxLength = 100;

    public const int CourseCodeMaxLength = 24;
    public const int CourseNameMaxLength = 140;
    public const int InstructorNameMaxLength = 120;
    public const int CourseDescriptionMaxLength = 1000;
    public const int CourseColorHexMaxLength = 16;
    public const double MinCreditHours = 0.0;
    public const double MaxCreditHours = 10.0;

    public const int ScheduleRoomMaxLength = 80;
    public const int AttendanceRemarksMaxLength = 300;

    public const int AssignmentTitleMaxLength = 160;
    public const int AssignmentDescriptionMaxLength = 2000;
    public const int ExamTitleMaxLength = 160;
    public const int ExamLocationMaxLength = 120;
    public const int ExamNotesMaxLength = 1500;
    public const int ExamMinDurationMinutes = 5;
    public const int ExamMaxDurationMinutes = 600;

    public const int NoteTitleMaxLength = 160;
    public const int NoteContentMaxLength = 100000;
    public const int NoteTagsMaxLength = 500;
    public const int StudyTaskTitleMaxLength = 160;
    public const int StudyTaskDescriptionMaxLength = 1000;
    public const string LikeEscapeCharacter = "\\";

    /// <summary>
    /// Escapes SQL LIKE special wildcards (\, %, _) so user search terms such as "100%" or "CSE_3101"
    /// match literal characters rather than unintended wildcards.
    /// </summary>
    public static string BuildContainsLikePattern(string searchText)
    {
        ArgumentNullException.ThrowIfNull(searchText);
        var escaped = searchText.Trim()
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
        return $"%{escaped}%";
    }

    private static TimeSpan NormalizeMinutePrecision(TimeSpan raw)
    {
        var totalMinutes = Math.Clamp((int)raw.TotalMinutes, 0, (24 * 60) - 1);
        return TimeSpan.FromMinutes(totalMinutes);
    }

    private static string NormalizeTypography(string? rawValue)
    {
        if (string.IsNullOrEmpty(rawValue))
        {
            return string.Empty;
        }

        return rawValue
            .Replace('\u2018', '\'')
            .Replace('\u2019', '\'')
            .Replace('\u201C', '"')
            .Replace('\u201D', '"')
            .Replace('\u00A0', ' ')
            .Trim();
    }

    private static void ValidateRequiredMeaningfulText(
        IDictionary<string, string> errors,
        string key,
        string? rawValue,
        int maxLength,
        string requiredMessage,
        string tooLongMessage,
        string invalidContentMessage,
        int minLength = 2,
        int minLetters = 1,
        int minAlphanumerics = 1)
    {
        var value = NormalizeTypography(rawValue);
        if (string.IsNullOrEmpty(value))
        {
            errors[key] = requiredMessage;
        }
        else if (value.Length > maxLength)
        {
            errors[key] = tooLongMessage;
        }
        else if (value.Length < minLength ||
                 value.Count(char.IsLetter) < minLetters ||
                 value.Count(char.IsLetterOrDigit) < minAlphanumerics)
        {
            errors[key] = invalidContentMessage;
        }
    }

    private static bool IsAllowedIdentifierChar(char ch) =>
        char.IsLetterOrDigit(ch) || ch is '-' or '_' or '.' or '/';

    private static bool IsCombiningMark(char ch) =>
        CharUnicodeInfo.GetUnicodeCategory(ch) is
            UnicodeCategory.NonSpacingMark or
            UnicodeCategory.SpacingCombiningMark;

    private static bool IsValidPersonName(string fullName) =>
        fullName.Length >= 2 &&
        fullName.Count(char.IsLetter) >= 2 &&
        !fullName.Any(char.IsDigit) &&
        fullName.All(ch => char.IsLetter(ch) || IsCombiningMark(ch) || char.IsWhiteSpace(ch) || ch is '.' or '-' or '\'');

    private static bool IsValidAcademicLabel(string value, int minLength, int minLetters) =>
        value.Length >= minLength &&
        value.Count(char.IsLetter) >= minLetters &&
        value.All(ch =>
            char.IsLetterOrDigit(ch) ||
            IsCombiningMark(ch) ||
            char.IsWhiteSpace(ch) ||
            ch is '&' or '-' or '.' or '(' or ')' or '/' or ',' or '\'' or '·' or '#' or '+');

    private static bool IsValidStudentIdentifier(string studentId)
    {
        if (!char.IsLetterOrDigit(studentId[0]) || !char.IsLetterOrDigit(studentId[^1]))
        {
            return false;
        }

        if (!studentId.All(IsAllowedIdentifierChar))
        {
            return false;
        }

        for (var i = 1; i < studentId.Length; i++)
        {
            if (!char.IsLetterOrDigit(studentId[i]) && !char.IsLetterOrDigit(studentId[i - 1]))
            {
                return false;
            }
        }

        var alphanumerics = studentId.Where(char.IsLetterOrDigit).ToArray();
        if (alphanumerics.Length < 4 || alphanumerics.Distinct().Count() < 2)
        {
            return false;
        }

        if (studentId.All(char.IsDigit) && studentId.Length < StudentIdMinLength)
        {
            return false;
        }

        return true;
    }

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

        var localPart = email[..atIndex];
        var domain = email[(atIndex + 1)..];
        if (localPart.StartsWith('.') ||
            localPart.EndsWith('.') ||
            localPart.Contains("..", StringComparison.Ordinal) ||
            !localPart.Any(char.IsLetterOrDigit))
        {
            return false;
        }

        if (domain.StartsWith('.') ||
            domain.EndsWith('.') ||
            domain.Contains("..", StringComparison.Ordinal))
        {
            return false;
        }

        var labels = domain.Split('.');
        if (labels.Length < 2)
        {
            return false;
        }

        foreach (var label in labels)
        {
            if (string.IsNullOrEmpty(label) ||
                !char.IsLetterOrDigit(label[0]) ||
                !char.IsLetterOrDigit(label[^1]) ||
                !label.All(ch => char.IsLetterOrDigit(ch) || ch == '-'))
            {
                return false;
            }
        }

        var tld = labels[^1];
        if (tld.Length < 2 || !tld.All(char.IsAsciiLetter))
        {
            return false;
        }

        return MailAddress.TryCreate(email, out var parsed) &&
               string.Equals(parsed.Address, email, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Parses optional numeric score and syllabus weight fields shared by Assignment and Exam forms.
    /// </summary>
    public static Dictionary<string, string> ParseAssessmentScoreInputs(
        string? obtainedText,
        string? maxText,
        string? weightText,
        out double? obtainedMarks,
        out double? maxMarks,
        out double? weightPercentage)
    {
        var errors = new Dictionary<string, string>(StringComparer.Ordinal);
        obtainedMarks = ParseOptionalNumeric(obtainedText, "ObtainedMarks", "Enter a numeric score (e.g., 18.5).", errors);
        maxMarks = ParseOptionalNumeric(maxText, "MaxMarks", "Enter numeric maximum marks (e.g., 20).", errors);
        weightPercentage = ParseOptionalNumeric(weightText, "WeightPercentage", "Enter numeric weight percentage (0–100).", errors);
        return errors;
    }

    private static double? ParseOptionalNumeric(
        string? raw,
        string errorKey,
        string errorMessage,
        IDictionary<string, string> errors)
    {
        var trimmed = (raw ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        if (TryParseCreditHours(trimmed, out var parsed))
        {
            return parsed;
        }

        errors[errorKey] = errorMessage;
        return null;
    }
}
