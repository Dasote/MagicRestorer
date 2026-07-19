using MagicRestorer.Models;

namespace MagicRestorer.Services;

public sealed class ProcessingEstimateService
{
    public ProcessingEstimate Calculate(VideoMetadata metadata, OutputPlan plan, VideoJobSettings settings)
    {
        var range = VideoRangeService.Resolve(settings, metadata);
        var frameCount = Math.Max(1, (long)Math.Round(range.DurationSeconds * metadata.FramesPerSecond));
        var inputMegapixels = (double)metadata.Width * metadata.Height / 1_000_000d;
        var secondsPerFramePerMegapixel = settings.ModelPreset == UpscaleModelPreset.Anime ? 0.7 : 3.0;
        var aiScaleFactor = plan.AiScale == 4 ? 1.8 : 1.0;
        var qualityFactor = settings.QualityPreset == QualityPreset.Highest ? 6.0 :
            settings.QualityPreset == QualityPreset.Standard ? 0.9 : 1.0;
        var performanceFactor = settings.PerformancePreset == PerformancePreset.Balanced ? 1.0 : 0.65;
        var interpolationSeconds = plan.NeedsInterpolation
            ? frameCount * plan.FrameRatio * ((double)plan.OutputWidth * plan.OutputHeight / 1_000_000d) * 0.12
            : 0;
        var seconds = frameCount * inputMegapixels * secondsPerFramePerMegapixel * aiScaleFactor * qualityFactor +
                      interpolationSeconds * performanceFactor;
        var bytes = frameCount * ((long)metadata.Width * metadata.Height * 3L +
                                  (long)plan.OutputWidth * plan.OutputHeight * 3L);
        if (plan.NeedsInterpolation)
            bytes += (long)(frameCount * plan.FrameRatio) * plan.OutputWidth * plan.OutputHeight * 3L;
        return new ProcessingEstimate(seconds, bytes);
    }

    public EstimateCalibration Calibrate(IEnumerable<JobHistoryEntry> history, VideoJobSettings settings)
    {
        var ratios = history.Where(entry =>
                entry.BaselineEstimatedSeconds > 0 &&
                entry.ModelPreset == settings.ModelPreset &&
                entry.QualityPreset == settings.QualityPreset &&
                entry.PerformancePreset == settings.PerformancePreset)
            .OrderByDescending(entry => entry.CompletedAt)
            .Take(10)
            .Select(entry => (entry.CompletedAt - entry.StartedAt).TotalSeconds / entry.BaselineEstimatedSeconds)
            .Where(ratio => double.IsFinite(ratio) && ratio is >= 0.1 and <= 10)
            .OrderBy(ratio => ratio)
            .ToArray();
        if (ratios.Length == 0) return new EstimateCalibration(1, 0);
        var middle = ratios.Length / 2;
        var median = ratios.Length % 2 == 0 ? (ratios[middle - 1] + ratios[middle]) / 2 : ratios[middle];
        return new EstimateCalibration(Math.Clamp(median, 0.25, 4), ratios.Length);
    }
}
