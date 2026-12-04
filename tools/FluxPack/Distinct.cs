using Sambient.Dsp;
using Sambient.Dsp.Flux;
using Sambient.Dsp.Wavetables;
using Sambient.Engine;

namespace Sambient.FluxTool;

/// <summary>
/// Distinctness metric of the FLUXY sources as the user hears them: every source is played through the real FLUXY voice (engine,
/// sample only, LOOP MED, natural onset on, no scan) on the same notes (C3 and C4) at an early and a middle scan position, and the
/// long-term spectrum of the sustained part (0.5 .. 2.4 s) is reduced to 1/3-octave band levels (100 Hz .. 10 kHz, 21 bands, mean level
/// removed so only the spectral SHAPE counts). Two sources are as different as the RMS difference of those band levels (dB).
/// The same code backs the <c>FluxDistinctnessTests</c> gate and <c>FluxPack --distinct</c> (which can score any pack file).
/// </summary>
public static class Distinct
{
    public const int Fs = 48000;
    public const int Bands = 21;
    public const double FloorDb = 60.0;      // band levels are floored this far below the loudest band (analysis noise, not sound)

    public sealed record Cond(string Name, int Note, float Harmonic);

    /// <summary>The conditions: C3 and C4, early (HARMONIC 25 = slice 50) and middle (64 = slice 128) scan position.</summary>
    public static readonly Cond[] Conds =
    [
        new("C3 early", 48, 25f), new("C3 mid", 48, 64f), new("C4 early", 60, 25f), new("C4 mid", 60, 64f),
    ];

    public static double BandCentre(int band) => 1000.0 * Math.Pow(2.0, (band - 10) / 3.0);

    /// <summary>Loads a pack (bytes of a factory.bin) into a bank and waits for the analysis.</summary>
    public static FluxBank LoadBank(byte[] pack)
    {
        var bank = new FluxBank();
        bank.LoadFactoryAsync(new MemoryStream(pack)).GetAwaiter().GetResult();
        return bank;
    }

    /// <summary>Mono render (left channel) of source <paramref name="slot"/> held at <paramref name="note"/> for <paramref name="seconds"/>.</summary>
    public static float[] RenderNote(FluxBank bank, int slot, int note, float harmonic, double seconds, int loop = 1, int onset = 1, float attackKnob = 0f)
    {
        var waves = new WavetableBank(); waves.EnsureBuiltAsync(1).GetAwaiter().GetResult();
        var p = new ParameterStore();
        p.Set(0, ParamId.Structure, (float)Structure.Flux);
        p.Set(0, ParamId.Wave, 1); p.Set(0, ParamId.Attack, attackKnob); p.Set(0, ParamId.Release, 40);
        p.Set(0, ParamId.FilterType, 0);
        p.Set(0, ParamId.Balance, 0f);
        p.Set(0, ParamId.Level, 100);
        p.Set(0, ParamId.FluxSource, slot);
        p.Set(0, ParamId.FluxLoop, loop); p.Set(0, ParamId.FluxOnset, onset);
        p.Set(0, ParamId.Harmonic, harmonic);
        var e = new AudioEngine(Fs, p, waves, flux: bank);
        e.NoteOn(0, note, 100);
        int frames = (int)(seconds * Fs);
        var o = new float[frames]; var buf = new float[512 * 2];
        for (int done = 0; done < frames; done += 512)
        {
            int n = Math.Min(512, frames - done);
            Array.Clear(buf); e.Render(buf, n);
            for (int i = 0; i < n; i++) o[done + i] = buf[2 * i];
        }
        return o;
    }

