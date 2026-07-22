namespace MagicRestorer.Models;

public enum JobManifestStatus
{
    Running,
    Interrupted,
    Failed,
    Completed
}

public sealed class JobManifest
{
    public int SchemaVersion { get; set; } = 2;
    public string JobId { get; set; } = Guid.NewGuid().ToString("N");
    public string WorkspacePath { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.Now;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.Now;
    public JobManifestStatus Status { get; set; } = JobManifestStatus.Running;
    public int OwnerProcessId { get; set; }
    public string CurrentStage { get; set; } = "Preparing";
    public string LastCompletedStage { get; set; } = "None";
    public string? LastError { get; set; }
    public List<double> SceneChangeTimes { get; set; } = new();
    public string? RealEsrganModelName { get; set; }
    public int? RealEsrganScale { get; set; }
    public bool? RealEsrganUseTta { get; set; }
    public VideoJobSettings? Settings { get; set; }
}
