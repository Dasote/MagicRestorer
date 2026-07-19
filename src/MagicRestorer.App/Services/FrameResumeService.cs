using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace MagicRestorer.Services;

public sealed class PendingFrameBatch : IDisposable
{
    internal PendingFrameBatch(string inputDirectory, string? temporaryDirectory,
        long completedFrameCount, long pendingFrameCount, long copiedFrameCount)
    {
        InputDirectory = inputDirectory;
        TemporaryDirectory = temporaryDirectory;
        CompletedFrameCount = completedFrameCount;
        PendingFrameCount = pendingFrameCount;
        CopiedFrameCount = copiedFrameCount;
    }

    public string InputDirectory { get; }
    public string? TemporaryDirectory { get; }
    public long CompletedFrameCount { get; }
    public long PendingFrameCount { get; }
    public long CopiedFrameCount { get; }

    public void Dispose()
    {
        if (TemporaryDirectory is null || !Directory.Exists(TemporaryDirectory)) return;
        try { Directory.Delete(TemporaryDirectory, recursive: true); }
        catch { }
    }
}

public static class FrameResumeService
{
    private static readonly byte[] PngSignature = [137, 80, 78, 71, 13, 10, 26, 10];
    private static readonly byte[] PngEndChunk = [0, 0, 0, 0, 73, 69, 78, 68, 174, 66, 96, 130];

    public static PendingFrameBatch PreparePendingBatch(string inputDirectory, string outputDirectory)
    {
        var inputFiles = Directory.EnumerateFiles(inputDirectory, "*.png")
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var pendingFiles = new List<string>();
        long completed = 0;

        foreach (var inputFile in inputFiles)
        {
            var outputFile = Path.Combine(outputDirectory, Path.GetFileName(inputFile));
            var outputExists = File.Exists(outputFile);
            if (outputExists && IsCompletePng(outputFile)) completed++;
            else
            {
                // A cancelled image write can leave a truncated PNG. Remove it so
                // progress counts and the next Real-ESRGAN write are both correct.
                if (outputExists) File.Delete(outputFile);
                pendingFiles.Add(inputFile);
            }
        }

        // A fresh job can use the original folder directly. A fully completed
        // folder needs no temporary batch and will be reused by the caller.
        if (completed == 0 || pendingFiles.Count == 0)
            return new PendingFrameBatch(inputDirectory, null, completed, pendingFiles.Count, 0);

        var workspace = Directory.GetParent(Path.GetFullPath(inputDirectory))?.FullName
            ?? throw new InvalidOperationException("The input frame directory has no workspace parent.");
        var batchDirectory = Path.Combine(workspace, $"upscale_pending_{Guid.NewGuid():N}");
        Directory.CreateDirectory(batchDirectory);
        long copied = 0;

        try
        {
            foreach (var source in pendingFiles)
            {
                var destination = Path.Combine(batchDirectory, Path.GetFileName(source));
                if (!CreateHardLink(destination, source, IntPtr.Zero))
                {
                    // Hard links are metadata-only and are normally available on
                    // NTFS. Copying is a compatibility fallback for other volumes.
                    File.Copy(source, destination, overwrite: false);
                    copied++;
                }
            }
            return new PendingFrameBatch(batchDirectory, batchDirectory,
                completed, pendingFiles.Count, copied);
        }
        catch
        {
            try { Directory.Delete(batchDirectory, recursive: true); } catch { }
            throw;
        }
    }

    public static long CountCompleteFrames(string inputDirectory, string outputDirectory)
    {
        if (!Directory.Exists(inputDirectory) || !Directory.Exists(outputDirectory)) return 0;
        return Directory.EnumerateFiles(inputDirectory, "*.png").LongCount(inputFile =>
        {
            var outputFile = Path.Combine(outputDirectory, Path.GetFileName(inputFile));
            return File.Exists(outputFile) && IsCompletePng(outputFile);
        });
    }

    private static bool IsCompletePng(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete, 4096, FileOptions.SequentialScan);
            if (stream.Length < PngSignature.Length + PngEndChunk.Length) return false;

            Span<byte> signature = stackalloc byte[PngSignature.Length];
            stream.ReadExactly(signature);
            if (!signature.SequenceEqual(PngSignature)) return false;

            stream.Seek(-PngEndChunk.Length, SeekOrigin.End);
            Span<byte> endChunk = stackalloc byte[PngEndChunk.Length];
            stream.ReadExactly(endChunk);
            return endChunk.SequenceEqual(PngEndChunk);
        }
        catch
        {
            return false;
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateHardLink(string newFileName, string existingFileName, IntPtr securityAttributes);
}
