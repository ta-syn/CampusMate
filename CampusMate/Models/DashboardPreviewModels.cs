namespace CampusMate.Models;

/// <summary>
/// Live summary KPI metric record displayed on the Dashboard.
/// </summary>
public sealed record DashboardMetric(
    string Title,
    string Value,
    string Caption,
    string IconKey,
    SemanticTone Tone);
