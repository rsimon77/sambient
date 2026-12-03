using System.Diagnostics;
using Sambient.Dsp.Effects;
using Sambient.Dsp.Wavetables;
using Sambient.Engine;
using Sambient.Seq;
using Xunit.Abstractions;

namespace Sambient.Tests;

/// <summary>The GRAIN send effect: capture length, bounds, freeze, pitch accuracy, allocation, patch switching, CPU, engine routing, project storage.</summary>
public class GrainFxTests
{
    private const int Fs = 48000;
    private readonly ITestOutputHelper _out;
    public GrainFxTests(ITestOutputHelper output) => _out = output;

    private static float[] Sine(int n, double hz, float amp = 0.3f)
    {
        var x = new float[n];
        for (int i = 0; i < n; i++) x[i] = amp * (float)Math.Sin(2 * Math.PI * hz * i / Fs);
        return x;
    }

    private static float[] Noise(int n, float amp, int seed)
    {
        var rng = new Random(seed);
        var x = new float[n];
        for (int i = 0; i < n; i++) x[i] = (float)(rng.NextDouble() * 2 - 1) * amp;
        return x;
    }

    /// <summary>Runs the effect over the input in blocks (L = R input) and returns the wet left channel.</summary>
    private static float[] Run(GrainFx fx, float[] input, int block = 256)
    {
        var o = new float[input.Length];
        var r = new float[block];
        for (int s = 0; s < input.Length; s += block)
        {
            int m = Math.Min(block, input.Length - s);
            fx.Process(input.AsSpan(s, m), input.AsSpan(s, m), o.AsSpan(s, m), r.AsSpan(0, m));
        }
        return o;
    }

    private static double Rms(float[] x, int from, int count)
    {
        double s = 0;
        for (int i = from; i < from + count; i++) s += (double)x[i] * x[i];
        return Math.Sqrt(s / count);
    }

    // ------------------------------------------------------------------ sync length

    [Theory]
    [InlineData(40f, 0, 0.125 * 4 * 60 / 40)]
    [InlineData(60f, 1, 0.25 * 4)]
    [InlineData(90f, 2, 0.5 * 4 * 60 / 90)]
    [InlineData(120f, 3, 4 * 60 / 120.0)]
    [InlineData(250f, 3, 4 * 60 / 250.0)]
    [InlineData(40f, 3, 6.0)]
    public void CaptureLength_FollowsTempoAndSync(float bpm, int sync, double seconds)
    {
        Assert.Equal((int)Math.Round(seconds * Fs), GrainFx.CaptureSamples(bpm, sync, Fs));
        var fx = new GrainFx(Fs);
        fx.SetTempo(bpm); fx.SetSync(sync);
        Assert.Equal((int)Math.Round(seconds * Fs), fx.CaptureLength);
    }

    [Fact]
    public void CaptureLength_IsClampedToTheSupportedTempoRange_AndFitsTheBufferAtEveryRate()
    {
        foreach (int fs in new[] { 44100, 48000, 96000 })
        {
            var fx = new GrainFx(fs);
            fx.SetTempo(1f); fx.SetSync(3);                 // slower than supported -> 40 BPM, the longest buffer
            Assert.Equal(GrainFx.CaptureSamples(40f, 3, fs), fx.CaptureLength);
            fx.SetTempo(9999f); fx.SetSync(0);
            Assert.Equal(GrainFx.CaptureSamples(250f, 0, fs), fx.CaptureLength);
            var buf = Noise(4096, 0.5f, 3);
            Run(fx, buf);                                    // no out-of-range access after the changes
        }
    }

    // ------------------------------------------------------------------ bounds

    [Fact]
    public void AllPatches_AtMacroExtremes_StayFiniteAndBounded_EvenWithNaNInput()
    {
        var input = Noise(Fs * 3, 1.0f, 11);
        input[1000] = float.NaN; input[2000] = float.PositiveInfinity; input[3000] = float.NegativeInfinity;
        for (int p = 0; p < GrainPatches.Count; p++)
            foreach (var (a, b) in new[] { (0f, 0f), (127f, 127f), (0f, 127f), (127f, 0f) })
                foreach (int sync in new[] { 0, 3 })
                {
                    var fx = new GrainFx(Fs);
                    fx.SetSync(sync); fx.SetMix(127f);
                    fx.SetParams(GrainPatches.Get(p).Resolve(a, b));
                    var o = Run(fx, input);
                    foreach (float v in o) Assert.True(float.IsFinite(v) && Math.Abs(v) <= 2.3f, $"patch {p} A{a} B{b} sync {sync}: {v}");
                }
    }

