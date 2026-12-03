using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Parsed class schedule event extracted from an RFC-5545 `.ics` file prior to course matching.
/// </summary>
public sealed record ParsedIcsScheduleEvent(
    string Summary,
    string? CourseCodeHint,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string Room,
    AttendanceSessionType SessionKind);

/// <summary>
/// Pure RFC-5545 iCalendar (.ics) serializer &amp; parser for CampusMate recurring weekly class schedules,
/// assignment deadlines, and scheduled exams. Compatible with Apple Calendar, Google Calendar, and Outlook.
/// </summary>
public static partial class IcsCalendarSerializer
{
    public static string SerializeAcademicCalendar(
        IReadOnlyList<ClassScheduleItem> schedules,
        IReadOnlyList<AssignmentListItem>? assignments = null,
        IReadOnlyList<ExamListItem>? exams = null,
        DateOnly? anchorDate = null,
        string calendarName = "CampusMate Academic Schedule")
    {
        ArgumentNullException.ThrowIfNull(schedules);

        var today = anchorDate ?? DateOnly.FromDateTime(DateTime.Today);
        var stampUtc = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

        var sb = new StringBuilder(2048);
        AppendLine(sb, "BEGIN:VCALENDAR");
        AppendLine(sb, "VERSION:2.0");
        AppendLine(sb, "PRODID:-//CampusMate//Academic Companion//EN");
        AppendLine(sb, "CALSCALE:GREGORIAN");
        AppendLine(sb, "METHOD:PUBLISH");
        AppendLine(sb, $"X-WR-CALNAME:{EscapeText(calendarName)}");

        foreach (var item in schedules)
        {
            var firstOccurrence = NextOrSameWeekday(today, item.DayOfWeek);
            var startLocal = firstOccurrence.ToDateTime(item.StartTime);
            var endLocal = firstOccurrence.ToDateTime(item.EndTime);
            if (endLocal <= startLocal)
            {
                endLocal = startLocal.AddHours(1);
            }

            AppendLine(sb, "BEGIN:VEVENT");
            AppendLine(sb, $"UID:campusmate-schedule-{item.Id}@campusmate.local");
            AppendLine(sb, $"DTSTAMP:{stampUtc}");
            AppendLine(sb, $"DTSTART:{FormatLocalDateTime(startLocal)}");
            AppendLine(sb, $"DTEND:{FormatLocalDateTime(endLocal)}");
            AppendLine(sb, $"RRULE:FREQ=WEEKLY;BYDAY={ToRfc5545Day(item.DayOfWeek)}");
            AppendLine(sb, $"SUMMARY:{EscapeText($"{item.CourseCode} · {item.CourseName} ({item.SessionKindLabel})")}");
            AppendLine(sb, $"LOCATION:{EscapeText(item.Room)}");
            AppendLine(sb, $"DESCRIPTION:{EscapeText($"Recurring {item.SessionKindLabel} for {item.CourseCode} — {item.CourseName} in {item.Room}.")}");
            AppendLine(sb, "END:VEVENT");
        }

        if (assignments is not null)
        {
            foreach (var assignment in assignments)
            {
                if (assignment.IsSubmitted)
                {
                    continue;
                }

                AppendLine(sb, "BEGIN:VEVENT");
                AppendLine(sb, $"UID:campusmate-assignment-{assignment.Id}@campusmate.local");
                AppendLine(sb, $"DTSTAMP:{stampUtc}");
                if (assignment.DueTime is { } dueTime)
                {
                    var start = assignment.DueDate.ToDateTime(dueTime);
                    AppendLine(sb, $"DTSTART:{FormatLocalDateTime(start)}");
                    AppendLine(sb, $"DTEND:{FormatLocalDateTime(start.AddMinutes(30))}");
                }
                else
                {
                    AppendLine(sb, $"DTSTART;VALUE=DATE:{assignment.DueDate:yyyyMMdd}");
                    AppendLine(sb, $"DTEND;VALUE=DATE:{assignment.DueDate.AddDays(1):yyyyMMdd}");
                }

                AppendLine(sb, $"SUMMARY:{EscapeText($"Due: [{assignment.CourseCode}] {assignment.Title}")}");
                var desc = string.IsNullOrWhiteSpace(assignment.Description)
                    ? $"Assignment for {assignment.CourseCode} ({assignment.PriorityLabel} priority)"
                    : assignment.Description;
                AppendLine(sb, $"DESCRIPTION:{EscapeText(desc)}");
                AppendLine(sb, "END:VEVENT");
            }
        }

        if (exams is not null)
        {
            foreach (var exam in exams)
            {
                AppendLine(sb, "BEGIN:VEVENT");
                AppendLine(sb, $"UID:campusmate-exam-{exam.Id}@campusmate.local");
                AppendLine(sb, $"DTSTAMP:{stampUtc}");
                if (exam.StartTime is { } startTime)
                {
                    var start = exam.ExamDate.ToDateTime(startTime);
                    var durationMins = exam.DurationMinutes is > 0 ? exam.DurationMinutes.Value : 90;
                    AppendLine(sb, $"DTSTART:{FormatLocalDateTime(start)}");
                    AppendLine(sb, $"DTEND:{FormatLocalDateTime(start.AddMinutes(durationMins))}");
                }
                else
                {
                    AppendLine(sb, $"DTSTART;VALUE=DATE:{exam.ExamDate:yyyyMMdd}");
                    AppendLine(sb, $"DTEND;VALUE=DATE:{exam.ExamDate.AddDays(1):yyyyMMdd}");
                }

                AppendLine(sb, $"SUMMARY:{EscapeText($"Exam: [{exam.CourseCode}] {exam.Title} ({exam.ExamTypeLabel})")}");
                if (exam.HasLocation)
                {
                    AppendLine(sb, $"LOCATION:{EscapeText(exam.Location)}");
                }

                if (exam.HasNotes)
                {
                    AppendLine(sb, $"DESCRIPTION:{EscapeText(exam.Notes)}");
                }

                AppendLine(sb, "END:VEVENT");
            }
        }

        AppendLine(sb, "END:VCALENDAR");
        return sb.ToString();
    }

