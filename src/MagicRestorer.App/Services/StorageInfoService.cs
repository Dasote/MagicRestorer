using MagicRestorer.Models;
using System.Diagnostics;
using System.IO;

namespace MagicRestorer.Services;

public sealed class StorageInfoService
{
    public async Task<WorkspaceStorageInfo?> TryDetectAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            var drive = Path.GetPathRoot(Path.GetFullPath(path))?.TrimEnd('\\');
            if (string.IsNullOrWhiteSpace(drive) || drive.Length < 1) return null;
            var letter = drive[0];
            var script = $"$d=Get-Partition -DriveLetter '{letter}'|Get-Disk;" +
                         "$p=Get-PhysicalDisk|Where-Object FriendlyName -eq $d.FriendlyName|Select-Object -First 1;" +
                         "Write-Output ($d.FriendlyName+'|'+$p.MediaType+'|'+$d.BusType)";
            var startInfo = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            startInfo.ArgumentList.Add("-NoProfile");
            startInfo.ArgumentList.Add("-NonInteractive");
            startInfo.ArgumentList.Add("-Command");
            startInfo.ArgumentList.Add(script);
            using var process = Process.Start(startInfo);
            if (process is null) return null;
            var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            if (process.ExitCode != 0) return null;
            var fields = output.Trim().Split('|', StringSplitOptions.TrimEntries);
            return fields.Length >= 3 ? new WorkspaceStorageInfo(drive, fields[0], fields[1], fields[2]) : null;
        }
        catch
        {
            return null;
        }
    }
}
