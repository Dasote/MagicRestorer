using System.Text;
using MagicRestorer.Services;

namespace MagicRestorer.Models;

public sealed class ToolPaths
{
    public string? Ffmpeg { get; init; }
    public string? Ffprobe { get; init; }
    public string? RealEsrgan { get; init; }
    public string? Rife { get; init; }

    public List<string> GetMissingFor(bool doubleFps)
    {
        var missing = new List<string>();
        if (Ffmpeg is null) missing.Add(LocalizationService.T("FfmpegMissing"));
        if (Ffprobe is null) missing.Add(LocalizationService.T("FfprobeMissing"));
        if (RealEsrgan is null) missing.Add(LocalizationService.T("RealEsrganMissing"));
        if (doubleFps && Rife is null) missing.Add(LocalizationService.T("RifeMissing"));
        return missing;
    }

    public string ToDisplayString()
    {
        var builder = new StringBuilder();
        builder.AppendLine($"FFmpeg: {Ffmpeg ?? LocalizationService.T("NotDetected")}");
        builder.AppendLine($"FFprobe: {Ffprobe ?? LocalizationService.T("NotDetected")}");
        builder.AppendLine($"Real-ESRGAN: {RealEsrgan ?? LocalizationService.T("NotDetected")}");
        builder.AppendLine($"RIFE: {Rife ?? LocalizationService.T("NotDetected")}");
        return builder.ToString().TrimEnd();
    }
}
