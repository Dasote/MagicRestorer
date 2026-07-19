namespace MagicRestorer.Models;

public enum UpscaleModelPreset
{
    General,
    Anime,
    Game
}

public enum QualityPreset
{
    High,
    Standard,
    Highest
}

public enum PerformancePreset
{
    Balanced,
    Fast,
    Maximum
}

public enum FrameRateMode
{
    Keep,
    Double,
    Target60,
    Target90,
    Target120,
    Custom
}

public enum OutputResolutionMode
{
    Original,
    FullHd,
    QuadHd,
    UltraHd,
    Scale2x,
    Scale4x,
    Monitor,
    Custom
}

public enum AspectRatioMode
{
    Fit,
    Pad,
    Crop,
    Custom
}

public sealed class VideoJobSettings
{
    public required string InputPath { get; init; }
    public required string OutputPath { get; init; }
    public UpscaleModelPreset ModelPreset { get; init; } = UpscaleModelPreset.General;
    public QualityPreset QualityPreset { get; init; } = QualityPreset.High;
    public PerformancePreset PerformancePreset { get; init; } = PerformancePreset.Balanced;
    public OutputResolutionMode OutputResolution { get; init; } = OutputResolutionMode.Scale2x;
    public FrameRateMode FrameRateMode { get; init; } = FrameRateMode.Keep;
    public AspectRatioMode AspectRatioMode { get; init; } = AspectRatioMode.Fit;
    public int MonitorWidth { get; init; }
    public int MonitorHeight { get; init; }
    public double MonitorRefreshRate { get; init; }
    public int CustomWidth { get; init; }
    public int CustomHeight { get; init; }
    public double CustomFramesPerSecond { get; init; }
    public bool Deinterlace { get; init; }
    public bool Denoise { get; init; } = true;
    public bool ProtectSceneChanges { get; init; } = true;
    public bool PreviewOnly { get; init; }
    public int PreviewSeconds { get; init; } = 10;
    public bool RangeEnabled { get; init; }
    public double RangeStartSeconds { get; init; }
    public double RangeEndSeconds { get; init; }
    public bool KeepWorkspace { get; init; }
    public int RealEsrganGpuId { get; init; } = 0;
    public int RealEsrganTileSize { get; init; } = 0;
    public int RealEsrganLoadThreads { get; init; } = 1;
    public int RealEsrganProcessThreads { get; init; } = 2;
    public int RealEsrganSaveThreads { get; init; } = 2;
    public string WorkspaceRootPath { get; init; } = string.Empty;
    public string? ResumeWorkspace { get; set; }
}