    /// <summary>1/3-octave band levels (dB, mean removed, floored) of the sustained part of a render.</summary>
    public static double[] BandLevels(float[] x)
    {
        const int N = 8192;
        int a = (int)(0.5 * Fs), b = Math.Min(x.Length, (int)(2.4 * Fs));
        var pow = new double[N / 2 + 1];
        var re = new double[N]; var im = new double[N];
        int frames = 0;
        for (int s = a; s + N <= b; s += N / 2)
        {
            for (int i = 0; i < N; i++) { re[i] = x[s + i] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / N)); im[i] = 0; }
            Fft(re, im);
            for (int k = 0; k <= N / 2; k++) pow[k] += re[k] * re[k] + im[k] * im[k];
            frames++;
        }
        var lev = new double[Bands];
        for (int band = 0; band < Bands; band++)
        {
            double lo = BandCentre(band) / Math.Pow(2, 1.0 / 6), hi = BandCentre(band) * Math.Pow(2, 1.0 / 6), e = 0;
            for (int k = 1; k <= N / 2; k++) { double f = k * (double)Fs / N; if (f >= lo && f < hi) e += pow[k]; }
            lev[band] = 10 * Math.Log10(e / Math.Max(1, frames) + 1e-20);
        }
        double mx = lev.Max();
        for (int i = 0; i < Bands; i++) lev[i] = Math.Max(lev[i], mx - FloorDb);
        double mean = lev.Average();
        for (int i = 0; i < Bands; i++) lev[i] -= mean;
        return lev;
    }

    /// <summary>
    /// Share of the sustained power that lies outside the strongest 1/3-octave band and its two neighbours (0 for a sine, small for a
    /// mellow tone with a weak 2nd / 3rd harmonic, large for a rich or noisy sound), measured on the unnormalised spectrum.
    /// </summary>
    public static double Richness(float[] x)
    {
        const int N = 8192;
        int a = (int)(0.5 * Fs), b = Math.Min(x.Length, (int)(2.4 * Fs));
        var pow = new double[N / 2 + 1]; var re = new double[N]; var im = new double[N];
        for (int s = a; s + N <= b; s += N / 2)
        {
            for (int i = 0; i < N; i++) { re[i] = x[s + i] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / N)); im[i] = 0; }
            Fft(re, im);
            for (int k = 0; k <= N / 2; k++) pow[k] += re[k] * re[k] + im[k] * im[k];
        }
        var band = new double[Bands + 2]; double total = 0;
        for (int k = 3; k <= N / 2; k++)
        {
            double f = k * (double)Fs / N; total += pow[k];
            int bi = (int)Math.Round(3.0 * Math.Log2(f / 1000.0)) + 10;
            if (bi >= 0 && bi < Bands) band[bi + 1] += pow[k];
        }
        int top = 1; for (int i = 1; i <= Bands; i++) if (band[i] > band[top]) top = i;
        double core = band[top - 1] + band[top] + band[Math.Min(Bands + 1, top + 1)];
        return total > 0 ? 1.0 - core / total : 0;
    }

    /// <summary>Band levels for every condition and source: [condition][source].</summary>
    public static (double[][][] Levels, double[][] Rich) Measure(FluxBank bank, int sources = FluxBank.FactoryCount)
    {
        var lev = new double[Conds.Length][][]; var rich = new double[Conds.Length][];
        for (int c = 0; c < Conds.Length; c++) { lev[c] = new double[sources][]; rich[c] = new double[sources]; }
        Parallel.For(0, Conds.Length * sources, k =>
        {
            int c = k / sources, s = k % sources;
            var x = RenderNote(bank, s + 1, Conds[c].Note, Conds[c].Harmonic, 2.5);
            lev[c][s] = BandLevels(x); rich[c][s] = Richness(x);
        });
        return (lev, rich);
    }

    public static double Distance(double[] a, double[] b)
    {
        double acc = 0; for (int i = 0; i < a.Length; i++) { double d = a[i] - b[i]; acc += d * d; }
        return Math.Sqrt(acc / a.Length);
    }

    /// <summary>For every source the smallest distance to any other source (over all conditions the worst case) and the pair it belongs to.</summary>
    public static (double Min, int Other, string Cond)[] NearestNeighbours(double[][][] lev)
    {
        int n = lev[0].Length;
        var res = new (double, int, string)[n];
        for (int s = 0; s < n; s++)
        {
            double best = double.MaxValue; int other = -1; string cn = "";
            for (int o = 0; o < n; o++)
            {
                if (o == s) continue;
                for (int c = 0; c < lev.Length; c++)
                {
                    double d = Distance(lev[c][s], lev[c][o]);
                    if (d < best) { best = d; other = o; cn = Conds[c].Name; }
                }
            }
            res[s] = (best, other, cn);
        }
        return res;
    }

    /// <summary>Gate thresholds (calibrated on the revised content: min pair distance 6.9 dB, min richness 5.5 %, min scan evolution 2.8 dB).</summary>
    public const double MinPairDb = 6.0, MinRichnessPercent = 3.0, MinEvolutionDb = 2.0;

    /// <summary>Everything that breaks the distinctness gate for the sources of <paramref name="bank"/> (empty = passes).</summary>
    public static List<string> Violations(FluxBank bank, int sources = FluxBank.FactoryCount)
    {
        var bad = new List<string>();
        var (lev, rich) = Measure(bank, sources);
        for (int a = 0; a < sources; a++)
        {
            for (int b = a + 1; b < sources; b++)
                for (int c = 0; c < Conds.Length; c++)
                {
                    double d = Distance(lev[c][a], lev[c][b]);
                    if (d < MinPairDb) bad.Add($"{FluxBank.IdOf(a + 1)} and {FluxBank.IdOf(b + 1)} sound alike at {Conds[c].Name}: {d:F1} dB < {MinPairDb} dB");
                }
            for (int c = 0; c < Conds.Length; c++)
                if (100 * rich[c][a] < MinRichnessPercent) bad.Add($"{FluxBank.IdOf(a + 1)} is near a sine at {Conds[c].Name}: {100 * rich[c][a]:F2} % of the power outside its strongest band");
            for (int c = 0; c < Conds.Length; c += 2)
            {
                double ev = Distance(lev[c][a], lev[c + 1][a]);
                if (ev < MinEvolutionDb) bad.Add($"{FluxBank.IdOf(a + 1)} does not change along the scan at {Conds[c].Name.Split(' ')[0]}: {ev:F1} dB < {MinEvolutionDb} dB");
            }
        }
        return bad;
    }

    public static void Fft(double[] re, double[] im)
    {
        int n = re.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            int bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i < j) { (re[i], re[j]) = (re[j], re[i]); (im[i], im[j]) = (im[j], im[i]); }
        }
        for (int len = 2; len <= n; len <<= 1)
        {
            double ang = -2 * Math.PI / len, wr = Math.Cos(ang), wi = Math.Sin(ang);
            for (int i = 0; i < n; i += len)
            {
                double cr = 1, ci = 0;
                for (int k = 0; k < len / 2; k++)
                {
                    int u = i + k, v = i + k + len / 2;
                    double tr = re[v] * cr - im[v] * ci, ti = re[v] * ci + im[v] * cr;
                    re[v] = re[u] - tr; im[v] = im[u] - ti; re[u] += tr; im[u] += ti;
                    double ncr = cr * wr - ci * wi; ci = cr * wi + ci * wr; cr = ncr;
                }
            }
        }
    }
}
