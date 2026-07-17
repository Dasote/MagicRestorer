using MagicRestorer.Services;

namespace MagicRestorer.Models;

public sealed class VideoMetadata
{
    public int Width { get; init; }
    public int Height { get; init; }
    public double FramesPerSecond { get; init; }
    public double DurationSeconds { get; init; }
    public long EstimatedFrameCount { get; init; }
    public string FieldOrder { get; init; } = "unknown";

    public bool IsInterlaced => FieldOrder is not ("progressive" or "unknown" or "");

    public string ToDisplayString()
    {
        var duration = TimeSpan.FromSeconds(Math.Max(0, DurationSeconds));
        var scan = IsInterlaced ? LocalizationService.T("Interlaced", FieldOrder) : LocalizationService.T("Progressive");
        return LocalizationService.T("VideoMetadata", Width, Height, FramesPerSecond, duration, EstimatedFrameCount, scan);
    }
}
