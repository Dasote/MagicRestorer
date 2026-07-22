using MagicRestorer.Models;

namespace MagicRestorer.Services;

public static class RealEsrganModelSelector
{
    public static RealEsrganExecutionPlan Select(VideoJobSettings settings, int requestedScale)
    {
        if (requestedScale is not (2 or 4))
            throw new ArgumentOutOfRangeException(nameof(requestedScale), requestedScale,
                "Real-ESRGAN scale must be 2 or 4.");

        // x4plus models are native 4x models. Passing -s 2 makes the NCNN tiler
        // stitch native-4x tiles into a 2x canvas and corrupts the whole frame.
        // animevideov3 is the bundled model that supplies both x2 and x4 data.
        var modelName = requestedScale == 2
            ? "realesr-animevideov3"
            : settings.ModelPreset == UpscaleModelPreset.Anime
                ? settings.QualityPreset == QualityPreset.Standard
                    ? "realesr-animevideov3"
                    : "realesrgan-x4plus-anime"
                : "realesrgan-x4plus";

        return new RealEsrganExecutionPlan(
            modelName,
            requestedScale,
            settings.QualityPreset == QualityPreset.Highest);
    }

    public static bool LegacySelectionWasCompatible(VideoJobSettings settings, int scale)
    {
        var legacyModel = settings.ModelPreset == UpscaleModelPreset.Anime
            ? settings.QualityPreset == QualityPreset.Standard
                ? "realesr-animevideov3"
                : "realesrgan-x4plus-anime"
            : "realesrgan-x4plus";

        return scale == 4 || string.Equals(legacyModel, "realesr-animevideov3", StringComparison.Ordinal);
    }
}
