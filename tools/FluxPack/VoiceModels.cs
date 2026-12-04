namespace Sambient.FluxTool;

/// <summary>A set of formants: centre frequency (Hz), bandwidth (Hz), linear gain.</summary>
public sealed record Formants(double[] Fc, double[] Bw, double[] Gain)
{
    public static readonly Formants Ah = new([730, 1090, 2440, 3300, 4500], [85, 100, 130, 180, 250], [1.0, 0.55, 0.28, 0.18, 0.07]);
    public static readonly Formants Oh = new([570, 840, 2410, 3300, 4500], [75, 90, 130, 180, 250], [1.0, 0.45, 0.20, 0.14, 0.06]);
    public static readonly Formants Ee = new([270, 2290, 3010, 3500, 4500], [60, 100, 150, 200, 250], [1.0, 0.95, 0.55, 0.25, 0.10]);
    public static readonly Formants Eh = new([530, 1840, 2480, 3300, 4500], [70, 100, 140, 190, 250], [1.0, 0.55, 0.30, 0.16, 0.07]);
    public static readonly Formants Oo = new([300, 870, 2240, 3300, 4500], [60, 90, 120, 180, 250], [1.0, 0.18, 0.10, 0.10, 0.05]);

    public static Formants Lerp(Formants a, Formants b, double t)
    {
        double[] L(double[] x, double[] y) => x.Zip(y, (p, q) => p + (q - p) * t).ToArray();
        // frequencies interpolate in the log domain (perceptually even glides)
        double[] Lf(double[] x, double[] y) => x.Zip(y, (p, q) => Math.Exp(Math.Log(p) + (Math.Log(q) - Math.Log(p)) * t)).ToArray();
        return new Formants(Lf(a.Fc, b.Fc), L(a.Bw, b.Bw), L(a.Gain, b.Gain));
    }

    /// <summary>Magnitude of the vocal-tract filter at <paramref name="hz"/> (power sum of resonance peaks, formants scaled by <paramref name="shift"/>).</summary>
    public double Magnitude(double hz, double shift)
    {
        double s = 0;
        for (int i = 0; i < Fc.Length; i++)
        {
            double x = (hz - Fc[i] * shift) / (0.5 * Bw[i]);
            s += Gain[i] * Gain[i] / (1.0 + x * x);
        }
        return Math.Sqrt(s) + 0.004;
    }
}

public sealed record VoiceParams
{
    public double Midi = 57, Seconds = 4.0;
    public double[] DetuneCents = [-9, -3, 4, 10];
    public double[] Onset = [0.0, 0.07, 0.14, 0.23];       // staggered entrance of the singers (s)
    public double[] FormantShift = [0.97, 1.0, 1.02, 1.04];
    public double Attack = 0.6, Release = 0.7;
    public double VibHz = 5.2, VibDepth = 0.0045, VibOnset = 0.7;
    public double Jitter = 0.0010, Drift = 0.0012, Shimmer = 0.05;
    public double Breath = 0.035;
    public double TiltHz = 650;
    public double Brilliance = 0;          // extra gain above 2.8 kHz (choral "singer's formant" / air)
    public Func<double, Formants> Vowel = _ => Formants.Ah;   // formants over time (s)
    public ulong Seed = 71;
}

