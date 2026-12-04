using Sambient.Dsp;

namespace Sambient.FluxTool;

/// <summary>Deterministic xorshift64* generator: the whole pack is a pure function of the seeds (byte-reproducible).</summary>
public sealed class Rng
{
    private ulong _s;
    public Rng(ulong seed) { _s = seed * 0x9E3779B97F4A7C15UL + 0x1234567UL; if (_s == 0) _s = 1; for (int i = 0; i < 4; i++) Bits(); }
    private ulong Bits() { _s ^= _s >> 12; _s ^= _s << 25; _s ^= _s >> 27; return _s * 0x2545F4914F6CDD1DUL; }
    /// <summary>Uniform in [0, 1).</summary>
    public double Next() => (Bits() >> 11) * (1.0 / 9007199254740992.0);
    /// <summary>Uniform in [-1, 1).</summary>
    public double Signed() => 2.0 * Next() - 1.0;
    /// <summary>Roughly Gaussian with unit variance (sum of twelve uniforms).</summary>
    public double Gauss() { double s = 0; for (int i = 0; i < 12; i++) s += Next(); return s - 6.0; }
}

/// <summary>Direct-form biquad (RBJ cookbook), state in doubles.</summary>
public sealed class Biquad
{
    private double _b0, _b1, _b2, _a1, _a2, _x1, _x2, _y1, _y2;
    public double B0 => _b0;

    private void Set(double b0, double b1, double b2, double a0, double a1, double a2)
    {
        _b0 = b0 / a0; _b1 = b1 / a0; _b2 = b2 / a0; _a1 = a1 / a0; _a2 = a2 / a0;
    }
    public static Biquad LowPass(double fs, double fc, double q = 0.7071)
    {
        var f = new Biquad(); double w = 2 * Math.PI * fc / fs, c = Math.Cos(w), a = Math.Sin(w) / (2 * q);
        f.Set((1 - c) / 2, 1 - c, (1 - c) / 2, 1 + a, -2 * c, 1 - a); return f;
    }
    public static Biquad HighPass(double fs, double fc, double q = 0.7071)
    {
        var f = new Biquad(); double w = 2 * Math.PI * fc / fs, c = Math.Cos(w), a = Math.Sin(w) / (2 * q);
        f.Set((1 + c) / 2, -(1 + c), (1 + c) / 2, 1 + a, -2 * c, 1 - a); return f;
    }
    /// <summary>Band-pass with 0 dB peak gain.</summary>
    public static Biquad BandPass(double fs, double fc, double q)
    {
        var f = new Biquad(); double w = 2 * Math.PI * fc / fs, c = Math.Cos(w), a = Math.Sin(w) / (2 * q);
        f.Set(a, 0, -a, 1 + a, -2 * c, 1 - a); return f;
    }
    public static Biquad Peak(double fs, double fc, double q, double gainDb)
    {
        var f = new Biquad(); double w = 2 * Math.PI * fc / fs, c = Math.Cos(w), A = Math.Pow(10, gainDb / 40), a = Math.Sin(w) / (2 * q);
        f.Set(1 + a * A, -2 * c, 1 - a * A, 1 + a / A, -2 * c, 1 - a / A); return f;
    }
    public double Tick(double x)
    {
        double y = _b0 * x + _b1 * _x1 + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;
        _x2 = _x1; _x1 = x; _y2 = _y1; _y1 = y;
        return y;
    }
}

/// <summary>y = (1-p) x + p y1 (DC gain 1).</summary>
public sealed class OnePole
{
    private double _p, _y;
    public OnePole(double pole) { _p = pole; }
    public static OnePole FromCutoff(double fs, double fc) => new(Math.Exp(-2 * Math.PI * fc / fs));
    public double Tick(double x) { _y = (1 - _p) * x + _p * _y; return _y; }
    public double Last => _y;
}

