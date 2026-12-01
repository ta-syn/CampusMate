using System;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Offline rule-based Academic Risk Radar &amp; Timetable Gap Study Suggester.
/// </summary>
public interface IAcademicAdvisorService
{
    Task<AcademicAdvisorSnapshot> AnalyzeWorkspaceAsync(
        DateOnly? todayLocalOverride = null,
        CancellationToken cancellationToken = default);

    Task<StudyTask> ApplySuggestionAsync(
        AdvisorStudySuggestion suggestion,
        CancellationToken cancellationToken = default);
}
