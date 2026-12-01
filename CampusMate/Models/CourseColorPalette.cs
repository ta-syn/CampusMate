using System;
using System.Collections.Generic;

namespace CampusMate.Models;

/// <summary>
/// Curated semantic-friendly accent palette for courses, weekly routine blocks, and charts.
/// </summary>
public static class CourseColorPalette
{
    public static IReadOnlyList<(string Name, string Hex)> Presets { get; } =
    [
        ("Obsidian Cyan", "#0EA5E9"),
        ("Cobalt Blue", "#3B82F6"),
        ("Emerald", "#10B981"),
        ("Violet", "#8B5CF6"),
        ("Amber", "#F59E0B"),
        ("Rose", "#F43F5E"),
        ("Teal", "#14B8A6"),
        ("Indigo", "#6366F1")
    ];

    public static string Resolve(string? configuredHex, string? courseCode)
    {
        if (!string.IsNullOrWhiteSpace(configuredHex) && IsValidHex(configuredHex.Trim()))
        {
            return configuredHex.Trim().ToUpperInvariant();
        }

        if (string.IsNullOrWhiteSpace(courseCode))
        {
            return Presets[0].Hex;
        }

        uint hash = 2166136261;
        foreach (var ch in courseCode.Trim().ToUpperInvariant())
        {
            hash ^= ch;
            hash *= 16777619;
        }

        return Presets[(int)(hash % (uint)Presets.Count)].Hex;
    }

    public static bool IsValidHex(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            return false;
        }

        var trimmed = hex.Trim();
        if (trimmed.Length != 7 || trimmed[0] != '#')
        {
            return false;
        }

        for (var i = 1; i < 7; i++)
        {
            var c = trimmed[i];
            var isHex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
            if (!isHex)
            {
                return false;
            }
        }

        return true;
    }
}
