using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CampusMate.Infrastructure;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Produces RFC-4180 CSVs, YAML-annotated Markdown notes, and printable HTML academic reports,
/// writing via Avalonia <see cref="IStorageProvider"/> save pickers cleanly.
/// </summary>
public sealed class DataExportService : IDataExportService
{
    public string BuildCoursesCsv(IReadOnlyList<CourseListItem> courses)
    {
        ArgumentNullException.ThrowIfNull(courses);

        var sb = new StringBuilder();
        sb.AppendLine("CourseCode,CourseName,Semester,CreditHours,Instructor,TargetAttendancePercent,GradeDisplay,ColorHex");
        foreach (var c in courses)
        {
            sb.Append(EscapeCsv(c.CourseCode)).Append(',')
              .Append(EscapeCsv(c.CourseName)).Append(',')
              .Append(EscapeCsv(c.SemesterName ?? "All Semesters")).Append(',')
              .Append(c.CreditHours.ToString("0.##", CultureInfo.InvariantCulture)).Append(',')
              .Append(EscapeCsv(c.HasInstructor ? c.InstructorDisplay : string.Empty)).Append(',')
              .Append(c.TargetAttendancePercent?.ToString("0.#", CultureInfo.InvariantCulture) ?? string.Empty).Append(',')
              .Append(EscapeCsv(c.GradeBadgeText)).Append(',')
              .AppendLine(EscapeCsv(c.ColorHex));
        }

        return sb.ToString();
    }

    public string BuildAttendanceCsv(IReadOnlyList<CourseAttendanceSummary> summaries)
    {
        ArgumentNullException.ThrowIfNull(summaries);

        var sb = new StringBuilder();
        sb.AppendLine("CourseCode,CourseName,TotalClasses,Present,Absent,Late,Excused,Percentage,Status");
        foreach (var s in summaries)
        {
            sb.Append(EscapeCsv(s.CourseCode)).Append(',')
              .Append(EscapeCsv(s.CourseName)).Append(',')
              .Append(s.TotalRecordedClasses.ToString(CultureInfo.InvariantCulture)).Append(',')
              .Append(s.PresentCount.ToString(CultureInfo.InvariantCulture)).Append(',')
              .Append(s.AbsentCount.ToString(CultureInfo.InvariantCulture)).Append(',')
              .Append(s.LateCount.ToString(CultureInfo.InvariantCulture)).Append(',')
              .Append(s.ExcusedCount.ToString(CultureInfo.InvariantCulture)).Append(',')
              .Append(s.AttendancePercentage?.ToString("0.0", CultureInfo.InvariantCulture) ?? "0.0").Append(',')
              .AppendLine(EscapeCsv(s.StatusLabel));
        }

        return sb.ToString();
    }

