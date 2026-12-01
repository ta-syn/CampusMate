using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Manages the single active Student Profile stored locally in SQLite.
/// </summary>
public interface IStudentService
{
    /// <summary>
    /// Returns the single active student profile (ordered deterministically by Id), or null if none exists.
    /// </summary>
    Task<Student?> GetActiveProfileAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns lightweight student identity metadata without loading binary avatar data.
    /// </summary>
    Task<StudentIdentityProjection?> GetActiveIdentitySummaryAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates the student profile when none exists. Throws if validation fails or an active profile already exists.
    /// </summary>
    Task<Student> CreateProfileAsync(StudentInput input, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing student profile after enforcing domain validation and uniqueness checks.
    /// </summary>
    Task<Student> UpdateProfileAsync(int id, StudentInput input, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates or clears the stored profile picture bytes for an existing student record.
    /// </summary>
    Task<Student> UpdateAvatarAsync(int id, byte[]? avatarData, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the student profile matching <paramref name="id"/>.
    /// </summary>
    Task<bool> DeleteProfileAsync(int id, CancellationToken cancellationToken = default);
}
