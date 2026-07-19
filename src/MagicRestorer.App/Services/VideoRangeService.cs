using MagicRestorer.Models;
using System.Globalization;

namespace MagicRestorer.Services;

public static class VideoRangeService
{
    private const double MinimumDurationSeconds = 0.1;

    public static VideoRange Resolve(VideoJobSettings settings, VideoMetadata metadata)
    {
        var sourceDuration = Math.Max(MinimumDurationSeconds, metadata.DurationSeconds);
        var start = settings.RangeEnabled ? settings.RangeStartSeconds : 0;
        var end = settings.RangeEnabled ? settings.RangeEndSeconds : sourceDuration;
        if (!double.IsFinite(start) || start < 0 || start >= sourceDuration)
            throw new ArgumentOutOfRangeException(nameof(settings.RangeStartSeconds),
                LocalizationService.T("RangeStartInvalid"));
        if (!double.IsFinite(end) || end <= start || end > sourceDuration + 0.05)
            throw new ArgumentOutOfRangeException(nameof(settings.RangeEndSeconds),
                LocalizationService.T("RangeEndInvalid"));
        end = Math.Min(end, sourceDuration);
        if (settings.PreviewOnly)
            end = Math.Min(end, start + Math.Max(1, settings.PreviewSeconds));
        var duration = end - start;
        if (duration < MinimumDurationSeconds)
            throw new ArgumentException(LocalizationService.T("RangeTooShort"));
        var partial = start > 0.001 || end < sourceDuration - 0.001;
        return new VideoRange(start, duration, partial);
    }

    public static bool TryParseTimecode(string? value, out double seconds)
    {
        seconds = 0;
        var text = value?.Trim();
        if (string.IsNullOrWhiteSpace(text)) return false;
        var parts = text.Split(':');
        if (parts.Length is < 1 or > 3) return false;
        if (parts.Any(part => !double.TryParse(part, NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out _))) return false;
        var values = parts.Select(part => double.Parse(part, CultureInfo.InvariantCulture)).ToArray();
        if (values.Any(number => number < 0)) return false;
        seconds = values.Length switch
        {
            3 when values[1] < 60 && values[2] < 60 => values[0] * 3600 + values[1] * 60 + values[2],
            2 when values[1] < 60 => values[0] * 60 + values[1],
            1 => values[0],
            _ => double.NaN
        };
        return double.IsFinite(seconds);
    }

    public static string FormatTimecode(double seconds)
    {
        var value = TimeSpan.FromSeconds(Math.Max(0, seconds));
        var wholeHours = (long)value.TotalHours;
        return $"{wholeHours:00}:{value.Minutes:00}:{value.Seconds:00}.{value.Milliseconds / 100:0}";
    }
}