    public string BuildAssignmentsCsv(IReadOnlyList<AssignmentListItem> assignments)
    {
        ArgumentNullException.ThrowIfNull(assignments);

        var sb = new StringBuilder();
        sb.AppendLine("CourseCode,Title,DueDate,DueTime,Status,DeadlineLabel,Priority,Score,WeightPercent");
        foreach (var a in assignments)
        {
            sb.Append(EscapeCsv(a.CourseCode)).Append(',')
              .Append(EscapeCsv(a.Title)).Append(',')
              .Append(a.DueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(',')
              .Append(a.DueTime?.ToString("HH:mm", CultureInfo.InvariantCulture) ?? string.Empty).Append(',')
              .Append(EscapeCsv(a.StoredStatusLabel)).Append(',')
              .Append(EscapeCsv(a.DeadlineLabel)).Append(',')
              .Append(EscapeCsv(a.PriorityLabel)).Append(',')
              .Append(EscapeCsv(a.ScoreDisplay)).Append(',')
              .AppendLine(a.WeightPercentage?.ToString("0.#", CultureInfo.InvariantCulture) ?? string.Empty);
        }

        return sb.ToString();
    }

    public string BuildNoteMarkdown(NoteListItem note)
    {
        ArgumentNullException.ThrowIfNull(note);

        var sb = new StringBuilder();
        sb.AppendLine("---");
        sb.Append("title: ").AppendLine(note.Title);
        sb.Append("course: ").AppendLine(note.HasCourse ? note.CourseCode : "Independent");
        if (note.HasTags)
        {
            sb.Append("tags: ").AppendLine(note.TagsDisplay);
        }

        sb.Append("pinned: ").AppendLine(note.IsPinned ? "true" : "false");
        sb.Append("updated: ").AppendLine(note.SourceNote.UpdatedAt.ToString("O", CultureInfo.InvariantCulture));
        sb.AppendLine("---");
        sb.AppendLine();
        sb.Append("# ").AppendLine(note.Title);
        sb.AppendLine();
        sb.AppendLine(note.Content);
        return sb.ToString();
    }

    public string BuildAcademicReportHtml(
        Student? student,
        Semester? activeSemester,
        GpaSummaryMetrics gpaSummary,
        IReadOnlyList<CourseListItem> courses,
        IReadOnlyList<ClassScheduleItem> schedules,
        IReadOnlyList<AssignmentListItem> assignments,
        IReadOnlyList<ExamListItem> exams)
    {
        ArgumentNullException.ThrowIfNull(gpaSummary);
        ArgumentNullException.ThrowIfNull(courses);
        ArgumentNullException.ThrowIfNull(schedules);
        ArgumentNullException.ThrowIfNull(assignments);
        ArgumentNullException.ThrowIfNull(exams);

        static string H(string? text) => WebUtility.HtmlEncode(text ?? string.Empty);

        var sb = new StringBuilder(4096);
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html lang=\"en\"><head><meta charset=\"utf-8\"/>");
        sb.Append("<title>CampusMate Academic Summary — ").Append(H(student?.FullName ?? "Student")).AppendLine("</title>");
        sb.AppendLine("<style>");
        sb.AppendLine("body{font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,sans-serif;color:#0F172A;max-width:960px;margin:32px auto;padding:0 20px;line-height:1.5}");
        sb.AppendLine("h1{margin:0 0 4px;font-size:26px} h2{margin:28px 0 10px;font-size:17px;border-bottom:1px solid #E2E8F0;padding-bottom:6px}");
        sb.AppendLine(".meta{color:#475569;font-size:13px;margin-bottom:20px} .cards{display:grid;grid-template-columns:repeat(4,1fr);gap:12px;margin:16px 0}");
        sb.AppendLine(".card{border:1px solid #CBD5E1;border-radius:10px;padding:12px;background:#F8FAFC} .card .val{font-size:22px;font-weight:700;color:#0284C7}");
        sb.AppendLine("table{width:100%;border-collapse:collapse;font-size:13px;margin-top:8px} th,td{border:1px solid #E2E8F0;padding:8px 10px;text-align:left}");
        sb.AppendLine("th{background:#F1F5F9;font-weight:600} @media print{body{margin:10px}}");
        sb.AppendLine("</style></head><body>");

        sb.Append("<h1>").Append(H(student?.FullName ?? "CampusMate Student")).AppendLine(" — Academic Summary</h1>");
        sb.Append("<div class=\"meta\">");
        if (student is not null)
        {
            sb.Append("ID: ").Append(H(student.StudentId)).Append(" · ").Append(H(student.Department)).Append(" · ").Append(H(student.University)).Append(" · ");
        }

        sb.Append("Term: ").Append(H(activeSemester?.Name ?? student?.Semester ?? "All Semesters"))
          .Append(" · Generated ").Append(H(DateTime.Now.ToString("MMM d, yyyy h:mm tt", CultureInfo.InvariantCulture)))
          .AppendLine("</div>");

        sb.AppendLine("<div class=\"cards\">");
        sb.Append("<div class=\"card\"><div>GPA</div><div class=\"val\">").Append(H(gpaSummary.GpaDisplay)).AppendLine("</div></div>");
        sb.Append("<div class=\"card\"><div>Courses</div><div class=\"val\">").Append(courses.Count.ToString(CultureInfo.InvariantCulture)).AppendLine("</div></div>");
        sb.Append("<div class=\"card\"><div>Pending Assignments</div><div class=\"val\">").Append(assignments.Count(a => !a.IsSubmitted).ToString(CultureInfo.InvariantCulture)).AppendLine("</div></div>");
        sb.Append("<div class=\"card\"><div>Upcoming Exams</div><div class=\"val\">").Append(exams.Count(e => e.IsUpcoming).ToString(CultureInfo.InvariantCulture)).AppendLine("</div></div>");
        sb.AppendLine("</div>");

        sb.AppendLine("<h2>Courses &amp; Gradebook</h2>");
        sb.AppendLine("<table><thead><tr><th>Code</th><th>Course</th><th>Credits</th><th>Instructor</th><th>Grade</th></tr></thead><tbody>");
        foreach (var c in courses)
        {
            sb.Append("<tr><td>").Append(H(c.CourseCode)).Append("</td><td>").Append(H(c.CourseName)).Append("</td><td>")
              .Append(c.CreditHours.ToString("0.#", CultureInfo.InvariantCulture)).Append("</td><td>")
              .Append(H(c.InstructorDisplay)).Append("</td><td>").Append(H(c.GradeBadgeText)).AppendLine("</td></tr>");
        }

        sb.AppendLine("</tbody></table>");

        sb.AppendLine("<h2>Weekly Class Schedule</h2>");
        sb.AppendLine("<table><thead><tr><th>Day</th><th>Course</th><th>Type</th><th>Time</th><th>Room</th></tr></thead><tbody>");
        foreach (var s in schedules)
        {
            sb.Append("<tr><td>").Append(H(s.DayTitle)).Append("</td><td>").Append(H($"{s.CourseCode} — {s.CourseName}")).Append("</td><td>")
              .Append(H(s.SessionKindLabel)).Append("</td><td>").Append(H(s.TimeRangeDisplay)).Append("</td><td>")
              .Append(H(s.Room)).AppendLine("</td></tr>");
        }

        sb.AppendLine("</tbody></table>");

        sb.AppendLine("<h2>Upcoming Assignments &amp; Exams</h2>");
        sb.AppendLine("<table><thead><tr><th>Type</th><th>Course</th><th>Title</th><th>Date</th><th>Status / Info</th></tr></thead><tbody>");
        foreach (var a in assignments.Where(x => !x.IsSubmitted))
        {
            sb.Append("<tr><td>Assignment</td><td>").Append(H(a.CourseCode)).Append("</td><td>").Append(H(a.Title)).Append("</td><td>")
              .Append(H(a.DueDateDisplay)).Append("</td><td>").Append(H(a.DeadlineLabel)).AppendLine("</td></tr>");
        }

        foreach (var e in exams.Where(x => x.IsUpcoming))
        {
            sb.Append("<tr><td>").Append(H(e.ExamTypeLabel)).Append("</td><td>").Append(H(e.CourseCode)).Append("</td><td>")
              .Append(H(e.Title)).Append("</td><td>").Append(H(e.ExamDateDisplay)).Append("</td><td>")
              .Append(H(e.CountdownLabel)).AppendLine("</td></tr>");
        }

        sb.AppendLine("</tbody></table></body></html>");
        return sb.ToString();
    }

