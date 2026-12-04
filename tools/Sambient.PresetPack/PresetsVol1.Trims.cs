namespace Sambient.PackTool;

internal static partial class PresetsVol1
{
    private static (float[] Layers, float PatternDb) CalibrationFor(string name)
        => Calibration.TryGetValue(name, out var c) ? (c.Layers, c.PatternDb) : ([0f, 0f, 0f, 0f], 0f);

    public static (float[] Layers, float PatternDb) CalibrationOf(string name) => CalibrationFor(name);
}
