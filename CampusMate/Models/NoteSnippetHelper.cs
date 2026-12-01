using System;
using System.Collections.Generic;
using System.Linq;

namespace CampusMate.Models;

/// <summary>
/// Pure helper utilities for parsing note #tags and extracting centered search match snippets.
/// </summary>
public static class NoteSnippetHelper
{
    public static IReadOnlyList<string> ParseTags(string? rawTags)
    {
        if (string.IsNullOrWhiteSpace(rawTags))
        {
            return Array.Empty<string>();
        }

        var parts = rawTags.Split([' ', ',', ';', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<string>(parts.Length);

        foreach (var part in parts)
        {
            var cleaned = part.Trim().TrimStart('#');
            if (cleaned.Length == 0 || !cleaned.Any(char.IsLetterOrDigit))
            {
                continue;
            }

            // Keep compact, safe tag tokens
            var token = $"#{cleaned.ToLowerInvariant()}";
            if (seen.Add(token))
            {
                result.Add(token);
            }
        }

        return result;
    }

    public static string? NormalizeTagsString(string? rawTags)
    {
        var tags = ParseTags(rawTags);
        return tags.Count == 0 ? null : string.Join(' ', tags);
    }

    public static string ExtractMatchSnippet(string? content, string? query, int maxLength = 150)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return string.Empty;
        }

        var singleLine = content
            .Replace("\r\n", " ", StringComparison.Ordinal)
            .Replace('\n', ' ')
            .Replace('\r', ' ')
            .Trim();

        if (singleLine.Length <= maxLength)
        {
            return singleLine;
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            var needle = query.Trim();
            var matchIndex = singleLine.IndexOf(needle, StringComparison.OrdinalIgnoreCase);
            if (matchIndex >= 0)
            {
                var windowStart = Math.Max(0, matchIndex - (maxLength / 3));
                if (windowStart > 0)
                {
                    var spaceAfterStart = singleLine.IndexOf(' ', windowStart);
                    if (spaceAfterStart > windowStart && spaceAfterStart < matchIndex)
                    {
                        windowStart = spaceAfterStart + 1;
                    }
                }

                var remaining = singleLine.Length - windowStart;
                var take = Math.Min(maxLength, remaining);
                var slice = singleLine.Substring(windowStart, take).Trim();
                var prefix = windowStart > 0 ? "..." : string.Empty;
                var suffix = windowStart + take < singleLine.Length ? "..." : string.Empty;
                return $"{prefix}{slice}{suffix}";
            }
        }

        return $"{singleLine[..(maxLength - 3)].TrimEnd()}...";
    }
}