    public static DateOnly NextOrSameWeekday(DateOnly anchor, DayOfWeek targetDay)
    {
        var delta = ((int)targetDay - (int)anchor.DayOfWeek + 7) % 7;
        return anchor.AddDays(delta);
    }

    public static string ToRfc5545Day(DayOfWeek day) => day switch
    {
        DayOfWeek.Sunday => "SU",
        DayOfWeek.Monday => "MO",
        DayOfWeek.Tuesday => "TU",
        DayOfWeek.Wednesday => "WE",
        DayOfWeek.Thursday => "TH",
        DayOfWeek.Friday => "FR",
        DayOfWeek.Saturday => "SA",
        _ => "MO"
    };

    private static string FormatLocalDateTime(DateTime local) =>
        local.ToString("yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture);

    public static string EscapeText(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return string.Empty;
        }

        return raw
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\r\n", "\\n", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal)
            .Replace("\r", string.Empty, StringComparison.Ordinal)
            .Replace(";", "\\;", StringComparison.Ordinal)
            .Replace(",", "\\,", StringComparison.Ordinal);
    }

    private static void AppendLine(StringBuilder sb, string contentLine)
    {
        // RFC 5545 section 3.1 recommends folding lines longer than 75 chars using CRLF + single space
        const int maxLineLength = 74;
        if (contentLine.Length <= maxLineLength)
        {
            sb.Append(contentLine).Append("\r\n");
            return;
        }

        var index = 0;
        var first = true;
        while (index < contentLine.Length)
        {
            var chunkLength = Math.Min(first ? maxLineLength : maxLineLength - 1, contentLine.Length - index);
            if (!first)
            {
                sb.Append(' ');
            }

            sb.Append(contentLine, index, chunkLength).Append("\r\n");
            index += chunkLength;
            first = false;
        }
    }

    public static IReadOnlyList<ParsedIcsScheduleEvent> ParseIcsSchedules(string? rawIcsContent)
    {
        if (string.IsNullOrWhiteSpace(rawIcsContent))
        {
            return [];
        }

        // Unfold RFC-5545 wrapped lines (CRLF + space/tab or LF + space/tab).
        var unfolded = Regex.Replace(
            rawIcsContent.Replace("\r\n", "\n", StringComparison.Ordinal),
            @"\n[ \t]",
            string.Empty);

        var results = new List<ParsedIcsScheduleEvent>();
        var inEvent = false;
        var props = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var rawLine in unfolded.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.TrimEnd('\r');
            if (line.Equals("BEGIN:VEVENT", StringComparison.OrdinalIgnoreCase))
            {
                inEvent = true;
                props.Clear();
                continue;
            }

            if (line.Equals("END:VEVENT", StringComparison.OrdinalIgnoreCase))
            {
                if (inEvent)
                {
                    AppendParsedEvent(props, results);
                }

                inEvent = false;
                props.Clear();
                continue;
            }

            if (!inEvent)
            {
                continue;
            }

            var colonIdx = line.IndexOf(':');
            if (colonIdx <= 0)
            {
                continue;
            }

            var keyPart = line[..colonIdx];
            var semiIdx = keyPart.IndexOf(';');
            var propName = (semiIdx >= 0 ? keyPart[..semiIdx] : keyPart).Trim();
            var value = line[(colonIdx + 1)..];
            props[propName] = value;
        }

