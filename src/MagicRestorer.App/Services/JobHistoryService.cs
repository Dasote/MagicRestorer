using MagicRestorer.Models;
using System.IO;
using System.Text.Json;

namespace MagicRestorer.Services;

public sealed class JobHistoryService
{
    private const string HistoryDirectoryName = "History";
    private readonly JsonSerializerOptions _options = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };

    public string Save(string workspaceRoot, PipelineExecutionResult result)
    {
        var directory = Path.Combine(Path.GetFullPath(workspaceRoot), HistoryDirectoryName);
        Directory.CreateDirectory(directory);
        var entry = new JobHistoryEntry
        {
            JobId = result.JobId,
            InputPath = result.InputPath,
            OutputPath = result.OutputPath,
            WorkspacePath = result.WorkspacePath,
            LogPath = result.LogPath,
            StartedAt = result.StartedAt,
            CompletedAt = result.CompletedAt,
            InputWidth = result.InputWidth,
            InputHeight = result.InputHeight,
            InputFramesPerSecond = result.InputFramesPerSecond,
            OutputWidth = result.OutputWidth,
            OutputHeight = result.OutputHeight,
            OutputFramesPerSecond = result.OutputFramesPerSecond,
            OutputBytes = result.OutputBytes,
            RangeStartSeconds = result.RangeStartSeconds,
            RangeDurationSeconds = result.RangeDurationSeconds,
            ModelPreset = result.ModelPreset,
            QualityPreset = result.QualityPreset,
            PerformancePreset = result.PerformancePreset,
            BaselineEstimatedSeconds = result.BaselineEstimatedSeconds,
            Stages = result.Stages.ToList()
        };
        var path = Path.Combine(directory, $"{result.CompletedAt:yyyyMMdd_HHmmss}_{result.JobId}.json");
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(entry, _options));
        File.Move(temporary, path, overwrite: true);
        return path;
    }

    public IReadOnlyList<JobHistoryEntry> Load(IEnumerable<string> workspaceRoots, int maximum = 100)
    {
        return workspaceRoots.Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(Path.GetFullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(root => Path.Combine(root, HistoryDirectoryName))
            .Where(Directory.Exists)
            .SelectMany(directory => Directory.EnumerateFiles(directory, "*.json"))
            .Select(TryLoad)
            .Where(entry => entry is not null)
            .Cast<JobHistoryEntry>()
            .GroupBy(entry => entry.JobId, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.OrderByDescending(entry => entry.CompletedAt).First())
            .OrderByDescending(entry => entry.CompletedAt)
            .Take(Math.Max(1, maximum))
            .ToArray();
    }

    private JobHistoryEntry? TryLoad(string path)
    {
        try { return JsonSerializer.Deserialize<JobHistoryEntry>(File.ReadAllText(path), _options); }
        catch { return null; }
    }
}
