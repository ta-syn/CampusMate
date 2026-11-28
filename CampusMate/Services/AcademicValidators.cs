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
    public const double MinCreditHours = 0.5;
    public const double MaxCreditHours = 10.0;

    public const int ScheduleRoomMaxLength = 80;
    public const int AttendanceRemarksMaxLength = 300;

    public const int AssignmentTitleMaxLength = 160;
    public const int AssignmentDescriptionMaxLength = 2000;
    public const int ExamTitleMaxLength = 160;
    public const int ExamLocationMaxLength = 120;
    public const int ExamNotesMaxLength = 1500;

    public const int NoteTitleMaxLength = 160;
    public const int NoteContentMaxLength = 10000;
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
        else if (!IsValidPersonName(fullName))
        {
            errors[nameof(Student.FullName)] = "Enter a real full name using letters (no numbers or dummy symbols).";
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

        var department = (input.Department ?? string.Empty).Trim();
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

        var university = (input.University ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(university))
        {
            errors[nameof(Student.University)] = "University name is required.";
        }
        else if (university.Length > UniversityMaxLength)
        {
            errors[nameof(Student.University)] = $"University name cannot exceed {UniversityMaxLength} characters.";
        }
        else if (!IsValidAcademicLabel(university, minLength: 3, minLetters: 3))
        {
            errors[nameof(Student.University)] =
                "Enter a valid university name (e.g., American International University-Bangladesh or AIUB).";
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
            FullName: input.FullName.Trim(),
            StudentId: input.StudentId.Trim(),
            Email: input.Email.Trim(),
            Department: input.Department.Trim(),
            University: input.University.Trim(),
            Semester: input.Semester.Trim());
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
            "Enter a valid course code (e.g., CSE 3101) using at least 2 letters.",
            minLength: 3,
            minLetters: 2,
            minAlphanumerics: 3);

        ValidateRequiredMeaningfulText(
            errors,
            nameof(Course.CourseName),
            input.CourseName,
            CourseNameMaxLength,
            "Course name is required.",
            $"Course name cannot exceed {CourseNameMaxLength} characters.",
            "Enter a meaningful course name using letters (at least 2 letters).");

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

        if (input.EndTime <= input.StartTime)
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
            Room: input.Room.Trim());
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

        var trimmedRemarks = input.Remarks?.Trim();
        return new AttendanceInput(
            CourseId: input.CourseId,
            ClassDate: input.ClassDate,
            Status: input.Status,
            Remarks: string.IsNullOrEmpty(trimmedRemarks) ? null : trimmedRemarks);
    }

    public static IReadOnlyDictionary<string, string> ValidateAssignment(AssignmentInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = new Dictionary<string, string>(StringComparer.Ordinal);

        if (input.CourseId <= 0)
        {
            errors[nameof(Assignment.CourseId)] = "Select a course for this assignment.";
        }

        ValidateRequiredMeaningfulText(
            errors,
            nameof(Assignment.Title),
            input.Title,
            AssignmentTitleMaxLength,
            "Assignment title is required.",
            $"Title cannot exceed {AssignmentTitleMaxLength} characters.",
            "Enter a meaningful assignment title using letters (at least 2 letters).");

        var description = input.Description?.Trim();
        if (!string.IsNullOrEmpty(description) && description.Length > AssignmentDescriptionMaxLength)
        {
            errors[nameof(Assignment.Description)] =
                $"Description cannot exceed {AssignmentDescriptionMaxLength} characters.";
        }

        var maxAllowedDate = DateOnly.FromDateTime(DateTime.Today).AddYears(10);
        if (input.DueDate == default || input.DueDate.Year < 2000 || input.DueDate > maxAllowedDate)
        {
            errors[nameof(Assignment.DueDate)] = "Select a valid due date (from year 2000 up to 10 years ahead).";
        }

        if (!Enum.IsDefined(input.Priority))
        {
            errors[nameof(Assignment.Priority)] = "Select a valid assignment priority (Low, Medium, or High).";
        }

        if (input.Status is not (AssignmentStatus.Pending or AssignmentStatus.InProgress or AssignmentStatus.Submitted or AssignmentStatus.Completed))
        {
            errors[nameof(Assignment.Status)] = "Select Pending, In Progress, or Submitted (Overdue is calculated automatically).";
        }

        return errors;
    }

    public static AssignmentInput NormalizeAssignment(AssignmentInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var trimmedDescription = input.Description?.Trim();
        var normalizedStatus = input.Status == AssignmentStatus.Completed
            ? AssignmentStatus.Submitted
            : input.Status;

        return new AssignmentInput(
            CourseId: input.CourseId,
            Title: input.Title.Trim(),
            Description: string.IsNullOrEmpty(trimmedDescription) ? null : trimmedDescription,
            DueDate: input.DueDate,
            Priority: input.Priority,
            Status: normalizedStatus);
    }

    public static IReadOnlyDictionary<string, string> ValidateExam(ExamInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = new Dictionary<string, string>(StringComparer.Ordinal);

        if (input.CourseId <= 0)
        {
            errors[nameof(Exam.CourseId)] = "Select a course for this exam.";
        }

        ValidateRequiredMeaningfulText(
            errors,
            nameof(Exam.Title),
            input.Title,
            ExamTitleMaxLength,
            "Exam title is required.",
            $"Exam title cannot exceed {ExamTitleMaxLength} characters.",
            "Enter a meaningful exam title using letters (at least 2 letters).");

        if (!Enum.IsDefined(input.ExamType))
        {
            errors[nameof(Exam.ExamType)] = "Select a valid exam type.";
        }

        var maxAllowedDate = DateOnly.FromDateTime(DateTime.Today).AddYears(10);
        if (input.ExamDate == default || input.ExamDate.Year < 2000 || input.ExamDate > maxAllowedDate)
        {
            errors[nameof(Exam.ExamDate)] = "Select a valid exam date (from year 2000 up to 10 years ahead).";
        }

        var location = input.Location?.Trim();
        if (!string.IsNullOrEmpty(location) && location.Length > ExamLocationMaxLength)
        {
            errors[nameof(Exam.Location)] = $"Location cannot exceed {ExamLocationMaxLength} characters.";
        }

        var notes = input.Notes?.Trim();
        if (!string.IsNullOrEmpty(notes) && notes.Length > ExamNotesMaxLength)
        {
            errors[nameof(Exam.Notes)] = $"Notes cannot exceed {ExamNotesMaxLength} characters.";
        }

        return errors;
    }

    public static ExamInput NormalizeExam(ExamInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var trimmedLocation = input.Location?.Trim();
        var trimmedNotes = input.Notes?.Trim();

        return new ExamInput(
            CourseId: input.CourseId,
            Title: input.Title.Trim(),
            ExamType: input.ExamType,
            ExamDate: input.ExamDate,
            Location: string.IsNullOrEmpty(trimmedLocation) ? null : trimmedLocation,
            Notes: string.IsNullOrEmpty(trimmedNotes) ? null : trimmedNotes);
    }

    public static IReadOnlyDictionary<string, string> ValidateNote(NoteInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = new Dictionary<string, string>(StringComparer.Ordinal);

        if (input.CourseId.HasValue && input.CourseId.Value <= 0)
        {
            errors[nameof(Note.CourseId)] = "Select a valid course or choose Independent Note.";
        }

        ValidateRequiredMeaningfulText(
            errors,
            nameof(Note.Title),
            input.Title,
            NoteTitleMaxLength,
            "Note title is required.",
            $"Note title cannot exceed {NoteTitleMaxLength} characters.",
            "Enter a meaningful note title using letters (at least 2 letters).");

        var content = (input.Content ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(content))
        {
            errors[nameof(Note.Content)] = "Note content is required.";
        }
        else if (!content.Any(char.IsLetterOrDigit))
        {
            errors[nameof(Note.Content)] = "Note content must contain meaningful text (letters or numbers).";
        }
        else if (content.Length > NoteContentMaxLength)
        {
            errors[nameof(Note.Content)] = $"Note content cannot exceed {NoteContentMaxLength} characters.";
        }

        return errors;
    }

    public static NoteInput NormalizeNote(NoteInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return new NoteInput(
            CourseId: input.CourseId is > 0 ? input.CourseId : null,
            Title: input.Title.Trim(),
            Content: input.Content.TrimEnd(),
            IsPinned: input.IsPinned);
    }

    public static IReadOnlyDictionary<string, string> ValidateStudyTask(StudyTaskInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = new Dictionary<string, string>(StringComparer.Ordinal);

        ValidateRequiredMeaningfulText(
            errors,
            nameof(StudyTask.Title),
            input.Title,
            StudyTaskTitleMaxLength,
            "Task title is required.",
            $"Task title cannot exceed {StudyTaskTitleMaxLength} characters.",
            "Enter a meaningful task title using letters (at least 2 letters).");

        var description = input.Description?.Trim();
        if (!string.IsNullOrEmpty(description) && description.Length > StudyTaskDescriptionMaxLength)
        {
            errors[nameof(StudyTask.Description)] =
                $"Description cannot exceed {StudyTaskDescriptionMaxLength} characters.";
        }

        if (input.DueDate.HasValue)
        {
            var maxAllowedDate = DateOnly.FromDateTime(DateTime.Today).AddYears(10);
            if (input.DueDate.Value == default || input.DueDate.Value.Year < 2000 || input.DueDate.Value > maxAllowedDate)
            {
                errors[nameof(StudyTask.DueDate)] = "Select a valid target date (from year 2000 up to 10 years ahead).";
            }
        }

        if (!Enum.IsDefined(input.Priority))
        {
            errors[nameof(StudyTask.Priority)] = "Select a valid priority (Low, Medium, or High).";
        }

        return errors;
    }

    public static StudyTaskInput NormalizeStudyTask(StudyTaskInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var trimmedDescription = input.Description?.Trim();
        return new StudyTaskInput(
            Title: input.Title.Trim(),
            Description: string.IsNullOrEmpty(trimmedDescription) ? null : trimmedDescription,
            DueDate: input.DueDate,
            Priority: input.Priority,
            IsCompleted: input.IsCompleted);
    }

    private static TimeSpan NormalizeMinutePrecision(TimeSpan raw)
    {
        var totalMinutes = ((int)raw.TotalMinutes % (24 * 60) + (24 * 60)) % (24 * 60);
        return TimeSpan.FromMinutes(totalMinutes);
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
        int minLetters = 2,
        int minAlphanumerics = 2)
    {
        var value = (rawValue ?? string.Empty).Trim();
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
            ch is '&' or '-' or '.' or '(' or ')' or '/' or ',' or '\'' or '·');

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

        if (studentId.All(char.IsDigit) && studentId.Length < 8)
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
}