    [Fact]
    public void RawExtremeParameters_AreBounded_WithFeedbackAndAllGrains()
    {
        var input = Noise(Fs * 4, 1.0f, 12);
        foreach (var mode in Enum.GetValues<GrainPitchMode>())
            foreach (var shape in Enum.GetValues<GrainWindow>())
            {
                var fx = new GrainFx(Fs);
                fx.SetMix(127f);
                fx.SetParams(new GrainParams(500f, 40f, 1f, 0.25f, 1f, 1f, 12f, 1f, mode, shape, 0.9f).Clamped());
                var o = Run(fx, input);
                Assert.True(fx.ActiveGrains <= GrainFx.MaxGrains);
                foreach (float v in o) Assert.True(float.IsFinite(v) && Math.Abs(v) <= 2.3f);
                fx.SetParams(new GrainParams(10f, 40f, 0f, 2f, 0f, 0f, -12f, 1f, mode, shape, 0.9f).Clamped());
                o = Run(fx, input);
                foreach (float v in o) Assert.True(float.IsFinite(v) && Math.Abs(v) <= 2.3f);
            }
    }

    [Fact]
    public void Clamped_FixesNaNAndRanges()
    {
        var p = new GrainParams(float.NaN, 1000f, -3f, 100f, 5f, 9f, 99f, -1f, (GrainPitchMode)77, (GrainWindow)99, 5f).Clamped();
        Assert.Equal(120f, p.SizeMs); Assert.Equal(40f, p.Overlap); Assert.Equal(0f, p.Position); Assert.Equal(2f, p.Warp);
        Assert.Equal(1f, p.Reverse); Assert.Equal(1f, p.Spread); Assert.Equal(12f, p.PitchSemis); Assert.Equal(0f, p.PitchRand);
        Assert.Equal(GrainPitchMode.Fixed, p.PitchMode); Assert.Equal(GrainWindow.Hann, p.Shape); Assert.Equal(0.9f, p.Feedback);
    }

    [Fact]
    public void Silence_InSilence_Out_AndNoGrowthFromTheDenormalDither()
    {
        var fx = new GrainFx(Fs);
        fx.SetParams(GrainPatches.Get(12).Resolve(63.5f, 63.5f));
        var o = Run(fx, new float[Fs * 2]);
        Assert.True(Rms(o, 0, o.Length) < 1e-6);
    }

    // ------------------------------------------------------------------ freeze

    [Fact]
    public void Freeze_HoldsTheBufferContent_WhileWithoutFreezeTheTailDies()
    {
        var tone = Sine(Fs, 330, 0.4f);
        var p = new GrainParams(150f, 6f, 1f, 1f, 0f, 0.5f, 0f, 0f, GrainPitchMode.Fixed, GrainWindow.Hann, 0f);
        float[] Scenario(bool freeze)
        {
            var fx = new GrainFx(Fs);
            fx.SetTempo(120f); fx.SetSync(2);               // 1 s of capture
            fx.SetParams(p);
            Run(fx, tone);
            fx.SetFreeze(freeze);
            return Run(fx, new float[Fs * 5]);
        }
        var held = Scenario(true);
        var free = Scenario(false);
        double heldLate = Rms(held, Fs * 3, Fs * 2), freeLate = Rms(free, Fs * 3, Fs * 2);
        _out.WriteLine($"late RMS frozen {heldLate:E2}, unfrozen {freeLate:E2}");
        Assert.True(heldLate > 0.05, "frozen content keeps sounding");
        Assert.True(freeLate < 1e-3, "without freeze the cloud dies once the capture is flushed with silence");
    }

    [Fact]
    public void PatchFreeze_BehavesLikeTheFreezeSwitch()
    {
        var fx = new GrainFx(Fs);
        fx.SetParams(GrainParams.Default with { Freeze = true });
        Assert.True(fx.Frozen);
        fx.SetParams(GrainParams.Default);
        Assert.False(fx.Frozen);
        fx.SetFreeze(true);
        Assert.True(fx.Frozen);
    }

    // ------------------------------------------------------------------ pitch

