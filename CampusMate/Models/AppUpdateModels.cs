using System;
using System.Collections.Generic;
using System.Globalization;

namespace CampusMate.Models;

/// <summary>
/// Represents the lifecycle state of the GitHub Releases version check.
/// </summary>
public enum AppUpdateStatus
{
    NotChecked,
    Checking,
    UpToDate,
    UpdateAvailable,
    OfflineOrError
}

/// <summary>
/// Immutable snapshot describing the current and latest known CampusMate release.
/// </summary>
public sealed record AppUpdateCheckResult(
    AppUpdateStatus Status,
    string CurrentVersion,
    string? LatestVersion,
    string? ReleaseTitle,
    string? ReleaseNotesSummary,
    Uri? ReleasePageUri,
    Uri? DownloadUri,
    string? DownloadAssetName,
    DateTimeOffset? CheckedAtUtc,
    string StatusMessage)
{
    public bool IsUpdateAvailable => Status == AppUpdateStatus.UpdateAvailable;
}

/// <summary>
/// Deterministic SemVer 2.0 comparison helpers for release tags (for example v1.0.0 vs v2.0.0-rc.1).
/// </summary>
public static class AppUpdateVersionComparer
{
    public static string? NormalizeVersionTag(string? rawVersion)
    {
        if (!TryParseSemVer(rawVersion, out var parsed))
        {
            return null;
        }

        return parsed.CanonicalText;
    }

    public static bool IsNewerVersion(string? candidateVersion, string? currentVersion) =>
        TryParseSemVer(candidateVersion, out var candidate) &&
        TryParseSemVer(currentVersion, out var current) &&
        Compare(candidate, current) > 0;

    public static int CompareVersions(string? leftVersion, string? rightVersion)
    {
        var leftValid = TryParseSemVer(leftVersion, out var left);
        var rightValid = TryParseSemVer(rightVersion, out var right);

        if (!leftValid && !rightValid)
        {
            return 0;
        }

        if (!leftValid)
        {
            return -1;
        }

        if (!rightValid)
        {
            return 1;
        }

        return Compare(left, right);
    }

    private static int Compare(ParsedSemVer left, ParsedSemVer right)
    {
        var maxCoreLength = Math.Max(left.CoreParts.Length, right.CoreParts.Length);
        for (var i = 0; i < maxCoreLength; i++)
        {
            var leftPart = i < left.CoreParts.Length ? left.CoreParts[i] : 0;
            var rightPart = i < right.CoreParts.Length ? right.CoreParts[i] : 0;
            var diff = leftPart.CompareTo(rightPart);
            if (diff != 0)
            {
                return diff;
            }
        }

        if (left.PreReleaseIdentifiers.Count == 0 && right.PreReleaseIdentifiers.Count == 0)
        {
            return 0;
        }

        // Per SemVer 2.0, a normal version has higher precedence than a pre-release version.
        if (left.PreReleaseIdentifiers.Count == 0)
        {
            return 1;
        }

        if (right.PreReleaseIdentifiers.Count == 0)
        {
            return -1;
        }

        var sharedPreCount = Math.Min(left.PreReleaseIdentifiers.Count, right.PreReleaseIdentifiers.Count);
        for (var i = 0; i < sharedPreCount; i++)
        {
            var leftId = left.PreReleaseIdentifiers[i];
            var rightId = right.PreReleaseIdentifiers[i];

            var leftIsNum = int.TryParse(leftId, NumberStyles.None, CultureInfo.InvariantCulture, out var leftNum);
            var rightIsNum = int.TryParse(rightId, NumberStyles.None, CultureInfo.InvariantCulture, out var rightNum);

            if (leftIsNum && rightIsNum)
            {
                var numDiff = leftNum.CompareTo(rightNum);
                if (numDiff != 0)
                {
                    return numDiff;
                }
            }
            else if (leftIsNum != rightIsNum)
            {
                // Numeric identifiers always have lower precedence than non-numeric identifiers.
                return leftIsNum ? -1 : 1;
            }
            else
            {
                var strDiff = StringComparer.OrdinalIgnoreCase.Compare(leftId, rightId);
                if (strDiff != 0)
                {
                    return strDiff;
                }
            }
        }

        return left.PreReleaseIdentifiers.Count.CompareTo(right.PreReleaseIdentifiers.Count);
    }

    private static bool TryParseSemVer(string? rawVersion, out ParsedSemVer parsed)
    {
        parsed = default;
        if (string.IsNullOrWhiteSpace(rawVersion))
        {
            return false;
        }

        var trimmed = rawVersion.Trim();
        if (trimmed.StartsWith('v') || trimmed.StartsWith('V'))
        {
            trimmed = trimmed[1..].TrimStart();
        }

        var buildIndex = trimmed.IndexOf('+');
        if (buildIndex >= 0)
        {
            trimmed = trimmed[..buildIndex];
        }

        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return false;
        }

        string coreText;
        var preReleaseParts = Array.Empty<string>();
        string? normalizedPreRelease = null;

        var dashIndex = trimmed.IndexOf('-');
        if (dashIndex >= 0)
        {
            coreText = trimmed[..dashIndex];
            var preReleaseText = trimmed[(dashIndex + 1)..];
            if (string.IsNullOrWhiteSpace(preReleaseText))
            {
                return false;
            }

            preReleaseParts = preReleaseText.Split('.');
            foreach (var part in preReleaseParts)
            {
                if (string.IsNullOrWhiteSpace(part))
                {
                    return false;
                }
            }

            normalizedPreRelease = string.Join('.', preReleaseParts);
        }
        else
        {
            coreText = trimmed;
        }

        var coreSegments = coreText.Split('.');
        if (coreSegments.Length is < 1 or > 4)
        {
            return false;
        }

        var coreNumbers = new int[coreSegments.Length];
        for (var i = 0; i < coreSegments.Length; i++)
        {
            if (!int.TryParse(coreSegments[i], NumberStyles.None, CultureInfo.InvariantCulture, out var segmentNumber))
            {
                return false;
            }

            coreNumbers[i] = segmentNumber;
        }

        var canonicalCore = string.Join('.', coreNumbers);
        var canonicalText = normalizedPreRelease is null
            ? canonicalCore
            : $"{canonicalCore}-{normalizedPreRelease}";

        parsed = new ParsedSemVer(coreNumbers, preReleaseParts, canonicalText);
        return true;
    }

    private readonly record struct ParsedSemVer(
        int[] CoreParts,
        IReadOnlyList<string> PreReleaseIdentifiers,
        string CanonicalText);
}
