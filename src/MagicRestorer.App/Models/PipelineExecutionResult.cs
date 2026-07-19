namespace MagicRestorer.Models;

public sealed record StagePerformance(
    string Stage,
    double ElapsedSeconds,
    long Frames,
    double FramesPerSecond,
    double? AverageGpuPercent,
    long? PeakGpuMemoryMiB);

public sealed record PipelineExecutionResult(
    string JobId,
    string InputPath,
    string OutputPath,
    string WorkspacePath,
    string LogPath,
    DateTimeOffset StartedAt,
    DateTimeOffset CompletedAt,
    int InputWidth,
    int InputHeight,
    double InputFramesPerSecond,
    int OutputWidth,
    int OutputHeight,
    double OutputFramesPerSecond,
    long OutputBytes,
    double RangeStartSeconds,
    double RangeDurationSeconds,
    UpscaleModelPreset ModelPreset,
    QualityPreset QualityPreset,
    PerformancePreset PerformancePreset,
    double BaselineEstimatedSeconds,
    IReadOnlyList<StagePerformance> Stages)
{
    public TimeSpan TotalElapsed => CompletedAt - StartedAt;
}
