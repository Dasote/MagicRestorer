using MagicRestorer.Models;
using System.Globalization;
using System.IO;
using System.Text.Json;

namespace MagicRestorer.Services;

public sealed class VideoProbeService
{
    private readonly ToolLocator _toolLocator;
    private readonly ProcessRunner _runner = new();

    public VideoProbeService(ToolLocator toolLocator)
    {
        _toolLocator = toolLocator;
    }

    public async Task<VideoMetadata> ProbeAsync(string inputPath, CancellationToken cancellationToken)
    {
        var ffprobe = _toolLocator.ResolveAll().Ffprobe
            ?? throw new FileNotFoundException(LocalizationService.T("FfprobeNotFound"));

        var args = new[]
        {
            "-v", "error",
            "-select_streams", "v:0",
            "-show_entries", "stream=width,height,avg_frame_rate,r_frame_rate,nb_frames,field_order:format=duration",
            "-of", "json",
            inputPath
        };

        var json = await _runner.RunCaptureStdoutAsync(new ProcessCommand(ffprobe, args), cancellationToken);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        var stream = root.GetProperty("streams").EnumerateArray().FirstOrDefault();
        if (stream.ValueKind == JsonValueKind.Undefined)
            throw new InvalidOperationException(LocalizationService.T("NoVideoStream"));

        var width = ReadInt(stream, "width");
        var height = ReadInt(stream, "height");
        var avg = ReadString(stream, "avg_frame_rate");
        var raw = ReadString(stream, "r_frame_rate");
        var fps = ParseRational(avg);
        if (fps <= 0) fps = ParseRational(raw);
        if (fps <= 0) throw new InvalidOperationException(LocalizationService.T("FpsUnavailable"));

        var duration = 0d;
        if (root.TryGetProperty("format", out var format))
            double.TryParse(ReadString(format, "duration"), NumberStyles.Float, CultureInfo.InvariantCulture, out duration);

        var frameCount = ReadLong(stream, "nb_frames");
        if (frameCount <= 0 && duration > 0) frameCount = (long)Math.Round(duration * fps);

        return new VideoMetadata
        {
            Width = width,
            Height = height,
            FramesPerSecond = fps,
            DurationSeconds = duration,
            EstimatedFrameCount = frameCount,
            FieldOrder = ReadString(stream, "field_order") ?? "unknown"
        };
    }

    public async Task<MediaContainerInfo> ProbeContainerAsync(string inputPath, CancellationToken cancellationToken)
    {
        var ffprobe = _toolLocator.ResolveAll().Ffprobe
            ?? throw new FileNotFoundException(LocalizationService.T("FfprobeNotFound"));
        var args = new[]
        {
            "-v", "error",
            "-show_entries", "stream=index,codec_type,codec_name:stream_tags=language,title:chapter=id",
            "-of", "json",
            inputPath
        };
        var json = await _runner.RunCaptureStdoutAsync(new ProcessCommand(ffprobe, args), cancellationToken);
        using var document = JsonDocument.Parse(json);
        var streams = new List<MediaStreamInfo>();
        if (document.RootElement.TryGetProperty("streams", out var streamElements))
        {
            foreach (var stream in streamElements.EnumerateArray())
            {
                var tags = stream.TryGetProperty("tags", out var value) ? value : default;
                streams.Add(new MediaStreamInfo(
                    ReadInt(stream, "index"),
                    ReadString(stream, "codec_type") ?? "unknown",
                    ReadString(stream, "codec_name") ?? "unknown",
                    ReadTag(tags, "language"),
                    ReadTag(tags, "title")));
            }
        }

        var chapterCount = document.RootElement.TryGetProperty("chapters", out var chapters)
            ? chapters.GetArrayLength()
            : 0;
        return new MediaContainerInfo
        {
            AudioStreams = streams.Where(stream => stream.CodecType == "audio").ToArray(),
            SubtitleStreams = streams.Where(stream => stream.CodecType == "subtitle").ToArray(),
            ChapterCount = chapterCount
        };
    }

    private static int ReadInt(JsonElement element, string name)
        => element.TryGetProperty(name, out var value) && value.TryGetInt32(out var result) ? result : 0;

    private static long ReadLong(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value)) return 0;
        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var number)) return number;
        return long.TryParse(value.GetString(), out var parsed) ? parsed : 0;
    }

    private static string? ReadString(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value)) return null;
        return value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
    }

    private static string? ReadTag(JsonElement tags, string name)
        => tags.ValueKind == JsonValueKind.Object ? ReadString(tags, name) : null;

    private static double ParseRational(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return 0;
        var parts = value.Split('/');
        if (parts.Length == 2 &&
            double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var numerator) &&
            double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var denominator) &&
            denominator != 0)
        {
            return numerator / denominator;
        }

        return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result)
            ? result
            : 0;
    }
}
