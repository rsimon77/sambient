namespace Sambient.FluxTool;

public sealed record FluteParams
{
    public double Midi = 69, Seconds = 3.5;
    public double JetRatio = 0.32, JetReflection = 0.5, EndReflection = 0.5;
    public double Pressure = 0.95, PressureSwell = 0.10;   // blowing pressure and its slow swell (relative)
    public double Attack = 0.28, Release = 0.45;
    public double BreathNoise = 0.28;                      // noise inside the jet (relative to the pressure)
    public double AirNoise = 0.020;                        // directly audible band-limited air noise (absolute, relative to the bore output)
    public double VibHz = 4.8, VibDepth = 0.035, VibOnset = 1.0;
    public double OutLp = 5200;
    public ulong Seed = 21;
}

public sealed record ReedParams
{
    public double Midi = 57, Seconds = 4.0;
    public double Pressure = 0.62, PressureSwell = 0.12;
    public double Attack = 0.7, Release = 0.6;
    public double Slope = -0.3, Offset = 0.7;
    public double BorePole = 0.62, BoreGain = 0.95;
    public double Noise = 0.012;
    public double TremHz = 4.4, TremDepth = 0.03, TremOnset = 1.4;
    public double OutLp = 3600;
    public ulong Seed = 31;
}

public static class WindModels
{
    /// <summary>Waveguide flute (Cook): bore delay, jet delay with a cubic jet nonlinearity, breath noise, slow pressure swell.</summary>
    public static double[] Flute(FluteParams p, double scale = 1.0)
    {
        int n = (int)(p.Seconds * Kit.Rate);
        double f0 = Kit.Hz(p.Midi) * scale;
        double bore = Kit.Rate / (f0 * 0.66666) - 2.0;
        double jet = bore * p.JetRatio;
        var boreLine = new DelayLine((int)bore + 16); var jetLine = new DelayLine((int)jet + 16);
        var lp = new OnePole(0.7 - 0.1 * 22050.0 / Kit.Rate);
        var dc = Biquad.HighPass(Kit.Rate, 20, 0.7071);
        var rng = new Rng(p.Seed); var air = Biquad.BandPass(Kit.Rate, 3400, 0.8); var airLp = Biquad.LowPass(Kit.Rate, 6500, 0.7);
        var wP = new Wander(p.Seed + 1, Kit.Rate, 1.1); var wN = new Wander(p.Seed + 2, Kit.Rate, 2.0);
        double vPhase = rng.Next() * 6.283;
        var y = new double[n];
        double boreOut = 0;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)Kit.Rate;
            double env = Kit.Ramp(t, 0, p.Attack) * (1.0 - Kit.Ramp(t, p.Seconds - p.Release, p.Seconds));
            double swell = 1.0 + p.PressureSwell * (Math.Sin(Math.PI * t / p.Seconds) - 0.5) + 0.02 * wP.Tick();
            double vib = p.VibDepth * Kit.Ramp(t, p.VibOnset, p.VibOnset + 1.0) * Math.Sin(2 * Math.PI * p.VibHz * t + vPhase);
            double breath = p.Pressure * env * swell;
            breath += breath * p.BreathNoise * (0.8 + 0.4 * wN.Tick()) * rng.Signed();
            breath += breath * vib;
            boreOut = boreLine.Read(bore);
            double temp = dc.Tick(-lp.Tick(boreOut));
            double diff = breath - p.JetReflection * temp;
            double jd = jetLine.Read(jet);
            jetLine.Write(diff);
            double x = jd;
            double jt = Math.Clamp(x * (x * x - 1.0), -1.0, 1.0);
            double inp = jt + p.EndReflection * temp;
            boreLine.Write(inp);
            y[i] = 0.3 * boreOut + p.AirNoise * env * airLp.Tick(air.Tick(rng.Signed())) * 4.0;
        }
        var o = Biquad.LowPass(Kit.Rate, p.OutLp, 0.6);
        for (int i = 0; i < n; i++) y[i] = o.Tick(y[i]);
        return y;
    }

    /// <summary>Single-reed waveguide (clarinet-like): cylindrical bore with an inverting reflection, reed reflection table, pressure ramp.</summary>
    public static double[] Reed(ReedParams p, double scale = 1.0)
    {
        int n = (int)(p.Seconds * Kit.Rate);
        double f0 = Kit.Hz(p.Midi) * scale;
        double len = Kit.Rate / f0 * 0.5 - 1.5;
        var line = new DelayLine((int)len + 16);
        var lp = new OnePole(p.BorePole);
        var rng = new Rng(p.Seed); var wP = new Wander(p.Seed + 1, Kit.Rate, 0.8); var wL = new Wander(p.Seed + 2, Kit.Rate, 0.6);
        var y = new double[n];
        double ph = rng.Next() * 6.283;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)Kit.Rate;
            double env = Kit.Ramp(t, 0, p.Attack) * (1.0 - Kit.Ramp(t, p.Seconds - p.Release, p.Seconds));
            double swell = 1.0 + p.PressureSwell * (Math.Sin(Math.PI * t / p.Seconds) - 0.4) + 0.03 * wP.Tick();
            double trem = 1.0 + p.TremDepth * Kit.Ramp(t, p.TremOnset, p.TremOnset + 1.0) * Math.Sin(2 * Math.PI * p.TremHz * t + ph);
            double breath = p.Pressure * env * swell * trem;
            breath += p.Noise * env * rng.Signed();
            double dl = line.Read(len * (1.0 + 0.0003 * wL.Tick()));
            double pd = -p.BoreGain * lp.Tick(dl) - breath;
            double reed = Math.Clamp(p.Offset + p.Slope * pd, -1.0, 1.0);
            line.Write(breath + pd * reed);
            y[i] = dl;
        }
        var bell = Biquad.LowPass(Kit.Rate, p.OutLp, 0.6); var formant = Biquad.Peak(Kit.Rate, 1500, 1.0, 3.0);
        for (int i = 0; i < n; i++) y[i] = bell.Tick(formant.Tick(y[i]));
        return y;
    }
}
