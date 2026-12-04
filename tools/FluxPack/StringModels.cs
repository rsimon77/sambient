namespace Sambient.FluxTool;

/// <summary>Parameters of the bowed-string waveguide (stick-slip friction table, bridge loss, body resonances).</summary>
public sealed record BowParams
{
    public double Midi = 57, Seconds = 4.0;
    public double Beta = 0.127;            // bow position as a fraction of the string length (bridge side)
    public double Pressure = 0.82;         // 0..1 bow force (>= 0.7 keeps the Helmholtz regime; low force at high speed gives a surface-sound octave) (friction table slope = 5 - 4 * pressure)
    public double MaxVel = 0.20;           // bow speed at full swell
    public double VelDrift = 0.08;         // relative slow wander of the bow speed
    public double RosinNoise = 0.012;      // noise on the relative speed (scrape)
    public double SpeedNoiseHz = 0;        // >0: noise-modulated bow speed (scrape) low-passed at this frequency
    public double SpeedNoise = 0;          // depth of that modulation (relative)
    public double VibHz = 5.2, VibDepth = 0.0035, VibOnset = 0.9;   // relative delay modulation (0.35 % = 6 cents)
    public double Drift = 0.0006;          // slow random pitch wander (relative)
    public double Attack = 0.35, SustainStart = 0.9, Release = 0.55, SwellDepth = 0.25;
    public double BridgePole = 0.55, BridgeGain = 0.93;   // bridge reflection: one-pole low-pass and loss
    public double OutLp = 6500;            // output low-pass (Hz)
    public (double Fc, double Q, double Db)[] Body = [(275, 4, 6), (460, 5, 6), (2200, 2, 2)];
    public double BodyMix = 0.8;
    public double PressureSwell = 0.0;     // extra pressure growth with the swell (brighter at the peak)
    public ulong Seed = 1;
}

public static class StringModels
{
    /// <summary>One bowed-string voice (McIntyre-Schumacher waveguide as in Smith / Cook): two delay segments around the bow.</summary>
    public static double[] Bowed(BowParams p, double scale = 1.0, double detuneCents = 0, double startDelay = 0.0)
    {
        int n = (int)(p.Seconds * Kit.Rate);
        double f0 = Kit.Hz(p.Midi) * Math.Pow(2.0, detuneCents / 1200.0) * scale;
        double total = Kit.Rate / f0 - p.BridgePole / (1 - p.BridgePole) - 0.6;
        var neck = new DelayLine((int)total + 8);
        var bridge = new DelayLine((int)total + 8);
        var bridgeLp = new OnePole(p.BridgePole);
        var rng = new Rng(p.Seed);
        var vibPhase = rng.Next() * 2 * Math.PI;
        var wDrift = new Wander(p.Seed + 11, Kit.Rate, 1.3);
        var wVel = new Wander(p.Seed + 12, Kit.Rate, 0.9);
        var wSpeed = new Wander(p.Seed + 13, Kit.Rate, Math.Max(1.0, p.SpeedNoiseHz));
        var wVib = new Wander(p.Seed + 14, Kit.Rate, 0.5);
        var y = new double[n];
        double slopeBase = 5.0 - 4.0 * p.Pressure;
        double bridgeOut = 0, neckOut = 0;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)Kit.Rate - startDelay;
            double env = Kit.Ramp(t, 0, p.Attack) * (1.0 - Kit.Ramp(t, p.Seconds - startDelay - p.Release, p.Seconds - startDelay));
            // slow swell: the bow speed grows during the sustain and relaxes again
            double swell = 1.0 - p.SwellDepth + p.SwellDepth * Math.Sin(Math.PI * Math.Clamp(t / (p.Seconds - startDelay), 0, 1));
            double vibAmt = p.VibDepth * Kit.Ramp(t, p.VibOnset, p.VibOnset + 0.9) * (1.0 + 0.25 * wVib.Tick());
            double mod = vibAmt * Math.Sin(2 * Math.PI * p.VibHz * t + vibPhase) + p.Drift * wDrift.Tick();
            double scaleLen = 1.0 / (1.0 + mod);
            double vel = p.MaxVel * env * swell * (1.0 + p.VelDrift * wVel.Tick());
            if (p.SpeedNoise > 0) vel *= 1.0 + p.SpeedNoise * wSpeed.Tick();
            double slope = slopeBase - p.PressureSwell * (swell - 1.0);

            double Lb = Math.Max(1.5, total * p.Beta * scaleLen), Ln = Math.Max(1.5, total * (1 - p.Beta) * scaleLen);
            bridgeOut = bridge.Read(Lb);
            neckOut = neck.Read(Ln);
            double bridgeRefl = -p.BridgeGain * bridgeLp.Tick(bridgeOut);
            double nutRefl = -0.995 * neckOut;
            double stringVel = bridgeRefl + nutRefl;
            double diff = vel * (1.0 + p.RosinNoise * 5.0 * rng.Signed() * (env > 0 ? 1 : 0)) - stringVel;
            double tt = Math.Abs(slope * diff) + 0.75;
            double table = Math.Clamp(1.0 / (tt * tt * tt * tt), 0.01, 1.0);
            double newVel = diff * table;
            neck.Write(bridgeRefl + newVel);
            bridge.Write(nutRefl + newVel);
            y[i] = bridgeOut;
        }
        return Body(y, p);
    }

    private static double[] Body(double[] x, BowParams p)
    {
        var body = p.Body.Select(b => (F: Biquad.BandPass(Kit.Rate, b.Fc, b.Q), G: Kit.Db(b.Db))).ToArray();
        var lp = Biquad.LowPass(Kit.Rate, p.OutLp, 0.6);
        var y = new double[x.Length];
        for (int i = 0; i < x.Length; i++)
        {
            double s = 0; foreach (var b in body) s += b.G * b.F.Tick(x[i]);
            y[i] = lp.Tick(x[i] * (1.0 - 0.5 * p.BodyMix) + p.BodyMix * 0.35 * s);
        }
        return y;
    }
}

