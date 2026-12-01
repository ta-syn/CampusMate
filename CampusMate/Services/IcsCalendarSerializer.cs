using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Pure RFC-5545 iCalendar (.ics) serializer for CampusMate recurring weekly class schedules,
/// assignment deadlines, and scheduled exams. Compatible with Apple Calendar, Google Calendar, and Outlook.
/// </summary>
public static class IcsCalendarSerializer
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
}
