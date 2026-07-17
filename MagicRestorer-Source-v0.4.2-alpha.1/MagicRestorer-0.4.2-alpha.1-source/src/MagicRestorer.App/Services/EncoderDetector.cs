namespace MagicRestorer.Services;

public enum VideoEncoderKind
{
    HevcNvenc,
    LibX264
}

public sealed class EncoderDetector
{
    private readonly ProcessRunner _runner = new();

    public async Task<VideoEncoderKind> DetectAsync(string ffmpegPath, CancellationToken cancellationToken)
    {
        var result = await _runner.RunAsync(
            new ProcessCommand(ffmpegPath, new[] { "-hide_banner", "-encoders" }),
            null,
            cancellationToken);

        if (result.ExitCode == 0 &&
            (result.StandardOutput.Contains("hevc_nvenc", StringComparison.OrdinalIgnoreCase) ||
             result.StandardError.Contains("hevc_nvenc", StringComparison.OrdinalIgnoreCase)))
        {
            var probe = await _runner.RunAsync(
                new ProcessCommand(ffmpegPath, new[]
                {
                    "-hide_banner", "-loglevel", "error",
                    "-f", "lavfi", "-i", "color=size=256x256:rate=1",
                    "-frames:v", "1", "-c:v", "hevc_nvenc", "-f", "null", "-"
                }),
                null,
                cancellationToken);

            if (probe.ExitCode == 0)
                return VideoEncoderKind.HevcNvenc;
        }

        return VideoEncoderKind.LibX264;
    }
}
