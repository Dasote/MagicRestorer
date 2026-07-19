namespace MagicRestorer.Models;

public sealed record DeletedRecoverableJob(
    string WorkspacePath,
    long ReleasedBytes,
    string ArchivedManifestPath,
    string? ArchivedLogPath);
