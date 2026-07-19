namespace MagicRestorer.Models;

public sealed record VideoRange(double StartSeconds, double DurationSeconds, bool IsPartial)
{
    public double EndSeconds => StartSeconds + DurationSeconds;
}
