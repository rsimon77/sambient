using Sambient.Audio;
using Sambient.Dsp.Effects;
using Sambient.Dsp.Noise;
using Sambient.Engine;
using Sambient.Seq;

namespace Sambient.Tests;

/// <summary>Line input in the engine (LN.IN source, direct mix, sends / FX flags), sampling (AUTO-REC, stop, slot placement), project persistence.</summary>
public class LineInTests
{
    private const int Block = 256;

    /// <summary>Engine + ring + a block-wise input generator (sine per channel, continuous phase).</summary>
    private sealed class Rig
    {
        public readonly AudioEngine E;
        public readonly InputRing Ring = new(8192, 0, 8192);
        public readonly int Fs;
        public double HzL = 1000, HzR = 1000, AmpL = 0.5, AmpR = 0.5;
        private long _pos;
        private readonly float[] _in = new float[Block * 2], _out = new float[Block * 2];

        public Rig(int fs = 48000, Action<ParameterStore>? cfg = null, bool attach = true)
        {
            Fs = fs;
            var p = new ParameterStore();
            p.Set(GlobalParamId.ReverbType, (float)ReverbType.Off);
            p.Set(GlobalParamId.FxType, (float)MasterFxType.Off);
            for (int l = 0; l < 4; l++) { p.Set(l, ParamId.Attack, 0); p.Set(l, ParamId.Release, 20); p.Set(l, ParamId.FilterType, 0); }
            cfg?.Invoke(p);
            E = new AudioEngine(fs, p, null, new NoiseBank());
            if (attach) E.AttachInput(Ring);
        }

        /// <summary>Feeds and renders <paramref name="frames"/> frames (multiples of the block size); returns the interleaved output.</summary>
        public float[] Run(int frames, bool silent = false, bool keep = true)
        {
            var all = keep ? new float[frames * 2] : Array.Empty<float>();
            for (int done = 0; done < frames; done += Block)
            {
                for (int i = 0; i < Block; i++)
                {
                    double t = (_pos + i) / (double)Fs;
                    _in[2 * i] = silent ? 0f : (float)(AmpL * Math.Sin(2 * Math.PI * HzL * t));
                    _in[2 * i + 1] = silent ? 0f : (float)(AmpR * Math.Sin(2 * Math.PI * HzR * t));
                }
                _pos += Block;
                Ring.Write(_in, Block);
                E.Render(_out, Block);
                if (keep) Array.Copy(_out, 0, all, done * 2, Block * 2);
            }
            return all;
        }
    }

    private static float Peak(float[] x, int from, int to, int ch)
    {
        float p = 0;
        for (int i = from; i < to; i++) p = Math.Max(p, Math.Abs(x[2 * i + ch]));
        return p;
    }

    private static float Rms(float[] x, int from, int to, int ch)
    {
        double e = 0;
        for (int i = from; i < to; i++) e += x[2 * i + ch] * x[2 * i + ch];
        return (float)Math.Sqrt(e / (to - from));
    }

