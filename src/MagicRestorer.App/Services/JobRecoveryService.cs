using MagicRestorer.Models;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MagicRestorer.Services;

public sealed class JobRecoveryService
{
    public const string ManifestFileName = "job-manifest.json";
    private readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };
    private readonly IReadOnlyList<string> _jobsRoots;
    public string JobsRoot => _jobsRoots[0];

    public JobRecoveryService(string? jobsRoot = null)
    {
        _jobsRoots = new[] { Path.GetFullPath(jobsRoot ?? WorkspaceStorageService.LegacyDefaultRoot) };
    }

    public JobRecoveryService(IEnumerable<string> jobsRoots)
    {
        _jobsRoots = jobsRoots.Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(Path.GetFullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (_jobsRoots.Count == 0)
            _jobsRoots = new[] { Path.GetFullPath(WorkspaceStorageService.LegacyDefaultRoot) };
    }

    public JobManifest Create(string workspace, VideoJobSettings settings)
    {
        var manifest = new JobManifest
        {
            WorkspacePath = Path.GetFullPath(workspace),
            Settings = settings,
            OwnerProcessId = Environment.ProcessId
        };
        Save(manifest);
        return manifest;
    }

    public JobManifest? Load(string workspace)
    {
        try
        {
            var path = Path.Combine(Path.GetFullPath(workspace), ManifestFileName);
            return File.Exists(path)
                ? JsonSerializer.Deserialize<JobManifest>(File.ReadAllText(path), _options)
                : null;
        }
        catch
        {
            return null;
        }
    }

    public IReadOnlyList<JobManifest> FindRecoverable()
    {
        return _jobsRoots.Where(Directory.Exists)
            .SelectMany(Directory.EnumerateDirectories)
            .Select(Load)
            .Where(manifest => manifest is not null && manifest.Settings is not null &&
                               (manifest.Status is JobManifestStatus.Interrupted or JobManifestStatus.Failed ||
                                manifest.Status == JobManifestStatus.Running && !IsOwnedByRunningProcess(manifest)))
            .Cast<JobManifest>()
            .OrderByDescending(manifest => manifest.UpdatedAt)
            .ToArray();
    }

    public void Update(JobManifest manifest, JobManifestStatus status, string currentStage,
        string? lastCompletedStage = null, string? error = null, IReadOnlyList<double>? sceneChangeTimes = null)
    {
        manifest.Status = status;
        if (status == JobManifestStatus.Running) manifest.OwnerProcessId = Environment.ProcessId;
        manifest.CurrentStage = currentStage;
        if (lastCompletedStage is not null) manifest.LastCompletedStage = lastCompletedStage;
        manifest.LastError = error;
        if (sceneChangeTimes is not null) manifest.SceneChangeTimes = sceneChangeTimes.ToList();
        manifest.UpdatedAt = DateTimeOffset.Now;
        Save(manifest);
    }

    public bool IsValidWorkspace(string workspace)
    {
        try
        {
            var full = Path.GetFullPath(workspace);
            return _jobsRoots.Any(value => full.StartsWith(
                       value.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
                       StringComparison.OrdinalIgnoreCase)) && Directory.Exists(full);
        }
        catch
        {
            return false;
        }
    }

    public DeletedRecoverableJob DeleteRecoverableJob(string workspace)
    {
        var full = Path.GetFullPath(workspace);
        var parent = Directory.GetParent(full)?.FullName;
        var managedRoot = _jobsRoots.FirstOrDefault(root => string.Equals(
            root.TrimEnd(Path.DirectorySeparatorChar),
            parent?.TrimEnd(Path.DirectorySeparatorChar),
            StringComparison.OrdinalIgnoreCase));
        if (managedRoot is null)
            throw new InvalidOperationException(LocalizationService.T("DeleteJobOutsideRoot"));
        if (!Directory.Exists(full))
            throw new DirectoryNotFoundException(LocalizationService.T("DeleteJobMissing"));

        var manifest = Load(full)
            ?? throw new InvalidOperationException(LocalizationService.T("DeleteJobInvalidManifest"));
        if (!string.Equals(Path.GetFullPath(manifest.WorkspacePath), full,
                StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(LocalizationService.T("DeleteJobManifestMismatch"));
        if (manifest.Settings is null)
            throw new InvalidOperationException(LocalizationService.T("DeleteJobInvalidManifest"));
        if (manifest.Status is not (JobManifestStatus.Interrupted or JobManifestStatus.Failed))
            throw new InvalidOperationException(LocalizationService.T("DeleteJobStatusRejected", manifest.Status));

        var releasedBytes = WorkspaceStorageService.GetDirectorySize(full, CancellationToken.None);
        var archiveDirectory = Directory.CreateDirectory(Path.Combine(managedRoot, "Logs", "DeletedJobs")).FullName;
        var archivePrefix = $"{DateTime.Now:yyyyMMdd_HHmmss}_{manifest.JobId}_{Guid.NewGuid():N}";
        var archivedManifest = Path.Combine(archiveDirectory, archivePrefix + ".manifest.json");
        File.Copy(Path.Combine(full, ManifestFileName), archivedManifest, overwrite: false);

        string? archivedLog = null;
        var sourceLog = Path.Combine(full, "magic-restorer.log");
        if (File.Exists(sourceLog))
        {
            archivedLog = Path.Combine(archiveDirectory, archivePrefix + ".log");
            File.Copy(sourceLog, archivedLog, overwrite: false);
        }

        Directory.Delete(full, recursive: true);
        return new DeletedRecoverableJob(full, releasedBytes, archivedManifest, archivedLog);
    }

    private void Save(JobManifest manifest)
    {
        Directory.CreateDirectory(manifest.WorkspacePath);
        var path = Path.Combine(manifest.WorkspacePath, ManifestFileName);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(manifest, _options));
        File.Move(temporary, path, overwrite: true);
    }

    private static bool IsOwnedByRunningProcess(JobManifest manifest)
    {
        try
        {
            if (manifest.OwnerProcessId > 0)
            {
                using var owner = Process.GetProcessById(manifest.OwnerProcessId);
                return !owner.HasExited && owner.StartTime <= manifest.CreatedAt.LocalDateTime.AddMinutes(1);
            }

            // Manifests created before OwnerProcessId was introduced can still belong
            // to a running older app. Its process must have started no later than the job.
            return Process.GetProcessesByName("MagicRestorer").Any(process =>
            {
                using (process)
                {
                    try { return !process.HasExited && process.StartTime <= manifest.CreatedAt.LocalDateTime.AddMinutes(1); }
                    catch { return false; }
                }
            });
        }
        catch
        {
            return false;
        }
    }
}
