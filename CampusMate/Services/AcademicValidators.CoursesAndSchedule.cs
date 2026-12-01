using System;
using System.Collections.Generic;
using System.Globalization;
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

        return errors;
    }

    public static CourseInput NormalizeCourse(CourseInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var trimmedInstructor = NormalizeTypography(input.InstructorName);
        var trimmedDescription = NormalizeTypography(input.Description);

        return new CourseInput(
            CourseCode: NormalizeTypography(input.CourseCode),
            CourseName: NormalizeTypography(input.CourseName),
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

    public static IReadOnlyDictionary<string, string> ValidateClassScheduleForm(
        int? courseId,
        DayOfWeek? dayOfWeek,
        TimeSpan? startTime,
        TimeSpan? endTime,
        string? room,
        out ClassScheduleInput? normalized)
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
                Room: trimmedRoom);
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
            Room: NormalizeTypography(input.Room));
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

        if (input.Status is not (AttendanceStatus.Present or AttendanceStatus.Absent or AttendanceStatus.Late))
        {
            errors[nameof(Attendance.Status)] = "Attendance status must be Present, Absent, or Late.";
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
            Remarks: string.IsNullOrEmpty(trimmedRemarks) ? null : trimmedRemarks);
    }
}
