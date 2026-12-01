using System;

namespace CampusMate.Models;

/// <summary>
/// Represents the university student profile stored locally in SQLite.
/// </summary>
public sealed class Student
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string StudentId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string University { get; set; } = string.Empty;
    public string Semester { get; set; } = string.Empty;
    public string? PasswordHash { get; set; }
    public string? PasswordSalt { get; set; }
    public string? RecoveryKeyHash { get; set; }
    public string? RecoveryKeySalt { get; set; }
    public int FailedLoginCount { get; set; }
    public DateTime? LockoutUntilUtc { get; set; }
    public byte[]? AvatarData { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
