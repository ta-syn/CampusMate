namespace CampusMate.Models;

/// <summary>
/// Represents a single cross-module match returned by real-time SQLite global search.
/// </summary>
public sealed record GlobalSearchResultItem(
    int RecordId,
    AppSection Section,
    string ModuleLabel,
    string IconKey,
    string Title,
    string Subtitle,
    string BadgeText,
    SemanticTone Tone)
{
    public string AccessibilityLabel => $"{ModuleLabel}: {Title}. {Subtitle}";
}
