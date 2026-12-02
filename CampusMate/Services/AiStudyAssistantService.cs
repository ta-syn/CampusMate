using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// OpenAI-compatible chat-completions client targeting local Ollama or explicit HTTPS BYOK endpoints,
/// enforcing strict URL validation, bounded payloads, encrypted API key retrieval, and deterministic
/// offline fallback extraction when users opt for zero-network operation.
/// </summary>
public sealed class AiStudyAssistantService : IAiStudyAssistantService
{
    private const string ApiKeySecretNameConst = "ai.byok.apikey";
    public const string ApiKeySecretName = ApiKeySecretNameConst;
    private const int MaxResponseBytes = 256 * 1024;
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(45);
    private static readonly JsonSerializerOptions CaseInsensitiveJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IAppPreferencesService _preferencesService;
    private readonly ISecureCredentialStore _credentialStore;
    private readonly HttpClient _httpClient;
    private bool _disposed;

    public AiStudyAssistantService(
        IAppPreferencesService preferencesService,
        ISecureCredentialStore credentialStore,
        HttpMessageHandler? httpMessageHandler = null)
    {
        ArgumentNullException.ThrowIfNull(preferencesService);
        ArgumentNullException.ThrowIfNull(credentialStore);

        _preferencesService = preferencesService;
        _credentialStore = credentialStore;
        _httpClient = httpMessageHandler is null
            ? new HttpClient()
            : new HttpClient(httpMessageHandler, disposeHandler: false);
    }

    public bool IsAiEndpointEnabled => _preferencesService.LoadAiAssistantEnabled();

    public static bool IsSafeAiEndpointUri(Uri? uri)
    {
        if (uri is null || !uri.IsAbsoluteUri)
        {
            return false;
        }

        if (string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return !string.IsNullOrWhiteSpace(uri.Host);
        }

        // Plaintext HTTP is strictly permitted ONLY for loopback local Ollama/LM Studio servers.
        if (string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase))
        {
            return uri.IsLoopback ||
                   string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(uri.Host, "127.0.0.1", StringComparison.Ordinal);
        }

