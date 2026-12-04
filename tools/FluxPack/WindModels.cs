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

/// <summary>Parameters of the additive breath flute (<see cref="WindModels.Breath"/>).</summary>
public sealed record BreathParams
{
    public double Midi = 69, Seconds = 4.5;
    public double Attack = 0.10, Release = 0.55;
    public double VibHz = 5.1, VibDepth = 0.006, VibOnset = 0.9;
    public double Noise = 0.55;            // broadband breath noise rms relative to the tone rms
    public double PitchedNoise = 0.45;     // breath noise that rings at the pipe's resonances (comb filtered), relative to the tone rms
    public double PressureStart = 0.16;    // blowing pressure at the start (1 = full): soft whisper-like start, bright and rich at the end
    public double OutLp = 7000;
    public ulong Seed = 21;
}

public sealed record ReedParams
{
    public double Midi = 57, Seconds = 4.0;
    public double Pressure = 0.62, PressureSwell = 0.12;
    public double PressureStart = 1.0;     // relative pressure at the start; it grows to 1 over the first 3.4 s (soft -> buzzy)
    public double Attack = 0.7, Release = 0.6;
    public double Slope = -0.3, Offset = 0.7;
    public double BorePole = 0.62, BoreGain = 0.95;
    public double BorePoleEnd = -1;        // >= 0: the bore reflection low-pass glides from BorePole to this over the source (timbre evolution)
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

