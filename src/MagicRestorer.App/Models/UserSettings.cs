using MagicRestorer.Services;

namespace MagicRestorer.Models;

public sealed class UserSettings
{
    public int SchemaVersion { get; set; } = 1;
    public string? SelectedDisplayId { get; set; }
    public OutputResolutionMode OutputResolution { get; set; } = OutputResolutionMode.Monitor;
    public FrameRateMode FrameRateMode { get; set; } = FrameRateMode.Target60;
    public AspectRatioMode AspectRatioMode { get; set; } = AspectRatioMode.Fit;
    public int CustomWidth { get; set; } = 1920;
    public int CustomHeight { get; set; } = 1080;
    public double CustomFramesPerSecond { get; set; } = 60;
    public bool AutoApplyRecommendations { get; set; } = true;
    public bool ProtectSceneChanges { get; set; } = true;
    public string WorkspaceRootPath { get; set; } = string.Empty;
    public QualityPreset QualityPreset { get; set; } = QualityPreset.High;
    public PerformancePreset PerformancePreset { get; set; } = PerformancePreset.Balanced;
    public string Language { get; set; } = LocalizationService.Japanese;
}
