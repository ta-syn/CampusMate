using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// 100% deterministic, zero-hallucination offline academic workload analyzer &amp; timetable gap suggester.
/// Inspects upcoming assignments, exams, attendance margins, active study tasks, and class schedules
/// to surface workload collisions, neglected courses, and open gap study slots.
/// </summary>
public static class AcademicAdvisorCalculator
{
    private static readonly TimeOnly StudyDayStart = new(8, 0);
    private static readonly TimeOnly StudyDayEnd = new(20, 0);

    public static AcademicAdvisorSnapshot Analyze(
        IReadOnlyList<ClassScheduleItem> schedules,
        IReadOnlyList<CourseAttendanceSummary> attendanceSummaries,
        IReadOnlyList<AssignmentListItem> assignments,
        IReadOnlyList<ExamListItem> exams,
        IReadOnlyList<StudyTaskListItem> studyTasks,
        DateOnly? todayLocalOverride = null)
    {
        ArgumentNullException.ThrowIfNull(schedules);
        ArgumentNullException.ThrowIfNull(attendanceSummaries);
        ArgumentNullException.ThrowIfNull(assignments);
        ArgumentNullException.ThrowIfNull(exams);
        ArgumentNullException.ThrowIfNull(studyTasks);

        var today = todayLocalOverride ?? DateOnly.FromDateTime(DateTime.Today);
        var horizonEnd = today.AddDays(14);

        var signals = new List<AdvisorRiskSignal>();
        var suggestions = new List<AdvisorStudySuggestion>();

        var activeTasks = studyTasks.Where(t => !t.IsCompleted).ToList();
        var pendingAssignments = assignments
            .Where(a => !a.IsSubmitted && a.DueDate <= horizonEnd)
            .OrderBy(a => a.DueDate)
            .ToList();
        var upcomingExams = exams
            .Where(e => e.IsUpcoming && e.ExamDate <= horizonEnd)
            .OrderBy(e => e.ExamDate)
            .ToList();

        // 1. Detect 48-hour deadline & exam collision spikes (>= 3 items in any 2-day window, or >= 2 when an exam is present)
        for (var offset = 0; offset < 14; offset++)
        {
            var winStart = today.AddDays(offset);
            var winEnd = winStart.AddDays(1);
            var clusterAssigns = pendingAssignments.Where(a => a.DueDate >= winStart && a.DueDate <= winEnd).ToList();
            var clusterExams = upcomingExams.Where(e => e.ExamDate >= winStart && e.ExamDate <= winEnd).ToList();
            var totalLoad = clusterAssigns.Count + clusterExams.Count;

            if (totalLoad >= 3 || (clusterExams.Count >= 1 && clusterAssigns.Count >= 1 && totalLoad >= 2))
            {
                var windowLabel = $"{winStart:MMM d}–{winEnd:MMM d}";
                signals.Add(new AdvisorRiskSignal(
                    Id: $"cluster-{winStart:yyyyMMdd}",
                    Severity: clusterExams.Count > 0 ? AdvisorRiskSeverity.Critical : AdvisorRiskSeverity.Warning,
                    CategoryLabel: "Workload Spike",
                    Title: $"{totalLoad} deadlines clustered around {windowLabel}",
                    Detail: $"{clusterExams.Count} exam(s) and {clusterAssigns.Count} assignment(s) fall within 48 hours. Front-load prep this week.",
                    Tone: clusterExams.Count > 0 ? SemanticTone.Danger : SemanticTone.Warning,
                    TargetSection: clusterExams.Count > 0 ? AppSection.Exams : AppSection.Assignments));
                break; // Surface nearest major bottleneck cleanly
            }
        }

        // 2. Detect exams in <= 7 days lacking active linked StudyTasks & recommend open routine gap slot
        foreach (var exam in upcomingExams.Where(e => e.DaysUntilExam <= 7))
        {
            var hasPrepTask = activeTasks.Any(t =>
                t.ExamId == exam.Id ||
                t.CourseId == exam.CourseId);

            if (!hasPrepTask)
            {
                signals.Add(new AdvisorRiskSignal(
                    Id: $"exam-unprepped-{exam.Id}",
                    Severity: exam.DaysUntilExam <= 2 ? AdvisorRiskSeverity.Critical : AdvisorRiskSeverity.Warning,
                    CategoryLabel: "Exam Prep Gap",
                    Title: $"{exam.CourseCode} {exam.ExamTypeLabel} in {FormatDayCount(exam.DaysUntilExam)} has no study tasks",
                    Detail: $"\"{exam.Title}\" has zero active prep blocks scheduled in your Study Planner.",
                    Tone: exam.DaysUntilExam <= 2 ? SemanticTone.Danger : SemanticTone.Warning,
                    TargetSection: AppSection.Exams,
                    TargetRecordId: exam.Id));

                var gap = FindFirstAvailableStudySlot(schedules, today, exam.ExamDate);
                suggestions.Add(new AdvisorStudySuggestion(
                    Id: $"sug-exam-{exam.Id}",
                    CourseId: exam.CourseId,
                    CourseCode: exam.CourseCode,
                    AssignmentId: null,
                    ExamId: exam.Id,
                    DraftTitle: $"Revise {exam.CourseCode}: {exam.Title}",
                    ReasonSummary: $"{exam.CountdownLabel} · No active study block logged yet",
                    RecommendedDate: gap.Date,
                    RecommendedWindowLabel: gap.WindowLabel,
                    EstimatedMinutes: 90));
            }
        }

        // 3. Detect urgent assignments due within 4 days without active prep task
        foreach (var assign in pendingAssignments.Where(a => a.DeadlineDaysDelta <= 4))
        {
            var hasPrep = activeTasks.Any(t =>
                t.AssignmentId == assign.Id ||
                t.CourseId == assign.CourseId);

            if (!hasPrep)
            {
                signals.Add(new AdvisorRiskSignal(
                    Id: $"assign-unprepped-{assign.Id}",
                    Severity: assign.DeadlineDaysDelta <= 1 ? AdvisorRiskSeverity.Critical : AdvisorRiskSeverity.Warning,
                    CategoryLabel: "Deadline Risk",
                    Title: $"{assign.CourseCode}: {assign.Title} ({assign.DeadlineLabel})",
                    Detail: "Schedule a focused sprint before the deadline window closes.",
                    Tone: assign.DeadlineDaysDelta <= 1 ? SemanticTone.Danger : SemanticTone.Warning,
                    TargetSection: AppSection.Assignments,
                    TargetRecordId: assign.Id));

                var maxSearchDay = assign.DueDate > today ? assign.DueDate : today.AddDays(1);
                var gap = FindFirstAvailableStudySlot(schedules, today, maxSearchDay);
                suggestions.Add(new AdvisorStudySuggestion(
                    Id: $"sug-assign-{assign.Id}",
                    CourseId: assign.CourseId,
                    CourseCode: assign.CourseCode,
                    AssignmentId: assign.Id,
                    ExamId: null,
                    DraftTitle: $"Complete {assign.CourseCode}: {assign.Title}",
                    ReasonSummary: $"{assign.DeadlineLabel} · Open {gap.WindowLabel} slot detected",
                    RecommendedDate: gap.Date,
                    RecommendedWindowLabel: gap.WindowLabel,
                    EstimatedMinutes: 60));
            }
        }

        // 4. Attendance margin alerts (at or within 3% of threshold)
        foreach (var att in attendanceSummaries.Where(s => s.TotalRecordedClasses > 0 && s.AttendancePercentage.HasValue))
        {
            var pct = att.AttendancePercentage!.Value;
            if (pct < att.TargetPercent)
            {
                signals.Add(new AdvisorRiskSignal(
                    Id: $"att-below-{att.CourseId}",
                    Severity: SemanticCompareSeverity(att.ClassesNeededToRecover),
                    CategoryLabel: "Attendance",
                    Title: string.Format(CultureInfo.InvariantCulture, "{0} below target ({1:0.#}% / {2:0.#}%)", att.CourseCode, pct, att.TargetPercent),
                    Detail: string.IsNullOrWhiteSpace(att.MarginAdvice)
                        ? $"Attend upcoming {att.CourseCode} classes consecutively to recover above {att.TargetPercent:0.#}%."
                        : att.MarginAdvice,
                    Tone: SemanticTone.Danger,
                    TargetSection: AppSection.Attendance,
                    TargetRecordId: att.CourseId));
            }
            else if (pct - att.TargetPercent <= 3.0)
            {
                signals.Add(new AdvisorRiskSignal(
                    Id: $"att-razor-{att.CourseId}",
                    Severity: AdvisorRiskSeverity.Info,
                    CategoryLabel: "Margin Thin",
                    Title: string.Format(CultureInfo.InvariantCulture, "{0} near threshold ({1:0.#}%)", att.CourseCode, pct),
                    Detail: "Zero buffer margin remaining — missing the next session will drop below target.",
                    Tone: SemanticTone.Warning,
                    TargetSection: AppSection.Attendance,
                    TargetRecordId: att.CourseId));
            }
        }

        var orderedSignals = signals
            .OrderByDescending(s => s.Severity)
            .Take(6)
            .ToList();

        var orderedSuggestions = suggestions
            .GroupBy(s => s.DraftTitle, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .Take(4)
            .ToList();

        var (headline, tone) = orderedSignals.Any(s => s.Severity == AdvisorRiskSeverity.Critical)
            ? ($"{orderedSignals.Count} academic risk signals need attention", SemanticTone.Danger)
            : orderedSignals.Count > 0
                ? ($"{orderedSignals.Count} proactive study recommendations", SemanticTone.Warning)
                : ("On track — workload, attendance & study prep balanced", SemanticTone.Success);

        return new AcademicAdvisorSnapshot(
            RiskSignals: orderedSignals,
            StudySuggestions: orderedSuggestions,
            HeadlineSummary: headline,
            HeadlineTone: tone);
    }

    public static (DateOnly Date, string WindowLabel) FindFirstAvailableStudySlot(
        IReadOnlyList<ClassScheduleItem> schedules,
        DateOnly startDate,
        DateOnly endDate)
    {
        var lastDate = endDate < startDate ? startDate : endDate;
        for (var d = startDate; d <= lastDate && d <= startDate.AddDays(7); d = d.AddDays(1))
        {
            var busyBlocks = schedules
                .Where(s => s.DayOfWeek == d.DayOfWeek)
                .OrderBy(s => s.StartTime)
                .ToList();

            var cursor = StudyDayStart;
            foreach (var cls in busyBlocks)
            {
                if (cls.StartTime > cursor && (cls.StartTime.ToTimeSpan() - cursor.ToTimeSpan()).TotalMinutes >= 90)
                {
                    var slotEnd = cursor.AddMinutes(90);
                    return (d, $"{cursor:hh\\:mm}–{slotEnd:hh\\:mm}");
                }

                if (cls.EndTime > cursor)
                {
                    cursor = cls.EndTime.AddMinutes(15);
                }
            }

            if (StudyDayEnd > cursor && (StudyDayEnd.ToTimeSpan() - cursor.ToTimeSpan()).TotalMinutes >= 60)
            {
                var slotEnd = cursor.AddMinutes(Math.Min(90, (int)(StudyDayEnd.ToTimeSpan() - cursor.ToTimeSpan()).TotalMinutes));
                return (d, $"{cursor:hh\\:mm}–{slotEnd:hh\\:mm}");
            }
        }

        return (startDate, "18:00–19:30");
    }

    private static AdvisorRiskSeverity SemanticCompareSeverity(int classesNeeded) =>
        classesNeeded >= 3 ? AdvisorRiskSeverity.Critical : AdvisorRiskSeverity.Warning;

    private static string FormatDayCount(int days) => days switch
    {
        0 => "today",
        1 => "tomorrow",
        _ => $"{days} days"
    };
}
