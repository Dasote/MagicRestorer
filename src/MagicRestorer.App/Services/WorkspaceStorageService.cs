using MagicRestorer.Models;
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

    public static Task<WorkspaceUsageInfo> MeasureUsageAsync(string? configuredPath, CancellationToken cancellationToken)
        => Task.Run(() => MeasureUsage(configuredPath, cancellationToken), cancellationToken);

    public static long CleanupCompletedJobs(string? configuredPath)
    {
        var root = ResolveRoot(configuredPath);
        if (!Directory.Exists(root)) return 0;
        long released = 0;
        var recovery = new JobRecoveryService(root);
        foreach (var directory in EnumerateJobDirectories(root))
        {
            var manifest = recovery.Load(directory);
            if (manifest?.Status != JobManifestStatus.Completed) continue;
            released += GetDirectorySize(directory, CancellationToken.None);
            Directory.Delete(directory, recursive: true);
        }
        return released;
    }

    private static WorkspaceUsageInfo MeasureUsage(string? configuredPath, CancellationToken cancellationToken)
    {
        var root = ResolveRoot(configuredPath);
        if (!Directory.Exists(root)) return new WorkspaceUsageInfo(root, 0, 0, 0, 0);
        long total = 0;
        long completed = 0;
        var completedCount = 0;
        var recoverableCount = 0;
        var recovery = new JobRecoveryService(root);
        foreach (var directory in EnumerateJobDirectories(root))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var size = GetDirectorySize(directory, cancellationToken);
            total += size;
            var manifest = recovery.Load(directory);
            if (manifest?.Status == JobManifestStatus.Completed)
            {
                completed += size;
                completedCount++;
            }
            else if (manifest?.Status is JobManifestStatus.Interrupted or JobManifestStatus.Failed or JobManifestStatus.Running)
            {
                recoverableCount++;
            }
        }
        return new WorkspaceUsageInfo(root, total, completed, completedCount, recoverableCount);
    }

    private static IEnumerable<string> EnumerateJobDirectories(string root)
        => Directory.EnumerateDirectories(root).Where(path =>
            !Path.GetFileName(path).Equals("Logs", StringComparison.OrdinalIgnoreCase) &&
            !Path.GetFileName(path).Equals("History", StringComparison.OrdinalIgnoreCase));

    public static long GetDirectorySize(string directory, CancellationToken cancellationToken)
    {
        long total = 0;
        try
        {
            foreach (var file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
            {
                cancellationToken.ThrowIfCancellationRequested();
                try { total += new FileInfo(file).Length; } catch { }
            }
        }
        catch (UnauthorizedAccessException) { }
        catch (DirectoryNotFoundException) { }
        return total;
    }
}
