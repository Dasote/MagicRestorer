using MagicRestorer.Models;
using System.Diagnostics;
using System.Globalization;

namespace MagicRestorer.Services;

public sealed class HardwareMetricsService
{
    public async Task<HardwareMetrics?> TryReadNvidiaAsync(int gpuId, CancellationToken cancellationToken)
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "nvidia-smi.exe",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            startInfo.ArgumentList.Add("--id=" + gpuId.ToString(CultureInfo.InvariantCulture));
            startInfo.ArgumentList.Add("--query-gpu=utilization.gpu,memory.used,memory.total,power.draw");
            startInfo.ArgumentList.Add("--format=csv,noheader,nounits");

            using var process = Process.Start(startInfo);
            if (process is null) return null;
            var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            if (process.ExitCode != 0) return null;

            var fields = output.Trim().Split(',', StringSplitOptions.TrimEntries);
            if (fields.Length < 4) return null;
            return new HardwareMetrics(
                int.Parse(fields[0], CultureInfo.InvariantCulture),
                int.Parse(fields[1], CultureInfo.InvariantCulture),
                int.Parse(fields[2], CultureInfo.InvariantCulture),
                double.Parse(fields[3], CultureInfo.InvariantCulture));
        }
        catch
        {
            return null;
        }
    }
}
