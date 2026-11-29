namespace Sambient.Dsp.Noise;

/// <summary>Shape of the loop crossfade baked into a recorded / imported sample (manual: EXP / LINE).</summary>
public enum CrossfadeCurve
{
    /// <summary>Equal-power (sin / cos) fade: no level dip for uncorrelated material. The "EXP" curve of the hardware.</summary>
    Exp,
    /// <summary>Linear gain fades (sums to unity gain for correlated material).</summary>
    Line,
}

/// <summary>Post-processing applied to a captured or imported sample.</summary>
/// <param name="Name">Slot name (normalised by <see cref="SampleNames.Normalize"/>).</param>
/// <param name="CrossfadeSeconds">0 = OFF, otherwise 1..4 s (any positive value is accepted; clamped to half the sample).</param>
/// <param name="Curve">Fade shape of the crossfade.</param>
/// <param name="Normalize">Scale the loudest peak to <see cref="SampleDsp.NormalizeTarget"/>.</param>
public sealed record SampleProcessing(string Name, float CrossfadeSeconds = 0f, CrossfadeCurve Curve = CrossfadeCurve.Exp, bool Normalize = true);

/// <summary>Slot-name rules (the hardware shows 4 to 8 characters).</summary>
public static class SampleNames
{
    public const int MinLength = 4, MaxLength = 8;

    /// <summary>Upper-cases, keeps letters / digits / space and a few symbols, cuts to 8 characters, pads to 4 with '_'.</summary>
    public static string Normalize(string? name)
    {
        var sb = new System.Text.StringBuilder(MaxLength);
        foreach (char c0 in (name ?? "").Trim())
        {
            if (sb.Length >= MaxLength) break;
            char c = char.ToUpperInvariant(c0);
            if (c is >= 'A' and <= 'Z' or >= '0' and <= '9' or ' ' or '-' or '_' or '.' or '+' or '#') sb.Append(c);
            else if (!char.IsControl(c)) sb.Append('_');
        }
        string s = sb.ToString().TrimEnd();
        if (s.Length == 0) s = "SMPL";
        return s.PadRight(MinLength, '_');
    }
}

/// <summary>Non-real-time sample utilities: resampling, loop crossfade, normalisation. Everything allocates; never call from the audio thread.</summary>
public static class SampleDsp
{
    public const int TargetRate = NoiseTextures.SampleRate;     // 32 kHz
    public const int MaxSeconds = 8;
    public const int MaxFrames = TargetRate * MaxSeconds;
    /// <summary>Normalisation target: -1 dBFS peak.</summary>
    public const float NormalizeTarget = 0.8912509f;

    // ------------------------------------------------------------ resampling

    private const int Zeros = 16;            // sinc zero crossings on each side (kernel half width at the lower of the two rates)
    private const int TableRes = 512;        // table points per zero crossing
    private static readonly float[] Kernel = BuildKernel();

    private static float[] BuildKernel()
    {
        // windowed sinc over x in [0, Zeros], Blackman-Harris window; +1 guard entry for the interpolation
        var k = new float[Zeros * TableRes + 2];
        for (int i = 0; i < k.Length; i++)
        {
            double x = (double)i / TableRes;
            double sinc = x < 1e-12 ? 1.0 : Math.Sin(Math.PI * x) / (Math.PI * x);
            double w = x >= Zeros ? 0.0 : BlackmanHarris(0.5 + 0.5 * x / Zeros);
            k[i] = (float)(sinc * w);
        }
        return k;
    }

    // window argument u in [0.5, 1]: right half of a symmetric Blackman-Harris window (1 at the centre, ~0 at the edge)
    private static double BlackmanHarris(double u)
        => 0.35875 - 0.48829 * Math.Cos(2 * Math.PI * u) + 0.14128 * Math.Cos(4 * Math.PI * u) - 0.01168 * Math.Cos(6 * Math.PI * u);

    /// <summary>
    /// Band-limited (windowed-sinc, 32 taps at unity ratio, wider when down-sampling so aliasing is filtered) sample-rate
    /// conversion. The output has <c>round(n × dst / src)</c> frames; the first output frame lines up with the first input frame.
    /// </summary>
    public static float[] Resample(float[] src, int srcRate, int dstRate)
    {
        ArgumentNullException.ThrowIfNull(src);
        if (srcRate <= 0 || dstRate <= 0) throw new ArgumentOutOfRangeException(nameof(srcRate));
        if (srcRate == dstRate || src.Length == 0) return (float[])src.Clone();
        double ratio = (double)dstRate / srcRate;
        int outLen = (int)Math.Round(src.Length * ratio);
        var dst = new float[outLen];
        double fc = Math.Min(1.0, ratio);                 // cut-off relative to the source Nyquist
        double half = Zeros / fc;                         // kernel half width in source samples
        int n = src.Length;
        for (int j = 0; j < outLen; j++)
        {
            double t = j / ratio;
            int k0 = (int)Math.Ceiling(t - half), k1 = (int)Math.Floor(t + half);
            double acc = 0;
            for (int k = Math.Max(0, k0); k <= Math.Min(n - 1, k1); k++)
            {
                double x = Math.Abs(k - t) * fc;
                if (x >= Zeros) continue;
                double p = x * TableRes;
                int ip = (int)p;
                double fr = p - ip;
                double w = Kernel[ip] + (Kernel[ip + 1] - Kernel[ip]) * fr;
                acc += src[k] * w;
            }
            dst[j] = (float)(acc * fc);
        }
        return dst;
    }

