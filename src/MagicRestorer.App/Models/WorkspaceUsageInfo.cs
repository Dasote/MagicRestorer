namespace MagicRestorer.Models;

public sealed record WorkspaceUsageInfo(
    string RootPath,
    long TotalBytes,
    long CompletedJobBytes,
    int CompletedJobCount,
    int RecoverableJobCount);
