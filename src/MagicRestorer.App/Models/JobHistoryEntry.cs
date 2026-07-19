using System.IO;
using MagicRestorer.Services;

namespace MagicRestorer.Models;

public sealed class JobHistoryEntry
{
    public int SchemaVersion { get; set; } = 1;
    public string JobId { get; set; } = string.Empty;
    public string InputPath { get; set; } = string.Empty;
    public string OutputPath { get; set; } = string.Empty;
    public string WorkspacePath { get; set; } = string.Empty;
    public string LogPath { get; set; } = string.Empty;
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset CompletedAt { get; set; }
    public int InputWidth { get; set; }
    public int InputHeight { get; set; }
    public double InputFramesPerSecond { get; set; }
    public int OutputWidth { get; set; }
    public int OutputHeight { get; set; }
    public double OutputFramesPerSecond { get; set; }
    public long OutputBytes { get; set; }
    public double RangeStartSeconds { get; set; }
    public double RangeDurationSeconds { get; set; }
    public UpscaleModelPreset ModelPreset { get; set; }
    public QualityPreset QualityPreset { get; set; }
    public PerformancePreset PerformancePreset { get; set; }
    public double BaselineEstimatedSeconds { get; set; }
    public List<StagePerformance> Stages { get; set; } = new();

    public double TotalMinutes => Math.Max(0, (CompletedAt - StartedAt).TotalMinutes);
    public string CompletedDisplay => CompletedAt.LocalDateTime.ToString("g");
    public string InputName => Path.GetFileName(InputPath);
    public string OutputSummary => $"{OutputWidth}×{OutputHeight} / {OutputFramesPerSecond:0.###}fps";
    public string RangeSummary => RangeDurationSeconds > 0
        ? $"{VideoRangeService.FormatTimecode(RangeStartSeconds)} - {VideoRangeService.FormatTimecode(RangeStartSeconds + RangeDurationSeconds)}"
        : "-";
    public string DurationSummary => (CompletedAt - StartedAt).ToString(@"hh\:mm\:ss");
}
