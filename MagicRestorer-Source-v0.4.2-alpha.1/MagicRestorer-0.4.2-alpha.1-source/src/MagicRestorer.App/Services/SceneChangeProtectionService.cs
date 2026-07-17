using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace MagicRestorer.Services;

public sealed partial class SceneChangeProtectionService
{
    public IReadOnlyList<double> ParseSceneChangeTimes(string ffmpegOutput)
        => SceneTimeRegex().Matches(ffmpegOutput)
            .Select(match => double.TryParse(match.Groups[1].Value, NumberStyles.Float,
                CultureInfo.InvariantCulture, out var value) ? value : -1)
            .Where(value => value >= 0)
            .Distinct()
            .OrderBy(value => value)
            .ToArray();

    public IReadOnlyDictionary<int, int> BuildReplacementMap(
        int sourceFrameCount,
        int outputFrameCount,
        IReadOnlyList<double> sceneChangeTimes,
        double durationSeconds)
    {
        var replacements = new Dictionary<int, int>();
        if (sourceFrameCount < 2 || outputFrameCount < 2 || durationSeconds <= 0)
            return replacements;

        foreach (var sceneTime in sceneChangeTimes)
        {
            var cutSourceIndex = Math.Clamp(
                (int)Math.Round(sceneTime * sourceFrameCount / durationSeconds),
                1,
                sourceFrameCount - 1);
            var before = cutSourceIndex - 1;

            for (var outputIndex = 0; outputIndex < outputFrameCount; outputIndex++)
            {
                var sourcePosition = outputIndex * (sourceFrameCount - 1d) / (outputFrameCount - 1d);
                if (sourcePosition <= before || sourcePosition >= cutSourceIndex) continue;
                replacements[outputIndex] = sourcePosition - before < 0.5 ? before : cutSourceIndex;
            }
        }

        return replacements;
    }

    public int Apply(
        string sourceDirectory,
        string outputDirectory,
        IReadOnlyList<double> sceneChangeTimes,
        double durationSeconds)
    {
        var sourceFiles = Directory.EnumerateFiles(sourceDirectory, "*.png")
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
        var outputFiles = Directory.EnumerateFiles(outputDirectory, "*.png")
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
        var replacements = BuildReplacementMap(sourceFiles.Length, outputFiles.Length,
            sceneChangeTimes, durationSeconds);

        foreach (var (outputIndex, sourceIndex) in replacements)
            File.Copy(sourceFiles[sourceIndex], outputFiles[outputIndex], overwrite: true);
        return replacements.Count;
    }

    [GeneratedRegex(@"lavfi\.scd\.time:\s*([0-9]+(?:\.[0-9]+)?)", RegexOptions.IgnoreCase)]
    private static partial Regex SceneTimeRegex();
}