    // ------------------------------------------------------------ loop crossfade

    /// <summary>Fade-in / fade-out gains at position <paramref name="t"/> (0..1) of the crossfade.</summary>
    public static (float In, float Out) FadeGains(CrossfadeCurve curve, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        if (curve == CrossfadeCurve.Line) return (t, 1f - t);
        float a = t * (MathF.PI * 0.5f);
        return (MathF.Sin(a), MathF.Cos(a));
    }

    /// <summary>
    /// Bakes a loop crossfade: the last <paramref name="xfadeFrames"/> frames are faded out while the first ones fade in over the same
    /// region, and the sample is shortened by that many frames. Afterwards the loop point (last frame -> first frame) is as smooth as
    /// two neighbouring source frames. The length is clamped to half the sample. Returns new arrays (the inputs are left alone).
    /// </summary>
    public static (float[] L, float[] R) ApplyLoopCrossfade(float[] l, float[] r, int xfadeFrames, CrossfadeCurve curve)
    {
        int n = Math.Min(l.Length, r.Length);
        int x = Math.Min(xfadeFrames, n / 2);
        if (x <= 0) return ((float[])l.Clone(), (float[])r.Clone());
        int len = n - x;
        var ol = new float[len]; var or = new float[len];
        Array.Copy(l, ol, len); Array.Copy(r, or, len);
        for (int i = 0; i < x; i++)
        {
            // t runs 0 -> 1 over the region; at i = 0 the output equals the source frame len (the one that follows frame len-1)
            var (gi, go) = FadeGains(curve, (float)i / x);
            ol[i] = l[i] * gi + l[len + i] * go;
            or[i] = r[i] * gi + r[len + i] * go;
        }
        return (ol, or);
    }

    // ------------------------------------------------------------ normalisation

    /// <summary>Scales both channels by one gain so the loudest peak equals <paramref name="target"/>. Silent input is left alone. Returns the gain.</summary>
    public static float Normalize(float[] l, float[] r, float target = NormalizeTarget)
    {
        float peak = 0f;
        foreach (var v in l) { float a = MathF.Abs(v); if (a > peak) peak = a; }
        foreach (var v in r) { float a = MathF.Abs(v); if (a > peak) peak = a; }
        if (peak < 1e-6f) return 1f;
        float g = target / peak;
        for (int i = 0; i < l.Length; i++) l[i] *= g;
        for (int i = 0; i < r.Length; i++) r[i] *= g;
        return g;
    }

    // ------------------------------------------------------------ pipeline

    /// <summary>
    /// Turns captured / imported audio into a slot sample: trim to 8 s of SOURCE material, resample to 32 kHz, bake the loop
    /// crossfade, normalise. NaN / infinity become 0. <paramref name="right"/> may be the same array as <paramref name="left"/> (mono).
    /// </summary>
    public static NoiseSample Build(float[] left, float[] right, int sourceRate, SampleProcessing p)
    {
        bool mono = ReferenceEquals(left, right);
        int n = Math.Min(left.Length, right.Length);
        int maxSrc = (int)Math.Min(int.MaxValue, (long)sourceRate * MaxSeconds);
        n = Math.Min(n, maxSrc);
        var l = new float[n];
        for (int i = 0; i < n; i++) l[i] = Clean(left[i]);
        float[] r;
        if (mono) r = l;
        else { r = new float[n]; for (int i = 0; i < n; i++) r[i] = Clean(right[i]); }
        if (sourceRate != TargetRate)
        {
            l = Resample(l, sourceRate, TargetRate);
            r = mono ? l : Resample(r, sourceRate, TargetRate);
        }
        if (l.Length > MaxFrames) l = l.AsSpan(0, MaxFrames).ToArray();
        if (r.Length > MaxFrames) r = r.AsSpan(0, MaxFrames).ToArray();
        if (ReferenceEquals(l, r)) r = (float[])l.Clone();
        if (l.Length < 4) { l = new float[4]; r = new float[4]; }
        int xf = (int)Math.Round(Math.Clamp(p.CrossfadeSeconds, 0f, 4f) * TargetRate);
        if (xf > 0) (l, r) = ApplyLoopCrossfade(l, r, xf, p.Curve);
        if (p.Normalize) Normalize(l, r);
        return new NoiseSample(SampleNames.Normalize(p.Name), TargetRate, l, r);
    }

    private static float Clean(float v) => float.IsFinite(v) ? Math.Clamp(v, -4f, 4f) : 0f;
}
