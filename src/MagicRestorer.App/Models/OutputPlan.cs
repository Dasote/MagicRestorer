namespace MagicRestorer.Models;

public sealed class OutputPlan
{
    public required int OutputWidth { get; init; }
    public required int OutputHeight { get; init; }
    public required double OutputFramesPerSecond { get; init; }
    public required string VideoFilter { get; init; }
    public required string ResolutionAdvice { get; init; }
    public required string FrameRateAdvice { get; init; }
    public string? Warning { get; init; }
    public bool NeedsInterpolation { get; init; }
    public long TargetFrameCount { get; init; }
    public double PixelRatio { get; init; }
    public double FrameRatio { get; init; }
    public int AiScale { get; init; }
}

public sealed record RecommendedOutputSettings(
    OutputResolutionMode ResolutionMode,
    FrameRateMode FrameRateMode,
    AspectRatioMode AspectRatioMode,
    string ResolutionReason,
    string FrameRateReason);
