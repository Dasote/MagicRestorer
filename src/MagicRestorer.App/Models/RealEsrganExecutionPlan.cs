namespace MagicRestorer.Models;

public sealed record RealEsrganExecutionPlan(string ModelName, int Scale, bool UseTta)
{
    public bool Matches(JobManifest manifest)
        => string.Equals(ModelName, manifest.RealEsrganModelName, StringComparison.Ordinal) &&
           Scale == manifest.RealEsrganScale &&
           UseTta == manifest.RealEsrganUseTta;
}
