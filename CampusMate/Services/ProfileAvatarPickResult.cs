namespace CampusMate.Services;

/// <summary>
/// Result returned when selecting and validating a local profile image from the user's device.
/// </summary>
public sealed record ProfileAvatarPickResult(
    byte[]? ImageBytes,
    string? FileName,
    string? ErrorMessage);