/// <summary>Power-of-two ring buffer with a fractional, Hermite-interpolated read (modulatable delay).</summary>
public sealed class DelayLine
{
    private readonly double[] _b; private readonly int _mask; private int _w;
    public DelayLine(int maxDelay) { int n = 8; while (n < maxDelay + 8) n <<= 1; _b = new double[n]; _mask = n - 1; }
    public void Write(double x) { _b[_w] = x; _w = (_w + 1) & _mask; }
    /// <summary>Value written <paramref name="d"/> samples ago (d &gt;= 1 for a causal loop; the newest sample is d = 1).</summary>
    public double Read(double d)
    {
        double pos = _w - d; int i = (int)Math.Floor(pos); double t = pos - i;
        return Hermite4.Interpolate(_b[(i - 1) & _mask], _b[i & _mask], _b[(i + 1) & _mask], _b[(i + 2) & _mask], t);
    }
}

/// <summary>Smooth random drift: low-passed white noise scaled to roughly unit rms (slow vibrato wander, bow-force drift, jitter).</summary>
public sealed class Wander
{
    private readonly Rng _r; private readonly double _p; private readonly double _gain; private double _y1, _y2;
    public Wander(ulong seed, double fs, double cutoffHz)
    {
        _r = new Rng(seed); _p = Math.Exp(-2 * Math.PI * cutoffHz / fs);
        // two cascaded one-poles: the output level is measured once (not derived) and normalised to unit rms
        _gain = 1.0 / Calibrate(seed ^ 0xABCDEF, _p);
    }
    private static double Calibrate(ulong seed, double p)
    {
        var r = new Rng(seed); double y1 = 0, y2 = 0, acc = 0; int n = 40000;
        for (int i = 0; i < n; i++) { y1 = (1 - p) * r.Signed() + p * y1; y2 = (1 - p) * y1 + p * y2; if (i > 4000) acc += y2 * y2; }
        return Math.Sqrt(acc / (n - 4001));
    }
    public double Tick() { _y1 = (1 - _p) * _r.Signed() + _p * _y1; _y2 = (1 - _p) * _y1 + _p * _y2; return _y2 * _gain; }
}

/// <summary>Two-pole resonator with an amplitude normalisation so that white noise of unit variance in gives about unit variance out.</summary>
public sealed class Resonator
{
    private readonly double _a1, _a2, _g; private double _y1, _y2;
    /// <param name="t60">time in seconds for the free ringing to fall by 60 dB</param>
    public Resonator(double fs, double hz, double t60)
    {
        double r = Math.Exp(-6.9078 / (t60 * fs)), w = 2 * Math.PI * hz / fs;
        _a1 = 2 * r * Math.Cos(w); _a2 = -r * r;
        double c = Math.Cos(w);
        // output variance of a unit-variance white input
        double var = (1 + r * r) / ((1 - r * r) * ((1 + r * r) * (1 + r * r) - 4 * r * r * c * c));
        _g = 1.0 / Math.Sqrt(var);
    }
    public double Tick(double x) { double y = _g * x + _a1 * _y1 + _a2 * _y2; _y2 = _y1; _y1 = y; return y; }
}

public static class Kit
{
    public const int Rate = 32000;

    /// <summary>Smooth 0..1 ramp (raised cosine) from <paramref name="t0"/> to <paramref name="t1"/>.</summary>
    public static double Ramp(double t, double t0, double t1)
    {
        if (t <= t0) return 0; if (t >= t1) return 1;
        return 0.5 - 0.5 * Math.Cos(Math.PI * (t - t0) / (t1 - t0));
    }

    public static double Hz(double midi) => 440.0 * Math.Pow(2.0, (midi - 69.0) / 12.0);
    public static double Db(double db) => Math.Pow(10.0, db / 20.0);

    /// <summary>Applies a 30 Hz high-pass and removes any remaining mean, fades the ends (5 ms in, <paramref name="fadeOut"/> s out) and scales to a -3 dBFS peak.</summary>
    public static float[] Finish(double[] x, double fadeOutSeconds = 0.005)
    {
        var hp = Biquad.HighPass(Rate, 30.0, 0.7071);
        var y = new double[x.Length];
        for (int i = 0; i < x.Length; i++) y[i] = hp.Tick(x[i]);
        double mean = y.Average();
        int fi = (int)(0.005 * Rate), fo = Math.Max(fi, (int)(fadeOutSeconds * Rate));
        double peak = 0;
        for (int i = 0; i < y.Length; i++)
        {
            double g = 1;
            if (i < fi) g *= 0.5 - 0.5 * Math.Cos(Math.PI * i / fi);
            int j = y.Length - 1 - i;
            if (j < fo) g *= 0.5 - 0.5 * Math.Cos(Math.PI * j / fo);
            y[i] = (y[i] - mean) * g;
            peak = Math.Max(peak, Math.Abs(y[i]));
        }
        double scale = peak > 1e-12 ? 0.70710678 / peak : 0;
        var o = new float[y.Length];
        for (int i = 0; i < o.Length; i++) o[i] = (float)(y[i] * scale);
        return o;
    }

