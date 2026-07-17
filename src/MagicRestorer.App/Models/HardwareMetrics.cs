namespace MagicRestorer.Models;

public sealed record HardwareMetrics(
    int GpuUtilizationPercent,
    int GpuMemoryUsedMiB,
    int GpuMemoryTotalMiB,
    double GpuPowerWatts);
