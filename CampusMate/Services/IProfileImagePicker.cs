using System.Threading;
using System.Threading.Tasks;

namespace CampusMate.Services;

/// <summary>
/// Opens the native device file dialog so a student can pick a profile picture offline.
/// </summary>
public interface IProfileImagePicker
{
    /// <summary>
    /// Prompts the user to pick a local image file. Returns null when the picker dialog is cancelled.
    /// </summary>
    Task<ProfileAvatarPickResult?> PickProfileImageAsync(CancellationToken cancellationToken = default);
}
