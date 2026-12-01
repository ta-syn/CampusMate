using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CampusMate.Models;

/// <summary>
/// Active recall Q&amp;A flashcard generated from a student study note.
/// </summary>
public sealed record AiFlashcardItem(string Question, string Answer);

/// <summary>
/// Suggested deadline/task kind parsed from syllabus or exam outline text.
/// </summary>
public enum AiDraftKind
{
    StudyTask = 0,
    Assignment = 1
}

/// <summary>
/// Editable preview item generated from a pasted syllabus before explicit user confirmation.
/// </summary>
public sealed class AiSyllabusDraftItem : ObservableObject
{
    private bool _isSelected = true;

    public AiSyllabusDraftItem(
        string title,
        AiDraftKind kind,
        DateOnly? suggestedDate,
        int estimatedMinutes,
        string? notes = null)
    {
        Title = title;
        Kind = kind;
        SuggestedDate = suggestedDate;
        EstimatedMinutes = Math.Clamp(estimatedMinutes, 10, 480);
        Notes = notes ?? string.Empty;
    }

    public string Title { get; }
    public AiDraftKind Kind { get; }
    public DateOnly? SuggestedDate { get; }
    public int EstimatedMinutes { get; }
    public string Notes { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public string KindLabel => Kind == AiDraftKind.Assignment ? "Assignment" : "Study Task";
    public string MetaSummary => SuggestedDate.HasValue
        ? $"{KindLabel} · Due {SuggestedDate:MMM d, yyyy} · {EstimatedMinutes}m"
        : $"{KindLabel} · Est. {EstimatedMinutes}m";
}
