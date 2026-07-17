namespace MagicRestorer.Models;

public enum ToolUpdateState
{
    Current,
    UpdateAvailable,
    Unknown,
    Error
}

public sealed record ToolUpdateResult(
    string ToolName,
    string InstalledVersion,
    string? LatestVersion,
    ToolUpdateState State,
    string OfficialSourceUrl,
    string Message);

public sealed record ToolUpdateReport(DateTimeOffset CheckedAt, IReadOnlyList<ToolUpdateResult> Results)
{
    public bool HasUpdates => Results.Any(x => x.State == ToolUpdateState.UpdateAvailable);
    public bool HasErrors => Results.Any(x => x.State == ToolUpdateState.Error);
}
