namespace CampusMate.Models;

/// <summary>
/// Represents the startup authentication gate state computed from SQLite.
/// </summary>
public enum AuthMode
{
    Register = 0,
    Login = 1,
    SetPassword = 2,
    Recover = 3
}

/// <summary>
/// Input model used during offline student registration (profile + initial password).
/// </summary>
public sealed record RegisterStudentInput(
    string FullName,
    string StudentId,
    string Email,
    string Department,
    string University,
    string Semester,
    string Password,
    string ConfirmPassword);

/// <summary>
/// Describes the authentication mode required on launch or after signing out.
/// </summary>
public sealed record AuthStartupState(
    AuthMode Mode,
    Student? ExistingStudent);

/// <summary>
/// Result returned when attempting to sign in locally.
/// </summary>
public sealed record LoginResult(
    bool Succeeded,
    Student? Student,
    string? ErrorMessage);

/// <summary>
/// Lightweight active student projection avoiding avatar and auth blobs on Dashboard summaries.
/// </summary>
public sealed record StudentIdentityProjection(
    string FullName,
    string StudentId,
    string Department,
    string Semester);
