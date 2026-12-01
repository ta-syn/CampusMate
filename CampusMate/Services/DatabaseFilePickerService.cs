using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CampusMate.Infrastructure;

namespace CampusMate.Services;

/// <summary>
/// Avalonia StorageProvider implementation for picking SQLite backup export and restore files.
/// </summary>
public sealed class DatabaseFilePickerService : IDatabaseFilePicker
{
    private static readonly FilePickerFileType SqliteFileFilter = new("SQLite Database Backup")
    {
        Patterns = ["*.db", "*.sqlite", "*.sqlite3"],
        MimeTypes = ["application/x-sqlite3", "application/vnd.sqlite3"]
    };

    public async Task<string?> PickExportBackupPathAsync(
        string suggestedFileName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var topLevel = TopLevelResolver.ResolveActiveTopLevel();
        if (topLevel?.StorageProvider is not { CanSave: true } storageProvider)
        {
            return null;
        }

        var options = new FilePickerSaveOptions
        {
            Title = "Export CampusMate SQLite Backup",
            SuggestedFileName = suggestedFileName,
            DefaultExtension = "db",
            FileTypeChoices = [SqliteFileFilter],
            ShowOverwritePrompt = true
        };

        var file = await Dispatcher.UIThread.InvokeAsync(() => storageProvider.SaveFilePickerAsync(options));
        return file?.TryGetLocalPath();
    }

    public async Task<string?> PickRestoreBackupPathAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var topLevel = TopLevelResolver.ResolveActiveTopLevel();
        if (topLevel?.StorageProvider is not { CanOpen: true } storageProvider)
        {
            return null;
        }

        var options = new FilePickerOpenOptions
        {
            Title = "Select CampusMate Backup File to Restore",
            AllowMultiple = false,
            FileTypeFilter = [SqliteFileFilter]
        };

        var files = await Dispatcher.UIThread.InvokeAsync(() => storageProvider.OpenFilePickerAsync(options));
        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }
}