public sealed record PluckParams
{
    public double Midi = 55, Seconds = 4.0;
    public double T60 = 6.0;               // fundamental decay (s)
    public double Damp = 0.30;             // loop low-pass pole (higher = darker, faster decay of the partials)
    public double Stiff = -0.08;           // dispersion all-pass coefficient (negative: partials slightly sharp)
    public double PickPos = 0.18;          // pluck position as a fraction of the string
    public double PickBright = 0.55;       // excitation low-pass pole (higher = softer pluck)
    public double SecondGain = 0.5, SecondDetuneCents = 0.9, SecondT60Scale = 0.8;   // second polarisation (beating, double decay)
    public double Noise = 0.02;            // finger / pick noise burst level
    public (double Fc, double Q, double Db, double T60)[] Soundboard = [(98, 8, 8, 0.25), (200, 10, 6, 0.2), (400, 8, 3, 0.15)];
    public double BoardMix = 0.3;
    public double OutLp = 7000;
    public double Pre = 0.0;               // seconds of lead-in silence before the pluck
    public ulong Seed = 5;
}

public static class PluckModels
{
    private sealed class Ap1
    {
        private readonly double _a; private double _x1, _y1;
        public Ap1(double a) { _a = a; }
        public double Tick(double x) { double y = _a * x + _x1 - _a * _y1; _x1 = x; _y1 = y; return y; }
    }

    /// <summary>Extended Karplus-Strong: damping low-pass, dispersion all-pass, fractional-delay all-pass, pick-position comb, two polarisations.</summary>
    public static double[] Plucked(PluckParams p, double scale = 1.0)
    {
        int n = (int)(p.Seconds * Kit.Rate);
        double f0 = Kit.Hz(p.Midi) * scale;
        var rng = new Rng(p.Seed);
        double[] a = String(p, f0, 1.0, 1.0, p.T60, rng, n);
        double[] b = String(p, f0 * Math.Pow(2, p.SecondDetuneCents / 1200.0), p.SecondGain, 0.7, p.T60 * p.SecondT60Scale, rng, n);
        var y = new double[n];
        for (int i = 0; i < n; i++) y[i] = a[i] + b[i];
        if (p.Noise > 0)
        {
            var bp = Biquad.BandPass(Kit.Rate, 2400, 1.2); var tn = new Rng(p.Seed + 99);
            for (int i = 0; i < (int)(0.012 * Kit.Rate) && i < n; i++) y[i] += p.Noise * bp.Tick(tn.Signed()) * Math.Exp(-i / (0.003 * Kit.Rate));
        }
        // soundboard resonators ring from the string signal
        var res = p.Soundboard.Select(s => (R: new Resonator(Kit.Rate, s.Fc, s.T60), G: Kit.Db(s.Db) * 0.02)).ToArray();
        var lp = Biquad.LowPass(Kit.Rate, p.OutLp, 0.6);
        var o = new double[n];
        for (int i = 0; i < n; i++)
        {
            double s = 0; foreach (var r in res) s += r.G * r.R.Tick(y[i]);
            o[i] = lp.Tick(y[i] + p.BoardMix * s * 8);
        }
        return o;
    }

    private static double[] String(PluckParams p, double f0, double amp, double bright, double t60, Rng rng, int n)
    {
        double dampDelay = p.Damp / (1 - p.Damp);
        double total = Kit.Rate / f0 - dampDelay;
        int nInt = Math.Max(4, (int)Math.Round(total) - 1);
        double d = total - nInt;            // 0.5 .. 1.5 samples left for the all-pass
        double c = (1 - d) / (1 + d);       // first-order all-pass (Thiran) coefficient
        // loop gain for the requested fundamental T60 (the damping filter has unity gain at DC)
        double g = Math.Pow(10.0, -3.0 / (t60 * f0));
        var line = new double[nInt]; int w = 0;
        var damp = new OnePole(p.Damp); var stiff = new Ap1(p.Stiff); var frac = new Ap1(c);

        // excitation: low-passed noise burst through the pick-position comb, one period long
        var e = new double[nInt + 1];
        var pick = new OnePole(p.PickBright * (2.0 - bright) * 0.5 + 0.0);
        for (int i = 0; i < nInt; i++) e[i] = pick.Tick(rng.Signed());
        int m = Math.Max(1, (int)Math.Round(p.PickPos * nInt));
        var ec = new double[nInt + 1];
        for (int i = 0; i < nInt; i++) ec[i] = e[i] - (i >= m ? e[i - m] : 0.0);
        double ep = 0; for (int i = 0; i < nInt; i++) ep = Math.Max(ep, Math.Abs(ec[i]));
        // triangular shape (pluck displacement is largest at the pick point)
        for (int i = 0; i < nInt; i++) ec[i] *= amp / Math.Max(ep, 1e-9) * (0.4 + 0.6 * (1.0 - Math.Abs(2.0 * i / nInt - 1.0)));

        var y = new double[n];
        int lead = (int)(p.Pre * Kit.Rate);
        for (int i = 0; i < n; i++)
        {
            double outv = line[w];                                   // sample written nInt steps ago
            y[i] = outv;
            double v = g * damp.Tick(outv);
            v = stiff.Tick(v); v = frac.Tick(v);
            int k = i - lead;
            if (k >= 0 && k < nInt) v += ec[k];
            line[w] = v; w++; if (w >= nInt) w = 0;
        }
        return y;
    }
}
