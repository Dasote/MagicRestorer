using MagicRestorer.Services;

namespace MagicRestorer.Models;

public sealed class DisplayInfo
{
    public required string Id { get; init; }
    public required string DeviceName { get; init; }
    public required string DisplayName { get; init; }
    public bool IsPrimary { get; init; }
    public int PixelWidth { get; init; }
    public int PixelHeight { get; init; }
    public double RefreshRate { get; init; }
    public double ScalePercent { get; init; } = 100;
    public bool? IsHdrSupported { get; init; }
    public bool? IsHdrEnabled { get; init; }
    public int WorkAreaX { get; init; }
    public int WorkAreaY { get; init; }
    public int WorkAreaWidth { get; init; }
    public int WorkAreaHeight { get; init; }
    public bool IsPortrait => PixelHeight > PixelWidth;
    public string DisplayLabel => ToDisplayString();

    public string ToDisplayString()
    {
        var primary = IsPrimary ? LocalizationService.T("PrimarySuffix") : string.Empty;
        var hdr = IsHdrEnabled == true ? LocalizationService.T("HdrEnabledSuffix") :
            IsHdrSupported == true ? LocalizationService.T("HdrSupportedSuffix") : string.Empty;
        return $"{DisplayName}{primary} — {PixelWidth}×{PixelHeight} / {RefreshRate:0.##}Hz / {ScalePercent:0}%{hdr}";
    }

    public override string ToString() => ToDisplayString();
}
