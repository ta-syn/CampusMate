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

        ValidateAssessmentScoreFields(errors, input.ObtainedMarks, input.MaxMarks, input.WeightPercentage);

        return errors;
    }

    public static AssignmentInput NormalizeAssignment(AssignmentInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var trimmedDescription = NormalizeTypography(input.Description);
        var normalizedStatus = input.Status == AssignmentStatus.Completed
            ? AssignmentStatus.Submitted
            : input.Status;

        var normalizedDueTime = input.DueTime is { } dt
            ? new TimeOnly(dt.Hour, dt.Minute)
            : (TimeOnly?)null;

        return new AssignmentInput(
            CourseId: input.CourseId,
            Title: NormalizeTypography(input.Title),
            Description: string.IsNullOrEmpty(trimmedDescription) ? null : trimmedDescription,
            DueDate: input.DueDate,
            Priority: input.Priority,
            Status: normalizedStatus,
            ObtainedMarks: input.ObtainedMarks is { } marks ? Math.Round(marks, 2) : null,
            MaxMarks: input.MaxMarks is { } max ? Math.Round(max, 2) : null,
            WeightPercentage: input.WeightPercentage is { } weight ? Math.Round(weight, 2) : null,
            DueTime: normalizedDueTime);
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

        if (input.DurationMinutes is { } duration &&
            (duration < ExamMinDurationMinutes || duration > ExamMaxDurationMinutes))
        {
            errors[nameof(Exam.DurationMinutes)] =
                $"Exam duration must be between {ExamMinDurationMinutes} and {ExamMaxDurationMinutes} minutes.";
        }

        ValidateAssessmentScoreFields(errors, input.ObtainedMarks, input.MaxMarks, input.WeightPercentage);

        return errors;
    }

    public static ExamInput NormalizeExam(ExamInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var trimmedLocation = NormalizeTypography(input.Location);
        var trimmedNotes = NormalizeTypography(input.Notes);
        var normalizedStart = input.StartTime is { } st
            ? new TimeOnly(st.Hour, st.Minute)
            : (TimeOnly?)null;

        return new ExamInput(
            CourseId: input.CourseId,
            Title: NormalizeTypography(input.Title),
            ExamType: input.ExamType,
            ExamDate: input.ExamDate,
            Location: string.IsNullOrEmpty(trimmedLocation) ? null : trimmedLocation,
            Notes: string.IsNullOrEmpty(trimmedNotes) ? null : trimmedNotes,
            ObtainedMarks: input.ObtainedMarks is { } marks ? Math.Round(marks, 2) : null,
            MaxMarks: input.MaxMarks is { } max ? Math.Round(max, 2) : null,
            WeightPercentage: input.WeightPercentage is { } weight ? Math.Round(weight, 2) : null,
            StartTime: normalizedStart,
            DurationMinutes: input.DurationMinutes);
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

        var rawTags = input.Tags?.Trim();
        if (!string.IsNullOrEmpty(rawTags) && rawTags.Length > NoteTagsMaxLength)
        {
            errors[nameof(Note.Tags)] = $"Tags cannot exceed {NoteTagsMaxLength} characters.";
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
            IsPinned: input.IsPinned,
            Tags: NoteSnippetHelper.NormalizeTagsString(input.Tags));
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

        if (input.CourseId.HasValue && input.CourseId.Value <= 0)
        {
            errors[nameof(StudyTask.CourseId)] = "Select a valid course link.";
        }

        if (input.AssignmentId.HasValue && input.AssignmentId.Value <= 0)
        {
            errors[nameof(StudyTask.AssignmentId)] = "Select a valid assignment link.";
        }

        if (input.ExamId.HasValue && input.ExamId.Value <= 0)
        {
            errors[nameof(StudyTask.ExamId)] = "Select a valid exam link.";
        }

        if (input.EstimatedMinutes is { } est && (est < 5 || est > 600))
        {
            errors[nameof(StudyTask.EstimatedMinutes)] = "Estimated study minutes must be between 5 and 600.";
        }

        if (!Enum.IsDefined(input.RecurrenceRule))
        {
            errors[nameof(StudyTask.RecurrenceRule)] = "Select a valid recurrence rule.";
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
            IsCompleted: input.IsCompleted,
            CourseId: input.CourseId is > 0 ? input.CourseId : null,
            AssignmentId: input.AssignmentId is > 0 ? input.AssignmentId : null,
            ExamId: input.ExamId is > 0 ? input.ExamId : null,
            EstimatedMinutes: input.EstimatedMinutes,
            RecurrenceRule: Enum.IsDefined(input.RecurrenceRule) ? input.RecurrenceRule : StudyRecurrenceRule.None);
    }

    private static void ValidateAssessmentScoreFields(
        IDictionary<string, string> errors,
        double? obtainedMarks,
        double? maxMarks,
        double? weightPercentage)
    {
        if (maxMarks is { } max && (!double.IsFinite(max) || max <= 0.0 || max > 10000.0))
        {
            errors["MaxMarks"] = "Maximum marks must be greater than 0 (up to 10,000).";
        }

        if (obtainedMarks is { } marks)
        {
            if (!double.IsFinite(marks) || marks < 0.0)
            {
                errors["ObtainedMarks"] = "Obtained marks cannot be negative.";
            }
            else if (!maxMarks.HasValue || maxMarks.Value <= 0.0)
            {
                errors["MaxMarks"] = "Enter maximum marks alongside your obtained score.";
            }
            else if (marks > maxMarks.Value * 1.5)
            {
                errors["ObtainedMarks"] = $"Obtained marks cannot exceed 150% of max marks ({maxMarks.Value:0.##}).";
            }
        }

        if (weightPercentage is { } weight && (!double.IsFinite(weight) || weight < 0.0 || weight > 100.0))
        {
            errors["WeightPercentage"] = "Syllabus weight percentage must be between 0 and 100.";
        }
    }
}
