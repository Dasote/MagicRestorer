using System.Diagnostics;
using System.Text;

namespace MagicRestorer.Services;

public sealed record ProcessCommand(
    string FileName,
    IReadOnlyList<string> Arguments,
    string? WorkingDirectory = null);

public sealed record ProcessResult(
    int ExitCode,
    string StandardOutput,
    string StandardError,
    TimeSpan ProcessorTime,
    long PeakWorkingSetBytes);

public sealed class ProcessRunner
{
    public async Task<ProcessResult> RunAsync(
        ProcessCommand command,
        Action<string>? onLine,
        CancellationToken cancellationToken)
    {
        var startInfo = CreateStartInfo(command);
        using var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        var stdout = new StringBuilder();
        var stderr = new StringBuilder();
        var exitCompletion = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);

        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is null) return;
            lock (stdout) stdout.AppendLine(e.Data);
            onLine?.Invoke(e.Data);
        };
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is null) return;
            lock (stderr) stderr.AppendLine(e.Data);
            onLine?.Invoke(e.Data);
        };
        process.Exited += (_, _) => exitCompletion.TrySetResult(process.ExitCode);

        if (!process.Start())
            throw new InvalidOperationException(LocalizationService.T("ProcessStartFailed", command.FileName));

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        using var registration = cancellationToken.Register(() =>
        {
            try
            {
                if (!process.HasExited) process.Kill(entireProcessTree: true);
            }
            catch
            {
                // Cancellation is best effort.
            }
        });

        var exitCode = await exitCompletion.Task.WaitAsync(cancellationToken);
        TimeSpan processorTime;
        long peakWorkingSet;
        try
        {
            process.Refresh();
            processorTime = process.TotalProcessorTime;
        }
        catch
        {
            processorTime = TimeSpan.Zero;
        }
        try
        {
            peakWorkingSet = process.PeakWorkingSet64;
        }
        catch
        {
            peakWorkingSet = 0;
        }
        await process.WaitForExitAsync(CancellationToken.None);

        string outText;
        string errText;
        lock (stdout) outText = stdout.ToString();
        lock (stderr) errText = stderr.ToString();

        return new ProcessResult(exitCode, outText, errText, processorTime, peakWorkingSet);
    }

    public async Task<string> RunCaptureStdoutAsync(ProcessCommand command, CancellationToken cancellationToken)
    {
        var result = await RunAsync(command, null, cancellationToken);
        if (result.ExitCode != 0)
            throw new InvalidOperationException(LocalizationService.T("CommandFailed", result.ExitCode, result.StandardError));
        return result.StandardOutput;
    }

    private static ProcessStartInfo CreateStartInfo(ProcessCommand command)
    {
        var info = new ProcessStartInfo
        {
            FileName = command.FileName,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            WorkingDirectory = command.WorkingDirectory ?? string.Empty
        };

        foreach (var argument in command.Arguments) info.ArgumentList.Add(argument);
        return info;
    }
}