    /// <summary>
    /// Breath flute: additive harmonic tone (fundamental, strong 2nd, decaying upper series; the upper harmonics grow with the blowing
    /// pressure, so the sound evolves from a soft airy whisper to a bright, rich tone) with vibrato and jitter, plus strong breath noise:
    /// broadband jet noise with turbulent flutter and noise that rings at the pipe resonances (comb filter), and a "chiff" at the start
    /// (noise burst and a short overblown 2nd / 3rd harmonic).
    /// </summary>
    public static double[] Breath(BreathParams p)
    {
        int n = (int)(p.Seconds * Kit.Rate);
        double f0 = Kit.Hz(p.Midi);
        double[] baseAmp = [1.0, 0.55, 0.32, 0.15, 0.10, 0.055, 0.035, 0.024, 0.016, 0.011, 0.008, 0.005];
        var rng = new Rng(p.Seed);
        var wP = new Wander(p.Seed + 1, Kit.Rate, 0.8); var wV = new Wander(p.Seed + 2, Kit.Rate, 0.5);
        var wF = new Wander(p.Seed + 3, Kit.Rate, 7.0); var wJ = new Wander(p.Seed + 4, Kit.Rate, 70.0);
        var air = Biquad.BandPass(Kit.Rate, 3300, 0.6); var airLo = Biquad.LowPass(Kit.Rate, 1500, 0.7);
        var comb = new DelayLine((int)(Kit.Rate / f0) + 8); double combDelay = Kit.Rate / f0; double combY = 0;
        var chiff = Biquad.BandPass(Kit.Rate, Math.Min(5200, 5 * f0), 1.2);
        double phase = rng.Next(), vph = rng.Next() * 6.283;
        var tone = new double[n]; var noise = new double[n];
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)Kit.Rate;
            double env = Kit.Ramp(t, 0, p.Attack) * (1.0 - Kit.Ramp(t, p.Seconds - p.Release, p.Seconds));
            double envN = Kit.Ramp(t, 0, p.Attack * 0.5) * (1.0 - Kit.Ramp(t, p.Seconds - p.Release * 0.8, p.Seconds));
            double pres = Math.Clamp(p.PressureStart + (1.0 - p.PressureStart) * Kit.Ramp(t, 0.15, 3.6) + 0.07 * wP.Tick(), 0.1, 1.1);
            double vib = p.VibDepth * Kit.Ramp(t, p.VibOnset, p.VibOnset + 1.0) * (1.0 + 0.3 * wV.Tick()) * Math.Sin(2 * Math.PI * p.VibHz * t + vph);
            double f = f0 * (1.0 + vib + 0.0009 * wJ.Tick());
            phase += f / Kit.Rate; phase -= Math.Floor(phase);
            double ang = 2 * Math.PI * phase, c1 = Math.Cos(ang), s1 = Math.Sin(ang), zr = c1, zi = s1, acc = 0;
            double chiffAmp = 1.0 + 2.2 * Math.Exp(-t / 0.05);       // overblown transient on the 2nd and 3rd harmonics
            for (int k = 1; k <= baseAmp.Length; k++)
            {
                if (k * f > 0.42 * Kit.Rate) break;
                double a = baseAmp[k - 1] * Math.Pow(pres, 0.7 * k);
                if (k == 2 || k == 3) a *= chiffAmp;
                acc += a * zi;
                double nzr = zr * c1 - zi * s1; zi = zr * s1 + zi * c1; zr = nzr;
            }
            tone[i] = env * acc * Math.Pow(pres, 1.2);
            double w = rng.Signed();
            combY = w + 0.93 * comb.Read(combDelay); comb.Write(combY);
            double flutter = Math.Max(0.1, 1.0 + 0.6 * wF.Tick());
            double nz = air.Tick(w) * 1.0 + airLo.Tick(w) * 0.5 + 0.12 * combY;
            noise[i] = envN * Math.Sqrt(0.55 + 0.45 * pres) * flutter * nz + 5.0 * chiff.Tick(rng.Signed()) * Math.Exp(-t / 0.035);
        }
        double rms = Math.Sqrt(tone.Skip(n / 4).Take(n / 2).Select(q => q * q).Average());
        double nrmsBroad = Math.Sqrt(noise.Skip(n / 4).Take(n / 2).Select(q => q * q).Average());
        var y = new double[n]; var o = Biquad.LowPass(Kit.Rate, p.OutLp, 0.6);
        for (int i = 0; i < n; i++) y[i] = o.Tick(tone[i] + (p.Noise + p.PitchedNoise * 0.5) * rms * noise[i] / Math.Max(nrmsBroad, 1e-9));
        return y;
    }

    /// <summary>Single-reed waveguide (clarinet-like): cylindrical bore with an inverting reflection, reed reflection table, pressure ramp.</summary>
    public static double[] Reed(ReedParams p, double scale = 1.0)
    {
        int n = (int)(p.Seconds * Kit.Rate);
        double f0 = Kit.Hz(p.Midi) * scale;
        double len = Kit.Rate / f0 * 0.5 - 1.5;
        var line = new DelayLine((int)len + 16);
        double lpY = 0;
        // the bore low-pass adds a phase delay of about pole / (1 - pole) samples: keep the total delay constant while the pole glides, so the pitch stays put
        double D(double pole) => pole / (1.0 - pole);
        double totalLen = len + D(p.BorePole);
        var rng = new Rng(p.Seed); var wP = new Wander(p.Seed + 1, Kit.Rate, 0.8); var wL = new Wander(p.Seed + 2, Kit.Rate, 0.6);
        var y = new double[n];
        double ph = rng.Next() * 6.283;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)Kit.Rate;
            double env = Kit.Ramp(t, 0, p.Attack) * (1.0 - Kit.Ramp(t, p.Seconds - p.Release, p.Seconds));
            double swell = 1.0 + p.PressureSwell * (Math.Sin(Math.PI * t / p.Seconds) - 0.4) + 0.03 * wP.Tick();
            double trem = 1.0 + p.TremDepth * Kit.Ramp(t, p.TremOnset, p.TremOnset + 1.0) * Math.Sin(2 * Math.PI * p.TremHz * t + ph);
            double breath = p.Pressure * env * swell * trem * (p.PressureStart + (1.0 - p.PressureStart) * Kit.Ramp(t, 0.2, 3.4));
            breath += p.Noise * env * rng.Signed();
            double poleNow = p.BorePoleEnd >= 0 ? p.BorePole + (p.BorePoleEnd - p.BorePole) * Math.Clamp(t / p.Seconds, 0, 1) : p.BorePole;
            double dl = line.Read((totalLen - D(poleNow)) * (1.0 + 0.0003 * wL.Tick()));
            double pole = poleNow;
            lpY = (1 - pole) * dl + pole * lpY;
            double pd = -p.BoreGain * lpY - breath;
            double reed = Math.Clamp(p.Offset + p.Slope * pd, -1.0, 1.0);
            line.Write(breath + pd * reed);
            y[i] = dl;
        }
        var bell = Biquad.LowPass(Kit.Rate, p.OutLp, 0.6); var formant = Biquad.Peak(Kit.Rate, 1500, 1.0, 3.0);
        for (int i = 0; i < n; i++) y[i] = bell.Tick(formant.Tick(y[i]));
        return y;
    }
}
