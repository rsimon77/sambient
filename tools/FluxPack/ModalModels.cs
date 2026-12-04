namespace Sambient.FluxTool;

/// <summary>Modal synthesis: decaying sinusoids (bell, tine) and noise-driven high-Q resonators (glass).</summary>
public static class ModalModels
{
    /// <summary>One mode: frequency (Hz), amplitude, T60 (s), doublet split (Hz, 0 = single).</summary>
    public readonly record struct Mode(double Hz, double Amp, double T60, double Split = 0, double Second = 0.8);

    private static void AddMode(double[] y, Mode m, double phase, double delay = 0.0)
    {
        double k = 6.907755 / m.T60;
        void One(double hz, double amp, double ph)
        {
            double w = 2 * Math.PI * hz / Kit.Rate;
            for (int i = 0; i < y.Length; i++)
            {
                double t = i / (double)Kit.Rate - delay;
                if (t < 0) continue;
                y[i] += amp * Math.Exp(-k * t) * Math.Sin(w * i + ph);
            }
        }
        if (m.Split > 0) { One(m.Hz - 0.5 * m.Split, m.Amp, phase); One(m.Hz + 0.5 * m.Split, m.Amp * m.Second, phase + 1.7); }
        else One(m.Hz, m.Amp, phase);
    }

    /// <summary>Inharmonic metal bell: twelve modes with their own decays, detuned doublets for beating, a strike-noise burst.</summary>
    public static double[] Bell(double seconds = 4.0, ulong seed = 41)
    {
        int n = (int)(seconds * Kit.Rate); var rng = new Rng(seed);
        double fp = Kit.Hz(60);                    // the strike note
        double[] ratio = [0.56, 1.0, 1.19, 1.56, 2.07, 2.53, 2.74, 3.14, 4.17, 5.43, 6.8, 8.2];
        double[] amp = [0.55, 1.0, 0.75, 0.50, 0.70, 0.35, 0.28, 0.30, 0.20, 0.14, 0.09, 0.06];
        double[] t60 = [9.0, 7.0, 4.6, 4.0, 3.3, 2.3, 1.9, 1.6, 1.0, 0.8, 0.6, 0.45];
        var y = new double[n];
        for (int i = 0; i < ratio.Length; i++)
            AddMode(y, new Mode(fp * ratio[i], amp[i], t60[i], 0.12 + 0.55 * rng.Next()), rng.Next() * 6.283);
        // strike: a short band-limited noise burst plus a soft low thump
        var bp = Biquad.BandPass(Kit.Rate, 3200, 0.9); var th = Biquad.LowPass(Kit.Rate, 300);
        for (int i = 0; i < (int)(0.05 * Kit.Rate); i++)
        {
            double t = i / (double)Kit.Rate;
            y[i] += 0.30 * bp.Tick(rng.Signed()) * Math.Exp(-t / 0.004) + 0.25 * th.Tick(rng.Signed()) * Math.Exp(-t / 0.012);
        }
        return y;
    }

    /// <summary>Glass harmonica: mode pairs (bowl modes 1 : 2.32 : 4.25 : 6.63) excited by friction noise that swells in over time.</summary>
    public static double[] Glass(double seconds = 4.0, ulong seed = 51)
    {
        int n = (int)(seconds * Kit.Rate); var rng = new Rng(seed);
        double f0 = Kit.Hz(72);
        double[] ratio = [1.0, 2.32, 4.25, 6.63];
        double[] split = [0.9, 1.4, 1.9, 2.4];
        double[] t60 = [3.2, 1.7, 1.0, 0.6];
        double[] amp = [1.0, 0.09, 0.045, 0.02];
        double[] enter = [0.0, 0.55, 1.3, 2.0];
        var y = new double[n];
        var ph = new double[ratio.Length]; for (int m = 0; m < ph.Length; m++) ph[m] = rng.Next() * 6.283;
        for (int m = 0; m < ratio.Length; m++)
        {
            var ra = new Resonator(Kit.Rate, f0 * ratio[m] - 0.5 * split[m], t60[m]);
            var rb = new Resonator(Kit.Rate, f0 * ratio[m] + 0.5 * split[m], t60[m]);
            var w = new Wander(seed + 100 + (ulong)m, Kit.Rate, 0.7);
            var nz = new Rng(seed + 200 + (ulong)m);
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Kit.Rate;
                double env = Kit.Ramp(t, enter[m], enter[m] + 1.3) * (1.0 - Kit.Ramp(t, seconds - 0.9, seconds)) * Math.Max(0.15, 1.0 + 0.35 * w.Tick());
                double drive = env * nz.Signed() * 1.7;
                // a steady friction-driven component (the glass rings at its mode frequency) beside the noise-driven shimmer
                double steady = 1.5 * env * (Math.Sin(2 * Math.PI * (f0 * ratio[m] - 0.5 * split[m]) * t + ph[m]) + 0.55 * Math.Sin(2 * Math.PI * (f0 * ratio[m] + 0.5 * split[m]) * t + ph[m] + 1.3));
                y[i] += amp[m] * (ra.Tick(drive) + 0.55 * rb.Tick(drive * 0.9) + steady);
            }
        }
        return y;
    }

    /// <summary>Electric tine: fundamental doublet plus the fast-decaying bar mode (6.27x), hammer thump, asymmetric pickup.</summary>
    public static double[] Tine(double seconds = 3.5, ulong seed = 61)
    {
        int n = (int)(seconds * Kit.Rate); var rng = new Rng(seed);
        double f0 = Kit.Hz(57);
        var y = new double[n];
        AddMode(y, new Mode(f0, 1.0, 5.5, 0.6, 0.3), 0.3);
        AddMode(y, new Mode(f0 * 2.002, 0.10, 2.0), 1.1);
        AddMode(y, new Mode(f0 * 6.27, 0.36, 0.9, 0.9), 2.0);
        AddMode(y, new Mode(f0 * 17.55, 0.05, 0.12), 0.7);
        var th = Biquad.LowPass(Kit.Rate, 500);
        for (int i = 0; i < (int)(0.04 * Kit.Rate); i++)
            y[i] += 0.18 * th.Tick(rng.Signed()) * Math.Exp(-i / (0.010 * Kit.Rate));
        // magnetic pickup: asymmetric saturation that fades as the tine's amplitude decays
        double pk = y.Max(Math.Abs), g = 0.85 / pk;
        for (int i = 0; i < n; i++) { double x = y[i] * g; y[i] = x / (1.0 - 0.68 * x); }
        return y;
    }
}