public static class VoiceModels
{
    /// <summary>
    /// Source-filter voice ensemble. Each singer is a band-limited harmonic source (glottal tilt, vibrato, drift, jitter, shimmer) whose
    /// harmonic amplitudes follow a formant filter evaluated at the instantaneous frequency of each harmonic, plus aspiration noise through
    /// the first formants. Additive harmonics keep the pitch exact and the result free of aliasing.
    /// </summary>
    public static double[] Choir(VoiceParams p)
    {
        int n = (int)(p.Seconds * Kit.Rate);
        int voices = p.DetuneCents.Length;
        var y = new double[n];
        const int Block = 64;
        for (int v = 0; v < voices; v++)
        {
            var rng = new Rng(p.Seed + (ulong)v * 17);
            double f0 = Kit.Hz(p.Midi) * Math.Pow(2, p.DetuneCents[v] / 1200.0);
            int kMax = (int)(Math.Min(9500.0, 0.42 * Kit.Rate) / f0);
            var theta = new double[kMax + 2];
            for (int k = 1; k <= kMax; k++) theta[k] = 0.9 * rng.Signed();
            var cs = theta.Select(Math.Cos).ToArray(); var sn = theta.Select(Math.Sin).ToArray();
            var wDrift = new Wander(p.Seed + 300 + (ulong)v, Kit.Rate, 1.0);
            var wJit = new Wander(p.Seed + 400 + (ulong)v, Kit.Rate, 90.0);
            var wShim = new Wander(p.Seed + 500 + (ulong)v, Kit.Rate, 25.0);
            var wVib = new Wander(p.Seed + 600 + (ulong)v, Kit.Rate, 0.4);
            double vibHz = p.VibHz * (0.93 + 0.14 * rng.Next()), vPh = rng.Next() * 6.283;
            var amps = new double[kMax + 2]; var next = new double[kMax + 2];
            double phase = rng.Next();
            double fNow = f0;
            var aspir = new Biquad[3]; var nz = new Rng(p.Seed + 700 + (ulong)v);
            double gv = 1.0 / Math.Sqrt(voices);

            void Targets(double t, double fi, double[] dst)
            {
                var form = p.Vowel(t);
                for (int k = 1; k <= kMax; k++)
                {
                    double fk = k * fi;
                    double tilt = 1.0 / (1.0 + (fk / p.TiltHz) * (fk / p.TiltHz));
                    dst[k] = tilt * form.Magnitude(fk, p.FormantShift[v]) * (1.0 + (fk > 2800 ? p.Brilliance : 0.0)) * (fk > 0.38 * Kit.Rate ? Math.Max(0, (0.46 * Kit.Rate - fk) / (0.08 * Kit.Rate)) : 1.0);
                }
            }
            Targets(0, f0, amps);
            var formNow = p.Vowel(0);
            for (int j = 0; j < 3; j++) aspir[j] = Biquad.BandPass(Kit.Rate, formNow.Fc[j] * p.FormantShift[v], formNow.Fc[j] / formNow.Bw[j] * 0.7);

            for (int b0 = 0; b0 < n; b0 += Block)
            {
                double tb = (b0 + Block) / (double)Kit.Rate;
                Targets(tb, fNow, next);                       // amplitudes at the end of the block (from the frequency at its start)
                if (b0 % 512 == 0) { var fm = p.Vowel(tb); for (int j = 0; j < 3; j++) aspir[j] = Biquad.BandPass(Kit.Rate, fm.Fc[j] * p.FormantShift[v], fm.Fc[j] / fm.Bw[j] * 0.7); }
                int len = Math.Min(Block, n - b0);
                double fi = fNow;
                for (int s = 0; s < len; s++)
                {
                    int i = b0 + s; double t = i / (double)Kit.Rate;
                    double frac = (s + 1.0) / Block;
                    double vibAmt = p.VibDepth * Kit.Ramp(t, p.VibOnset + 0.1 * v, p.VibOnset + 0.1 * v + 0.9) * (1.0 + 0.3 * wVib.Tick());
                    fi = f0 * (1.0 + vibAmt * Math.Sin(2 * Math.PI * vibHz * t + vPh) + p.Drift * wDrift.Tick() + p.Jitter * wJit.Tick());
                    phase += fi / Kit.Rate; phase -= Math.Floor(phase);
                    double ang = 2 * Math.PI * phase, c1 = Math.Cos(ang), s1 = Math.Sin(ang);
                    double zr = c1, zi = s1, acc = 0;
                    for (int k = 1; k <= kMax; k++)
                    {
                        double a = amps[k] + (next[k] - amps[k]) * frac;
                        acc += a * (zi * cs[k] + zr * sn[k]);
                        double nzr = zr * c1 - zi * s1; zi = zr * s1 + zi * c1; zr = nzr;
                    }
                    double env = Kit.Ramp(t, p.Onset[v], p.Onset[v] + p.Attack) * (1.0 - Kit.Ramp(t, p.Seconds - p.Release - 0.04 * v, p.Seconds - 0.04 * v));
                    double shimmer = 1.0 + p.Shimmer * wShim.Tick();
                    double w = nz.Signed(); double asp = 0; foreach (var f in aspir) asp += f.Tick(w);
                    y[i] += gv * env * (acc * shimmer * 0.5 + p.Breath * asp * 6.0);
                }
                Array.Copy(next, amps, kMax + 2);
                fNow = fi;
            }
        }
        return y;
    }

    /// <summary>The sung-like vowel morph: a duet whose formants glide ee -> eh -> ah -> oh -> oo along the source (every scan position is a different vowel).</summary>
    public static double[] VowelMorph(ulong seed = 81)
    {
        Formants F(double t)
        {
            var f = Formants.Ee;
            f = Formants.Lerp(f, Formants.Eh, Kit.Ramp(t, 0.9, 1.5));
            f = Formants.Lerp(f, Formants.Ah, Kit.Ramp(t, 1.9, 2.5));
            f = Formants.Lerp(f, Formants.Oh, Kit.Ramp(t, 2.9, 3.5));
            return Formants.Lerp(f, Formants.Oo, Kit.Ramp(t, 3.9, 4.5));
        }
        return Choir(new VoiceParams
        {
            Midi = 52, Seconds = 5.0, DetuneCents = [-5, 6], Onset = [0.0, 0.09], FormantShift = [0.98, 1.03],
            Attack = 0.35, Release = 0.6, VibHz = 5.6, VibDepth = 0.0075, VibOnset = 0.5, TiltHz = 1500, Breath = 0.02, Vowel = F, Seed = seed,
        });
    }
}
