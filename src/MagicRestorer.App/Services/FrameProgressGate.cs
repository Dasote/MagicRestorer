namespace MagicRestorer.Services;

/// <summary>
/// Suppresses timer ticks that do not represent newly completed frames.
/// </summary>
public sealed class FrameProgressGate(long initialFrameCount)
{
    public long LastReportedFrameCount { get; private set; } = initialFrameCount;

    public bool TryAdvance(long completedFrameCount)
    {
        if (completedFrameCount <= LastReportedFrameCount) return false;
        LastReportedFrameCount = completedFrameCount;
        return true;
    }
}
