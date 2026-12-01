using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Strictly opt-in local Ollama / BYOK AI study assistant with safe offline heuristic fallback
/// and zero silent database mutations.
/// </summary>
public interface IAiStudyAssistantService : IDisposable
{
    bool IsAiEndpointEnabled { get; }

    Task<IReadOnlyList<AiFlashcardItem>> GenerateFlashcardsAsync(
        string noteTitle,
        string noteContent,
        bool useOfflineHeuristicFallback = true,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AiSyllabusDraftItem>> ParseSyllabusToDraftsAsync(
        string syllabusText,
        DateOnly? anchorDate = null,
        bool useOfflineHeuristicFallback = true,
        CancellationToken cancellationToken = default);
}
