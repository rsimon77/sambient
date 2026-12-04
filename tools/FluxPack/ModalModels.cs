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

    /// <summary>
    /// Rubbed glass: six bowl modes (slightly stretched ratios 1 : 2.02 : 3.06 : 4.12 : 5.2 : 6.3), each a pair of sinusoids split by a slow beating
    /// frequency, driven continuously like a wet finger on the rim: every mode has its own slow amplitude wander (so the spectrum keeps
    /// changing), friction noise rings in a narrow resonance at each mode, and the upper modes enter one after the other.
    /// </summary>
    public static double[] Glass(double seconds = 5.0, ulong seed = 51)
    {
        int n = (int)(seconds * Kit.Rate); var rng = new Rng(seed);
        double f0 = Kit.Hz(72);
        double[] ratio = [1.0, 2.02, 3.06, 4.12, 5.2, 6.3];
        double[] amp = [1.0, 0.55, 0.42, 0.30, 0.20, 0.12];
        double[] split = [0.7, 1.1, 1.6, 2.1, 2.7, 3.3];          // beating frequencies (Hz)
        double[] enter = [0.0, 0.15, 0.35, 0.6, 0.9, 1.2];
        double[] amRate = [0.21, 0.33, 0.27, 0.41, 0.17, 0.37];  // slow amplitude movement of each mode (Hz)
        var y = new double[n];
        for (int m = 0; m < ratio.Length; m++)
        {
            double fa = f0 * ratio[m] - 0.5 * split[m], fb = f0 * ratio[m] + 0.5 * split[m];
            double pa = rng.Next() * 6.283, pb = rng.Next() * 6.283, pm = rng.Next() * 6.283;
            var w = new Wander(seed + 100 + (ulong)m, Kit.Rate, 0.6);
            var res = new Resonator(Kit.Rate, f0 * ratio[m], 0.35);
            var nz = new Rng(seed + 200 + (ulong)m);
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Kit.Rate;
                double env = Kit.Ramp(t, enter[m], enter[m] + 0.8) * (1.0 - Kit.Ramp(t, seconds - 0.9, seconds));
                double am = 0.55 + 0.45 * Math.Sin(2 * Math.PI * amRate[m] * t + pm);
                double lvl = env * Math.Max(0.12, am * (1.0 + 0.3 * w.Tick()));
                double tone = Math.Sin(2 * Math.PI * fa * t + pa) + 0.85 * Math.Sin(2 * Math.PI * fb * t + pb);
                y[i] += amp[m] * lvl * (tone + 0.55 * res.Tick(nz.Signed()));
            }
        }
        return y;
    }

    /// <summary>Electric tine: fundamental doublet, bell-like upper partials (6.27x bar mode, 11.9x, 17.55x) that ring on, hammer thump and bark, slow tremolo, asymmetric pickup.</summary>
    public static double[] Tine(double seconds = 4.0, ulong seed = 61)
    {
        int n = (int)(seconds * Kit.Rate); var rng = new Rng(seed);
        double f0 = Kit.Hz(57);
        var y = new double[n];
        AddMode(y, new Mode(f0, 1.0, 5.5, 0.6, 0.3), 0.3);
        AddMode(y, new Mode(f0 * 2.002, 0.14, 5.0), 1.1);
        AddMode(y, new Mode(f0 * 3.01, 0.07, 4.0), 0.4);
        AddMode(y, new Mode(f0 * 6.06, 0.42, 6.0, 1.1, 0.7), 2.0);
        AddMode(y, new Mode(f0 * 9.93, 0.22, 4.5, 1.7, 0.7), 0.9);
        AddMode(y, new Mode(f0 * 15.2, 0.14, 3.5, 2.3, 0.7), 0.7);
        AddMode(y, new Mode(f0 * 21.4, 0.07, 2.5), 1.9);
        var th = Biquad.LowPass(Kit.Rate, 500);
        var bark = Biquad.BandPass(Kit.Rate, 2600, 2.5);
        for (int i = 0; i < (int)(0.06 * Kit.Rate); i++)
            y[i] += 0.18 * th.Tick(rng.Signed()) * Math.Exp(-i / (0.010 * Kit.Rate)) + 0.45 * bark.Tick(rng.Signed()) * Math.Exp(-i / (0.012 * Kit.Rate));
        // magnetic pickup: asymmetric saturation that fades as the tine's amplitude decays
        double pk = y.Max(Math.Abs), g = 0.85 / pk;
        for (int i = 0; i < n; i++)
        {
            double x = y[i] * g; x = x / (1.0 - 0.68 * x);
            double t = i / (double)Kit.Rate;
            double trem = 1.0 + 0.32 * Kit.Ramp(t, 0.5, 1.2) * Math.Sin(2 * Math.PI * 4.7 * t);     // suitcase-style tremolo
            y[i] = x * trem;
        }
        return y;
    }
}