        return results;
    }

    private static void AppendParsedEvent(
        Dictionary<string, string> props,
        List<ParsedIcsScheduleEvent> results)
    {
        var summary = props.TryGetValue("SUMMARY", out var rawSummary)
            ? UnescapeText(rawSummary).Trim()
            : string.Empty;

        if (string.IsNullOrWhiteSpace(summary) ||
            summary.StartsWith("Assignment:", StringComparison.OrdinalIgnoreCase) ||
            summary.StartsWith("Due:", StringComparison.OrdinalIgnoreCase) ||
            summary.StartsWith("Exam:", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (!props.TryGetValue("DTSTART", out var rawStart) || !TryParseIcsDateTime(rawStart, out var startDt))
        {
            return;
        }

        DateTime endDt;
        if (!props.TryGetValue("DTEND", out var rawEnd) || !TryParseIcsDateTime(rawEnd, out endDt))
        {
            endDt = startDt.AddHours(1);
        }

        var startTime = TimeOnly.FromDateTime(startDt);
        var endTime = TimeOnly.FromDateTime(endDt);
        if (endTime <= startTime)
        {
            return;
        }

        var rawLocation = props.TryGetValue("LOCATION", out var loc) ? UnescapeText(loc).Trim() : string.Empty;
        var room = rawLocation.Length >= 2 ? rawLocation[..Math.Min(rawLocation.Length, 40)] : "TBA";

        var sessionKind = summary.Contains("Lab", StringComparison.OrdinalIgnoreCase)
            ? AttendanceSessionType.Lab
            : summary.Contains("Tutorial", StringComparison.OrdinalIgnoreCase)
                ? AttendanceSessionType.Tutorial
                : AttendanceSessionType.Lecture;

        string? codeHint = null;
        var bracketMatch = BracketCourseCodeRegex().Match(summary);
        if (bracketMatch.Success)
        {
            codeHint = bracketMatch.Groups[1].Value.Trim();
        }
        else
        {
            var tokenMatch = LeadingCourseCodeRegex().Match(summary);
            if (tokenMatch.Success)
            {
                codeHint = tokenMatch.Groups[1].Value.Trim();
            }
        }

        var weekdays = new List<DayOfWeek>();
        if (props.TryGetValue("RRULE", out var rrule))
        {
            var byDayMatch = ByDayRegex().Match(rrule);
            if (byDayMatch.Success)
            {
                foreach (var code in byDayMatch.Groups[1].Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (TryParseRfc5545Day(code, out var mapped))
                    {
                        weekdays.Add(mapped);
                    }
                }
            }
        }

        if (weekdays.Count == 0)
        {
            weekdays.Add(startDt.DayOfWeek);
        }

        foreach (var day in weekdays)
        {
            results.Add(new ParsedIcsScheduleEvent(
                Summary: summary,
                CourseCodeHint: codeHint,
                DayOfWeek: day,
                StartTime: startTime,
                EndTime: endTime,
                Room: room,
                SessionKind: sessionKind));
        }
    }

    private static bool TryParseIcsDateTime(string raw, out DateTime parsed)
    {
        var clean = raw.Trim();
        if (clean.EndsWith("Z", StringComparison.OrdinalIgnoreCase) &&
            DateTime.TryParseExact(
                clean,
                "yyyyMMdd'T'HHmmss'Z'",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var utcDt))
        {
            parsed = utcDt.ToLocalTime();
            return true;
        }

        return DateTime.TryParseExact(
            clean,
            ["yyyyMMdd'T'HHmmss", "yyyyMMdd"],
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeLocal,
            out parsed);
    }

    private static bool TryParseRfc5545Day(string code, out DayOfWeek day)
    {
        switch (code.Trim().ToUpperInvariant())
        {
            case "SU": day = DayOfWeek.Sunday; return true;
            case "MO": day = DayOfWeek.Monday; return true;
            case "TU": day = DayOfWeek.Tuesday; return true;
            case "WE": day = DayOfWeek.Wednesday; return true;
            case "TH": day = DayOfWeek.Thursday; return true;
            case "FR": day = DayOfWeek.Friday; return true;
            case "SA": day = DayOfWeek.Saturday; return true;
            default: day = default; return false;
        }
    }

    public static string UnescapeText(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(raw.Length);
        for (var i = 0; i < raw.Length; i++)
        {
            if (raw[i] == '\\' && i + 1 < raw.Length)
            {
                var next = raw[i + 1];
                switch (next)
                {
                    case '\\':
                    case ';':
                    case ',':
                        sb.Append(next);
                        i++;
                        continue;
                    case 'n':
                    case 'N':
                        sb.Append('\n');
                        i++;
                        continue;
                }
            }

            sb.Append(raw[i]);
        }

        return sb.ToString();
    }

    [GeneratedRegex(@"^\[([A-Za-z]{2,8}\s?\d{2,5}[A-Za-z]?)\]")]
    private static partial Regex BracketCourseCodeRegex();

    [GeneratedRegex(@"^([A-Za-z]{2,6}\s?\d{3,4}[A-Za-z]?)\b")]
    private static partial Regex LeadingCourseCodeRegex();

    [GeneratedRegex(@"BYDAY=([A-Z,]+)", RegexOptions.IgnoreCase)]
    private static partial Regex ByDayRegex();
}