    public static short[] ToPcm(float[] x)
    {
        var p = new short[x.Length];
        for (int i = 0; i < x.Length; i++) p[i] = (short)Math.Clamp((int)Math.Round(x[i] * 32767.0), -32767, 32767);
        return p;
    }

    /// <summary>Fundamental of <paramref name="x"/> between <paramref name="t0"/> and <paramref name="t1"/> seconds by normalised autocorrelation
    /// near <paramref name="expectedHz"/> (+-20 %, parabolic peak refinement); NaN when there is no clear peak.</summary>
    public static double MeasureHz(float[] x, double t0, double t1, double expectedHz, int rate = Rate)
    {
        int a = (int)(t0 * rate), b = Math.Min(x.Length, (int)(t1 * rate));
        double p0 = rate / expectedHz; int lo = Math.Max(4, (int)(p0 * 0.4)), hi = (int)(p0 * 1.2) + 2;
        if (b - a < hi * 3) return double.NaN;
        int n = b - a - hi;
        var ac = new double[hi + 2];
        double e0 = 0;
        for (int i = 0; i < n; i++) e0 += (double)x[a + i] * x[a + i];
        for (int lag = lo - 1; lag <= hi; lag++)
        {
            double s = 0, e1 = 0;
            for (int i = 0; i < n; i++) { s += (double)x[a + i] * x[a + i + lag]; e1 += (double)x[a + i + lag] * x[a + i + lag]; }
            ac[lag] = s / Math.Sqrt(e0 * e1 + 1e-30);
        }
        int top = lo; for (int lag = lo; lag < hi; lag++) if (ac[lag] > ac[top]) top = lag;
        // the first strong peak, not a multiple of the period
        int best = top;
        for (int lag = lo + 1; lag < hi - 1; lag++)
            if (ac[lag] >= 0.9 * ac[top] && ac[lag] >= ac[lag - 1] && ac[lag] >= ac[lag + 1]) { best = lag; break; }
        if (ac[best] < 0.4 || best <= lo || best >= hi - 1) return double.NaN;
        double ym = ac[best - 1], y0 = ac[best], yp = ac[best + 1];
        double d = 0.5 * (ym - yp) / (ym - 2 * y0 + yp);
        return rate / (best + d);
    }

    /// <summary>
    /// Pitch calibration for nonlinear waveguide models whose sounding pitch is not exactly their delay length: renders with
    /// <c>render(scale)</c> (scale multiplies the target frequency the model is built for) and corrects the scale from the measured
    /// pitch until it is within about 0.5 cent. Deterministic (fixed iteration count).
    /// </summary>
    public static double[] Calibrate(Func<double, double[]> render, double targetHz, double t0, double t1, int iterations = 5)
    {
        double scale = 1.0; double[] y = render(scale);
        for (int it = 0; it < iterations; it++)
        {
            double hz = MeasureHz(Array.ConvertAll(y, v => (float)v), t0, t1, targetHz);
            if (double.IsNaN(hz)) break;
            double err = targetHz / hz;
            if (Math.Abs(1200 * Math.Log2(err)) < 0.4) break;
            scale = Math.Clamp(scale * err, 0.85, 1.15);
            y = render(scale);
        }
        return y;
    }

    public static void WriteWav(string path, float[] x, int rate = Rate)
    {
        using var f = File.Create(path);
        using var w = new BinaryWriter(f);
        int bytes = x.Length * 2;
        w.Write("RIFF"u8.ToArray()); w.Write(36 + bytes); w.Write("WAVEfmt "u8.ToArray());
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data"u8.ToArray()); w.Write(bytes);
        foreach (float v in x) w.Write((short)Math.Clamp((int)Math.Round(v * 32767.0), -32767, 32767));
    }
}
