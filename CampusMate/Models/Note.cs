using System;

namespace CampusMate.Models;

/// <summary>
/// Represents a student's study note, optionally linked to a course or kept standalone.
/// </summary>
public sealed class Note
{
    public int Id { get; set; }
    public Guid SyncId { get; set; } = Guid.NewGuid();
    public int? CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? Tags { get; set; }
    public bool IsPinned { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Course? Course { get; set; }
}
