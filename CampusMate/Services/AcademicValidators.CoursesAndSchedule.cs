using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CampusMate.Models;

namespace CampusMate.Services;

public static partial class AcademicValidators
{
    public static IReadOnlyDictionary<string, string> ValidateCourseForm(
        string? courseCode,
        string? courseName,
        string? creditHoursText,
        string? instructorName,
        string? description,
        out CourseInput? normalizedCourse,
        int? semesterId = null,
        string? targetAttendanceText = null,
        string? finalLetterGrade = null,
        string? finalNumericScoreText = null,
        string? colorHex = null)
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

        double? parsedTarget = null;
        var trimmedTarget = (targetAttendanceText ?? string.Empty).Trim();
        if (!string.IsNullOrEmpty(trimmedTarget))
        {
            if (!TryParseCreditHours(trimmedTarget, out var rawTarget))
            {
                errors[nameof(Course.TargetAttendancePercent)] = "Enter a numeric target percentage (e.g., 80).";
            }
            else
            {
                parsedTarget = rawTarget;
            }
        }

        double? parsedFinalScore = null;
        var trimmedScore = (finalNumericScoreText ?? string.Empty).Trim();
        if (!string.IsNullOrEmpty(trimmedScore))
        {
            if (!TryParseCreditHours(trimmedScore, out var rawScore))
            {
                errors[nameof(Course.FinalNumericScore)] = "Enter a numeric final score (e.g., 91.5).";
            }
            else
            {
                parsedFinalScore = rawScore;
            }
        }

        var candidate = new CourseInput(
            CourseCode: courseCode ?? string.Empty,
            CourseName: courseName ?? string.Empty,
            CreditHours: parsedCredits,
            InstructorName: instructorName,
            Description: description,
            SemesterId: semesterId,
            TargetAttendancePercent: parsedTarget,
            FinalLetterGrade: finalLetterGrade,
            FinalNumericScore: parsedFinalScore,
            ColorHex: colorHex);

        var entityErrors = ValidateCourse(candidate, skipCreditRangeCheck: errors.ContainsKey(nameof(Course.CreditHours)));
        foreach (var pair in entityErrors)
        {
            errors.TryAdd(pair.Key, pair.Value);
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

        ValidateRequiredMeaningfulText(
            errors,
            nameof(Course.CourseCode),
            input.CourseCode,
            CourseCodeMaxLength,
            "Course code is required.",
            $"Course code cannot exceed {CourseCodeMaxLength} characters.",
            "Enter a valid course code (e.g., CSE 3101 or C# 101) using at least 1 letter.",
            minLength: 2,
            minLetters: 1,
            minAlphanumerics: 1);

        ValidateRequiredMeaningfulText(
            errors,
            nameof(Course.CourseName),
            input.CourseName,
            CourseNameMaxLength,
            "Course name is required.",
            $"Course name cannot exceed {CourseNameMaxLength} characters.",
            "Enter a meaningful course name using letters.",
            minLength: 1,
            minLetters: 1,
            minAlphanumerics: 1);

        if (!skipCreditRangeCheck)
        {
            if (!double.IsFinite(input.CreditHours) ||
                input.CreditHours < MinCreditHours ||
                input.CreditHours > MaxCreditHours)
            {
                errors[nameof(Course.CreditHours)] =
                    $"Credit hours must be between {MinCreditHours:0.#} and {MaxCreditHours:0.#}.";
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

        if (input.TargetAttendancePercent is { } target &&
            (!double.IsFinite(target) || target < 50.0 || target > 100.0))
        {
            errors[nameof(Course.TargetAttendancePercent)] =
                "Target attendance must be between 50% and 100%.";
        }

        if (input.FinalNumericScore is { } finalScore &&
            (!double.IsFinite(finalScore) || finalScore < 0.0 || finalScore > 100.0))
        {
            errors[nameof(Course.FinalNumericScore)] =
                "Final numeric score must be between 0 and 100.";
        }

        var letter = input.FinalLetterGrade?.Trim();
        if (!string.IsNullOrEmpty(letter) &&
            (letter.Length > 8 || !letter.Any(char.IsLetter) || !letter.All(ch => char.IsLetter(ch) || ch is '+' or '-')))
        {
            errors[nameof(Course.FinalLetterGrade)] =
                "Enter a valid letter grade (e.g., A+, A, B+, or F).";
        }

        var color = input.ColorHex?.Trim();
        if (!string.IsNullOrEmpty(color) && !CourseColorPalette.IsValidHex(color))
        {
            errors[nameof(Course.ColorHex)] =
                "Enter a valid hex color code (e.g., #0EA5E9).";
        }

        return errors;
    }

    public static CourseInput NormalizeCourse(CourseInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var trimmedInstructor = NormalizeTypography(input.InstructorName);
        var trimmedDescription = NormalizeTypography(input.Description);
        var trimmedLetter = NormalizeTypography(input.FinalLetterGrade).ToUpperInvariant();
        var trimmedColor = input.ColorHex?.Trim().ToUpperInvariant();

        return new CourseInput(
            CourseCode: NormalizeTypography(input.CourseCode),
            CourseName: NormalizeTypography(input.CourseName),
            CreditHours: Math.Round(input.CreditHours, 2),
            InstructorName: string.IsNullOrEmpty(trimmedInstructor) ? null : trimmedInstructor,
            Description: string.IsNullOrEmpty(trimmedDescription) ? null : trimmedDescription,
            SemesterId: input.SemesterId is > 0 ? input.SemesterId : null,
            TargetAttendancePercent: input.TargetAttendancePercent is { } target ? Math.Round(target, 1) : null,
            FinalLetterGrade: string.IsNullOrEmpty(trimmedLetter) ? null : trimmedLetter,
            FinalNumericScore: input.FinalNumericScore is { } score ? Math.Round(score, 2) : null,
            ColorHex: string.IsNullOrEmpty(trimmedColor) ? null : trimmedColor);
    }

    public static bool TryParseCreditHours(string text, out double value)
    {
        if (double.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value))
        {
            return true;
        }

        return double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value);
    }