    /// <summary>Dominant frequency: the maximum of a Goertzel-style scan (0.25 Hz steps) within +-8 % of the expected frequency.</summary>
    private static double PeakHz(float[] x, int from, int to, double expected)
    {
        double best = 0, bestHz = 0;
        for (double hz = expected * 0.92; hz <= expected * 1.08; hz += 0.25)
        {
            double w = 2 * Math.PI * hz / Fs, re = 0, im = 0;
            for (int i = from; i < to; i++) { double win = 0.5 - 0.5 * Math.Cos(2 * Math.PI * (i - from) / (to - from)); re += x[i] * win * Math.Cos(w * i); im += x[i] * win * Math.Sin(w * i); }
            double m = re * re + im * im;
            if (m > best) { best = m; bestHz = hz; }
        }
        return bestHz;
    }

    [Theory]
    [InlineData(12f, 2.0)]
    [InlineData(-12f, 0.5)]
    [InlineData(7f, 1.4983070768766815)]
    [InlineData(0f, 1.0)]
    [InlineData(-5f, 0.7492353)]
    public void Harmonize_ShiftsASineByTheRequestedInterval(float semis, double ratio)
    {
        const double f0 = 500;
        var fx = new GrainFx(Fs);
        fx.SetTempo(100f); fx.SetSync(2);
        fx.SetParams(new GrainParams(120f, 8f, 0.4f, 1f, 0f, 0f, semis, 0f, GrainPitchMode.Fixed, GrainWindow.Hann, 0f));
        var o = Run(fx, Sine(Fs * 4, f0, 0.5f));
        double hz = PeakHz(o, Fs, Fs * 4, f0 * ratio);
        _out.WriteLine($"{semis:+0;-0} st: {hz:F2} Hz, expected {f0 * ratio:F2}");
        Assert.InRange(hz / (f0 * ratio), 0.985, 1.015);
    }

    [Fact]
    public void TimeWarp_ChangesThePitchLikePlaybackSpeed()
    {
        const double f0 = 400;
        var fx = new GrainFx(Fs);
        fx.SetTempo(100f); fx.SetSync(2);
        fx.SetParams(new GrainParams(140f, 8f, 0.4f, 0.5f, 0f, 0f, 0f, 0f, GrainPitchMode.Fixed, GrainWindow.Tukey, 0f));
        var o = Run(fx, Sine(Fs * 4, f0, 0.5f));
        Assert.InRange(PeakHz(o, Fs, Fs * 4, f0 * 0.5) / (f0 * 0.5), 0.985, 1.015);
    }

    [Fact]
    public void RandomIntervals_OnlyProduceTheOffered_Frequencies()
    {
        // OCTAVES with probability 1 on a 400 Hz sine: every grain is 200 or 800 Hz, never 400
        const double f0 = 400;
        var fx = new GrainFx(Fs);
        fx.SetTempo(100f); fx.SetSync(2);
        fx.SetParams(new GrainParams(150f, 6f, 0.5f, 1f, 0f, 0f, 0f, 1f, GrainPitchMode.Octaves, GrainWindow.Hann, 0f));
        var o = Run(fx, Sine(Fs * 4, f0, 0.5f));
        var seg = o.AsSpan(Fs, Fs * 3).ToArray();
        double Mag(double hz)
        {
            double w = 2 * Math.PI * hz / Fs, re = 0, im = 0;
            for (int i = 0; i < seg.Length; i++) { re += seg[i] * Math.Cos(w * i); im += seg[i] * Math.Sin(w * i); }
            return Math.Sqrt(re * re + im * im) / seg.Length;
        }
        double m200 = Mag(200), m400 = Mag(400), m800 = Mag(800);
        _out.WriteLine($"200 Hz {m200:F4}, 400 Hz {m400:F4}, 800 Hz {m800:F4}");
        Assert.True(m200 > 8 * m400 && m800 > 8 * m400);
    }

