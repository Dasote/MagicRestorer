using System.IO;

namespace MagicRestorer.Services;

public sealed record WorkspaceRootInfo(string Path, string DriveName, long AvailableFreeBytes);

public static class WorkspaceStorageService
{
    public static string LegacyDefaultRoot => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MagicRestorer", "Jobs");

    public static string GetPreferredRoot()
    {
        try
        {
            var drive = new DriveInfo("D:\\");
            if (drive.IsReady) return @"D:\MagicRestorer-Temp";
        }
        catch
        {
            // A D: drive is optional on other computers.
        }
        return LegacyDefaultRoot;
    }

    public static string ResolveRoot(string? configuredPath)
        => Path.GetFullPath(string.IsNullOrWhiteSpace(configuredPath) ? GetPreferredRoot() : configuredPath.Trim());

    public static WorkspaceRootInfo PrepareRoot(string? configuredPath)
    {
        var root = ResolveRoot(configuredPath);
        var driveRoot = Path.GetPathRoot(root)
            ?? throw new InvalidOperationException(LocalizationService.T("WorkspaceDriveUnknown"));
        if (root.TrimEnd(Path.DirectorySeparatorChar).Equals(
                driveRoot.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException(LocalizationService.T("WorkspaceRootRejected"), nameof(configuredPath));

        Directory.CreateDirectory(root);
        var probe = Path.Combine(root, $".magic-restorer-write-test-{Guid.NewGuid():N}.tmp");
        using (var stream = new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                   1, FileOptions.DeleteOnClose))
        {
            stream.WriteByte(0);
            stream.Flush(flushToDisk: true);
        }

        var drive = new DriveInfo(driveRoot);
        return new WorkspaceRootInfo(root, drive.Name, drive.AvailableFreeSpace);
    }
}
