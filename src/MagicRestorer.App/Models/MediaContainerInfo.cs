namespace MagicRestorer.Models;

public sealed record MediaStreamInfo(
    int Index,
    string CodecType,
    string CodecName,
    string? Language,
    string? Title)
{
    private static readonly HashSet<string> TextSubtitleCodecs = new(StringComparer.OrdinalIgnoreCase)
    {
        "ass", "ssa", "subrip", "srt", "webvtt", "mov_text", "text", "sami",
        "microdvd", "jacosub", "mpl2", "pjs", "realtext", "subviewer", "subviewer1",
        "vplayer", "stl"
    };

    public bool CanConvertToMovText => CodecType.Equals("subtitle", StringComparison.OrdinalIgnoreCase)
                                       && TextSubtitleCodecs.Contains(CodecName);
}

public sealed class MediaContainerInfo
{
    public IReadOnlyList<MediaStreamInfo> AudioStreams { get; init; } = Array.Empty<MediaStreamInfo>();
    public IReadOnlyList<MediaStreamInfo> SubtitleStreams { get; init; } = Array.Empty<MediaStreamInfo>();
    public int ChapterCount { get; init; }
}
