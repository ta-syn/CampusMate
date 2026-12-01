using System;
using System.Collections.Generic;

namespace CampusMate.Models;

/// <summary>
/// Urgency severity for offline deterministic academic advisor insights.
/// </summary>
public enum AdvisorRiskSeverity
{
    Info = 0,
    Warning = 1,
    Critical = 2
}

/// <summary>
/// A deterministic offline risk signal (workload spike, unprepped exam, or attendance caution).
/// </summary>
public sealed record AdvisorRiskSignal(
    string Id,
    AdvisorRiskSeverity Severity,
    string CategoryLabel,
    string Title,
    string Detail,
    SemanticTone Tone,
    AppSection TargetSection,
    int? TargetRecordId = null)
{
    public string AccessibilityLabel => $"{CategoryLabel}: {Title}. {Detail}";
}

/// <summary>
/// A concrete 1-click study block recommendation placed inside a real open gap of the weekly routine.
/// </summary>
public sealed record AdvisorStudySuggestion(
    string Id,
    int? CourseId,
    string CourseCode,
    int? AssignmentId,
    int? ExamId,
    string DraftTitle,
    string ReasonSummary,
    DateOnly RecommendedDate,
    string RecommendedWindowLabel,
    int EstimatedMinutes)
{
    public string ScheduleBadge => $"{RecommendedDate:MMM d} · {RecommendedWindowLabel}";
    public string DurationBadge => $"{EstimatedMinutes}m";
}

/// <summary>
/// Combined offline advisor snapshot displayed on Dashboard and Study Planner.
/// </summary>
public sealed record AcademicAdvisorSnapshot(
    IReadOnlyList<AdvisorRiskSignal> RiskSignals,
    IReadOnlyList<AdvisorStudySuggestion> StudySuggestions,
    string HeadlineSummary,
    SemanticTone HeadlineTone)
{
    public bool HasSignals => RiskSignals.Count > 0;
    public bool HasSuggestions => StudySuggestions.Count > 0;
}
