using System.Diagnostics;
using System.Text.Json.Nodes;
using Sambient.Dsp;
using Sambient.Dsp.Flux;
using Sambient.Dsp.Wavetables;
using Sambient.Engine;
using Sambient.Seq;
using Sambient.Tools;
using Xunit.Abstractions;

namespace Sambient.Tests;

/// <summary>FLUXY (Structure.Flux): analyzer, oscillator, voice integration, budget, compatibility, benchmark.</summary>
public class FluxTests
{
    private const int Sr = 32000, Fs = 48000;
    private readonly ITestOutputHelper _out;
    public FluxTests(ITestOutputHelper output) { _out = output; }

    // ------------------------------------------------------------------ helpers

    private static float[] Tone(double hz, double seconds, double[]? partialAmps = null, Func<double, double>? env = null, int sr = Sr)
    {
        partialAmps ??= [1.0];
        int n = (int)(seconds * sr);
        var x = new float[n];
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)sr, v = 0;
            for (int k = 0; k < partialAmps.Length; k++) v += partialAmps[k] * Math.Sin(2 * Math.PI * hz * (k + 1) * t);
            x[i] = (float)(v * (env?.Invoke(t / seconds) ?? 1.0) * 0.4);
        }
        return x;
    }

    private static FluxSource Build(float[] x, float? root = null, string name = "T")
    {
        Assert.True(FluxAnalyzer.TryBuild(x, Sr, "T:" + name, name, root, out var s, out var err), err);
        return s!;
    }

    private static double CentsOf(double hz, int midi) => 1200.0 * Math.Log2(hz / (440.0 * Math.Pow(2.0, (midi - 69) / 12.0)));

    private static double ZeroCrossingHz(float[] x, int from, int to, double fs)
    {
        double first = -1, last = -1; int count = 0;
        for (int i = Math.Max(from, 1); i < to; i++)
            if (x[i - 1] <= 0f && x[i] > 0f)
            {
                double pos = i - 1 + (0.0 - x[i - 1]) / (x[i] - (double)x[i - 1]);
                if (first < 0) first = pos;
                last = pos; count++;
            }
        return (count - 1) * fs / (last - first);
    }

    private sealed class Provider(FluxSource? src) : IFluxSourceProvider
    {
        public volatile FluxSource? Source = src;
        public FluxSource? Get(int index) => Source;
    }

    private static readonly WavetableBank SharedBank = MakeBank();
    private static WavetableBank MakeBank()
    {
        var b = new WavetableBank();
        foreach (int w in new[] { 1, 3, 8 }) b.EnsureBuiltAsync(w).GetAwaiter().GetResult();
        return b;
    }

    private static AudioEngine Engine(IFluxSourceProvider prov, Action<ParameterStore>? cfg = null, bool sampleOnly = true)
    {
        var p = new ParameterStore();
        p.Set(0, ParamId.Structure, (float)Structure.Flux);
        p.Set(0, ParamId.Wave, 1); p.Set(0, ParamId.Attack, 0); p.Set(0, ParamId.Release, 40);
        p.Set(0, ParamId.FilterType, 0);
        p.Set(0, ParamId.Balance, sampleOnly ? 0f : 63.5f);
        p.Set(0, ParamId.Level, 100);
        cfg?.Invoke(p);
        return new AudioEngine(Fs, p, SharedBank, flux: prov);
    }

    private static float[] RenderMono(AudioEngine e, int frames, int block = 256)
    {
        var o = new float[frames];
        var buf = new float[block * 2];
        for (int done = 0; done < frames; done += block)
        {
            int n = Math.Min(block, frames - done);
            Array.Clear(buf);
            e.Render(buf, n);
            for (int i = 0; i < n; i++) o[done + i] = buf[2 * i];
        }
        return o;
    }

    private static float[] Stereo(float[] mono)
    {
        var s = new float[mono.Length * 2];
        for (int i = 0; i < mono.Length; i++) s[2 * i] = s[2 * i + 1] = mono[i];
        return s;
    }

    private static float[] RenderOsc(FluxSource src, double step, int frames, Func<int, float> scan, float fadeFrames = 640f)
    {
        var o = new FluxOscillator();
        o.SetSampleRate(Fs);
        o.SetSource(src);
        o.SetLoopFade(fadeFrames);
        var y = new float[frames];
        for (int done = 0; done < frames; done += 32)
        {
            o.BeginChunk(step, 32);
            for (int i = done; i < Math.Min(frames, done + 32); i++) y[i] = o.Next(scan(i));
        }
        return y;
    }

    private static double SpikinessOf(float[] mono, int from, int to) => ClickAudit.Spikiness(Stereo(mono), from, to);

    /// <summary>The click criterion: the worst spikiness over [from, to) may not exceed 2x (6 dB, the audit's limit) the steady-state spikiness of the first 0.4 s.</summary>
    private static void AssertNoClick(float[] mono, int from, int to, string what)
    {
        var st = Stereo(mono);
        double baseline = Math.Max(ClickAudit.Spikiness(st, 4800, 4800 + Fs * 2 / 5), 4.0);
        double worst = ClickAudit.Spikiness(st, from, to);
        Assert.True(worst < 2.0 * baseline, $"{what}: spikiness {worst:F1} vs steady {baseline:F1}");
    }

    // ------------------------------------------------------------------ analyzer

    [Fact]
    public void Analyzer_Slices_AreOrderedZeroCrossingAlignedAndWholePeriods()
    {
        double hz = 110;
        var src = Build(Tone(hz, 2.5, [1, 0.5, 0.25], u => 0.5 + 0.5 * Math.Sin(2 * Math.PI * u * 1.5 + 1)));
        Assert.True(src.Pitched);
        Assert.Equal(257, src.SliceStarts.Length);
        Assert.Equal(256, src.SliceLoops.Length);
        Assert.Equal(256, src.SliceGains.Length);
        var d = src.Data(0);
        for (int i = 0; i < 256; i++)
        {
            int s = src.SliceStarts[i];
            if (i > 0) Assert.True(s > src.SliceStarts[i - 1], $"slice {i} start not increasing");
            Assert.True(d[s - 1] <= 0f && d[s] > 0f, $"slice {i} start is not a rising zero crossing");
            Assert.True(Math.Abs(d[s]) < 0.05f);                       // 110 Hz at 32 kHz: the step across the crossing is small
            double periods = src.SliceLoops[i] / src.PeriodFrames;
            Assert.True(Math.Abs(periods - Math.Round(periods)) < 1e-6 && periods >= 4, $"slice {i}: {periods} periods");
            Assert.True(src.SliceStarts[i] + src.SliceLoops[i] + 0.06 * Sr <= src.SliceStarts[256], $"slice {i} window leaves the region");
        }
        Assert.Equal(src.PeriodFrames, Sr / hz, 1);
        Assert.Equal(512, src.Overview.Length);
    }

    [Fact]
    public void Analyzer_GainNormalisation_EvensOutSliceLoudnessAtTheTargetRms()
    {
        // amplitude swells from 0.3 to 1 (10 dB): within the 0.25..4 gain clamp
        var src = Build(Tone(220, 3.0, [1, 0.4], u => 0.3 + 0.7 * u));
        var d = src.Data(0);
        double lo = 1e9, hi = -1e9, maxPeak = 0, sumDb = 0;
        for (int i = 0; i < 256; i++)
        {
            int s = src.SliceStarts[i], e = s + (int)src.SliceLoops[i];
            double acc = 0, pk = 0;
            for (int j = s; j < e; j++) { acc += (double)d[j] * d[j]; pk = Math.Max(pk, Math.Abs(d[j])); }
            double db = 20 * Math.Log10(Math.Sqrt(acc / (e - s)) * src.SliceGains[i]);
            lo = Math.Min(lo, db); hi = Math.Max(hi, db); sumDb += db;
            maxPeak = Math.Max(maxPeak, pk * src.SliceGains[i]);
            Assert.True(float.IsFinite(src.SliceGains[i]) && src.SliceGains[i] > 0);
        }
        Assert.True(hi - lo < 2.0, $"slice loudness spread after the gains: {hi - lo:F2} dB");
        // loudness-normalised (about the RMS of a full-scale wavetable, so the source is as loud as the sub), peaks capped at +6 dBFS
        double meanDb = sumDb / 256;
        Assert.InRange(meanDb, 20 * Math.Log10(0.45) - 1.0, 20 * Math.Log10(0.45) + 1.0);
        Assert.True(maxPeak <= 2.0 + 1e-3, $"slice peak {maxPeak:F3}");
    }

    [Theory]
    [InlineData(55)] [InlineData(110)] [InlineData(196)] [InlineData(329.63)] [InlineData(440)] [InlineData(880)] [InlineData(1318.5)] [InlineData(1760)]
    public void Yin_FindsTheRootOfSyntheticTonesWithinTwoCents(double hz)
    {
        var src = Build(Tone(hz, 2.0, [1, 0.5, 0.33]));
        Assert.True(src.Pitched);
        double expected = 69 + 12 * Math.Log2(hz / 440);
        double cents = (src.RootMidi - expected) * 100;
        Assert.True(Math.Abs(cents) < 2.0, $"{hz} Hz: {cents:F2} cents");
    }

    [Theory]
    [InlineData(110)] [InlineData(440)] [InlineData(1318.5)]
    public void Yin_IsRobustAt20DbSnr(double hz)
    {
        var x = Tone(hz, 2.0, [1, 0.5, 0.33]);
        var rnd = new Random(7);
        double sig = 0; foreach (float v in x) sig += (double)v * v; sig = Math.Sqrt(sig / x.Length);
        double amp = sig / 10.0 * Math.Sqrt(3);          // uniform noise rms = amp / sqrt(3), 20 dB below the signal
        for (int i = 0; i < x.Length; i++) x[i] += (float)((rnd.NextDouble() * 2 - 1) * amp);
        var src = Build(x);
        Assert.True(src.Pitched);
        double cents = (src.RootMidi - (69 + 12 * Math.Log2(hz / 440))) * 100;
        Assert.True(Math.Abs(cents) < 8.0, $"{hz} Hz: {cents:F2} cents");
    }

    [Fact]
    public void Noise_IsUnpitchedAndGetsTheC4Default_RootOverrideIsKept()
    {
        var rnd = new Random(3);
        var x = new float[Sr * 2];
        for (int i = 0; i < x.Length; i++) x[i] = (float)(rnd.NextDouble() * 2 - 1) * 0.3f;
        var src = Build(x);
        Assert.False(src.Pitched);
        Assert.Equal(60f, src.RootMidi);
        Assert.Equal(0.0, src.PeriodFrames);
        var user = Build(x, 52.5f);
        Assert.Equal(52.5f, user.RootMidi);
        // a detected pitched source keeps the user's root but the detected period
        var t = Build(Tone(220, 2, [1, 0.5]), 50f);
        Assert.Equal(50f, t.RootMidi);
        Assert.Equal(Sr / 220.0, t.PeriodFrames, 1);
    }

    [Fact]
    public void Analyzer_RejectsSilenceShortAndInvalidMaterial_AndIsDeterministic()
    {
        Assert.False(FluxAnalyzer.TryBuild(new float[Sr * 2], Sr, "x", "x", null, out _, out var e1)); Assert.NotNull(e1);
        Assert.False(FluxAnalyzer.TryBuild(Tone(220, 0.1), Sr, "x", "x", null, out _, out var e2)); Assert.Contains("0.25", e2);
        var bad = Tone(220, 1.0); bad[100] = float.NaN;
        Assert.False(FluxAnalyzer.TryBuild(bad, Sr, "x", "x", null, out _, out var e3)); Assert.NotNull(e3);
        var a = Build(Tone(220, 1.5, [1, 0.3])); var b = Build(Tone(220, 1.5, [1, 0.3]));
        Assert.True(a.SliceStarts.SequenceEqual(b.SliceStarts));
        Assert.True(a.SliceGains.SequenceEqual(b.SliceGains));
        Assert.Equal(a.RootMidi, b.RootMidi);
        // leading/trailing silence is trimmed away
        var padded = new float[Sr].Concat(Tone(220, 1.0)).Concat(new float[Sr]).ToArray();
        Assert.InRange(Build(padded).FrameCount, Sr * 0.95, Sr * 1.05);
    }

    [Fact]
    public void Mips_RemoveTheBandAboveTheirLimit()
    {
        // 12 kHz sine: level 1 keeps content up to ~7 kHz only
        var src = Build(Tone(12000, 1.0));
        double e0 = 0, e1 = 0;
        var d0 = src.Data(0); var d1 = src.Data(1);
        for (int i = 2000; i < 12000; i++) e0 += (double)d0[i] * d0[i];
        for (int i = 2000; i < 12000; i++) e1 += (double)d1[i] * d1[i];
        double db = 10 * Math.Log10(e1 / e0);
        Assert.True(db < -60, $"level 1 still holds {db:F1} dB of a 12 kHz tone");
        // a low tone passes with unity gain
        var low = Build(Tone(300, 1.0));
        double a0 = 0, a1 = 0; var l0 = low.Data(0); var l1 = low.Data(1);
        for (int i = 2000; i < 12000; i++) a0 += (double)l0[i] * l0[i];
        for (int i = 2000; i < 12000; i++) a1 += (double)l1[i] * l1[i];
        Assert.Equal(1.0, Math.Sqrt(a1 / a0), 2);
        // every level has the same length and indexing (stored at the full rate)
        for (int k = 1; k < FluxSource.MipLevels; k++) Assert.Equal(low.Data(0).Length, low.Data(k).Length);
    }

    // ------------------------------------------------------------------ oscillator

    [Theory]
    [InlineData(24)] [InlineData(36)] [InlineData(48)] [InlineData(60)] [InlineData(72)] [InlineData(84)] [InlineData(96)] [InlineData(108)]
    public void Oscillator_PitchIsAccurateAcrossTheKeyboard(int note)
    {
        var src = Build(Tone(261.6255653, 2.0), 60f);
        double step = Math.Pow(2, (note - 60) / 12.0) * Sr / Fs;
        var y = RenderOsc(src, step, Fs, _ => 127f);
        double hz = ZeroCrossingHz(y, 4800, Fs - 100, Fs);
        double cents = CentsOf(hz, note);
        Assert.True(Math.Abs(cents) < 3.0, $"note {note}: {cents:F2} cents");
    }

    [Theory]
    [InlineData(36)] [InlineData(60)] [InlineData(84)]
    public void Engine_FluxVoicePlaysTheNotePitch(int note)
    {
        var src = Build(Tone(261.6255653, 2.0), 60f);
        var e = Engine(new Provider(src));
        e.NoteOn(0, note, 100);
        var y = RenderMono(e, Fs);
        double cents = CentsOf(ZeroCrossingHz(y, 9600, Fs - 100, Fs), note);
        Assert.True(Math.Abs(cents) < 3.0, $"note {note}: {cents:F2} cents");
    }

    [Fact]
    public void Oscillator_PlaysBackwardsWithANegativeStepAndStaysInRange()
    {
        var src = Build(Tone(261.6255653, 2.0), 60f);
        var y = RenderOsc(src, -0.667, 20000, _ => 100f);
        Assert.All(y, v => Assert.True(float.IsFinite(v) && Math.Abs(v) < 1.5f));
        Assert.True(y.Max() > 0.3f);
    }

    [Fact]
    public void Oscillator_HighNotes_AreFreeOfAliasing()
    {
        // 60 harmonics of C4 (to 15.7 kHz), 1/k: unfiltered +36 st playback would fold partials above 24 kHz into the whole band
        var amps = Enumerable.Range(1, 60).Select(k => 1.0 / k).ToArray();
        var src = Build(Tone(261.6255653, 2.0, amps), 60f);
        double step = 8.0 * Sr / Fs;                               // +36 st
        var y = RenderOsc(src, step, Fs, _ => 127f);
        const int N = 16384;
        var re = new double[N]; var im = new double[N];
        for (int i = 0; i < N; i++) re[i] = y[8000 + i] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / N));
        new Fft(N).Forward(re, im);
        double total = 0, top = 0;
        for (int k = 1; k < N / 2; k++)
        {
            double p = re[k] * re[k] + im[k] * im[k];
            total += p;
            if (k * (double)Fs / N > Fs / 2.0 - 1000) top += p;
        }
        double db = 10 * Math.Log10(top / total);
        Assert.True(db < -60, $"energy in the top 1 kHz: {db:F1} dB");
        // the fundamental is there: 8 x C4 = 2093 Hz
        int bin = (int)Math.Round(2093.0 * N / Fs);
        Assert.True(re[bin] * re[bin] + im[bin] * im[bin] > total * 0.2);
    }

    [Theory]
    [InlineData(0.005)] [InlineData(0.020)] [InlineData(0.060)]
    public void Oscillator_LoopWraps_AreClickFree_PitchedAndUnpitched(double fadeSeconds)
    {
        var pitched = Build(Tone(261.6255653, 3.0, [1, 0.5, 0.3, 0.2, 0.1], u => 0.7 + 0.3 * Math.Sin(2 * Math.PI * u * 3)), 60f);
        // smoothed noise with a slowly moving level: no period, unpitched loops with the correlation search
        var rnd = new Random(11);
        float l1 = 0, l2 = 0;
        var noise = new float[Sr * 3];
        for (int i = 0; i < noise.Length; i++)
        {
            l1 += 0.2f * ((float)(rnd.NextDouble() * 2 - 1) - l1); l2 += 0.3f * (l1 - l2);
            noise[i] = l2 * 1.5f * (0.5f + 0.5f * MathF.Sin(2 * MathF.PI * i / Sr / 3 * 2.5f + 0.7f));
        }
        var bell = Build(noise, 60f);
        Assert.False(bell.Pitched);
        foreach (var src in new[] { pitched, bell })
        foreach (float scan in new[] { 0f, 100f, 200f })
        foreach (double step in new[] { 0.667, 1.0 })
        {
            // 10 s: several hundred loop wraps
            var y = RenderOsc(src, step, Fs * 10, _ => scan, (float)(fadeSeconds * Sr));
            AssertNoClick(y, 4800, y.Length - 100, $"pitched={src.Pitched} scan={scan} step={step} fade={fadeSeconds}");
        }
    }

    [Fact]
    public void Oscillator_ScanSweepsAndJumps_AreClickFree()
    {
        var src = Build(Tone(261.6255653, 3.0, [1, 0.5, 0.3, 0.2], u => 0.5 + 0.5 * Math.Sin(2 * Math.PI * u * 4)), 60f);
        // continuous sweep over the whole source in one second, then back
        var sweep = RenderOsc(src, 0.667, Fs * 2, i => i < Fs ? 255f * i / Fs : 255f * (2 * Fs - i) / Fs);
        AssertNoClick(sweep, 4800, sweep.Length - 100, "scan sweep");
        // abrupt moves (several slices per sample): the 5 ms crossfade hides the jump
        var jump = RenderOsc(src, 0.667, Fs * 2, i => (i / 12000) % 2 == 0 ? 10f : 230f);
        AssertNoClick(jump, 4800, jump.Length - 100, "scan jumps");
    }

    [Fact]
    public void Oscillator_NullSourceRendersSilence_AndSourceSwapRestarts()
    {
        var o = new FluxOscillator(); o.SetSampleRate(Fs); o.SetSource(null);
        o.BeginChunk(1.0, 32);
        for (int i = 0; i < 100; i++) Assert.Equal(0f, o.Next(50f));
        var src = Build(Tone(261.6255653, 1.0), 60f);
        o.SetSource(src); o.SetLoopFade(300);
        o.BeginChunk(0.667, 32);
        Assert.NotEqual(0f, Enumerable.Range(0, 64).Select(_ => o.Next(50f)).Max());
        Assert.Equal(50, o.Slice);
    }

    // ------------------------------------------------------------------ voice / engine

    [Fact]
    public void Engine_HarmonicIsTheSlicePosition_AndModScansIncludingBacktide()
    {
        var src = Build(Tone(261.6255653, 3.0, [1, 0.5]), 60f);
        var prov = new Provider(src);
        float Scan(AudioEngine e) => e.GetLayer(0).VoicesForTest.First(v => v.Active).LastScan;

        var e0 = Engine(prov, p => p.Set(0, ParamId.Harmonic, 0));
        e0.NoteOn(0, 60, 100); RenderMono(e0, 4800);
        Assert.Equal(0f, Scan(e0));
        var e1 = Engine(prov, p => p.Set(0, ParamId.Harmonic, 127));
        e1.NoteOn(0, 60, 100); RenderMono(e1, 4800);
        Assert.Equal(255f, Scan(e1), 0.01);
        var e2 = Engine(prov, p => p.Set(0, ParamId.Harmonic, 63.5f));
        e2.NoteOn(0, 60, 100); RenderMono(e2, 4800);
        Assert.Equal(127.5f, Scan(e2), 0.05);

        // MOD depth 0: frozen; triangle scan: moves both ways; width follows the depth
        List<float> Trace(Action<ParameterStore> cfg, int seconds = 6)
        {
            var e = Engine(prov, cfg);
            e.NoteOn(0, 60, 100);
            var t = new List<float>();
            var buf = new float[256 * 2];
            for (int i = 0; i < Fs * seconds / 256; i++) { e.Render(buf, 256); if (i % 4 == 0) t.Add(Scan(e)); }
            return t;
        }
        var frozen = Trace(p => { p.Set(0, ParamId.Harmonic, 60); p.Set(0, ParamId.ModDepth, 0); });
        Assert.True(frozen.Max() - frozen.Min() < 0.01f);
        var tri = Trace(p => { p.Set(0, ParamId.Harmonic, 63.5f); p.Set(0, ParamId.ModDepth, 64); p.Set(0, ParamId.ModShape, (float)LfoShape.Triangle); p.Set(0, ParamId.ModRate, 70); });
        Assert.InRange(tri.Max() - tri.Min(), 100f, 256f);
        Assert.True(tri.Min() >= 0f && tri.Max() <= 255f);

        // RAMP UP: rises inside each cycle; BACKTIDE (RampDown): falls inside each cycle, while the centre drifts forward
        var up = Trace(p => { p.Set(0, ParamId.Harmonic, 63.5f); p.Set(0, ParamId.ModDepth, 40); p.Set(0, ParamId.ModShape, (float)LfoShape.RampUp); p.Set(0, ParamId.ModRate, 50); });
        var back = Trace(p => { p.Set(0, ParamId.Harmonic, 63.5f); p.Set(0, ParamId.ModDepth, 40); p.Set(0, ParamId.ModShape, (float)LfoShape.RampDown); p.Set(0, ParamId.ModRate, 50); }, 12);
        int rises = 0, falls = 0, bRises = 0, bFalls = 0;
        for (int i = 1; i < up.Count; i++) { float d = up[i] - up[i - 1]; if (d > 0.01f) rises++; else if (d < -0.01f && d > -40f) falls++; }
        for (int i = 1; i < back.Count; i++) { float d = back[i] - back[i - 1]; if (d > 0.01f && d < 40f) bRises++; else if (d < -0.01f && d > -40f) bFalls++; }
        Assert.True(rises > 5 * Math.Max(1, falls), $"ramp up: {rises} rises / {falls} falls");
        Assert.True(bFalls > 3 * Math.Max(1, bRises), $"backtide: {bFalls} falls / {bRises} rises");
        // forward drift: the cycle minima climb
        var minima = new List<float>(); float cur = float.MaxValue;
        for (int i = 1; i < back.Count; i++)
        {
            cur = Math.Min(cur, back[i]);
            if (back[i] - back[i - 1] > 20f) { minima.Add(cur); cur = float.MaxValue; }      // the jump back up ends a cycle
        }
        Assert.True(minima.Count >= 3, $"cycles: {minima.Count}");
        Assert.True(minima[^1] > minima[0] + 2f, $"backtide drift: first {minima[0]:F1}, last {minima[^1]:F1}");
    }

    [Fact]
    public void Engine_BalanceBlendsSampleAndSub_SubOctAndMissingSource()
    {
        var src = Build(Tone(261.6255653, 2.0), 60f);
        double Rms(float[] y) { double a = 0; for (int i = 9600; i < y.Length; i++) a += (double)y[i] * y[i]; return Math.Sqrt(a / (y.Length - 9600)); }
        var prov = new Provider(src);
        var sampleOnly = Engine(prov, p => p.Set(0, ParamId.Balance, 0)); sampleOnly.NoteOn(0, 60, 100);
        var subOnly = Engine(prov, p => p.Set(0, ParamId.Balance, 127)); subOnly.NoteOn(0, 60, 100);
        var ys = RenderMono(sampleOnly, Fs / 2); var yb = RenderMono(subOnly, Fs / 2);
        Assert.True(Rms(ys) > 0.01 && Rms(yb) > 0.01);
        // sub at +-1 octave: frequency
        foreach (int oct in new[] { -1, 1, 2 })
        {
            var e = Engine(prov, p => { p.Set(0, ParamId.Balance, 127); p.Set(0, ParamId.FluxSubOct, oct); p.Set(0, ParamId.Wave, 1); p.Set(0, ParamId.Harmonic, 0); });
            e.NoteOn(0, 60, 100);
            var y = RenderMono(e, Fs);
            double hz = ZeroCrossingHz(y, 9600, Fs - 100, Fs);
            Assert.True(Math.Abs(CentsOf(hz, 60 + 12 * oct)) < 6.0, $"sub oct {oct}: {hz:F1} Hz");
        }
        // no source: the layer plays its sub oscillator alone, whatever BALANCE says
        var none = Engine(new Provider(null), p => p.Set(0, ParamId.Balance, 0)); none.NoteOn(0, 60, 100);
        var yn = RenderMono(none, Fs / 2);
        Assert.True(Rms(yn) > 0.01);
        Assert.All(yn, v => Assert.True(float.IsFinite(v)));
    }

    [Fact]
    public void Engine_SourceSwapAndStructureSwitches_AreClickFree_AndStayFinite()
    {
        var a = Build(Tone(261.6255653, 3.0, [1, 0.5, 0.3], u => 0.6 + 0.4 * Math.Sin(2 * Math.PI * u * 2)), 60f, "A");
        var b = Build(Tone(261.6255653, 3.0, [1, 0.2, 0.7, 0.4], u => 0.6 + 0.4 * Math.Cos(2 * Math.PI * u * 3)), 60f, "B");
        var prov = new Provider(a);
        var e = Engine(prov, p => p.Set(0, ParamId.Balance, 40), sampleOnly: false);
        foreach (int n in new[] { 55, 60, 64, 67 }) e.NoteOn(0, n, 100);
        var buf = new List<float>();
        void Run(int frames) => buf.AddRange(RenderMono(e, frames));
        Run(Fs / 2);
        prov.Source = b; Run(Fs / 2);                                 // mid-note source swap: sounding voices keep A, nothing may click
        e.NoteOn(0, 62, 100); Run(Fs / 2);                           // a new note picks up B
        e.SetParam(0, ParamId.FluxLoop, 2); Run(Fs / 4);
        e.SetParam(0, ParamId.Harmonic, 127); Run(Fs / 4);
        e.SetParam(0, ParamId.Harmonic, 0); Run(Fs / 4);
        var y = buf.ToArray();
        Assert.All(y, v => Assert.True(float.IsFinite(v) && Math.Abs(v) < 2f));
        AssertNoClick(y, 4800, y.Length - 100, "swap / loop / position moves");
    }

    [Fact]
    public void ClickAudit_FluxScenariosAndStructureSwitchesStayBelowTheLimit()
    {
        ClickAudit.Banks();
        var all = ClickAudit.Scenarios().Where(s => s.Name.Contains("Flux")).ToList();
        Assert.True(all.Count >= 48, $"{all.Count} flux scenarios");
        Assert.Contains(all, s => s.Name == "Structure Pad1->Flux");
        Assert.Contains(all, s => s.Name == "Structure Flux->Atmos2");
        var res = new (AuditScenario, ClickResult)[all.Count];
        Parallel.For(0, all.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => res[i] = (all[i], ClickAudit.Run(all[i], reverb: false)));
        var bad = res.Where(x => x.Item2.WorstDb > x.Item1.LimitDb).Select(x => $"{x.Item1.Name}: near {x.Item2.BlockDb:F1} dB, 80 ms {x.Item2.SettleDb:F1} dB (limit {x.Item1.LimitDb:F0})").ToList();
        Assert.True(bad.Count == 0, "clicks:\n" + string.Join("\n", bad));
    }

    [Fact]
    public void Engine_UnisonMonoAndChordModes_Render()
    {
        var src = Build(Tone(261.6255653, 2.0, [1, 0.4]), 60f);
        foreach (var (mode, chord) in new[] { (VoiceMode.Unison, 0), (VoiceMode.Mono, 0), (VoiceMode.Legato, 0), (VoiceMode.Poly, 2), (VoiceMode.Arp, 0) })
        {
            var e = Engine(new Provider(src), p => { p.Set(0, ParamId.VoiceMode, (float)mode); p.Set(0, ParamId.ChordStyle, chord); p.Set(0, ParamId.Balance, 63.5f); });
            e.NoteOn(0, 60, 100); e.NoteOn(0, 64, 100);
            var y = RenderMono(e, Fs);
            Assert.All(y, v => Assert.True(float.IsFinite(v)));
            Assert.True(y.Max() > 0.01f, mode.ToString());
        }
    }

    [Fact]
    public void Engine_FluxRender_AllocatesNothing_WithModUnisonAndSourceSwaps()
    {
        var a = Build(Tone(261.6255653, 2.0, [1, 0.4]), 60f, "A");
        var b = Build(Tone(196.0, 2.0, [1, 0.6, 0.3]), 55f, "B");
        var prov = new Provider(a);
        var e = Engine(prov, p =>
        {
            p.Set(0, ParamId.VoiceMode, (float)VoiceMode.Unison); p.Set(0, ParamId.Balance, 63.5f);
            p.Set(0, ParamId.ModDepth, 80); p.Set(0, ParamId.ModShape, (float)LfoShape.RampDown); p.Set(0, ParamId.ModRate, 90);
            p.Set(0, ParamId.Lfo1Assign, (float)LfoAssign.Harmonic); p.Set(0, ParamId.Lfo1Depth, 60); p.Set(0, ParamId.Lfo1Rate, 80);
            p.Set(0, ParamId.FilterType, 1);
        });
        foreach (int n in new[] { 48, 55, 60, 64 }) e.NoteOn(0, n, 100);
        var buf = new float[512 * 2];
        for (int i = 0; i < 200; i++) e.Render(buf, 512);             // warm up
        using var stop = new CancellationTokenSource();
        var swapper = new Thread(() => { bool f = false; while (!stop.IsCancellationRequested) { prov.Source = (f = !f) ? a : b; Thread.Yield(); } });
        swapper.Start();
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 400; i++)
        {
            if (i % 40 == 0) { e.SetParam(0, ParamId.FluxLoop, i / 40 % 3); e.SetParam(0, ParamId.FluxSubOct, (i / 40 % 5) - 2); e.SetParam(0, ParamId.FluxOnset, i / 80 % 2); e.NoteOn(0, 50 + i % 20, 90); }
            e.Render(buf, 512);
        }
        long after = GC.GetAllocatedBytesForCurrentThread();
        stop.Cancel(); swapper.Join();
        Assert.Equal(0, after - before);
        Assert.All(buf, v => Assert.True(float.IsFinite(v)));
    }

    // ------------------------------------------------------------------ loop lengths and natural attack (fluxy-distinct)

    private static float[] RenderOsc2(FluxSource src, double step, int frames, Func<int, float> scan, Func<int, int> table, bool onset, int chunk = 32)
    {
        var o = new FluxOscillator();
        o.SetSampleRate(Fs);
        o.SetSource(src);
        o.SetOnset(onset);
        var y = new float[frames];
        for (int done = 0; done < frames; done += chunk)
        {
            int t = table(done);
            o.SetLoop(t, (float)(FluxSource.LoopFadeSeconds[t] * Sr));
            o.BeginChunk(step, chunk);
            for (int i = done; i < Math.Min(frames, done + chunk); i++) y[i] = o.Next(scan(i));
        }
        return y;
    }

    /// <summary>A pitched source whose first 0.25 s (bright burst) differs from everything after it (a mellow sustain).</summary>
    private static FluxSource BurstThenSustain()
    {
        var x = Tone(220, 0.25, [1, 0.9, 0.8, 0.7], u => 1.0).Concat(Tone(220, 3.0, [1, 0.12], u => 0.6)).ToArray();
        return Build(x, 57f, "BURST");
    }

    [Fact]
    public void Analyzer_BuildsThreeLoopTables_ShortMedLong_PitchedWithinHalfAPeriodOfWholePeriods()
    {
        var src = Build(Tone(110, 4.0, [1, 0.5, 0.25], u => 0.5 + 0.5 * Math.Sin(2 * Math.PI * u * 1.5 + 1)));
        Assert.True(src.Pitched);
        double period = src.PeriodFrames;
        for (int i = 0; i < 256; i++)
        {
            double l0 = src.SliceLoopsFor(0)[i], l1 = src.SliceLoopsFor(1)[i], l2 = src.SliceLoopsFor(2)[i];
            Assert.True(l0 <= l1 + 1e-9 && l1 <= l2 + 1e-9, $"slice {i}: {l0} {l1} {l2}");
            for (int t = 0; t < 3; t++)
            {
                double fade = FluxSource.MaxFadeSeconds * Sr;
                Assert.True(src.SliceStarts[i] + src.SliceLoopsFor(t)[i] + fade <= src.SliceStarts[256], $"slice {i} table {t} window leaves the region");
                Assert.True(float.IsFinite(src.SliceGainsFor(t)[i]) && src.SliceGainsFor(t)[i] > 0);
            }
        }
        // slices well inside the region get the full target lengths (nearest whole periods, trimmed by at most half a period)
        for (int i = 0; i < 100; i += 10)
        {
            Assert.InRange(src.SliceLoopsFor(1)[i], 0.150 * Sr - 1.5 * period, 0.150 * Sr + 1.5 * period);
            Assert.InRange(src.SliceLoopsFor(2)[i], 0.420 * Sr - 1.5 * period, 0.420 * Sr + 1.5 * period);
            Assert.True(src.SliceLoopsFor(0)[i] / period >= 4 - 1e-6 && src.SliceLoopsFor(0)[i] < src.SliceLoopsFor(1)[i]);
        }
    }

    [Fact]
    public void Analyzer_UnpitchedLoopTables_AreCorrelationChosenAndMedLongAreLonger_ShortSourcesShrinkTheLongLoops()
    {
        var rnd = new Random(11);
        var x = new float[Sr * 4];
        for (int i = 0; i < x.Length; i++) x[i] = (float)(rnd.NextDouble() * 2 - 1) * 0.3f;
        var src = Build(x);
        Assert.False(src.Pitched);
        for (int i = 0; i < 100; i += 10)
        {
            Assert.InRange(src.SliceLoopsFor(1)[i], 0.150 * Sr - 330, 0.150 * Sr + 330);
            Assert.InRange(src.SliceLoopsFor(2)[i], 0.420 * Sr - 330, 0.420 * Sr + 330);
        }
        // a 0.9 s source: the long loops of the last slices shrink to what is left, the analysis does not fail and every window fits
        var shortSrc = Build(Tone(220, 0.9, [1, 0.4]));
        Assert.True(shortSrc.SliceLoopsFor(2)[255] < shortSrc.SliceLoopsFor(2)[0]);
        for (int i = 0; i < 256; i++)
            Assert.True(shortSrc.SliceStarts[i] + shortSrc.SliceLoopsFor(2)[i] + FluxSource.MaxFadeSeconds * Sr <= shortSrc.SliceStarts[256] + 1e-6, $"slice {i}");
    }

    [Fact]
    public void Onset_PlaysTheSourceStartAtNotePitch_ThenHandsOverToTheScannedLoop_AndOffChangesNothing()
    {
        var src = BurstThenSustain();
        var d = src.Data(0);
        double g0 = src.SliceGains[0];
        const double step = 0.667;
        var o = new FluxOscillator(); o.SetSampleRate(Fs); o.SetSource(src); o.SetOnset(true);
        o.SetLoop(0, (float)(FluxSource.LoopFadeSeconds[0] * Sr));
        int hold = (int)(src.Onset.Hold / step) - 8;
        var y = new float[hold];
        for (int done = 0; done < hold; done += 32)
        {
            o.BeginChunk(step, 32);
            for (int i = done; i < Math.Min(hold, done + 32); i++) y[i] = o.Next(200f);     // the scan is far away from the start
        }
        for (int i = 0; i < hold; i++)
        {
            double pos = FluxSource.DataOffset + i * step; int k = (int)pos;
            float expect = Hermite4.Interpolate(d[k - 1], d[k], d[k + 1], d[k + 2], (float)(pos - k)) * (float)g0;
            Assert.True(Math.Abs(y[i] - expect) < 2e-5f, $"sample {i}: {y[i]} vs the source start {expect}");
        }
        Assert.True(o.OnsetActive);
        // after the onset (0.2 s of source time) the oscillator is a plain scanned loop again, at the same level as without onset
        var on = RenderOsc2(src, step, Fs, _ => 200f, _ => 1, true);
        var off = RenderOsc2(src, step, Fs, _ => 200f, _ => 1, false);
        double rOn = Rms(on.AsSpan(Fs / 2)), rOff = Rms(off.AsSpan(Fs / 2));
        Assert.InRange(20 * Math.Log10(rOn / rOff), -1.5, 1.5);
        // the onset ends: the oscillator reports it
        var o2 = new FluxOscillator(); o2.SetSampleRate(Fs); o2.SetSource(src); o2.SetOnset(true);
        o2.SetLoop(1, (float)(FluxSource.LoopFadeSeconds[1] * Sr));
        for (int done = 0; done < Fs / 2; done += 32) { o2.BeginChunk(step, 32); for (int i = 0; i < 32; i++) o2.Next(200f); }
        Assert.False(o2.OnsetActive);
        // the mellow sustain has far fewer upper partials than the burst: the first 70 ms must be much brighter than the same render without onset
        double hfOn = HighShare(on, 0, 2000), hfOff = HighShare(off, 0, 2000);
        Assert.True(hfOn > 3 * hfOff, $"onset brightness {hfOn:F3} vs {hfOff:F3}");
    }

    private static double Rms(ReadOnlySpan<float> x) { double a = 0; foreach (float v in x) a += (double)v * v; return Math.Sqrt(a / Math.Max(1, x.Length)); }

    /// <summary>Share of the energy of x[from, to) that sits above the second harmonic of 220 Hz (first difference as a crude high-pass).</summary>
    private static double HighShare(float[] x, int from, int to)
    {
        double e = 0, d = 0;
        for (int i = from + 1; i < to; i++) { e += (double)x[i] * x[i]; double q = x[i] - x[i - 1]; d += q * q; }
        return d / Math.Max(e, 1e-12);
    }

    [Fact]
    public void Onset_NotesStartClickFree_WhateverTheScanPositionAndPitchStep()
    {
        var pitched = BurstThenSustain();
        var rnd = new Random(5);
        var noise = new float[Sr * 3];
        for (int i = 0; i < noise.Length; i++) noise[i] = (float)(rnd.NextDouble() * 2 - 1) * 0.3f * (i < 6400 ? 2.5f : 1f);
        var unpitched = Build(noise);
        foreach (var src in new[] { pitched, unpitched })
        foreach (float scan in new[] { 0f, 60f, 130f, 230f })
        foreach (double step in new[] { 0.5, 0.667, 1.0, 2.0 })
        foreach (int table in new[] { 0, 1, 2 })
        {
            var y = RenderOsc2(src, step, Fs * 2, _ => scan, _ => table, true);
            AssertNoClick(y, 200, y.Length - 100, $"onset pitched={src.Pitched} scan={scan} step={step} loop={table}");
        }
    }

    [Fact]
    public void Loop_SettingChanges_AreClickFree_PitchedAndUnpitched_StaticAndScanning()
    {
        var pitched = Build(Tone(220, 3.0, [1, 0.5, 0.3, 0.2], u => 0.5 + 0.5 * Math.Sin(2 * Math.PI * u * 4)), 57f);
        var rnd = new Random(9);
        var noise = new float[Sr * 3];
        for (int i = 0; i < noise.Length; i++) noise[i] = (float)(rnd.NextDouble() * 2 - 1) * 0.3f;
        var unpitched = Build(noise);
        int[] seq = [0, 2, 1, 0, 1, 2, 0, 2];
        foreach (var src in new[] { pitched, unpitched })
        foreach (double step in new[] { 0.667, 1.0 })
        foreach (bool sweep in new[] { false, true })
        {
            int seg = Fs / 4;
            var y = RenderOsc2(src, step, seg * seq.Length, i => sweep ? 255f * i / (seg * seq.Length) : 100f, i => seq[Math.Min(seq.Length - 1, i / seg)], false);
            AssertNoClick(y, 4800, y.Length - 100, $"LOOP changes pitched={src.Pitched} step={step} sweep={sweep}");
        }
    }

    [Fact]
    public void Engine_OnsetParameter_IsAppendedDefaultsToOn_AndShapesTheFirstFewHundredMilliseconds()
    {
        Assert.Equal((int)ParamId.FluxSubOct + 1, (int)ParamId.FluxOnset);
        Assert.Equal((0f, 1f, 1f), (ParamTable.Get(ParamId.FluxOnset).Min, ParamTable.Get(ParamId.FluxOnset).Max, ParamTable.Get(ParamId.FluxOnset).Default));
        Assert.True(LockRules.IsLockable(ParamId.FluxOnset));
        var src = BurstThenSustain();
        float[] Run(int onset)
        {
            var e = Engine(new Provider(src), p => { p.Set(0, ParamId.FluxOnset, onset); p.Set(0, ParamId.Harmonic, 100); });
            e.NoteOn(0, 57, 100);
            return RenderMono(e, Fs / 2);
        }
        var on = Run(1); var off = Run(0);
        Assert.True(HighShare(on, 0, 1500) > 3 * HighShare(off, 0, 1500), "the natural attack must carry the burst's upper partials");
        Assert.InRange(20 * Math.Log10(Rms(on.AsSpan(Fs / 4)) / Rms(off.AsSpan(Fs / 4))), -2.0, 2.0);     // same sustain level afterwards
        AssertNoClick(on, 100, on.Length - 100, "engine onset");
    }

    // ------------------------------------------------------------------ structure, budget, compatibility

    [Fact]
    public void Structure_EnumIsAppendedAndTheClampConstantFollowsIt()
    {
        Assert.Equal(5, (int)Structure.Atmos2);
        Assert.Equal(6, (int)Structure.Flux);
        Assert.Equal((int)Enum.GetValues<Structure>().Max(), StructureInfo.MaxIndex);
        Assert.Equal(StructureInfo.MaxIndex, (int)ParamTable.Get(ParamId.Structure).Max);
        Assert.Equal(2, StructureInfo.OscillatorCount(Structure.Flux));
        Assert.Equal(3, StructureInfo.OscillatorCost(Structure.Flux));
        Assert.False(StructureInfo.IsDrone(Structure.Flux));
        // appended parameters, after GrainSend
        Assert.Equal((int)ParamId.GrainSend + 1, (int)ParamId.FluxSource);
        Assert.Equal((int)ParamId.GrainSend + 3, (int)ParamId.FluxSubOct);
        Assert.Equal((1f, 20f, 1f), (ParamTable.Get(ParamId.FluxSource).Min, ParamTable.Get(ParamId.FluxSource).Max, ParamTable.Get(ParamId.FluxSource).Default));
        Assert.Equal((0f, 2f, 1f), (ParamTable.Get(ParamId.FluxLoop).Min, ParamTable.Get(ParamId.FluxLoop).Max, ParamTable.Get(ParamId.FluxLoop).Default));
        Assert.Equal((-2f, 2f, 0f), (ParamTable.Get(ParamId.FluxSubOct).Min, ParamTable.Get(ParamId.FluxSubOct).Max, ParamTable.Get(ParamId.FluxSubOct).Default));
        Assert.False(LockRules.IsLockable(ParamId.FluxSource));
        Assert.True(LockRules.IsLockable(ParamId.FluxLoop));
    }

    [Fact]
    public void Budget_FluxCostsThreePerVoice_AndUnisonFourTimesThat()
    {
        var src = Build(Tone(261.6255653, 1.0), 60f);
        AudioEngine Make(bool unison)
        {
            var p = new ParameterStore();
            for (int l = 0; l < 3; l++) { p.Set(l, ParamId.Wave, 1); p.Set(l, ParamId.Attack, 0); p.Set(l, ParamId.Release, 120); p.Set(l, ParamId.Structure, (float)Structure.Flux); }
            if (unison) p.Set(0, ParamId.VoiceMode, (float)VoiceMode.Unison);
            p.Set(GlobalParamId.ClassicBudget, 1);
            return new AudioEngine(Fs, p, SharedBank, flux: new Provider(src));
        }
        var e = Make(false);
        e.NoteOn(0, 60, 100); e.NoteOn(0, 64, 100);
        RenderMono(e, 256);
        Assert.Equal(6, e.OscillatorsUsed);
        // 34 / 3 = 11 voices fit; the 12th steals
        var f = Make(false);
        for (int n = 40; n < 55; n++) f.NoteOn(0, n, 100);
        RenderMono(f, 512);
        Assert.True(f.OscillatorsUsed <= 34, $"{f.OscillatorsUsed}");
        Assert.Equal(33, f.OscillatorsUsed);
        var u = Make(true);
        u.NoteOn(0, 60, 100);
        RenderMono(u, 256);
        Assert.Equal(12, u.OscillatorsUsed);
    }

    [Fact]
    public void Compatibility_OldProjectsAndPalettesLoadWithFluxDefaults_AndRoundTrip()
    {
        var pal = new PatternPalette("FLUXY");
        pal.SetLayer(0, ParamId.Structure, (float)Structure.Flux);
        pal.SetLayer(0, ParamId.FluxSource, 7); pal.SetLayer(0, ParamId.FluxLoop, 2); pal.SetLayer(0, ParamId.FluxSubOct, -1);
        var q = PatternJson.TryParse(PatternJson.Serialize(pal))!;
        Assert.Equal((6f, 7f, 2f, -1f), (q.GetLayer(0, ParamId.Structure), q.GetLayer(0, ParamId.FluxSource), q.GetLayer(0, ParamId.FluxLoop), q.GetLayer(0, ParamId.FluxSubOct)));

        var proj = Project.CreateNew("Fluxy");
        Assert.True(proj.SetPalette(0, 0, pal));
        string json = ProjectFile.Serialize(proj);
        var r = ProjectFile.Parse(json);
        Assert.True(r.Ok, r.Error);
        Assert.Equal(7f, r.Project!.GetPalette(0, 0).GetLayer(0, ParamId.FluxSource));

        // an "old" file: no FLUX keys, structure within the old range
        var root = JsonNode.Parse(json)!;
        foreach (var palette in root["palettes"]!.AsArray())
            foreach (var layer in palette!["layers"]!.AsArray()!)
            {
                foreach (var key in new[] { "FluxSource", "FluxLoop", "FluxSubOct", "FluxOnset" }) layer!.AsObject().Remove(key);
                layer!.AsObject()["Structure"] = 5;
            }
        var old = ProjectFile.Parse(root.ToJsonString());
        Assert.True(old.Ok, old.Error);
        Assert.Empty(old.Warnings);
        var o = old.Project!.GetPalette(0, 0);
        for (int l = 0; l < 4; l++)
            Assert.Equal((1f, 1f, 0f, 1f), (o.GetLayer(l, ParamId.FluxSource), o.GetLayer(l, ParamId.FluxLoop), o.GetLayer(l, ParamId.FluxSubOct), o.GetLayer(l, ParamId.FluxOnset)));
        Assert.Equal(5f, o.GetLayer(0, ParamId.Structure));
    }

    [Fact]
    public void BuiltInProvider_SuppliesTheToneForEveryIndex_AndTheDefaultEngineUsesIt()
    {
        var tone = BuiltInFluxProvider.Instance.Tone;
        Assert.Same(tone, BuiltInFluxProvider.Instance.Get(1));
        Assert.Same(tone, BuiltInFluxProvider.Instance.Get(20));
        Assert.True(tone.Pitched);
        Assert.InRange(CentsOf(440 * Math.Pow(2, (tone.RootMidi - 69) / 12.0), 60), -1, 1);
        var p = new ParameterStore();
        p.Set(0, ParamId.Structure, (float)Structure.Flux); p.Set(0, ParamId.Wave, 1); p.Set(0, ParamId.Attack, 0); p.Set(0, ParamId.Balance, 0);
        var e = new AudioEngine(Fs, p, SharedBank);                   // no provider argument: the built-in stand-in
        e.NoteOn(0, 60, 100);
        Assert.True(RenderMono(e, Fs / 2).Max() > 0.02f);
    }

    // ------------------------------------------------------------------ benchmark

    [Fact]
    public void Benchmark_FluxVoiceCostVersusWavetable()
    {
        var src = BuiltInFluxProvider.Instance.Tone;
        var table = SharedBank.Get(1)!;

        // ---- oscillator only: ns per sample
        const int N = 5_000_000;
        var o = new FluxOscillator(); o.SetSampleRate(Fs); o.SetSource(src); o.SetLoopFade(640);
        var w = new WavetableOscillator(); w.SetWave(table); w.SetFrequency(261.6, Fs); w.SetPosition(40);
        float sink = 0;
        for (int rep = 0; rep < 2; rep++)
        {
            for (int i = 0; i < N / 10; i++) { if ((i & 31) == 0) o.BeginChunk(0.667, 32); sink += o.Next(100.3f + (i & 1023) * 0.01f); sink += w.Next(); }
        }
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < N; i++) { if ((i & 31) == 0) o.BeginChunk(0.667, 32); sink += o.Next(100.3f + (i & 1023) * 0.01f); }
        double fluxNs = sw.Elapsed.TotalMilliseconds * 1e6 / N;
        sw.Restart();
        for (int i = 0; i < N; i++) { w.SetPosition(40 + (i & 1023) * 0.01f); sink += w.Next(); }
        double wtNs = sw.Elapsed.TotalMilliseconds * 1e6 / N;

        // ---- whole voices through the engine: 512 frames at 48 kHz, 8 voices, filter + envelope included
        double Voice(Structure s)
        {
            var p = new ParameterStore();
            p.Set(0, ParamId.Structure, (float)s); p.Set(0, ParamId.Wave, 1); p.Set(0, ParamId.Attack, 0); p.Set(0, ParamId.Release, 100);
            p.Set(0, ParamId.Balance, s == Structure.Flux ? 40 : 63.5f);
            p.Set(0, ParamId.Harmonic, 60); p.Set(0, ParamId.ModDepth, 0);
            var e = new AudioEngine(Fs, p, SharedBank);
            foreach (int n in new[] { 36, 43, 48, 52, 55, 60, 64, 67 }) e.NoteOn(0, n, 100);
            var buf = new float[512 * 2];
            for (int i = 0; i < 200; i++) e.Render(buf, 512);
            var t = Stopwatch.StartNew();
            const int blocks = 600;
            for (int i = 0; i < blocks; i++) e.Render(buf, 512);
            return t.Elapsed.TotalMilliseconds * 1e6 / (blocks * 512.0 * 8.0);       // ns per voice-sample
        }
        // ---- analysis time (worker thread work): 3 s and 8 s sources
        double Analyse(double seconds)
        {
            var x = Tone(196.0, seconds, [1, 0.6, 0.3, 0.2], u => 0.6 + 0.4 * Math.Sin(2 * Math.PI * u * 2));
            Build(x);                                                     // warm
            var t = Stopwatch.StartNew();
            for (int i = 0; i < 3; i++) Build(x);
            return t.Elapsed.TotalMilliseconds / 3;
        }
        double an3 = Analyse(3), an8 = Analyse(8);
        double a1 = Voice(Structure.Atmos1), pad = Voice(Structure.Pad1), fx = Voice(Structure.Flux);
        _out.WriteLine($"analysis (pitched, YIN + slicing + gains + mips): 3 s source {an3:F0} ms, 8 s source {an8:F0} ms");
        _out.WriteLine($"oscillator: FLUX {fluxNs:F1} ns/sample, wavetable {wtNs:F1} ns/sample, ratio {fluxNs / wtNs:F2}");
        _out.WriteLine($"voice (512 frames @ 48 kHz, 8 voices): ATMOS1 (1 wavetable osc) {a1:F1} ns/sample, PAD1 (3 osc) {pad:F1}, FLUX {fx:F1}; FLUX/ATMOS1 {fx / a1:F2}, FLUX/PAD1 {fx / pad:F2}");
        _out.WriteLine($"64 FLUX voices x 512 frames ~ {fx * 64 * 512 / 1e6:F2} ms per block (budget 10.67 ms)");
        Console.WriteLine($"[flux-benchmark] analysis 3 s {an3:F0} ms 8 s {an8:F0} ms | oscillator FLUX {fluxNs:F1} wavetable {wtNs:F1} ns/sample | voice ATMOS1 {a1:F1} PAD1 {pad:F1} FLUX {fx:F1} ns/sample | 64 voices {fx * 64 * 512 / 1e6:F2} ms/block {sink}");
        Assert.True(fx <= 3.0 * pad, $"a FLUX voice ({fx:F0} ns) must cost at most 3x a PAD1 voice ({pad:F0} ns)");
        Assert.True(fx * 64 * 512 / 1e6 < 3.0, "64 voices must render a 512-frame block in well under the 10.7 ms budget (design target 1.5 ms; the bound is loose for loaded CI machines)");
    }
}
