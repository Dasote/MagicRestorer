namespace MagicRestorer.Models;

public sealed record PipelineProgress(
    string Stage,
    double Percent,
    string? Message = null,
    TimeSpan? EstimatedRemaining = null);
