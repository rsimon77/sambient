using System.Runtime.CompilerServices;

namespace Sambient.Dsp;

/// <summary>
/// 4-point cubic Hermite (Catmull-Rom) interpolation, shared by the wavetable oscillator, the NOISE sample voice, the FX
/// delay lines / grains, the wavetable recipes and the FLUX oscillator. The four points are the samples at -1, 0, +1, +2 around
/// the integer position; <c>t</c> in [0,1) is the fractional position between the middle two. The result is exact at t = 0
/// (returns <c>y0</c>) and t = 1 (returns <c>y1</c>). Pure arithmetic: allocation-free, any thread.
/// </summary>
public static class Hermite4
{
    /// <summary>Interpolates between <paramref name="y0"/> (t = 0) and <paramref name="y1"/> (t = 1).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Interpolate(float ym1, float y0, float y1, float y2, float t)
    {
        float c1 = 0.5f * (y1 - ym1);
        float c2 = ym1 - 2.5f * y0 + 2f * y1 - 0.5f * y2;
        float c3 = 0.5f * (y2 - ym1) + 1.5f * (y0 - y1);
        return ((c3 * t + c2) * t + c1) * t + y0;
    }

    /// <summary>Double-precision variant (offline analysis, wavetable recipes).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Interpolate(double ym1, double y0, double y1, double y2, double t)
    {
        double c1 = 0.5 * (y1 - ym1);
        double c2 = ym1 - 2.5 * y0 + 2 * y1 - 0.5 * y2;
        double c3 = 0.5 * (y2 - ym1) + 1.5 * (y0 - y1);
        return ((c3 * t + c2) * t + c1) * t + y0;
    }
}
