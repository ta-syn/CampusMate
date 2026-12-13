using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CampusMate.Data;
using CampusMate.Infrastructure;
using SkiaSharp;

namespace CampusMate.Services;

/// <summary>
/// Avalonia desktop StorageProvider implementation for importing a custom Glass background image safely.
/// Decodes via SkiaSharp, caps dimensions at 2560x1440 for smooth 60 FPS blur caching, and stores locally.
/// </summary>
public sealed class WallpaperImagePickerService : IWallpaperImagePicker
{
    public const int MaxRawWallpaperBytes = 15 * 1024 * 1024;
    public const int MaxWallpaperDimension = 2560;

    private static readonly FilePickerFileType ImageFileFilter = new("Wallpaper Images")
    {
        Patterns = ["*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp"],
        MimeTypes = ["image/png", "image/jpeg", "image/webp", "image/bmp"]
    };

    private readonly IDatabasePathProvider _databasePathProvider;

    public WallpaperImagePickerService(IDatabasePathProvider databasePathProvider)
    {
        ArgumentNullException.ThrowIfNull(databasePathProvider);
        _databasePathProvider = databasePathProvider;
    }

    public async Task<WallpaperPickResult?> PickWallpaperImageAsync(CancellationToken cancellationToken = default)
    {
        var topLevel = TopLevelResolver.ResolveActiveTopLevel();
        if (topLevel?.StorageProvider is not { CanOpen: true } storageProvider)
        {
            return new WallpaperPickResult(null, null, "File picker is unavailable right now.");
        }

        var options = new FilePickerOpenOptions
        {
            Title = "Choose Glass Background Image",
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
            if (stream.CanSeek && stream.Length > MaxRawWallpaperBytes)
            {
                return new WallpaperPickResult(
                    null,
                    selected.Name,
                    "Selected wallpaper is larger than 15 MB. Please choose a smaller image.");
            }

            using var buffer = new MemoryStream();
            var chunk = new byte[16384];
            var totalRead = 0;
            while (true)
            {
                var bytesRead = await stream.ReadAsync(chunk, cancellationToken).ConfigureAwait(false);
                if (bytesRead == 0)
                {
                    break;
                }

                totalRead += bytesRead;
                if (totalRead > MaxRawWallpaperBytes)
                {
                    return new WallpaperPickResult(
                        null,
                        selected.Name,
                        "Selected wallpaper is larger than 15 MB. Please choose a smaller image.");
                }

                buffer.Write(chunk, 0, bytesRead);
            }

            var normalizedBytes = NormalizeWallpaperBytes(buffer.ToArray());
            var dbDirectory = Path.GetDirectoryName(_databasePathProvider.DatabaseFilePath)
                ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CampusMate");
            var wallpaperDirectory = Path.Combine(dbDirectory, "wallpapers");
            Directory.CreateDirectory(wallpaperDirectory);
            var targetPath = Path.Combine(wallpaperDirectory, "glass-wallpaper.png");

            await FileSecurityHelper.WriteAllBytesRestrictedAsync(targetPath, normalizedBytes, cancellationToken)
                .ConfigureAwait(false);

            return new WallpaperPickResult(targetPath, selected.Name, null);
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (Exception ex)
        {
            return new WallpaperPickResult(
                null,
                selected.Name,
                $"Could not load the selected image: {ex.Message}");
        }
    }

    public static byte[] NormalizeWallpaperBytes(byte[] rawBytes)
    {
        ArgumentNullException.ThrowIfNull(rawBytes);
        if (rawBytes.Length == 0)
        {
            throw new InvalidOperationException("Selected wallpaper file is empty.");
        }

        using var ms = new MemoryStream(rawBytes, writable: false);
        using var codec = SKCodec.Create(ms)
            ?? throw new InvalidOperationException("Unsupported or corrupted image file.");
        using var decoded = SKBitmap.Decode(codec)
            ?? throw new InvalidOperationException("Unsupported or corrupted image file.");

        var scale = Math.Min(
            1.0,
            Math.Min(
                (double)MaxWallpaperDimension / Math.Max(1, decoded.Width),
                (double)MaxWallpaperDimension / Math.Max(1, decoded.Height)));

        var targetWidth = Math.Max(1, (int)Math.Round(decoded.Width * scale));
        var targetHeight = Math.Max(1, (int)Math.Round(decoded.Height * scale));

        using var targetBitmap = targetWidth == decoded.Width && targetHeight == decoded.Height
            ? decoded.Copy()
            : decoded.Resize(new SKImageInfo(targetWidth, targetHeight), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
                ?? throw new InvalidOperationException("Unable to resize wallpaper image.");

        using var encoded = SKImage.FromBitmap(targetBitmap).Encode(SKEncodedImageFormat.Png, 92)
            ?? throw new InvalidOperationException("Unable to encode normalized wallpaper.");

        return encoded.ToArray();
    }
}