    [Fact]
    public void ScalePitchMode_OffersInKeyIntervalsOnly()
    {
        // for a major scale every offered interval keeps >= 70 % of the scale inside the scale: no tritone, no minor 2nd / major 7th
        var fx = new GrainFx(Fs);
        fx.SetScale(0b101010110101);
        fx.SetTempo(100f); fx.SetSync(2);
        fx.SetParams(new GrainParams(150f, 6f, 0.5f, 1f, 0f, 0f, 0f, 1f, GrainPitchMode.Scale, GrainWindow.Hann, 0f));
        var o = Run(fx, Sine(Fs * 4, 300, 0.5f));
        const double r6 = 1.4142135623730951, r1 = 1.0594630943592953;            // tritone, minor 2nd above 300 Hz
        var seg = o.AsSpan(Fs, Fs * 3).ToArray();
        double Mag(double hz)
        {
            double w = 2 * Math.PI * hz / Fs, re = 0, im = 0;
            for (int i = 0; i < seg.Length; i++) { re += seg[i] * Math.Cos(w * i); im += seg[i] * Math.Sin(w * i); }
            return Math.Sqrt(re * re + im * im) / seg.Length;
        }
        double fifth = Mag(300 * 1.4983070768766815), octave = Mag(600), tritone = Mag(300 * r6), second = Mag(300 * r1);
        _out.WriteLine($"fifth {fifth:F4} octave {octave:F4} tritone {tritone:F4} minor2nd {second:F4}");
        Assert.True(fifth > 0.01 || octave > 0.01);
        Assert.True(tritone < 0.2 * Math.Max(fifth, octave) && second < 0.2 * Math.Max(fifth, octave));
    }

    // ------------------------------------------------------------------ determinism

    [Fact]
    public void SameSeed_GivesBitIdenticalOutput_DifferentSeedsDiffer()
    {
        var input = Noise(Fs, 0.4f, 5);
        float[] Go(uint seed)
        {
            var fx = new GrainFx(Fs, seed);
            fx.SetParams(GrainPatches.Get(0).Resolve(90f, 30f));
            return Run(fx, input);
        }
        Assert.Equal(Go(1234), Go(1234));
        Assert.NotEqual(Go(1234), Go(4321));
    }

    // ------------------------------------------------------------------ allocation