        return false;
    }

    public async Task<IReadOnlyList<AiFlashcardItem>> GenerateFlashcardsAsync(
        string noteTitle,
        string noteContent,
        bool useOfflineHeuristicFallback = true,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (string.IsNullOrWhiteSpace(noteContent))
        {
            throw new InputValidationException("Note content cannot be empty when generating study flashcards.");
        }

        if (!_preferencesService.LoadAiAssistantEnabled())
        {
            if (!useOfflineHeuristicFallback)
            {
                throw new InputValidationException("Enable AI Study Tools in Settings before sending notes to an AI endpoint.");
            }

            return ExtractHeuristicFlashcards(noteTitle, noteContent);
        }

        var trimmedBody = noteContent.Length > 8000 ? noteContent[..8000] : noteContent;
        var systemPrompt = "You generate active-recall study flashcards. Reply strictly with a JSON array of objects containing \"question\" and \"answer\" strings, and nothing else.";
        var userPrompt = $"Create 5 concise active-recall Q&A flashcards from this note.\nTitle: {noteTitle}\nContent:\n{trimmedBody}";

        try
        {
            var rawJson = await SendChatCompletionAsync(systemPrompt, userPrompt, cancellationToken).ConfigureAwait(false);
            var parsed = ParseFlashcardJson(rawJson);
            if (parsed.Count > 0)
            {
                return parsed;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch when (useOfflineHeuristicFallback)
        {
            // Fall through cleanly to local heuristic extractor
        }

        return useOfflineHeuristicFallback
            ? ExtractHeuristicFlashcards(noteTitle, noteContent)
            : [];
    }

    public async Task<IReadOnlyList<AiSyllabusDraftItem>> ParseSyllabusToDraftsAsync(
        string syllabusText,
        DateOnly? anchorDate = null,
        bool useOfflineHeuristicFallback = true,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (string.IsNullOrWhiteSpace(syllabusText))
        {
            throw new InputValidationException("Paste a syllabus, topic outline, or exam breakdown first.");
        }

        var today = anchorDate ?? DateOnly.FromDateTime(DateTime.Today);

        if (!_preferencesService.LoadAiAssistantEnabled())
        {
            if (!useOfflineHeuristicFallback)
            {
                throw new InputValidationException("Enable AI Study Tools in Settings before using external syllabus parsing.");
            }

            return ExtractHeuristicSyllabusDrafts(syllabusText, today);
        }

        var trimmed = syllabusText.Length > 8000 ? syllabusText[..8000] : syllabusText;
        var systemPrompt =
            "Extract study tasks and assignments from a course syllabus. Reply strictly with a JSON array of objects: " +
            "{\"title\": string, \"kind\": \"StudyTask\"|\"Assignment\", \"dueDate\": \"YYYY-MM-DD\"|null, \"estimatedMinutes\": number, \"notes\": string}.";
        var userPrompt = $"Today's date is {today:yyyy-MM-dd}. Parse actionable study blocks and deadlines from:\n{trimmed}";

        try
        {
            var rawJson = await SendChatCompletionAsync(systemPrompt, userPrompt, cancellationToken).ConfigureAwait(false);
            var parsed = ParseSyllabusJson(rawJson);
            if (parsed.Count > 0)
            {
                return parsed;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch when (useOfflineHeuristicFallback)
        {
            // Fall through cleanly to offline extractor
        }

        return useOfflineHeuristicFallback
            ? ExtractHeuristicSyllabusDrafts(syllabusText, today)
            : [];
    }

    public static IReadOnlyList<AiFlashcardItem> ExtractHeuristicFlashcards(string noteTitle, string noteContent)
    {
        var blocks = MarkdownBlockParser.Parse(noteContent);
        var cards = new List<AiFlashcardItem>(6);
        string currentTopic = string.IsNullOrWhiteSpace(noteTitle) ? "Core Concept" : noteTitle.Trim();

        foreach (var block in blocks)
        {
            if (cards.Count >= 6)
            {
                break;
            }

            switch (block)
            {
                case MarkdownHeadingBlock h:
                    var headingText = JoinInlines(h.Inlines);
                    if (!string.IsNullOrWhiteSpace(headingText))
                    {
                        currentTopic = headingText;
                    }
                    break;

                case MarkdownChecklistBlock cb:
                    var cText = JoinInlines(cb.Inlines);
                    if (!string.IsNullOrWhiteSpace(cText))
                    {
                        cards.Add(new AiFlashcardItem(
                            $"Review step under \"{currentTopic}\": What should you verify for \"{cText}\"?",
                            cText));
                    }
                    break;

                case MarkdownBulletBlock b:
                    var bText = JoinInlines(b.Inlines);
                    var colonIdx = bText.IndexOf(':');
                    if (colonIdx > 2 && colonIdx < bText.Length - 3)
                    {
                        cards.Add(new AiFlashcardItem(
                            $"Explain \"{bText[..colonIdx].Trim()}\" ({currentTopic}):",
                            bText[(colonIdx + 1)..].Trim()));
                    }
                    else if (bText.Length >= 10)
                    {
                        cards.Add(new AiFlashcardItem(
                            $"Recall key point in \"{currentTopic}\":",
                            bText));
                    }
                    break;

                case MarkdownQuoteBlock q:
                    var qText = JoinInlines(q.Inlines);
                    if (qText.Length >= 8)
                    {
                        cards.Add(new AiFlashcardItem(
                            $"Important rule under \"{currentTopic}\"?",
                            qText));
                    }
                    break;
            }
        }

        if (cards.Count == 0 && !string.IsNullOrWhiteSpace(noteContent))
        {
            var snippet = NoteSnippetHelper.ExtractMatchSnippet(noteContent, null, 220);
            cards.Add(new AiFlashcardItem(
                $"Summarize key takeaway from \"{currentTopic}\":",
                snippet));
        }

        return cards;
    }

    public static IReadOnlyList<AiSyllabusDraftItem> ExtractHeuristicSyllabusDrafts(string syllabusText, DateOnly today)
    {
        var lines = syllabusText.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var drafts = new List<AiSyllabusDraftItem>(10);
        var dateRegex = new Regex(@"\b(20\d{2}-\d{2}-\d{2})\b", RegexOptions.Compiled);

        foreach (var raw in lines)
        {
            if (drafts.Count >= 10)
            {
                break;
            }

            var line = raw.TrimStart('#', '-', '*', '•', ' ', '\t').Trim();
            if (line.Length < 5 || !line.Any(char.IsLetter))
            {
                continue;
            }

            DateOnly? parsedDate = null;
            var match = dateRegex.Match(line);
            if (match.Success && DateOnly.TryParseExact(match.Groups[1].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
            {
                parsedDate = d;
            }

            var lower = line.ToLowerInvariant();
            var isAssignment = lower.Contains("assignment", StringComparison.Ordinal) ||
                               lower.Contains("homework", StringComparison.Ordinal) ||
                               lower.Contains("lab", StringComparison.Ordinal) ||
                               lower.Contains("project", StringComparison.Ordinal) ||
                               lower.Contains("submit", StringComparison.Ordinal);

            var kind = isAssignment ? AiDraftKind.Assignment : AiDraftKind.StudyTask;
            var title = line.Length > 120 ? $"{line[..117].TrimEnd()}..." : line;
            var est = isAssignment ? 90 : 45;

            drafts.Add(new AiSyllabusDraftItem(
                title: title,
                kind: kind,
                suggestedDate: parsedDate ?? (isAssignment ? today.AddDays(drafts.Count + 3) : today.AddDays(drafts.Count + 1)),
                estimatedMinutes: est,
                notes: "Extracted locally from syllabus text"));
        }

        return drafts;
    }

    private async Task<string> SendChatCompletionAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken)
    {
        var endpointText = _preferencesService.LoadAiEndpointUrl();
        if (!Uri.TryCreate(endpointText, UriKind.Absolute, out var uri) || !IsSafeAiEndpointUri(uri))
        {
            throw new InputValidationException("AI endpoint URL must use HTTPS (or local HTTP on localhost / 127.0.0.1).");
        }

        var model = _preferencesService.LoadAiModelName();
        var apiKey = await _credentialStore.LoadSecretAsync(ApiKeySecretName, cancellationToken).ConfigureAwait(false);

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(RequestTimeout);

        var body = JsonSerializer.Serialize(new
        {
            model,
            temperature = 0.2,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            }
        });

        using var request = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }

        using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cts.Token)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cts.Token).ConfigureAwait(false);
        var buf = new byte[8192];
        using var ms = new System.IO.MemoryStream();
        while (true)
        {
            var read = await stream.ReadAsync(buf, cts.Token).ConfigureAwait(false);
            if (read == 0) break;
            if (ms.Length + read > MaxResponseBytes)
            {
                throw new InvalidOperationException($"AI provider response exceeded the {MaxResponseBytes / 1024} KB safety limit.");
            }
            ms.Write(buf, 0, read);
        }

        var responseJson = Encoding.UTF8.GetString(ms.ToArray());
        var completion = JsonSerializer.Deserialize<ChatCompletionDto>(responseJson);
        return completion?.Choices?.FirstOrDefault()?.Message?.Content ?? string.Empty;
    }

    private static List<AiFlashcardItem> ParseFlashcardJson(string rawContent)
    {
        var json = UnwrapJsonArray(rawContent);
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        var items = JsonSerializer.Deserialize<List<FlashcardDto>>(json, CaseInsensitiveJsonOptions);
        if (items is null)
        {
            return [];
        }

        return items
            .Where(i => !string.IsNullOrWhiteSpace(i.Question) && !string.IsNullOrWhiteSpace(i.Answer))
            .Select(i => new AiFlashcardItem(i.Question!.Trim(), i.Answer!.Trim()))
            .Take(8)
            .ToList();
    }

    private static List<AiSyllabusDraftItem> ParseSyllabusJson(string rawContent)
    {
        var json = UnwrapJsonArray(rawContent);
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        var items = JsonSerializer.Deserialize<List<SyllabusDraftDto>>(json, CaseInsensitiveJsonOptions);
        if (items is null)
        {
            return [];
        }

        var result = new List<AiSyllabusDraftItem>();
        foreach (var item in items.Take(12))
        {
            if (string.IsNullOrWhiteSpace(item.Title))
            {
                continue;
            }

            var kind = string.Equals(item.Kind, "Assignment", StringComparison.OrdinalIgnoreCase)
                ? AiDraftKind.Assignment
                : AiDraftKind.StudyTask;

            DateOnly? dueDate = null;
            if (!string.IsNullOrWhiteSpace(item.DueDate) &&
                DateOnly.TryParseExact(item.DueDate.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            {
                dueDate = parsed;
            }

            result.Add(new AiSyllabusDraftItem(
                title: item.Title.Trim(),
                kind: kind,
                suggestedDate: dueDate,
                estimatedMinutes: item.EstimatedMinutes is > 0 ? item.EstimatedMinutes.Value : 45,
                notes: item.Notes));
        }

        return result;
    }

    private static string UnwrapJsonArray(string raw)
    {
        var trimmed = (raw ?? string.Empty).Trim();
        var start = trimmed.IndexOf('[');
        var end = trimmed.LastIndexOf(']');
        return start >= 0 && end > start ? trimmed.Substring(start, end - start + 1) : string.Empty;
    }

    private static string JoinInlines(IReadOnlyList<MarkdownInlineSpan> spans) =>
        string.Concat(spans.Select(s => s.Text)).Trim();

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _httpClient.Dispose();
    }

    private sealed class ChatCompletionDto
    {
        [JsonPropertyName("choices")]
        public List<ChatChoiceDto>? Choices { get; set; }
    }

    private sealed class ChatChoiceDto
    {
        [JsonPropertyName("message")]
        public ChatMessageDto? Message { get; set; }
    }

    private sealed class ChatMessageDto
    {
        [JsonPropertyName("content")]
        public string? Content { get; set; }
    }

    private sealed class FlashcardDto
    {
        public string? Question { get; set; }
        public string? Answer { get; set; }
    }

    private sealed class SyllabusDraftDto
    {
        public string? Title { get; set; }
        public string? Kind { get; set; }
        public string? DueDate { get; set; }
        public int? EstimatedMinutes { get; set; }
        public string? Notes { get; set; }
    }
}