    public async Task<bool> ExportTextWithPickerAsync(
        string suggestedFileName,
        string dialogTitle,
        string extension,
        string fileTypeLabel,
        string content,
        CancellationToken cancellationToken = default)
    {
        var topLevel = TopLevelResolver.ResolveActiveTopLevel();
        if (topLevel?.StorageProvider is not { } storageProvider)
        {
            return false;
        }

        var normalizedExt = extension.TrimStart('.');
        var options = new FilePickerSaveOptions
        {
            Title = dialogTitle,
            SuggestedFileName = suggestedFileName,
            DefaultExtension = normalizedExt,
            ShowOverwritePrompt = true,
            FileTypeChoices =
            [
                new FilePickerFileType(fileTypeLabel)
                {
                    Patterns = [$"*.{normalizedExt}"]
                }
            ]
        };

        var file = await Dispatcher.UIThread.InvokeAsync(() => storageProvider.SaveFilePickerAsync(options));
        cancellationToken.ThrowIfCancellationRequested();
        if (file is null)
        {
            return false;
        }

        var localPath = file.TryGetLocalPath();
        if (!string.IsNullOrWhiteSpace(localPath))
        {
            await File.WriteAllTextAsync(localPath, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), cancellationToken)
                .ConfigureAwait(false);
            return true;
        }

        await using var stream = await file.OpenWriteAsync().ConfigureAwait(false);
        await using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        await writer.WriteAsync(content.AsMemory(), cancellationToken).ConfigureAwait(false);
        return true;
    }

    public async Task<string?> PickSaveFilePathAsync(
        string suggestedFileName,
        string dialogTitle,
        string extension,
        string fileTypeLabel,
        CancellationToken cancellationToken = default)
    {
        var topLevel = TopLevelResolver.ResolveActiveTopLevel();
        if (topLevel?.StorageProvider is not { } storageProvider)
        {
            return null;
        }

        var normalizedExt = extension.TrimStart('.');
        var options = new FilePickerSaveOptions
        {
            Title = dialogTitle,
            SuggestedFileName = suggestedFileName,
            DefaultExtension = normalizedExt,
            ShowOverwritePrompt = true,
            FileTypeChoices =
            [
                new FilePickerFileType(fileTypeLabel) { Patterns = [$"*.{normalizedExt}"] }
            ]
        };

        var file = await Dispatcher.UIThread.InvokeAsync(() => storageProvider.SaveFilePickerAsync(options));
        cancellationToken.ThrowIfCancellationRequested();
        return file?.TryGetLocalPath();
    }

    public async Task<string?> PickOpenFilePathAsync(
        string dialogTitle,
        string extension,
        string fileTypeLabel,
        CancellationToken cancellationToken = default)
    {
        var topLevel = TopLevelResolver.ResolveActiveTopLevel();
        if (topLevel?.StorageProvider is not { } storageProvider)
        {
            return null;
        }

        var normalizedExt = extension.TrimStart('.');
        var options = new FilePickerOpenOptions
        {
            Title = dialogTitle,
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType(fileTypeLabel) { Patterns = [$"*.{normalizedExt}"] }
            ]
        };

        var files = await Dispatcher.UIThread.InvokeAsync(() => storageProvider.OpenFilePickerAsync(options));
        cancellationToken.ThrowIfCancellationRequested();
        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }

    private static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        // Neutralize spreadsheet formula prefixes (OWASP CSV Injection) while preserving legitimate numeric literals.
        var trimmedStart = value.TrimStart();
        var needsFormulaGuard = trimmedStart.Length > 0 &&
            trimmedStart[0] is '=' or '+' or '-' or '@' or '\t' or '\r' &&
            !decimal.TryParse(value, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out _);

        var safeValue = needsFormulaGuard ? $"'{value}" : value;
        if (safeValue.IndexOfAny([',', '"', '\n', '\r']) < 0 && !needsFormulaGuard)
        {
            return safeValue;
        }

        return $"\"{safeValue.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }
}
