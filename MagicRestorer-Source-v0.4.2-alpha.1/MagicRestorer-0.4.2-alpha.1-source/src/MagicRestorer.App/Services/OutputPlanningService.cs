using MagicRestorer.Models;
using System.Globalization;

namespace MagicRestorer.Services;

public sealed class OutputPlanningService
{
    public RecommendedOutputSettings Recommend(VideoMetadata metadata, DisplayInfo display, UpscaleModelPreset preset)
    {
        var pixels = (long)metadata.Width * metadata.Height;
        var monitorPixels = (long)display.PixelWidth * display.PixelHeight;
        var resolutionReason = pixels < monitorPixels
            ? LocalizationService.T("RecommendUpscale", display.PixelWidth, display.PixelHeight)
            : pixels == monitorPixels
                ? LocalizationService.T("RecommendRestore")
                : LocalizationService.T("RecommendDownscale");

        var fpsMode = metadata.FramesPerSecond >= 59.5
            ? FrameRateMode.Keep
            : preset == UpscaleModelPreset.Game && display.RefreshRate >= 119.5
                ? FrameRateMode.Target120
                : FrameRateMode.Target60;
        var fpsReason = fpsMode switch
        {
            FrameRateMode.Keep => LocalizationService.T("RecommendKeepFps"),
            FrameRateMode.Target120 => LocalizationService.T("Recommend120"),
            _ => LocalizationService.T("Recommend60")
        };
        return new RecommendedOutputSettings(OutputResolutionMode.Monitor, fpsMode, AspectRatioMode.Fit,
            resolutionReason, fpsReason);
    }

    public OutputPlan CreatePlan(VideoMetadata metadata, DisplayInfo display, VideoJobSettings settings)
    {
        var bounds = ResolveBounds(metadata, display, settings);
        var fitted = FitWithin(metadata.Width, metadata.Height, bounds.Width, bounds.Height);
        var dimensions = settings.AspectRatioMode switch
        {
            AspectRatioMode.Pad or AspectRatioMode.Crop => (Even(bounds.Width), Even(bounds.Height)),
            _ => fitted
        };
        var fps = ResolveFramesPerSecond(metadata.FramesPerSecond, settings);
        var filter = BuildFilter(fitted.Width, fitted.Height, bounds.Width, bounds.Height, settings.AspectRatioMode);
        var pixelRatio = (double)dimensions.Item1 * dimensions.Item2 / Math.Max(1L, (long)metadata.Width * metadata.Height);
        var frameRatio = fps / Math.Max(0.001, metadata.FramesPerSecond);
        var warningParts = new List<string>();
        if (dimensions.Item1 > display.PixelWidth || dimensions.Item2 > display.PixelHeight)
            warningParts.Add(LocalizationService.T("MonitorExceeded"));
        if (fps >= 119.5) warningParts.Add(LocalizationService.T("Fps120Warning"));

        var resolutionAdvice = ((long)metadata.Width * metadata.Height) switch
        {
            var p when p < (long)display.PixelWidth * display.PixelHeight => LocalizationService.T("AdviceUpscale"),
            var p when p == (long)display.PixelWidth * display.PixelHeight => LocalizationService.T("AdviceRestore"),
            _ => settings.OutputResolution == OutputResolutionMode.Monitor ? LocalizationService.T("AdviceDownscale") : LocalizationService.T("AdviceKeepResolution")
        };
        var frameAdvice = fps > metadata.FramesPerSecond + 0.01
            ? LocalizationService.T("AdviceInterpolate", fps)
            : fps < metadata.FramesPerSecond - 0.01 ? LocalizationService.T("AdviceReduceFps") : LocalizationService.T("AdviceKeepFps");

        return new OutputPlan
        {
            OutputWidth = dimensions.Item1,
            OutputHeight = dimensions.Item2,
            OutputFramesPerSecond = fps,
            VideoFilter = filter,
            ResolutionAdvice = resolutionAdvice,
            FrameRateAdvice = frameAdvice,
            Warning = warningParts.Count == 0 ? null : string.Join(Environment.NewLine, warningParts),
            NeedsInterpolation = fps > metadata.FramesPerSecond + 0.01,
            TargetFrameCount = Math.Max(2, (long)Math.Round(metadata.EstimatedFrameCount * frameRatio)),
            PixelRatio = pixelRatio,
            FrameRatio = frameRatio,
            AiScale = dimensions.Item1 > metadata.Width * 2 || dimensions.Item2 > metadata.Height * 2 ? 4 : 2
        };
    }

    private static (int Width, int Height) ResolveBounds(VideoMetadata metadata, DisplayInfo display, VideoJobSettings settings)
        => settings.OutputResolution switch
        {
            OutputResolutionMode.Monitor => (display.PixelWidth, display.PixelHeight),
            OutputResolutionMode.FullHd => (1920, 1080),
            OutputResolutionMode.QuadHd => (2560, 1440),
            OutputResolutionMode.UltraHd => (3840, 2160),
            OutputResolutionMode.Custom => (Math.Max(2, settings.CustomWidth), Math.Max(2, settings.CustomHeight)),
            OutputResolutionMode.Scale2x => (metadata.Width * 2, metadata.Height * 2),
            OutputResolutionMode.Scale4x => (metadata.Width * 4, metadata.Height * 4),
            _ => (metadata.Width, metadata.Height)
        };

    private static double ResolveFramesPerSecond(double inputFps, VideoJobSettings settings)
        => settings.FrameRateMode switch
        {
            FrameRateMode.Double => inputFps * 2,
            FrameRateMode.Target60 => 60,
            FrameRateMode.Target90 => 90,
            FrameRateMode.Target120 => 120,
            FrameRateMode.Custom => Math.Clamp(settings.CustomFramesPerSecond, 1, 240),
            _ => inputFps
        };

    private static string BuildFilter(int width, int height, int boundWidth, int boundHeight, AspectRatioMode mode)
    {
        var w = Even(boundWidth);
        var h = Even(boundHeight);
        return mode switch
        {
            AspectRatioMode.Pad => $"scale={width}:{height}:flags=lanczos,pad={w}:{h}:(ow-iw)/2:(oh-ih)/2:black",
            AspectRatioMode.Crop => $"scale={w}:{h}:force_original_aspect_ratio=increase:flags=lanczos,crop={w}:{h}",
            _ => $"scale={width}:{height}:flags=lanczos"
        };
    }

    public static (int Width, int Height) FitWithin(int width, int height, int maxWidth, int maxHeight)
    {
        var ratio = Math.Min((double)maxWidth / width, (double)maxHeight / height);
        return (Even((int)Math.Round(width * ratio)), Even((int)Math.Round(height * ratio)));
    }

    private static int Even(int value) => Math.Max(2, value - Math.Abs(value % 2));
}