    [Fact]
    public void Process_AndAllSetters_NeverAllocate()
    {
        var fx = new GrainFx(Fs);
        var a = Noise(256, 0.3f, 1); var wl = new float[256]; var wr = new float[256];
        void Iterate(int i)
        {
            if (i % 5 == 0)
            {
                fx.SetParams(GrainPatches.Get(i % GrainPatches.Count).Resolve((i * 7) % 128, (i * 13) % 128));
                fx.SetFreeze(i % 11 < 3);
                fx.SetSync(i % 4); fx.SetTempo(60 + i % 120); fx.SetMix(i % 128); fx.SetScale(i & 0xFFF);
            }
            fx.Process(a, a, wl, wr);
        }
        for (int i = 0; i < 600; i++) Iterate(i);
        long best = long.MaxValue;
        for (int pass = 0; pass < 3; pass++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 600; i++) Iterate(i);
            best = Math.Min(best, GC.GetAllocatedBytesForCurrentThread() - before);
        }
        Assert.Equal(0, best);
    }

    [Fact]
    public async Task Engine_Render_WithGrain_NeverAllocates()
    {
        var p = new ParameterStore();
        var bank = new WavetableBank();
        await bank.EnsureBuiltAsync(1);
        var e = new AudioEngine(Fs, p, bank);
        for (int l = 0; l < 3; l++) { e.SetParam(l, ParamId.Wave, 1); e.SetParam(l, ParamId.GrainSend, 100); }
        e.SetGlobal(GlobalParamId.GrainToReverb, 90);
        var buf = new float[512 * 2];
        for (int l = 0; l < 3; l++) e.NoteOn(l, 48 + l * 7, 100);
        void Iteration(int i)
        {
            e.Parameters.Set(GlobalParamId.GrainType, i % 16);
            e.Parameters.Set(GlobalParamId.GrainA, (i * 17) % 128);
            e.Parameters.Set(GlobalParamId.GrainB, (i * 29) % 128);
            e.Parameters.Set(GlobalParamId.GrainFreeze, (i / 9) % 2);
            e.Parameters.Set(GlobalParamId.GrainSync, (i / 7) % 4);
            e.Parameters.Set(GlobalParamId.Bpm, 40 + i % 200);
            e.Parameters.Set(0, ParamId.GrainSend, (i * 5) % 128);
            e.Render(buf, 512);
        }
        for (int i = 0; i < 200; i++) Iteration(i);
        long best = long.MaxValue;
        for (int pass = 0; pass < 3; pass++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 200; i < 500; i++) Iteration(i);
            best = Math.Min(best, GC.GetAllocatedBytesForCurrentThread() - before);
        }
        Assert.Equal(0, best);
    }

    // ------------------------------------------------------------------ patch switching

    private static double MaxJump(float[] x, int from, int to)
    {
        double m = 0;
        for (int i = from + 1; i < to; i++) m = Math.Max(m, Math.Abs(x[i] - x[i - 1]));
        return m;
    }

    [Fact]
    public void SwitchingPatches_AddsNoClick_ComparedWithTheSteadyStateOfEveryPatchAndMacroPosition()
    {
        var input = Sine(Fs * 40, 220, 0.3f);
        float[] macro = { 0f, 63.5f, 127f };
        double steadyMax = 0; string worst = "";
        for (int p = 0; p < GrainPatches.Count; p++)
            foreach (float a in macro) foreach (float b in macro)
            {
                var fx = new GrainFx(Fs);
                fx.SetTempo(100f); fx.SetSync(2);
                fx.SetParams(GrainPatches.Get(p).Resolve(a, b));
                var o = Run(fx, input.AsSpan(0, Fs * 3).ToArray());
                double j = MaxJump(o, Fs, o.Length);
                if (j > steadyMax) { steadyMax = j; worst = $"patch {p} A{a} B{b}"; }
            }
        // switch to a random patch / macro position every 8 blocks (~43 ms) for 30 s
        var sw = new GrainFx(Fs);
        sw.SetTempo(100f); sw.SetSync(2);
        var rng = new Random(77);
        int n = Fs * 30, block = 256;
        var outAll = new float[n]; var r = new float[block];
        double switchMax = 0; int at = 0; int cur = 0; var patchAt = new int[n / block + 1]; var abAt = new (float, float)[n / block + 1];
        for (int s = 0; s < n; s += block)
        {
            if ((s / block) % 8 == 0)
            {
                cur = rng.Next(GrainPatches.Count);
                var ab = (macro[rng.Next(3)], macro[rng.Next(3)]);
                abAt[s / block] = ab;
                sw.SetParams(GrainPatches.Get(cur).Resolve(ab.Item1, ab.Item2));
            }
            patchAt[s / block] = cur;
            sw.Process(input.AsSpan(s, block), input.AsSpan(s, block), outAll.AsSpan(s, block), r);
        }
        for (int i = Fs + 1; i < n; i++) { double d = Math.Abs(outAll[i] - outAll[i - 1]); if (d > switchMax) { switchMax = d; at = i; } }
        _out.WriteLine("samples around: " + string.Join(" ", Enumerable.Range(at - 6, 12).Select(i => outAll[i].ToString("F3"))));
        { int blk = at / block; int sw0 = blk - blk % 8; _out.WriteLine($"max jump in block {blk} (switch block {sw0}, +{blk - sw0}), patch {patchAt[blk]} (prev {patchAt[Math.Max(0, sw0 - 1)]}) A/B {abAt[sw0]}"); }
        _out.WriteLine($"max sample-to-sample jump: steady states {steadyMax:F4} ({worst}), while switching {switchMax:F4} at {at / (double)Fs:F3} s (a 220 Hz sine at 0.3 has {0.3 * 2 * Math.PI * 220 / Fs:F4} per sample)");
        Assert.True(switchMax <= steadyMax * 1.25 + 1e-4, $"switching jump {switchMax} vs steady {steadyMax}");
    }

    [Fact]
    public async Task SwitchingPatchesInTheEngine_AddsNoClick()
    {
        var p = new ParameterStore();
        var bank = new WavetableBank();
        await bank.EnsureBuiltAsync(1);
        p.Set(GlobalParamId.ReverbType, 0f);
        var e = new AudioEngine(Fs, p, bank);
        e.SetParam(0, ParamId.Wave, 1); e.SetParam(0, ParamId.GrainSend, 100); e.SetParam(0, ParamId.FilterType, 0);
        e.SetParam(0, ParamId.Level, 40);
        e.NoteOn(0, 57, 100);
        e.SetGlobal(GlobalParamId.MasterVolume, 63.5f);
        var buf = new float[256 * 2];
        for (int i = 0; i < 400; i++) e.Render(buf, 256);              // reach a steady state
        double steady = 0, sw = 0; float prev = buf[(256 - 1) * 2];
        for (int t = 0; t < 16; t++)                                    // steady state of every patch (the louder ones are naturally rougher)
        {
            e.SetGlobal(GlobalParamId.GrainType, t);
            for (int i = 0; i < 300; i++) e.Render(buf, 256);
            prev = buf[(256 - 1) * 2];
            for (int i = 0; i < 300; i++) { e.Render(buf, 256); for (int k = 0; k < 256; k++) { steady = Math.Max(steady, Math.Abs(buf[k * 2] - prev)); prev = buf[k * 2]; } }
        }
        for (int i = 0; i < 1200; i++)
        {
            if (i % 6 == 0) { e.SetGlobal(GlobalParamId.GrainType, (i / 6) % 16); e.SetGlobal(GlobalParamId.GrainA, (i * 7) % 128); }
            e.Render(buf, 256);
            for (int k = 0; k < 256; k++) { sw = Math.Max(sw, Math.Abs(buf[k * 2] - prev)); prev = buf[k * 2]; }
        }
        _out.WriteLine($"engine: steady max jump {steady:F4}, switching {sw:F4}");
        Assert.True(sw <= steady * 1.6 + 1e-3);
    }

    // ------------------------------------------------------------------ patches

    [Fact]
    public void FactoryPatches_Are16_WithShortUniqueNames_AndCentreMacrosReproduceTheBase()
    {
        Assert.Equal(16, GrainPatches.Factory.Length);
        Assert.Equal(16, GrainPatches.Factory.Select(p => p.Name).Distinct().Count());
        foreach (var p in GrainPatches.Factory)
        {
            Assert.InRange(p.Name.Length, 1, 8);
            var c = p.Resolve(63.5f, 63.5f);
            Assert.Equal(p.Base.SizeMs, c.SizeMs, 2); Assert.Equal(p.Base.Overlap, c.Overlap, 2);
            Assert.Equal(p.Base.Warp, c.Warp, 3); Assert.Equal(p.Base.PitchSemis, c.PitchSemis, 3);
            // the macros actually move something at both ends
            Assert.NotEqual(p.Resolve(0, 63.5f), p.Resolve(127, 63.5f));
            Assert.NotEqual(p.Resolve(63.5f, 0), p.Resolve(63.5f, 127));
        }
    }

    [Fact]
    public void UserPatch_ReplacesTheFactoryPatchOfTheSameName_KeepingItsMacroLinks()
    {
        var f = GrainPatches.Get(0);
        var user = f.WithBase(f.Base with { SizeMs = 333f });
        Assert.False(user.IsFactory);
        Assert.Equal(f.Name, user.Name);
        Assert.Equal(f.A1, user.A1);
        var bank = new GrainPatchBank();
        bank.Set(0, user);
        Assert.Same(user, bank.Get(0));
        bank.ResetToFactory();
        Assert.Same(GrainPatches.Factory[0], bank.Get(0));
    }

    // ------------------------------------------------------------------ CPU

    [Fact]
    public void Cpu_32Grains_512Frames_Report()
    {
        var fx = new GrainFx(Fs);
        fx.SetTempo(60f); fx.SetSync(3);
        fx.SetParams(new GrainParams(500f, 40f, 1f, 1f, 0.3f, 1f, 0f, 0.5f, GrainPitchMode.Octaves, GrainWindow.Hann, 0.4f));
        var a = Noise(512, 0.3f, 1); var wl = new float[512]; var wr = new float[512];
        for (int i = 0; i < 400; i++) fx.Process(a, a, wl, wr);                    // fill the buffer, saturate the pool
        Assert.Equal(GrainFx.MaxGrains, fx.ActiveGrains);
        double best = double.MaxValue;
        for (int pass = 0; pass < 5; pass++)
        {
            var sw = Stopwatch.StartNew();
            for (int i = 0; i < 300; i++) fx.Process(a, a, wl, wr);
            best = Math.Min(best, sw.Elapsed.TotalMilliseconds / 300);
        }
        double period = 512.0 / Fs * 1000;
        _out.WriteLine($"GRAIN with 32 grains: {best * 1000:F1} us per 512-frame block = {best / period * 100:F2} % of the {period:F2} ms buffer period");
        Assert.True(best / period < 0.08, $"{best / period * 100:F2} % of the buffer period");
    }

    // ------------------------------------------------------------------ engine routing

    private static async Task<(AudioEngine, float[])> MakeEngine()
    {
        var p = new ParameterStore();
        var bank = new WavetableBank();
        await bank.EnsureBuiltAsync(1);
        for (int l = 0; l < 3; l++) { p.Set(l, ParamId.Wave, 1); p.Set(l, ParamId.Attack, 0); p.Set(l, ParamId.FilterType, 0); }
        p.Set(GlobalParamId.ReverbType, (float)ReverbType.Off);
        p.Set(GlobalParamId.FxType, (float)MasterFxType.Off);
        return (new AudioEngine(Fs, p, bank), new float[512 * 2]);
    }

    private static float Peak(ReadOnlySpan<float> a) { float p = 0; foreach (var s in a) p = Math.Max(p, Math.Abs(s)); return p; }

    [Fact]
    public async Task GrainSend_FeedsTheGrainBus_AndTheReturnReachesTheOutput_AndTheReverb()
    {
        var (e, buf) = await MakeEngine();
        e.NoteOn(0, 57, 100);
        e.SetGlobal(GlobalParamId.MasterVolume, 63.5f);
        for (int i = 0; i < 30; i++) e.Render(buf, 512);
        Assert.True(Peak(e.GrainSendBusL) < 1e-6f, "send 0: nothing reaches the bus");
        float dryOnly = Peak(buf);

        e.SetParam(0, ParamId.GrainSend, 127);
        e.SetGlobal(GlobalParamId.GrainToReverb, 0);
        for (int i = 0; i < 120; i++) e.Render(buf, 512);
        Assert.True(Peak(e.GrainSendBusL) > 0.05f);
        Assert.True(Peak(e.GrainOutL) > 0.005f, "the grain return is audible");
        Assert.True(e.Meters.Peak(MeterId.SendGrain) > 0.05f && e.Meters.Peak(MeterId.GrainOut) > 0.005f);
        Assert.True(Peak(e.ReverbSendBusL) < 1e-6f, "GRAIN -> REVERB at 0 keeps the reverb bus empty");

        e.SetGlobal(GlobalParamId.GrainToReverb, 127);
        for (int i = 0; i < 30; i++) e.Render(buf, 512);
        Assert.True(Peak(e.ReverbSendBusL) > 0.005f, "GRAIN -> REVERB feeds the reverb input");
        Assert.True(dryOnly > 0f);
    }

    [Fact]
    public void LineInGrainSend_IsAGlobalParameter_WithDefaultsThatKeepTheEffectOff()
    {
        var p = new ParameterStore();
        Assert.Equal(0f, p.Get(GlobalParamId.LineInGrainSend));
        Assert.Equal(0f, p.Get(0, ParamId.GrainSend));
        Assert.Equal(0f, p.Get(GlobalParamId.GrainType));
        Assert.Equal(63.5f, p.Get(GlobalParamId.GrainA)); Assert.Equal(63.5f, p.Get(GlobalParamId.GrainB));
        Assert.Equal(0f, p.Get(GlobalParamId.GrainFreeze));
        Assert.Equal(11, Enum.GetValues<ReverbType>().Length);
        Assert.Equal(10f, p.Set(GlobalParamId.ReverbType, 99f));          // MIRAGE is the last reverb type
    }

    [Fact]
    public void GrainSend_IsLockableLikeTheOtherSends()
    {
        Assert.True(LockRules.IsLockable(ParamId.GrainSend));
        Assert.True(LockRules.IsLockable(ParamId.ReverbSend));
        var store = new ParameterStore();
        store.Set(0, ParamId.GrainSend, 10);
        store.SetOverride(0, ParamId.GrainSend, 99);
        Assert.Equal(99f, store.Get(0, ParamId.GrainSend));
        Assert.Equal(10f, store.GetBase(0, ParamId.GrainSend));
    }

    // ------------------------------------------------------------------ project storage

    [Fact]
    public void ProjectRoundTrip_KeepsUserGrainPatches_AndPaletteGrainSettings()
    {
        var proj = Project.CreateNew("Grainy");
        var f = GrainPatches.Get(3);
        var custom = f.Base with { SizeMs = 222f, Overlap = 3.5f, Position = 0.25f, Warp = 0.75f, Reverse = 0.5f, Spread = 0.9f, PitchSemis = 7f,
            PitchRand = 0.4f, PitchMode = GrainPitchMode.Fifths, Shape = GrainWindow.Tukey, Feedback = 0.33f, Freeze = true };
        Assert.True(proj.SetGrainPatch("rvswell", custom));          // names match case-insensitively
        Assert.False(proj.SetGrainPatch("RVSWELL", custom));         // unchanged
        Assert.False(proj.SetGrainPatch("NOPE", custom));
        var pal = new PatternPalette("GRAINY");
        pal.SetGlobal(GlobalParamId.GrainType, 5); pal.SetGlobal(GlobalParamId.GrainA, 33); pal.SetGlobal(GlobalParamId.GrainB, 99);
        pal.SetGlobal(GlobalParamId.GrainFreeze, 1); pal.SetGlobal(GlobalParamId.GrainSync, 3); pal.SetGlobal(GlobalParamId.GrainMix, 77);
        pal.SetGlobal(GlobalParamId.GrainToReverb, 12); pal.SetLayer(1, ParamId.GrainSend, 45);

        string json = ProjectFile.Serialize(proj, (0, pal));
        var back = ProjectFile.Parse(json);
        Assert.True(back.Ok, back.Error);
        var patches = back.Project!.GetGrainPatches();
        Assert.Single(patches);
        var g = patches["RVSWELL"];
        Assert.Equal(custom.SizeMs, g.SizeMs, 3); Assert.Equal(custom.Overlap, g.Overlap, 3); Assert.Equal(custom.Warp, g.Warp, 3);
        Assert.Equal(custom.PitchMode, g.PitchMode); Assert.Equal(custom.Shape, g.Shape); Assert.True(g.Freeze);
        Assert.Equal(custom.Feedback, g.Feedback, 3);

        var p0 = back.Project.GetPalette(0, 0);
        Assert.Equal(5f, p0.GetGlobal(GlobalParamId.GrainType)); Assert.Equal(33f, p0.GetGlobal(GlobalParamId.GrainA));
        Assert.Equal(99f, p0.GetGlobal(GlobalParamId.GrainB)); Assert.Equal(1f, p0.GetGlobal(GlobalParamId.GrainFreeze));
        Assert.Equal(3f, p0.GetGlobal(GlobalParamId.GrainSync)); Assert.Equal(77f, p0.GetGlobal(GlobalParamId.GrainMix));
        Assert.Equal(12f, p0.GetGlobal(GlobalParamId.GrainToReverb)); Assert.Equal(45f, p0.GetLayer(1, ParamId.GrainSend));

        Assert.True(back.Project.ClearGrainPatch("RVSWELL"));
        Assert.Empty(back.Project.GetGrainPatches());
    }

    [Fact]
    public void OldProjectWithoutGrainData_LoadsWithTheEffectOff()
    {
        // an old file: no "grainPatches" section, palettes without any grain field
        var proj = Project.CreateNew("Old");
        string json = ProjectFile.Serialize(proj);
        var doc = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();
        doc.Remove("grainPatches");
        foreach (var pal in doc["palettes"]!.AsArray())
        {
            var obj = pal!.AsObject();
            if (obj["globals"] is System.Text.Json.Nodes.JsonObject g)
                foreach (var k in new[] { "GrainType", "GrainA", "GrainB", "GrainFreeze", "GrainSync", "GrainMix", "GrainToReverb" }) g.Remove(k);
            if (obj["layers"] is System.Text.Json.Nodes.JsonArray layers)
                foreach (var l in layers) if (l is System.Text.Json.Nodes.JsonObject lo) lo.Remove("GrainSend");
        }
        var r = ProjectFile.Parse(doc.ToJsonString());
        Assert.True(r.Ok, r.Error);
        Assert.Empty(r.Project!.GetGrainPatches());
        var pl = r.Project.GetPalette(0, 0);
        for (int l = 0; l < 4; l++) Assert.Equal(0f, pl.GetLayer(l, ParamId.GrainSend));
        Assert.Equal(0f, pl.GetGlobal(GlobalParamId.GrainType));
        Assert.Equal(63.5f, pl.GetGlobal(GlobalParamId.GrainA));
        Assert.Equal(2f, pl.GetGlobal(GlobalParamId.GrainSync));
    }

    [Fact]
    public void UnknownGrainPatchNames_AreIgnoredWithAWarning_AndBadValuesAreClamped()
    {
        var proj = Project.CreateNew("X");
        string json = ProjectFile.Serialize(proj);
        var doc = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();
        doc["grainPatches"] = System.Text.Json.Nodes.JsonNode.Parse(
            "[{\"name\":\"MYSTERY\",\"sizeMs\":50},{\"name\":\"cloud\",\"sizeMs\":9999,\"warp\":-4,\"shape\":\"Bogus\",\"pitchMode\":\"Scale\"}]");
        var r = ProjectFile.Parse(doc.ToJsonString());
        Assert.True(r.Ok, r.Error);
        Assert.Contains(r.Warnings, w => w.Contains("MYSTERY"));
        var g = Assert.Single(r.Project!.GetGrainPatches()).Value;
        Assert.Equal(500f, g.SizeMs); Assert.Equal(0.25f, g.Warp); Assert.Equal(GrainWindow.Hann, g.Shape); Assert.Equal(GrainPitchMode.Scale, g.PitchMode);
    }
}
