using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CampusMate.Data;
using CampusMate.Infrastructure;

namespace CampusMate.Services;

/// <summary>
/// Avalonia desktop StorageProvider implementation for picking a student avatar image from the local device.
/// </summary>
public sealed class ProfileImagePickerService : IProfileImagePicker
{
    private static readonly FilePickerFileType ImageFileFilter = new("Image Files")
    {
        Patterns = ["*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp", "*.gif"],
        MimeTypes = ["image/png", "image/jpeg", "image/webp", "image/bmp", "image/gif"]
    };

    public async Task<ProfileAvatarPickResult?> PickProfileImageAsync(CancellationToken cancellationToken = default)
    {
        var topLevel = TopLevelResolver.ResolveActiveTopLevel();
        if (topLevel?.StorageProvider is not { CanOpen: true } storageProvider)
        {
            return new ProfileAvatarPickResult(null, null, "File picker is unavailable right now.");
        }

        var options = new FilePickerOpenOptions
        {
            Title = "Choose Profile Picture",
            AllowMultiple = false,
            FileTypeFilter = [ImageFileFilter]
        };

        var files = await Dispatcher.UIThread.InvokeAsync(() => storageProvider.OpenFilePickerAsync(options));
        var selected = files.Count > 0 ? files[0] : null;
        if (selected is null)
        {
            return null;
        }

        try
        {
            await using var stream = await selected.OpenReadAsync();
            if (stream.CanSeek && stream.Length > AvatarImageCodec.MaxRawUploadBytes)
            {
                return new ProfileAvatarPickResult(
                    null,
                    selected.Name,
                    "Selected image is larger than 8 MB. Please choose a smaller photo.");
            }

            using var buffer = new MemoryStream();
            var chunk = new byte[16384];
            var totalRead = 0;
            while (true)
            {
                var bytesRead = await stream.ReadAsync(chunk, cancellationToken);
                if (bytesRead == 0)
                {
                    break;
                }

                totalRead += bytesRead;
                if (totalRead > AvatarImageCodec.MaxRawUploadBytes)
                {
                    return new ProfileAvatarPickResult(
                        null,
                        selected.Name,
                        "Selected image is larger than 8 MB. Please choose a smaller photo.");
                }

                buffer.Write(chunk, 0, bytesRead);
            }

            var normalized = AvatarImageCodec.NormalizeForStorage(buffer.ToArray());
            return new ProfileAvatarPickResult(normalized, selected.Name, null);
        }
        catch (InputValidationException ex)
        {
            return new ProfileAvatarPickResult(null, selected.Name, ex.UserMessage);
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (Exception ex)
        {
            return new ProfileAvatarPickResult(
                null,
                selected.Name,
                $"Could not read the selected image: {ex.Message}");
        }
    }
}
