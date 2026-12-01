using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusMate.Services;

/// <summary>
/// Entity Framework Core implementation of <see cref="IGlobalSearchService"/> querying all core
/// SQLite academic and productivity tables with literal wildcard escaping and clean projections.
/// </summary>
public sealed class GlobalSearchService : IGlobalSearchService
{
    private readonly IDbContextFactory<CampusMateDbContext> _contextFactory;

    public GlobalSearchService(IDbContextFactory<CampusMateDbContext> contextFactory)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        _contextFactory = contextFactory;
    }

    public async Task<IReadOnlyList<GlobalSearchResultItem>> SearchAsync(
        string? query,
        int maxResults = 21,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return [];
        }

        var limit = Math.Clamp(maxResults, 1, 50);
        var perModuleFetchLimit = Math.Min(limit, 20);
        var pattern = AcademicValidators.BuildContainsLikePattern(query);
        var escape = AcademicValidators.LikeEscapeCharacter;
        var todayLocal = DateOnly.FromDateTime(DateTime.Today);

        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            var moduleBuckets = new List<IReadOnlyList<GlobalSearchResultItem>>
            {
                await SearchCoursesAsync(context, pattern, escape, perModuleFetchLimit, cancellationToken),
                await SearchAssignmentsAsync(context, pattern, escape, perModuleFetchLimit, todayLocal, cancellationToken),
                await SearchExamsAsync(context, pattern, escape, perModuleFetchLimit, cancellationToken),
                await SearchNotesAsync(context, query, pattern, escape, perModuleFetchLimit, cancellationToken),
                await SearchSchedulesAsync(context, pattern, escape, perModuleFetchLimit, cancellationToken),
                await SearchStudyTasksAsync(context, pattern, escape, perModuleFetchLimit, todayLocal, cancellationToken),
                await SearchAttendancesAsync(context, pattern, escape, perModuleFetchLimit, cancellationToken)
            };

            return MergeBalancedResults(moduleBuckets, limit);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw DatabaseErrorTranslator.Translate(ex, "GlobalSearchService.SearchAsync");
        }
    }

    private static async Task<IReadOnlyList<GlobalSearchResultItem>> SearchCoursesAsync(
        CampusMateDbContext context,
        string pattern,
        string escape,
        int takeCount,
        CancellationToken cancellationToken)
    {
        var courses = await context.Courses
            .AsNoTracking()
            .Where(c =>
                EF.Functions.Like(c.CourseCode, pattern, escape) ||
                EF.Functions.Like(c.CourseName, pattern, escape) ||
                (c.InstructorName != null && EF.Functions.Like(c.InstructorName, pattern, escape)) ||
                (c.Description != null && EF.Functions.Like(c.Description, pattern, escape)))
            .OrderBy(c => c.CourseCode)
            .ThenBy(c => c.CourseName)
            .Select(c => new
            {
                c.Id,
                c.CourseCode,
                c.CourseName,
                c.CreditHours,
                c.InstructorName
            })
            .Take(takeCount)
            .ToListAsync(cancellationToken);

        return courses.Select(c =>
        {
            var credits = $"{c.CreditHours.ToString("0.#", CultureInfo.InvariantCulture)} cr";
            var subtitle = string.IsNullOrWhiteSpace(c.InstructorName)
                ? credits
                : $"{c.InstructorName} · {credits}";

            return new GlobalSearchResultItem(
                RecordId: c.Id,
                Section: AppSection.Courses,
                ModuleLabel: "Courses",
                IconKey: "IconCourses",
                Title: $"{c.CourseCode} · {c.CourseName}",
                Subtitle: subtitle,
                BadgeText: "Course",
                Tone: SemanticTone.Primary);
        }).ToList();
    }

    private static async Task<IReadOnlyList<GlobalSearchResultItem>> SearchAssignmentsAsync(
        CampusMateDbContext context,
        string pattern,
        string escape,
        int takeCount,
        DateOnly todayLocal,
        CancellationToken cancellationToken)
    {
        var assignments = await context.Assignments
            .AsNoTracking()
            .Where(a =>
                EF.Functions.Like(a.Title, pattern, escape) ||
                (a.Description != null && EF.Functions.Like(a.Description, pattern, escape)) ||
                EF.Functions.Like(a.Course.CourseCode, pattern, escape) ||
                EF.Functions.Like(a.Course.CourseName, pattern, escape))
            .OrderBy(a => a.DueDate)
            .ThenByDescending(a => a.Priority)
            .Select(a => new
            {
                a.Id,
                a.Title,
                a.DueDate,
                a.Status,
                CourseCode = a.Course.CourseCode
            })
            .Take(takeCount)
            .ToListAsync(cancellationToken);

        return assignments.Select(a =>
        {
            var dueDate = AcademicDeadlinesCalculator.NormalizeToLocalDate(a.DueDate);
            var isSubmitted = AcademicDeadlinesCalculator.IsSubmittedStatus(a.Status);
            var isOverdue = !isSubmitted && dueDate < todayLocal;

            var badgeText = isOverdue
                ? "Overdue"
                : AcademicDeadlinesCalculator.FormatAssignmentStatus(a.Status);
            var tone = isOverdue
                ? SemanticTone.Danger
                : AcademicDeadlinesCalculator.GetStoredStatusTone(a.Status);

            return new GlobalSearchResultItem(
                RecordId: a.Id,
                Section: AppSection.Assignments,
                ModuleLabel: "Assignments",
                IconKey: "IconAssignments",
                Title: a.Title,
                Subtitle: $"{a.CourseCode} · Due {dueDate.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)}",
                BadgeText: badgeText,
                Tone: tone);
        }).ToList();
    }

    private static async Task<IReadOnlyList<GlobalSearchResultItem>> SearchExamsAsync(
        CampusMateDbContext context,
        string pattern,
        string escape,
        int takeCount,
        CancellationToken cancellationToken)
    {
        var exams = await context.Exams
            .AsNoTracking()
            .Where(e =>
                EF.Functions.Like(e.Title, pattern, escape) ||
                (e.Location != null && EF.Functions.Like(e.Location, pattern, escape)) ||
                (e.Notes != null && EF.Functions.Like(e.Notes, pattern, escape)) ||
                EF.Functions.Like(e.Course.CourseCode, pattern, escape) ||
                EF.Functions.Like(e.Course.CourseName, pattern, escape))
            .OrderBy(e => e.ExamDate)
            .ThenBy(e => e.Title)
            .Select(e => new
            {
                e.Id,
                e.Title,
                e.ExamDate,
                e.ExamType,
                e.Location,
                CourseCode = e.Course.CourseCode
            })
            .Take(takeCount)
            .ToListAsync(cancellationToken);

        return exams.Select(e =>
        {
            var examDate = AcademicDeadlinesCalculator.NormalizeToLocalDate(e.ExamDate);
            var dateDisplay = examDate.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
            var subtitle = string.IsNullOrWhiteSpace(e.Location)
                ? $"{e.CourseCode} · {dateDisplay}"
                : $"{e.CourseCode} · {dateDisplay} · {e.Location}";

            return new GlobalSearchResultItem(
                RecordId: e.Id,
                Section: AppSection.Exams,
                ModuleLabel: "Exams",
                IconKey: "IconExams",
                Title: e.Title,
                Subtitle: subtitle,
                BadgeText: AcademicDeadlinesCalculator.FormatExamType(e.ExamType),
                Tone: AcademicDeadlinesCalculator.GetExamTypeTone(e.ExamType));
        }).ToList();
    }

    private static async Task<IReadOnlyList<GlobalSearchResultItem>> SearchNotesAsync(
        CampusMateDbContext context,
        string rawQuery,
        string pattern,
        string escape,
        int takeCount,
        CancellationToken cancellationToken)
    {
        var notes = await context.Notes
            .AsNoTracking()
            .Where(n =>
                EF.Functions.Like(n.Title, pattern, escape) ||
                EF.Functions.Like(n.Content, pattern, escape) ||
                (n.Tags != null && EF.Functions.Like(n.Tags, pattern, escape)) ||
                (n.Course != null && (
                    EF.Functions.Like(n.Course.CourseCode, pattern, escape) ||
                    EF.Functions.Like(n.Course.CourseName, pattern, escape))))
            .OrderByDescending(n => n.IsPinned)
            .ThenByDescending(n => n.UpdatedAt)
            .Select(n => new
            {
                n.Id,
                n.Title,
                n.Content,
                n.Tags,
                n.IsPinned,
                CourseCode = n.Course != null ? n.Course.CourseCode : null
            })
            .Take(takeCount)
            .ToListAsync(cancellationToken);

        return notes.Select(n =>
        {
            var prefix = string.IsNullOrWhiteSpace(n.CourseCode) ? "Standalone note" : n.CourseCode;
            var preview = NoteSnippetHelper.ExtractMatchSnippet(n.Content, rawQuery, maxLength: 68);
            var tagsSuffix = string.IsNullOrWhiteSpace(n.Tags) ? string.Empty : $" · {n.Tags}";
            var subtitle = string.IsNullOrEmpty(preview) ? $"{prefix}{tagsSuffix}" : $"{prefix} · {preview}";

            return new GlobalSearchResultItem(
                RecordId: n.Id,
                Section: AppSection.Notes,
                ModuleLabel: "Notes",
                IconKey: "IconNotes",
                Title: n.Title,
                Subtitle: subtitle,
                BadgeText: n.IsPinned ? "Pinned" : "Note",
                Tone: n.IsPinned ? SemanticTone.Warning : SemanticTone.Neutral);
        }).ToList();
    }

    private static async Task<IReadOnlyList<GlobalSearchResultItem>> SearchSchedulesAsync(
        CampusMateDbContext context,
        string pattern,
        string escape,
        int takeCount,
        CancellationToken cancellationToken)
    {
        var schedules = await context.ClassSchedules
            .AsNoTracking()
            .Where(s =>
                EF.Functions.Like(s.Room, pattern, escape) ||
                EF.Functions.Like(s.Course.CourseCode, pattern, escape) ||
                EF.Functions.Like(s.Course.CourseName, pattern, escape))
            .OrderBy(s => s.StartTime)
            .Select(s => new
            {
                s.Id,
                s.DayOfWeek,
                s.StartTime,
                s.EndTime,
                s.Room,
                CourseCode = s.Course.CourseCode
            })
            .ToListAsync(cancellationToken);

        return schedules
            .OrderBy(s => GetUniversityWeekdayRank(s.DayOfWeek))
            .ThenBy(s => s.StartTime)
            .ThenBy(s => s.CourseCode, StringComparer.OrdinalIgnoreCase)
            .Take(takeCount)
            .Select(s =>
            {
                var timeRange = $"{ClassScheduleItem.FormatTime(s.StartTime)} – {ClassScheduleItem.FormatTime(s.EndTime)}";
                return new GlobalSearchResultItem(
                    RecordId: s.Id,
                    Section: AppSection.Routine,
                    ModuleLabel: "Class Routine",
                    IconKey: "IconRoutine",
                    Title: $"{s.CourseCode} · {s.DayOfWeek}",
                    Subtitle: $"{timeRange} · {s.Room}",
                    BadgeText: s.DayOfWeek.ToString()[..3],
                    Tone: SemanticTone.Accent);
            })
            .ToList();
    }

    private static int GetUniversityWeekdayRank(DayOfWeek day)
    {
        var order = AttendanceCalculator.UniversityWeekOrder;
        for (var i = 0; i < order.Count; i++)
        {
            if (order[i] == day)
            {
                return i;
            }
        }

        return int.MaxValue;
    }

    private static async Task<IReadOnlyList<GlobalSearchResultItem>> SearchStudyTasksAsync(
        CampusMateDbContext context,
        string pattern,
        string escape,
        int takeCount,
        DateOnly todayLocal,
        CancellationToken cancellationToken)
    {
        var tasks = await context.StudyTasks
            .AsNoTracking()
            .Where(t =>
                EF.Functions.Like(t.Title, pattern, escape) ||
                (t.Description != null && EF.Functions.Like(t.Description, pattern, escape)))
            .OrderBy(t => t.IsCompleted)
            .ThenBy(t => t.DueDate ?? DateTime.MaxValue)
            .Select(t => new
            {
                t.Id,
                t.Title,
                t.DueDate,
                t.IsCompleted
            })
            .Take(takeCount)
            .ToListAsync(cancellationToken);

        return tasks.Select(t =>
        {
            DateOnly? dueDate = t.DueDate.HasValue
                ? AcademicDeadlinesCalculator.NormalizeToLocalDate(t.DueDate.Value)
                : null;
            var (_, statusLabel, statusTone) = ProductivityCalculator.ClassifyStudyTaskStatus(
                dueDate,
                t.IsCompleted,
                todayLocal);

            var subtitle = dueDate.HasValue
                ? $"Study task · Due {dueDate.Value.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)}"
                : "Study task · Flexible schedule";

            return new GlobalSearchResultItem(
                RecordId: t.Id,
                Section: AppSection.StudyPlanner,
                ModuleLabel: "Study Planner",
                IconKey: "IconStudyPlanner",
                Title: t.Title,
                Subtitle: subtitle,
                BadgeText: statusLabel,
                Tone: statusTone);
        }).ToList();
    }

    private static async Task<IReadOnlyList<GlobalSearchResultItem>> SearchAttendancesAsync(
        CampusMateDbContext context,
        string pattern,
        string escape,
        int takeCount,
        CancellationToken cancellationToken)
    {
        var logs = await context.Attendances
            .AsNoTracking()
            .Where(a =>
                (a.Remarks != null && EF.Functions.Like(a.Remarks, pattern, escape)) ||
                EF.Functions.Like(a.Course.CourseCode, pattern, escape) ||
                EF.Functions.Like(a.Course.CourseName, pattern, escape))
            .OrderByDescending(a => a.ClassDate)
            .ThenByDescending(a => a.Id)
            .Select(a => new
            {
                a.Id,
                a.ClassDate,
                a.Status,
                a.Remarks,
                CourseCode = a.Course.CourseCode
            })
            .Take(takeCount)
            .ToListAsync(cancellationToken);

        return logs.Select(a =>
        {
            var (badgeText, tone) = a.Status switch
            {
                AttendanceStatus.Present => ("Present", SemanticTone.Success),
                AttendanceStatus.Late => ("Late", SemanticTone.Warning),
                AttendanceStatus.Excused => ("Excused", SemanticTone.Primary),
                AttendanceStatus.Absent => ("Absent", SemanticTone.Danger),
                _ => (a.Status.ToString(), SemanticTone.Neutral)
            };

            var dateDisplay = a.ClassDate.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
            var remarks = BuildPreviewSnippet(a.Remarks, 48);
            var subtitle = string.IsNullOrEmpty(remarks)
                ? $"Attendance · {dateDisplay}"
                : $"{dateDisplay} · {remarks}";

            return new GlobalSearchResultItem(
                RecordId: a.Id,
                Section: AppSection.Attendance,
                ModuleLabel: "Attendance",
                IconKey: "IconAttendance",
                Title: $"{a.CourseCode} Session",
                Subtitle: subtitle,
                BadgeText: badgeText,
                Tone: tone);
        }).ToList();
    }

    private static IReadOnlyList<GlobalSearchResultItem> MergeBalancedResults(
        IReadOnlyList<IReadOnlyList<GlobalSearchResultItem>> buckets,
        int limit)
    {
        var totalAvailable = buckets.Sum(b => b.Count);
        if (totalAvailable <= limit)
        {
            return buckets.SelectMany(b => b).ToList();
        }

        // Preserve strong coverage across matching modules instead of letting one module consume the whole cap.
        var merged = new List<GlobalSearchResultItem>(limit);
        var indices = new int[buckets.Count];

        while (merged.Count < limit)
        {
            var addedInPass = false;
            for (var i = 0; i < buckets.Count && merged.Count < limit; i++)
            {
                var bucket = buckets[i];
                if (indices[i] < bucket.Count)
                {
                    merged.Add(bucket[indices[i]++]);
                    addedInPass = true;
                }
            }

            if (!addedInPass)
            {
                break;
            }
        }

        return merged;
    }

    private static string BuildPreviewSnippet(string? text, int maxLength = 56)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var singleLine = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return singleLine.Length <= maxLength
            ? singleLine
            : $"{singleLine[..(maxLength - 1)].TrimEnd()}…";
    }
}
