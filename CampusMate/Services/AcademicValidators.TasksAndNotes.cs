using System;
using System.Collections.Generic;
using System.Linq;
using CampusMate.Models;

namespace CampusMate.Services;

public static partial class AcademicValidators
{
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
            "Enter a meaningful assignment title using letters.",
            minLength: 1,
            minLetters: 1,
            minAlphanumerics: 1);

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

        var trimmedDescription = NormalizeTypography(input.Description);
        var normalizedStatus = input.Status == AssignmentStatus.Completed
            ? AssignmentStatus.Submitted
            : input.Status;

        return new AssignmentInput(
            CourseId: input.CourseId,
            Title: NormalizeTypography(input.Title),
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
            "Enter a meaningful exam title using letters.",
            minLength: 1,
            minLetters: 1,
            minAlphanumerics: 1);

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

        var trimmedLocation = NormalizeTypography(input.Location);
        var trimmedNotes = NormalizeTypography(input.Notes);

        return new ExamInput(
            CourseId: input.CourseId,
            Title: NormalizeTypography(input.Title),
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
            "Enter a meaningful note title using letters.",
            minLength: 1,
            minLetters: 1,
            minAlphanumerics: 1);

        var normalizedContent = (input.Content ?? string.Empty).TrimEnd();
        var trimmedContent = normalizedContent.Trim();
        if (string.IsNullOrEmpty(trimmedContent))
        {
            errors[nameof(Note.Content)] = "Note content is required.";
        }
        else if (!trimmedContent.Any(char.IsLetterOrDigit))
        {
            errors[nameof(Note.Content)] = "Note content must contain meaningful text (letters or numbers).";
        }
        else if (normalizedContent.Length > NoteContentMaxLength)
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
            Title: NormalizeTypography(input.Title),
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
            "Enter a meaningful task title using letters.",
            minLength: 1,
            minLetters: 1,
            minAlphanumerics: 1);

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

        var trimmedDescription = NormalizeTypography(input.Description);
        return new StudyTaskInput(
            Title: NormalizeTypography(input.Title),
            Description: string.IsNullOrEmpty(trimmedDescription) ? null : trimmedDescription,
            DueDate: input.DueDate,
            Priority: input.Priority,
            IsCompleted: input.IsCompleted);
    }
}