    private static void WaitFor(Func<bool> cond, int ms = 8000)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (!cond() && sw.ElapsedMilliseconds < ms) Thread.Sleep(5);
        Assert.True(cond(), "timed out");
    }

    // ------------------------------------------------------------------ direct mix

    [Fact]
    public void DirectLineMixPassesTheInputToTheOutputAndMetersIt()
    {
        var rig = new Rig();
        var o = rig.Run(Fs(0.4));
        Assert.InRange(Peak(o, 9600, 19200, 0), 0.49f, 0.51f);
        Assert.InRange(rig.E.Line.PeakLeft, 0.3f, 0.51f);
        Assert.True(rig.E.Line.HasSignal);
        Assert.False(rig.E.Line.Clipped);
    }

    private static int Fs(double seconds) => (int)(48000 * seconds) / Block * Block;

    [Fact]
    public void NothingAttachedMeansSilenceAndNoMeter()
    {
        var rig = new Rig(attach: false);
        var o = rig.Run(Fs(0.1));
        Assert.Equal(0f, Peak(o, 0, o.Length / 2, 0));
        Assert.Equal(0f, rig.E.Line.PeakLeft);
        Assert.False(rig.E.Line.IsAttached);
    }

    [Fact]
    public void GainMuteSilencesAndMonoSumsTheChannels()
    {
        var rig = new Rig(cfg: p => p.Set(GlobalParamId.LineInGain, 0));
        var o = rig.Run(Fs(0.2));
        Assert.True(Peak(o, 2000, 9000, 0) < 1e-4f);
        Assert.True(rig.E.Line.PeakLeft > 0.3f);                 // the meter shows the raw input even when the gain is MUTE

        var rig2 = new Rig(cfg: p => p.Set(GlobalParamId.LineInMono, 1));
        rig2.AmpR = 0;                                            // only the left channel carries signal
        var o2 = rig2.Run(Fs(0.2));
        float l = Peak(o2, 4000, 9000, 0), r = Peak(o2, 4000, 9000, 1);
        Assert.InRange(l, 0.24f, 0.26f);
        Assert.InRange(r, 0.24f, 0.26f);
    }

    [Fact]
    public void GainCurveFollowsTheLevelLaw()
    {
        var rig = new Rig(cfg: p => p.Set(GlobalParamId.LineInGain, 127));     // +6 dB
        var o = rig.Run(Fs(0.3));
        Assert.InRange(Peak(o, 4000, 14000, 0), AudioEngine.SoftClip(1f) - 0.005f, AudioEngine.SoftClip(1f) + 0.005f);   // 0.5 * 2 = 1.0, soft-clipped
        var half = new Rig(cfg: p => p.Set(GlobalParamId.LineInGain, 63.5f * (1 - 6f / 60f)));   // -6 dB
        var o2 = half.Run(Fs(0.3));
        Assert.InRange(Peak(o2, 4000, 14000, 0), 0.24f, 0.26f);
    }

    [Fact]
    public void ReverbAndShimmerSendsAreOffByDefaultAndFollowTheSettings()
    {
        var rig = new Rig();
        rig.Run(Fs(0.2));
        Assert.True(Peak(Span(rig.E.ReverbSendBusL), 0, Block, 0) < 1e-5f);
        Assert.True(Peak(Span(rig.E.ShimmerSendBusL), 0, Block, 0) < 1e-5f);

        rig.E.SetGlobal(GlobalParamId.LineInReverbSend, 127);
        rig.Run(Fs(0.2));
        Assert.True(Peak(Span(rig.E.ReverbSendBusL), 0, Block, 0) > 0.3f);
        Assert.True(Peak(Span(rig.E.ShimmerSendBusL), 0, Block, 0) < 1e-5f);

        rig.E.SetGlobal(GlobalParamId.LineInReverbSend, 0);
        rig.E.SetGlobal(GlobalParamId.LineInShimmerSend, 100);
        rig.Run(Fs(0.2));
        Assert.True(Peak(Span(rig.E.ShimmerSendBusL), 0, Block, 0) > 0.2f);
        Assert.True(Peak(Span(rig.E.ReverbSendBusL), 0, Block, 0) < 1e-5f);
    }

    // one-channel "interleaved" view of a bus so Peak() can be reused (ch 0)
    private static float[] Span(ReadOnlySpan<float> bus)
    {
        var a = new float[bus.Length * 2];
        for (int i = 0; i < bus.Length; i++) a[2 * i] = bus[i];
        return a;
    }

    [Fact]
    public void LineInFxSwitchDecidesWhetherTheDirectMixPassesTheMasterFx()
    {
        void Setup(ParameterStore p)
        {
            p.Set(GlobalParamId.FxType, (float)MasterFxType.Overdrive);
            p.Set(GlobalParamId.FxAmount, 127);
            p.Set(GlobalParamId.FxSpeed, 100);
        }
        var through = new Rig(cfg: p => { Setup(p); p.Set(GlobalParamId.LineInFx, 1); });
        var o1 = through.Run(Fs(0.4));
        var bypass = new Rig(cfg: p => { Setup(p); p.Set(GlobalParamId.LineInFx, 0); });
        var o2 = bypass.Run(Fs(0.4));

        double Dev(float[] o)
        {
            double worst = 0;
            for (int i = 14000; i < 19000; i++)
                worst = Math.Max(worst, Math.Abs(o[2 * i] - 0.5 * Math.Sin(2 * Math.PI * 1000 * i / 48000.0)));
            return worst;
        }
        Assert.True(Dev(o2) < 2e-3, $"bypassed line must stay clean, deviation {Dev(o2)}");
        Assert.True(Dev(o1) > 0.02, $"line through the overdrive must be distorted, deviation {Dev(o1)}");
    }

    // ------------------------------------------------------------------ LN.IN as the noise source

    private static void LineIn(ParameterStore p)
    {
        p.Set(3, ParamId.Wave, ParamTable.LineInWave);
        p.Set(3, ParamId.FilterType, 0);
    }

    [Fact]
    public void NoiseLayerLnInRoutesTheLineThroughLevelAndPanWithoutDoubling()
    {
        var rig = new Rig(cfg: LineIn);
        var o = rig.Run(Fs(0.5));
        // centre pan law cos(45deg) = 0.7071 at LEVEL 63.5 (0 dB): amplitude 0.5 * 0.7071; the direct mix is muted (no 0.5 + 0.35)
        Assert.InRange(Peak(o, 14000, 22000, 0), 0.34f, 0.37f);
        Assert.InRange(Peak(o, 14000, 22000, 1), 0.34f, 0.37f);
        // frequency: ~1000 Hz (count rising zero crossings in 0.1 s)
        int zc = 0;
        for (int i = 15000; i < 19800; i++) if (o[2 * (i - 1)] < 0 && o[2 * i] >= 0) zc++;
        Assert.InRange(zc, 98, 102);
    }

    [Fact]
    public void LnInPanLevelFilterAndKeyboardBehaveLikeTheLayerControls()
    {
        var rig = new Rig(cfg: p => { LineIn(p); p.Set(3, ParamId.Pan, -63); });
        var o = rig.Run(Fs(0.3));
        Assert.True(Peak(o, 8000, 14000, 0) > 0.45f);            // hard left: full amplitude
        Assert.True(Peak(o, 8000, 14000, 1) < 0.01f);

        var lvl = new Rig(cfg: p => { LineIn(p); p.Set(3, ParamId.Level, 63.5f * (1 - 6f / 60f)); });   // -6 dB
        var ol = lvl.Run(Fs(0.3));
        Assert.InRange(Peak(ol, 8000, 14000, 0), 0.17f, 0.19f);

        var flt = new Rig(cfg: p => { LineIn(p); p.Set(3, ParamId.FilterType, (float)FilterType.LowPass); p.Set(3, ParamId.Cutoff, 10); p.Set(3, ParamId.Resonance, 0); });
        var of = flt.Run(Fs(0.3));
        Assert.True(Peak(of, 8000, 14000, 0) < 0.05f);           // 1 kHz is far above a ~100 Hz low-pass

        // the keyboard is dead: notes change nothing
        var a = new Rig(cfg: LineIn); var b = new Rig(cfg: LineIn);
        b.E.NoteOn(3, 60, 120);
        var oa = a.Run(Fs(0.3)); var ob = b.Run(Fs(0.3));
        Assert.Equal(0, b.E.NoiseLayer.ActiveVoices);
        Assert.InRange(Rms(ob, 8000, 14000, 0) / Rms(oa, 8000, 14000, 0), 0.99f, 1.01f);
    }

    [Fact]
    public void LnInFadesWithAttackAndReleaseAndHandsTheInputBackToTheDirectMix()
    {
        var rig = new Rig(cfg: p => { LineIn(p); p.Set(3, ParamId.Attack, 70); p.Set(3, ParamId.Release, 70); });
        var o = rig.Run(Fs(0.1));
        Assert.True(Peak(o, 0, 600, 0) < 0.05f);                 // slow attack: the input fades in
        rig.Run(Fs(3));
        // leaving LN.IN: layer releases, the direct mix returns -> after the fades the level is the direct 0.5
        rig.E.SetParam(3, ParamId.Wave, 1);
        var o2 = rig.Run(Fs(6));
        Assert.InRange(Peak(o2, o2.Length / 2 - 9600, o2.Length / 2 - 100, 0), 0.49f, 0.51f);
    }

    [Fact]
    public void LnInOnlyAcceptsWaveNineOnTheNoiseLayer()
    {
        var p = new ParameterStore();
        Assert.Equal(9, p.Set(3, ParamId.Wave, 9));
        Assert.Equal(9, p.Set(3, ParamId.Wave, 20));             // clamped to LN.IN
        Assert.Equal(20, p.Set(0, ParamId.Wave, 20));
    }

    // ------------------------------------------------------------------ sampling

    private static SamplingOptions Opts(int slot, float? auto, float xfade = 0, float max = 8f, bool normalize = false)
        => new(slot, new SampleProcessing("test", xfade, CrossfadeCurve.Exp, normalize), auto, max);

    [Fact]
    public void ImmediateRecordingStartsWithTheNextBlockAndStopsAtTheMaximumLength()
    {
        var rig = new Rig(fs: 32000);
        Assert.True(rig.E.Sampler.Arm(Opts(2, null, max: 1f)));
        Assert.Equal(RecorderState.Armed, rig.E.Sampler.State);
        rig.Run(Fs32(0.25));
        Assert.Equal(RecorderState.Recording, rig.E.Sampler.State);
        Assert.InRange(rig.E.Sampler.Progress, 0.23f, 0.27f);
        rig.Run(Fs32(1.0));
        WaitFor(() => rig.E.Sampler.State == RecorderState.Done);
        Assert.Equal(1f, rig.E.Sampler.Progress);
        var s = rig.E.Noise.Get(2)!;
        Assert.Equal(32000, s.Length);
        Assert.True(rig.E.Noise.IsUser(2));
        Assert.Equal("TEST", s.Name);
        Assert.True(rig.E.Sampler.LastResult!.Ok);
    }

    private static int Fs32(double seconds) => (int)(32000 * seconds) / Block * Block;

    [Fact]
    public void AutoRecWaitsForTheThresholdAndStartsAtTheFirstLoudFrame()
    {
        var rig = new Rig(fs: 32000);
        var captured = new List<SampleRecorderResult>();
        rig.E.Sampler.Completed += captured.Add;
        Assert.True(rig.E.Sampler.Arm(Opts(5, -40f)));            // -40 dB = 0.01

        // below the threshold (amp 0.005 = -46 dB): stays armed, nothing recorded
        rig.AmpL = rig.AmpR = 0.005;
        rig.Run(Fs32(0.5));
        Assert.Equal(RecorderState.Armed, rig.E.Sampler.State);
        Assert.Equal(0f, rig.E.Sampler.Progress);

        // a level above the threshold in the middle of a block: recording starts there
        var rng = new Random(1);
        var block = new float[Block * 2];
        var quiet = new float[Block * 2];
        for (int i = 0; i < Block; i++) { float v = i < 100 ? 0.002f : 0.2f; block[2 * i] = v; block[2 * i + 1] = v; }
        var outb = new float[Block * 2];
        rig.Ring.Write(block, Block);
        rig.E.Render(outb, Block);
        Assert.Equal(RecorderState.Recording, rig.E.Sampler.State);
        Assert.Equal(Block - 100, (int)Math.Round(rig.E.Sampler.Progress * 8 * 32000));

        for (int i = 0; i < Block; i++) { quiet[2 * i] = 0.2f; quiet[2 * i + 1] = 0.2f; }
        for (int k = 0; k < 10; k++) { rig.Ring.Write(quiet, Block); rig.E.Render(outb, Block); }
        rig.E.Sampler.Stop();                                      // stop early
        rig.Ring.Write(quiet, Block); rig.E.Render(outb, Block);
        WaitFor(() => rig.E.Sampler.State == RecorderState.Done);
        var s = rig.E.Noise.Get(5)!;
        int expected = (Block - 100) + 11 * Block;                 // incl. the block in which Stop was processed
        Assert.Equal(expected, s.Length);
        Assert.Equal(0.2f, s.Left[0], 4);                          // the first recorded frame is the first loud one, not the quiet lead-in
        Assert.Single(captured);
    }

    [Fact]
    public void StoppingWhileArmedCancelsWithoutTouchingTheSlot()
    {
        var rig = new Rig(fs: 32000);
        var before = rig.E.Noise.Get(3);
        Assert.True(rig.E.Sampler.Arm(Opts(3, -30f)));
        Assert.False(rig.E.Sampler.Arm(Opts(4, null)));            // busy
        rig.E.Sampler.Stop();
        rig.Run(Fs32(0.1), silent: true);
        Assert.Equal(RecorderState.Idle, rig.E.Sampler.State);
        Assert.Same(before, rig.E.Noise.Get(3));
        Assert.True(rig.E.Sampler.Arm(Opts(3, null, max: 1f)));    // can be armed again
        rig.E.Sampler.Cancel();
        rig.Run(Fs32(0.1));
        Assert.Equal(RecorderState.Idle, rig.E.Sampler.State);
    }

    [Fact]
    public void RecordingIsResampledCrossfadedAndNormalised()
    {
        var rig = new Rig(fs: 48000);
        rig.AmpL = rig.AmpR = 0.1; rig.HzL = rig.HzR = 437;
        Assert.True(rig.E.Sampler.Arm(new SamplingOptions(7, new SampleProcessing("pad one", 1f, CrossfadeCurve.Line, true), null, 3f)));
        rig.Run(Fs(3.2));
        WaitFor(() => rig.E.Sampler.State == RecorderState.Done);
        var s = rig.E.Noise.Get(7)!;
        Assert.Equal(32000, s.SampleRate);
        Assert.Equal(2 * 32000, s.Length);                          // 3 s at 32 kHz minus 1 s crossfade
        float peak = 0; foreach (var v in s.Left) peak = Math.Max(peak, Math.Abs(v));
        Assert.Equal(SampleDsp.NormalizeTarget, peak, 3);
        Assert.Equal("PAD ONE", s.Name);
        // the loop seam is as smooth as neighbouring samples
        double maxStep = 0;
        for (int i = 1; i < s.Length; i++) maxStep = Math.Max(maxStep, Math.Abs(s.Left[i] - s.Left[i - 1]));
        Assert.True(Math.Abs(s.Left[0] - s.Left[^1]) <= maxStep * 1.1);
    }

    [Fact]
    public void RecordedSampleCanBeRenamedPlayedAndRevertedToTheFactoryTexture()
    {
        var bank = new NoiseBank();
        bank.EnsureBuiltAsync(1).GetAwaiter().GetResult();
        var factory = bank.Get(1)!;
        var changes = new List<int>();
        bank.SlotChanged += changes.Add;
        var s = new NoiseSample("MINE", 32000, new float[100], new float[100]);
        bank.Set(1, s);
        Assert.True(bank.IsUser(1));
        Assert.Equal("MINE", bank.GetName(1));
        Assert.Equal("NEWNAME", bank.Rename(1, "newname"));
        Assert.Equal("NEWNAME", bank.Get(1)!.Name);
        Assert.Same(s.Left, bank.Get(1)!.Left);
        Assert.Equal("ABCD", bank.Rename(1, "abcdefghijk")[..4]);
        bank.RevertToFactory(1).GetAwaiter().GetResult();
        Assert.False(bank.IsUser(1));
        Assert.Same(factory, bank.Get(1));
        Assert.Equal("RAIN", bank.GetName(1));
        Assert.Equal(new[] { 1, 1, 1, 1 }, changes);
        // a never-built slot is generated on demand
        bank.Set(4, s);
        bank.RevertToFactory(4).GetAwaiter().GetResult();
        Assert.Equal("FRST", bank.Get(4)!.Name);
        Assert.Null(bank.Rename(8, "x"));                           // slot 8 was never built
    }

    // ------------------------------------------------------------------ real-time rules

    [Fact]
    public void RenderAllocatesNothingWithLineInputAndRecordingActive()
    {
        var rig = new Rig(fs: 48000, cfg: p =>
        {
            p.Set(GlobalParamId.LineInReverbSend, 60);
            p.Set(GlobalParamId.LineInShimmerSend, 40);
            p.Set(GlobalParamId.ReverbType, 5);
            p.Set(GlobalParamId.FxType, (float)MasterFxType.TapeDelay);
            p.Set(GlobalParamId.FxAmount, 60);
        });
        Assert.True(rig.E.Sampler.Arm(Opts(2, -50f, xfade: 1f, normalize: true)));
        void Iter(int i)
        {
            if (i == 300) rig.E.Parameters.Set(3, ParamId.Wave, ParamTable.LineInWave);   // LN.IN while recording
            if (i == 700) rig.E.Parameters.Set(3, ParamId.Wave, 2);
            rig.E.SetGlobal(GlobalParamId.LineInMono, i / 100 % 2);
            rig.E.SetGlobal(GlobalParamId.LineInFx, i / 150 % 2);
            rig.E.SetGlobal(GlobalParamId.LineInGain, 40 + i % 60);
            if (i % 50 == 0) rig.E.NoteOn(3, 48 + i / 50 % 12, 100);
            rig.Run(Block, keep: false);
        }
        for (int i = 0; i < 200; i++) Iter(i);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 200; i < 1200; i++) Iter(i);
        long after = GC.GetAllocatedBytesForCurrentThread();
        Assert.Equal(RecorderState.Recording, rig.E.Sampler.State);                      // still capturing during the measurement
        Assert.Equal(0, after - before);
    }

    // ------------------------------------------------------------------ input session

    private sealed class FakeInput : IAudioInput
    {
        public bool Succeed = true; public InputStatus St = InputStatus.Closed; public string Text = "";
        public IReadOnlyList<AudioDeviceInfo> GetInputDevices() => [new AudioDeviceInfo(3, "Fake mic", 48000, 2, true)];
        public bool Start(int deviceId, int sampleRate, int framesPerBuffer, InputRing ring)
        {
            St = Succeed ? InputStatus.Running : InputStatus.NoDevice;
            Text = Succeed ? "" : "No audio input device found.";
            return Succeed;
        }
        public void Stop() { St = InputStatus.Closed; Text = ""; }
        public InputStatus Status => St;
        public string StatusText => Text;
        public string DeviceName => "Fake mic";
        public int DeviceChannels => 2;
        public int DeviceSampleRate => 48000;
        public double SilentSeconds => 0;
        public void Dispose() { }
    }

    [Fact]
    public void InputSessionAttachesOnSuccessAndFailsGracefully()
    {
        var fake = new FakeInput();
        var e = new AudioEngine(48000);
        using var session = new LineInSession(e, fake);
        Assert.Single(session.GetDevices());
        Assert.True(session.Start(-1));
        Assert.True(e.Line.IsAttached);
        Assert.True(session.IsOpen);
        session.Stop();
        Assert.False(e.Line.IsAttached);

        fake.Succeed = false;
        Assert.False(session.Start(-1));
        Assert.Equal(InputStatus.NoDevice, session.Status);
        Assert.Contains("No audio input", session.StatusText);
        Assert.False(e.Line.IsAttached);

        fake.Succeed = true; fake.St = InputStatus.Silent;
        Assert.Contains("permission", new LineInSession(e, new FakeInput { St = InputStatus.Silent }).StatusText);
    }

    // ------------------------------------------------------------------ project persistence

    private static NoiseSample Tone(string name, double hz, bool mono)
    {
        var l = new float[3200]; var r = new float[3200];
        for (int i = 0; i < l.Length; i++)
        {
            l[i] = (float)(0.5 * Math.Sin(2 * Math.PI * hz * i / 32000));
            r[i] = mono ? l[i] : (float)(0.3 * Math.Sin(2 * Math.PI * hz * 1.5 * i / 32000));
        }
        return new NoiseSample(name, 32000, l, r);
    }

    [Fact]
    public void ProjectRoundTripCarriesUserSamplesAndLeavesOtherSlotsToTheFactory()
    {
        var p = Project.CreateNew("Samples");
        Assert.False(p.IsDirty);
        var a = Tone("DRIP", 300, mono: false); var b = Tone("HUM", 80, mono: true);
        Assert.True(p.SetUserSample(2, UserSample.From(a)));
        Assert.True(p.IsDirty);
        p.SetUserSample(6, UserSample.From(b));
        p.SamplesJson = "{\"future\":{\"x\":1}}";

        var json = ProjectFile.Serialize(p);
        var q = ProjectFile.Parse(json);
        Assert.True(q.Ok, q.Error);
        Assert.Empty(q.Warnings);
        Assert.Equal(new[] { 2, 6 }, q.Project!.UserSampleSlots.ToArray());
        Assert.Null(q.Project.GetUserSample(1));
        var u2 = q.Project.GetUserSample(2)!; var u6 = q.Project.GetUserSample(6)!;
        Assert.Equal("DRIP", u2.Name);
        Assert.Equal(32000, u2.SampleRate);
        Assert.Equal(3200, u2.Frames);
        Assert.NotNull(u2.Right);
        Assert.Null(u6.Right);                                        // identical channels are stored once
        var back = u2.ToNoiseSample();
        for (int i = 0; i < 3200; i += 91)
        {
            Assert.True(Math.Abs(back.Left[i] - a.Left[i]) < 1e-4);
            Assert.True(Math.Abs(back.Right[i] - a.Right[i]) < 1e-4);
        }
        Assert.Contains("future", q.Project.SamplesJson);
        // stable on a second pass
        Assert.Equal(json, ProjectFile.Serialize(q.Project).Replace(q.Project.Modified.ToString("o"), p.Modified.ToString("o")));
    }

    [Fact]
    public void ProjectsWithoutSamplesAndDamagedSampleEntriesLoadTolerantly()
    {
        var plain = ProjectFile.Parse(ProjectFile.Serialize(Project.CreateNew()));
        Assert.True(plain.Ok);
        Assert.Empty(plain.Project!.UserSampleSlots);
        Assert.Null(plain.Project.SamplesJson);

        var p = Project.CreateNew();
        p.SetUserSample(1, UserSample.From(Tone("GOOD", 200, false)));
        string json = ProjectFile.Serialize(p);
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        // inject broken entries
        string broken = json.Replace("\"samples\": {", "\"samples\": {\"S2\":{\"name\":\"X\",\"sampleRate\":32000,\"channels\":2,\"pcm16\":\"!!notbase64!!\"},\"S3\":{\"name\":\"Y\",\"sampleRate\":5},\"S4\":7,");
        var r = ProjectFile.Parse(broken);
        Assert.True(r.Ok, r.Error);
        Assert.Equal(new[] { 1 }, r.Project!.UserSampleSlots.ToArray());
        Assert.Equal(3, r.Warnings.Count(w => w.Contains("Sample slot")));
    }

    [Fact]
    public void SampleSyncMarksTheProjectDirtyAndAppliesProjectsToTheBank()
    {
        var bank = new NoiseBank();
        using var sync = new SampleSync(bank);
        var proj = Project.CreateNew();
        sync.Bind(proj);
        Assert.False(proj.IsDirty);

        bank.Set(3, Tone("LIVE", 250, false));                        // e.g. a recording finished
        Assert.True(proj.IsDirty);
        Assert.Equal("LIVE", proj.GetUserSample(3)!.Name);
        proj.MarkClean();
        bank.Rename(3, "renamed");
        Assert.True(proj.IsDirty);
        Assert.Equal("RENAMED", proj.GetUserSample(3)!.Name);
        proj.MarkClean();
        bank.RevertToFactory(3).GetAwaiter().GetResult();
        Assert.True(proj.IsDirty);
        Assert.Null(proj.GetUserSample(3));

        // a project with its own sample in slot 5: binding shows it, binding a clean project resets the slot
        var other = Project.CreateNew();
        other.SetUserSample(5, UserSample.From(Tone("OWN", 120, true)));
        other.MarkClean();
        sync.Bind(other);
        Assert.False(other.IsDirty);                                  // loading never dirties
        Assert.True(bank.IsUser(5));
        Assert.Equal("OWN_", bank.GetName(5));
        var clean = Project.CreateNew();
        sync.Bind(clean);
        WaitFor(() => !bank.IsUser(5));
        Assert.False(clean.IsDirty);
        Assert.Null(clean.GetUserSample(5));
    }
}
