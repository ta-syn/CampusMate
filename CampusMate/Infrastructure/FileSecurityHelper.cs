using System;
using System.IO;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CampusMate.Infrastructure;

/// <summary>
/// Applies strict owner-only permissions (POSIX 0600 / Windows owner-only NTFS ACL) across local SQLite databases,
/// encryption keys, keystores, preferences JSON, and exported encrypted vault artifacts.
/// </summary>
public static class FileSecurityHelper
{
    public static void RestrictOwnerOnlyPermissions(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return;
        }

        if (OperatingSystem.IsWindows())
        {
            RestrictWindowsOwnerOnlyAcl(filePath);
            return;
        }

        try
        {
            File.SetUnixFileMode(filePath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
        catch
        {
            // Ignore filesystems that do not support POSIX file modes cleanly.
        }
    }

    public static void WriteAllTextRestricted(string path, string contents)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        using var stream = OpenRestrictedWriteStream(path, async: false);
        using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        writer.Write(contents);
        writer.Flush();
        RestrictOwnerOnlyPermissions(path);
    }

    public static async Task WriteAllTextRestrictedAsync(
        string path,
        string contents,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        await using var stream = OpenRestrictedWriteStream(path, async: true);
        await using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        await writer.WriteAsync(contents.AsMemory(), cancellationToken).ConfigureAwait(false);
        await writer.FlushAsync(cancellationToken).ConfigureAwait(false);
        RestrictOwnerOnlyPermissions(path);
    }

    public static async Task WriteAllBytesRestrictedAsync(
        string path,
        byte[] bytes,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        await using var stream = OpenRestrictedWriteStream(path, async: true);
        await stream.WriteAsync(bytes.AsMemory(), cancellationToken).ConfigureAwait(false);
        await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
        RestrictOwnerOnlyPermissions(path);
    }

    public static void CopyFileRestricted(string sourcePath, string destinationPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationPath);
        using var src = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var dst = OpenRestrictedWriteStream(destinationPath, async: false);
        src.CopyTo(dst);
        dst.Flush();
        RestrictOwnerOnlyPermissions(destinationPath);
    }

    public static void RestrictDatabaseArtifactsPermissions(string databaseFilePath)
    {
        if (string.IsNullOrWhiteSpace(databaseFilePath))
        {
            return;
        }

        RestrictOwnerOnlyPermissions(databaseFilePath);
        RestrictOwnerOnlyPermissions($"{databaseFilePath}-wal");
        RestrictOwnerOnlyPermissions($"{databaseFilePath}-shm");
        RestrictOwnerOnlyPermissions($"{databaseFilePath}.dbkey");
        RestrictOwnerOnlyPermissions($"{databaseFilePath}.prefs.json");
        RestrictOwnerOnlyPermissions($"{databaseFilePath}.secrets.json");
        RestrictOwnerOnlyPermissions($"{databaseFilePath}.keystore");
    }

    private static FileStream OpenRestrictedWriteStream(string path, bool async)
    {
        var options = new FileStreamOptions
        {
            Mode = FileMode.Create,
            Access = FileAccess.Write,
            Share = FileShare.None,
            BufferSize = 4096,
            Options = async ? FileOptions.Asynchronous : FileOptions.None
        };

        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        return new FileStream(path, options);
    }

    [SupportedOSPlatform("windows")]
    private static void RestrictWindowsOwnerOnlyAcl(string filePath)
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var userSid = identity.User;
            if (userSid is null)
            {
                return;
            }

            var fileInfo = new FileInfo(filePath);
            var security = new FileSecurity();
            security.SetOwner(userSid);
            security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            security.AddAccessRule(new FileSystemAccessRule(
                userSid,
                FileSystemRights.FullControl,
                AccessControlType.Allow));
            fileInfo.SetAccessControl(security);
        }
        catch
        {
            // Ignore non-NTFS filesystems or restricted containers.
        }
    }
}
