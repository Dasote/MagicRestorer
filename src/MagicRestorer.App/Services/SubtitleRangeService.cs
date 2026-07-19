using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace MagicRestorer.Services;

public static partial class SubtitleRangeService
{
    public static int ClampSrtFile(string path, double durationSeconds)
    {
        if (!File.Exists(path)) return 0;
        var duration = Math.Max(0, durationSeconds);
        var blocks = Regex.Split(File.ReadAllText(path), @"\r?\n\s*\r?\n")
            .Where(block => !string.IsNullOrWhiteSpace(block));
        var output = new List<string>();
        var sequence = 1;
        foreach (var block in blocks)
        {
            var lines = Regex.Split(block.Trim(), @"\r?\n");
            var timingIndex = Array.FindIndex(lines, line => line.Contains("-->", StringComparison.Ordinal));
            if (timingIndex < 0) continue;
            var match = TimingRegex().Match(lines[timingIndex]);
            if (!match.Success || !TryParseTimestamp(match.Groups[1].Value, out var start) ||
                !TryParseTimestamp(match.Groups[2].Value, out var end)) continue;
            if (start >= duration || end <= 0) continue;
            start = Math.Max(0, start);
            end = Math.Min(duration, end);
            if (end <= start + 0.001) continue;
            var textLines = lines.Skip(timingIndex + 1).ToArray();
            if (textLines.Length == 0) continue;
            output.Add(sequence.ToString(CultureInfo.InvariantCulture));
            output.Add($"{FormatTimestamp(start)} --> {FormatTimestamp(end)}");
            output.AddRange(textLines);
            output.Add(string.Empty);
            sequence++;
        }
        File.WriteAllText(path, string.Join(Environment.NewLine, output), new UTF8Encoding(false));
        return sequence - 1;
    }

    private static bool TryParseTimestamp(string value, out double seconds)
    {
        seconds = 0;
        var match = TimestampRegex().Match(value.Trim());
        if (!match.Success) return false;
        seconds = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) * 3600d +
                  int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture) * 60d +
                  int.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture) +
                  int.Parse(match.Groups[4].Value, CultureInfo.InvariantCulture) / 1000d;
        return true;
    }

    private static string FormatTimestamp(double seconds)
    {
        var totalMilliseconds = Math.Max(0L, (long)Math.Round(seconds * 1000));
        var hours = totalMilliseconds / 3_600_000;
        var minutes = totalMilliseconds / 60_000 % 60;
        var wholeSeconds = totalMilliseconds / 1000 % 60;
        var milliseconds = totalMilliseconds % 1000;
        return $"{hours:00}:{minutes:00}:{wholeSeconds:00},{milliseconds:000}";
    }

    [GeneratedRegex(@"^\s*(\d{1,}:[0-5]\d:[0-5]\d[,.]\d{3})\s*-->\s*(\d{1,}:[0-5]\d:[0-5]\d[,.]\d{3})")]
    private static partial Regex TimingRegex();

    [GeneratedRegex(@"^(\d{1,}):([0-5]\d):([0-5]\d)[,.](\d{3})$")]
    private static partial Regex TimestampRegex();
}