    public static IReadOnlyDictionary<string, string> ValidateClassScheduleForm(
        int? courseId,
        DayOfWeek? dayOfWeek,
        TimeSpan? startTime,
        TimeSpan? endTime,
        string? room,
        out ClassScheduleInput? normalized,
        AttendanceSessionType sessionKind = AttendanceSessionType.Lecture)
    {
        var errors = new Dictionary<string, string>(StringComparer.Ordinal);

        if (!courseId.HasValue || courseId.Value <= 0)
        {
            errors[nameof(ClassSchedule.CourseId)] = "Select a course for this class schedule.";
        }

        if (!dayOfWeek.HasValue || !Enum.IsDefined(dayOfWeek.Value))
        {
            errors[nameof(ClassSchedule.DayOfWeek)] = "Select a valid weekday.";
        }

        if (!startTime.HasValue)
        {
            errors[nameof(ClassSchedule.StartTime)] = "Start time is required.";
        }

        if (!endTime.HasValue)
        {
            errors[nameof(ClassSchedule.EndTime)] = "End time is required.";
        }

        var startOnly = startTime.HasValue ? TimeOnly.FromTimeSpan(NormalizeMinutePrecision(startTime.Value)) : default;
        var endOnly = endTime.HasValue ? TimeOnly.FromTimeSpan(NormalizeMinutePrecision(endTime.Value)) : default;

        if (startTime.HasValue && endTime.HasValue && endOnly <= startOnly)
        {
            errors[nameof(ClassSchedule.EndTime)] = "End time must be later than start time.";
        }

        var trimmedRoom = (room ?? string.Empty).Trim();
        ValidateRequiredMeaningfulText(
            errors,
            nameof(ClassSchedule.Room),
            trimmedRoom,
            ScheduleRoomMaxLength,
            "Classroom / room is required (e.g., Room 402).",
            $"Room cannot exceed {ScheduleRoomMaxLength} characters.",
            "Enter a valid classroom or room identifier (e.g., Room 402).",
            minLength: 2,
            minLetters: 0,
            minAlphanumerics: 2);

        if (errors.Count == 0 && courseId.HasValue && dayOfWeek.HasValue)
        {
            normalized = new ClassScheduleInput(
                CourseId: courseId.Value,
                DayOfWeek: dayOfWeek.Value,
                StartTime: startOnly,
                EndTime: endOnly,
                Room: trimmedRoom,
                SessionKind: Enum.IsDefined(sessionKind) ? sessionKind : AttendanceSessionType.Lecture);
        }
        else
        {
            normalized = null;
        }

        return errors;
    }

