using MagicRestorer.Models;
using System.Diagnostics;
using System.IO;

namespace MagicRestorer.Services;

public sealed class ToolLocator
{
    private readonly string _baseDirectory;

    public ToolLocator(string? baseDirectory = null)
    {
        _baseDirectory = baseDirectory ?? AppContext.BaseDirectory;
    }

    public ToolPaths ResolveAll()
    {
        return new ToolPaths
        {
            Ffmpeg = FindExecutable("MAGIC_RESTORER_FFMPEG", new[]
            {
                Path.Combine(_baseDirectory, "tools", "ffmpeg", "bin", "ffmpeg.exe"),
                Path.Combine(_baseDirectory, "tools", "ffmpeg", "ffmpeg.exe")
            }, "ffmpeg.exe"),
            Ffprobe = FindExecutable("MAGIC_RESTORER_FFPROBE", new[]
            {
                Path.Combine(_baseDirectory, "tools", "ffmpeg", "bin", "ffprobe.exe"),
                Path.Combine(_baseDirectory, "tools", "ffmpeg", "ffprobe.exe")
            }, "ffprobe.exe"),
            RealEsrgan = FindExecutable("MAGIC_RESTORER_REALESRGAN", new[]
            {
                Path.Combine(_baseDirectory, "tools", "realesrgan", "realesrgan-ncnn-vulkan.exe")
            }, "realesrgan-ncnn-vulkan.exe"),
            Rife = FindExecutable("MAGIC_RESTORER_RIFE", new[]
            {
                Path.Combine(_baseDirectory, "tools", "rife", "rife-ncnn-vulkan.exe")
            }, "rife-ncnn-vulkan.exe")
        };
    }

    private static string? FindExecutable(string environmentVariable, IEnumerable<string> localCandidates, string pathName)
    {
        var configured = Environment.GetEnvironmentVariable(environmentVariable);
        if (!string.IsNullOrWhiteSpace(configured) && File.Exists(configured))
            return Path.GetFullPath(configured);

        foreach (var candidate in localCandidates)
        {
            if (File.Exists(candidate)) return Path.GetFullPath(candidate);
        }

        return FindOnPath(pathName);
    }

    private static string? FindOnPath(string executable)
    {
        try
        {
            var info = new ProcessStartInfo
            {
                FileName = "where.exe",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            info.ArgumentList.Add(executable);

            using var process = Process.Start(info);
            if (process is null) return null;
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit(3000);
            if (process.ExitCode != 0) return null;

            return output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault(File.Exists);
        }
        catch
        {
            return null;
        }
    }
}
