namespace MagicRestorer.Models;

public sealed record ProcessingEstimate(double Seconds, long WorkspaceBytes);

public sealed record EstimateCalibration(double Factor, int SampleCount);