    public static IReadOnlyDictionary<string, string> ValidateClassSchedule(ClassScheduleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = new Dictionary<string, string>(StringComparer.Ordinal);

        if (input.CourseId <= 0)
        {
            errors[nameof(ClassSchedule.CourseId)] = "Select a course for this class schedule.";
        }

        if (!Enum.IsDefined(input.DayOfWeek))
        {
            errors[nameof(ClassSchedule.DayOfWeek)] = "Select a valid weekday.";
        }

        var normalizedStart = new TimeOnly(input.StartTime.Hour, input.StartTime.Minute);
        var normalizedEnd = new TimeOnly(input.EndTime.Hour, input.EndTime.Minute);
        if (normalizedEnd <= normalizedStart)
        {
            errors[nameof(ClassSchedule.EndTime)] = "End time must be later than start time.";
        }

        ValidateRequiredMeaningfulText(
            errors,
            nameof(ClassSchedule.Room),
            input.Room,
            ScheduleRoomMaxLength,
            "Classroom / room is required.",
            $"Room cannot exceed {ScheduleRoomMaxLength} characters.",
            "Enter a valid classroom or room identifier (e.g., Room 402).",
            minLength: 2,
            minLetters: 0,
            minAlphanumerics: 2);

        return errors;
    }

    public static ClassScheduleInput NormalizeClassSchedule(ClassScheduleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return new ClassScheduleInput(
            CourseId: input.CourseId,
            DayOfWeek: input.DayOfWeek,
            StartTime: new TimeOnly(input.StartTime.Hour, input.StartTime.Minute),
            EndTime: new TimeOnly(input.EndTime.Hour, input.EndTime.Minute),
            Room: NormalizeTypography(input.Room),
            SessionKind: Enum.IsDefined(input.SessionKind) ? input.SessionKind : AttendanceSessionType.Lecture);
    }

    public static IReadOnlyDictionary<string, string> ValidateAttendance(AttendanceInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = new Dictionary<string, string>(StringComparer.Ordinal);

        if (input.CourseId <= 0)
        {
            errors[nameof(Attendance.CourseId)] = "Select a course before marking attendance.";
        }

        var maxAllowedDate = DateOnly.FromDateTime(DateTime.Today).AddYears(1);
        if (input.ClassDate == default || input.ClassDate.Year < 2000 || input.ClassDate > maxAllowedDate)
        {
            errors[nameof(Attendance.ClassDate)] = "Enter a valid class date (from year 2000 up to one year ahead).";
        }

        if (input.Status is not (AttendanceStatus.Present or AttendanceStatus.Absent or AttendanceStatus.Late or AttendanceStatus.Excused))
        {
            errors[nameof(Attendance.Status)] = "Attendance status must be Present, Absent, Late, or Excused.";
        }

        if (!Enum.IsDefined(input.SessionType))
        {
            errors[nameof(Attendance.SessionType)] = "Select a valid session type (Regular, Lecture, Lab, or Tutorial).";
        }

        var remarks = input.Remarks?.Trim();
        if (!string.IsNullOrEmpty(remarks) && remarks.Length > AttendanceRemarksMaxLength)
        {
            errors[nameof(Attendance.Remarks)] = $"Remarks cannot exceed {AttendanceRemarksMaxLength} characters.";
        }

        return errors;
    }

    public static AttendanceInput NormalizeAttendance(AttendanceInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var trimmedRemarks = NormalizeTypography(input.Remarks);
        return new AttendanceInput(
            CourseId: input.CourseId,
            ClassDate: input.ClassDate,
            Status: input.Status,
            Remarks: string.IsNullOrEmpty(trimmedRemarks) ? null : trimmedRemarks,
            SessionType: Enum.IsDefined(input.SessionType) ? input.SessionType : AttendanceSessionType.Regular);
    }

    public static IReadOnlyDictionary<string, string> ValidateSemester(SemesterInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = new Dictionary<string, string>(StringComparer.Ordinal);
        var name = NormalizeTypography(input.Name);

        if (string.IsNullOrEmpty(name))
        {
            errors[nameof(Semester.Name)] = "Semester name is required (e.g., Fall 2026).";
        }
        else if (name.Length > SemesterMaxLength)
        {
            errors[nameof(Semester.Name)] = $"Semester name cannot exceed {SemesterMaxLength} characters.";
        }
        else if (!IsValidAcademicLabel(name, minLength: 3, minLetters: 2))
        {
            errors[nameof(Semester.Name)] = "Enter a valid semester name (e.g., Fall 2026 or Spring 2027).";
        }

        if (input.StartDate.HasValue && input.EndDate.HasValue && input.EndDate.Value < input.StartDate.Value)
        {
            errors[nameof(Semester.EndDate)] = "End date cannot be earlier than start date.";
        }

        return errors;
    }

    public static SemesterInput NormalizeSemester(SemesterInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return new SemesterInput(
            Name: NormalizeTypography(input.Name),
            StartDate: input.StartDate,
            EndDate: input.EndDate,
            IsCurrent: input.IsCurrent,
            IsArchived: input.IsArchived);
    }
}
