using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Exports academic workspaces into clean portable formats: RFC-5545 `.ics` calendars,
/// Markdown `.md` notes, `.csv` spreadsheets, and printable `.html` academic reports.
/// </summary>
public interface IDataExportService
{
    string BuildCoursesCsv(IReadOnlyList<CourseListItem> courses);

    string BuildAttendanceCsv(IReadOnlyList<CourseAttendanceSummary> summaries);

    string BuildAssignmentsCsv(IReadOnlyList<AssignmentListItem> assignments);

    string BuildNoteMarkdown(NoteListItem note);

    string BuildAcademicReportHtml(
        Student? student,
        Semester? activeSemester,
        GpaSummaryMetrics gpaSummary,
        IReadOnlyList<CourseListItem> courses,
        IReadOnlyList<ClassScheduleItem> schedules,
        IReadOnlyList<AssignmentListItem> assignments,
        IReadOnlyList<ExamListItem> exams);

    Task<bool> ExportTextWithPickerAsync(
        string suggestedFileName,
        string dialogTitle,
        string extension,
        string fileTypeLabel,
        string content,
        CancellationToken cancellationToken = default);

    Task<string?> PickSaveFilePathAsync(
        string suggestedFileName,
        string dialogTitle,
        string extension,
        string fileTypeLabel,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<string?>(null);

    Task<string?> PickOpenFilePathAsync(
        string dialogTitle,
        string extension,
        string fileTypeLabel,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<string?>(null);
}
