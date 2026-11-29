using Sambient.Control;
using Sambient.Engine;
using Sambient.Seq;

namespace Sambient.Tests;

internal sealed class FakeIn : IMidiInputPort
{
    public string Name { get; }
    public bool Disposed;
    public event Action<MidiMessage>? Received;
    public FakeIn(string name) => Name = name;
    public void Raise(MidiMessage m) => Received?.Invoke(m);
    public bool HasHandler => Received != null;
    public void Dispose() => Disposed = true;
}

internal sealed class FakeOut : IMidiOutputPort
{
    public string Name { get; }
    public readonly List<MidiMessage> Sent = new();
    public FakeOut(string name) => Name = name;
    public void Send(MidiMessage m) => Sent.Add(m);
    public void Dispose() { }
}

internal sealed class FakeFactory : IMidiPortFactory
{
    public readonly List<MidiPortInfo> Ports = new();
    public readonly Dictionary<string, FakeIn> Inputs = new();
    public readonly Dictionary<string, FakeOut> Outputs = new();

    public FakeFactory AddIn(string n) { Ports.Add(new MidiPortInfo(n, MidiPortDirection.In, LaunchkeyMk3Detector.ClassifyKind(n))); return this; }
    public FakeFactory AddOut(string n) { Ports.Add(new MidiPortInfo(n, MidiPortDirection.Out, MidiPortKind.Midi)); return this; }
    public IReadOnlyList<MidiPortInfo> List() => Ports.ToList();
    public IMidiInputPort? OpenInput(string name) => Inputs[name] = new FakeIn(name);
    public IMidiOutputPort? OpenOutput(string name) => Outputs[name] = new FakeOut(name);
}

/// <summary>Records the sequencer's MIDI sink calls.</summary>
internal sealed class CountingSink : ISeqMidiSink
{
    public int Ticks, Starts, Stops, AllOff;
    public readonly List<string> Log = new();
    public void NoteOn(int layer, int note, int velocity) { }
    public void NoteOff(int layer, int note) { }
    public void AllNotesOff() => AllOff++;
    public void ClockTick() { Ticks++; if (Log.Count < 4) Log.Add("T"); }
    public void ClockStart() { Starts++; Log.Add("S"); }
    public void ClockStop() { Stops++; Log.Add("X"); }
}

internal sealed class HubRig : IDisposable
{
    public readonly SeqRig Rig = new();
    public readonly FakeFactory Factory = new();
    public readonly MidiSettings Settings = new();
    public readonly NoteRouter Router;
    public readonly MidiHub Hub;
    public readonly MidiMap Map = MidiMap.CreateDefault();
    public readonly List<(int Layer, int Note, bool On)> Notes = new();
    public double Time;
    public const string Keys = "Launchkey MK3 49 LKMK3 MIDI Out";
    public const string Daw = "Launchkey MK3 49 LKMK3 DAW Out";
    public const string Iac = "IAC Driver Bus 1";

    public HubRig(Action<FakeFactory>? setup = null)
    {
        Factory.AddIn(Keys).AddIn(Daw).AddIn(Iac).AddOut("Out A");
        setup?.Invoke(Factory);
        Router = new NoteRouter(() => Rig.Engine, Rig.Engine.Parameters);
        Router.Listener = new Rec(Notes);
        Hub = new MidiHub(Factory, Settings, Router, () => Rig.Engine, () => Rig.Seq, Map, () => Time);
    }

    private sealed class Rec(List<(int, int, bool)> l) : INoteListener
    {
        public void NoteOn(int layer, int note, int velocity) => l.Add((layer, note, true));
        public void NoteOff(int layer, int note) => l.Add((layer, note, false));
    }

    public void SelectLayer(int layer0) => Rig.Engine.SetGlobal(GlobalParamId.SelectedLayer, layer0 + 1);
    public void In(MidiMessage m, string port = Keys, ControllerSource s = ControllerSource.Keys) => Hub.HandleInput(port, s, m);
    public int[] OnLayers(int note) => Notes.Where(n => n.Note == note && n.On).Select(n => n.Layer).OrderBy(x => x).ToArray();
    public FakeOut Out => Factory.Outputs["Out A"];
    public void Dispose() { Hub.Dispose(); Rig.Dispose(); }
}

public class MidiChannelRoutingTests
{
    [Theory]
    [InlineData(0, 2, new[] { 2 })]    // default: every channel follows the selected layer
    [InlineData(9, 1, new[] { 1 })]
    public void Default_AllChannels_FollowSelectedLayer(int ch0, int selected, int[] expected)
    {
        using var r = new HubRig();
        r.Hub.ApplySettings();
        r.SelectLayer(selected);
        r.In(MidiMessage.NoteOn(ch0, 60, 100));
        Assert.Equal(expected, r.OnLayers(60));
    }

    [Fact]
    public void LayerChannels_NoteOnChannelNPlaysEveryLayerWithThatChannel()
    {
        using var r = new HubRig();
        r.Settings.LayerChannels = [1, 1, 2, 0];
        r.Settings.AutoChannel = MidiChannels.Off;
        r.Hub.ApplySettings();
        r.SelectLayer(3);
        r.In(MidiMessage.NoteOn(0, 60, 100));      // channel 1 -> layers 1+2
        r.In(MidiMessage.NoteOn(1, 62, 100));      // channel 2 -> layer 3
        r.In(MidiMessage.NoteOn(2, 64, 100));      // channel 3 -> nobody (AUTO off)
        Assert.Equal([0, 1], r.OnLayers(60));
        Assert.Equal([2], r.OnLayers(62));
        Assert.Empty(r.OnLayers(64));
    }

    [Fact]
    public void Auto_Numeric_NotesGoToSelectedLayer_OtherChannelsIgnored()
    {
        using var r = new HubRig();
        r.Settings.AutoChannel = 5;
        r.Hub.ApplySettings();
        r.SelectLayer(2);
        r.In(MidiMessage.NoteOn(4, 60, 100));
        r.In(MidiMessage.NoteOn(0, 62, 100));
        Assert.Equal([2], r.OnLayers(60));
        Assert.Empty(r.OnLayers(62));
    }

    [Fact]
    public void Auto_AndLayerChannel_OnSameChannel_PlayBoth_WithoutDuplicates()
    {
        using var r = new HubRig();
        r.Settings.LayerChannels = [3, 0, 0, 0];
        r.Settings.AutoChannel = 3;
        r.Hub.ApplySettings();
        r.SelectLayer(0);
        r.In(MidiMessage.NoteOn(2, 60, 100));
        Assert.Equal([0], r.OnLayers(60));               // selected layer == layer 1: one note-on only
        r.SelectLayer(2);
        r.In(MidiMessage.NoteOn(2, 61, 100));
        Assert.Equal([0, 2], r.OnLayers(61));
    }

    [Fact]
    public void Any_ExcludesChannelsClaimedByALayer()
    {
        var s = new MidiSettings { LayerChannels = [1, 2, 3, 4], AutoChannel = MidiChannels.Any };
        Assert.Equal(1 << 0, s.LayerMask(0, selectedLayer: 3));      // claimed by L1 only
        Assert.Equal(1 << 3, s.LayerMask(8, selectedLayer: 3));      // unclaimed: selected layer
    }

    [Fact]
    public void NoteOff_GoesToTheLayersThatGotTheNoteOn_EvenAfterChannelSettingsChange()
    {
        using var r = new HubRig();
        r.Settings.LayerChannels = [1, 1, 0, 0];
        r.Hub.ApplySettings();
        r.In(MidiMessage.NoteOn(0, 60, 100));
        r.Settings.LayerChannels = [0, 0, 0, 0];
        r.In(MidiMessage.NoteOff(0, 60));
        var offs = r.Notes.Where(n => !n.On).Select(n => n.Layer).OrderBy(x => x).ToArray();
        Assert.Equal([0, 1], offs);
    }

    [Fact]
    public void NoteOn_Velocity0_IsNoteOff()
    {
        using var r = new HubRig();
        r.Hub.ApplySettings();
        r.In(MidiMessage.NoteOn(0, 60, 100));
        r.In(MidiMessage.NoteOn(0, 60, 0));
        Assert.Contains(r.Notes, n => n is { Note: 60, On: false });
    }

    [Fact]
    public void DawPort_NotesAreIgnored()
    {
        using var r = new HubRig();
        r.Hub.ApplySettings();
        r.In(MidiMessage.NoteOn(0, 60, 100), HubRig.Daw, ControllerSource.Daw);
        Assert.Empty(r.Notes);
    }

    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(15, 0, 0, 15)]
    [InlineData(16, 0, 1, 0)]
    [InlineData(37, 0, 2, 5)]
    [InlineData(127, 0, 7, 15)]
    public void Program_Maps_To_BankAndSlot(int program, int _, int bank, int slot)
    {
        Assert.Equal((bank, slot), MidiSettings.PaletteOf(program));
        Assert.Equal(program, MidiSettings.ProgramOf(bank, slot));
    }

    [Theory]
    [InlineData(MidiChannels.Any, 0, MidiChannels.Auto, 7, true)]     // PT.CH any
    [InlineData(5, 0, MidiChannels.Auto, 4, true)]                   // AUTO -> PT.CH 5
    [InlineData(5, 0, MidiChannels.Auto, 0, false)]
    [InlineData(MidiChannels.Off, 0, MidiChannels.Auto, 0, false)]    // PT.CH off: nothing
    [InlineData(5, 0, 9, 8, true)]                                    // explicit PC channel wins
    [InlineData(5, 0, 9, 4, false)]
    public void ProgramChannel_Acceptance(int ptch, int _, int pcCh, int channel0, bool expected)
    {
        var s = new MidiSettings { PatternChannel = ptch, ProgramChannel = pcCh };
        Assert.Equal(expected, s.AcceptsProgramChannel(channel0));
    }

    [Fact]
    public void OutChannel_Auto_UsesLayerChannel_ThenAutoChannel_ThenLayerNumber()
    {
        var s = new MidiSettings { LayerChannels = [5, 0, 0, 0], AutoChannel = 9, OutChannels = [0, 0, 12, 0] };
        Assert.Equal(4, s.OutChannel0(0));    // layer channel
        Assert.Equal(8, s.OutChannel0(1));    // AUTO channel
        Assert.Equal(11, s.OutChannel0(2));   // explicit
        s.AutoChannel = MidiChannels.Any;
        Assert.Equal(1, s.OutChannel0(1));    // layer number
    }
}

public class MidiProgramChangeTests
{
    [Fact]
    public void ProgramChange_Disabled_IsIgnored()
    {
        using var r = new HubRig();
        r.Hub.ApplySettings();
        r.In(MidiMessage.Program(0, 37));
        r.Rig.RenderSeconds(0.1);
        Assert.NotEqual((2, 5), (r.Rig.Seq.CurrentBank, r.Rig.Seq.CurrentSlot));
    }

    [Fact]
    public void ProgramChange_WhenStopped_LoadsAtOnce()
    {
        using var r = new HubRig();
        r.Settings.RxProgramChange = true;
        r.Hub.ApplySettings();
        (int, int)? raised = null;
        r.Hub.ProgramSelected += (b, s) => raised = (b, s);
        r.In(MidiMessage.Program(3, 37));
        r.Rig.RenderSeconds(0.1);
        Assert.Equal((2, 5), (r.Rig.Seq.CurrentBank, r.Rig.Seq.CurrentSlot));
        Assert.Equal((2, 5), raised);
    }

    [Fact]
    public void ProgramChange_WhilePlaying_IsQueuedUntilTheCycleEnds()
    {
        using var r = new HubRig();
        r.Settings.RxProgramChange = true;
        r.Hub.ApplySettings();
        r.Rig.Seq.SetStepNote(0, 0, 60);
        r.Rig.Seq.Play();
        r.Rig.RenderSeconds(0.2);
        r.In(MidiMessage.Program(0, 37));
        Assert.Equal((2, 5), r.Rig.Seq.QueuedSlot);
        Assert.NotEqual(2, r.Rig.Seq.CurrentBank);
        r.Rig.RenderSeconds(12);                        // 16 steps of 16ths at 120 BPM = 2 s; plenty
        Assert.Equal((2, 5), (r.Rig.Seq.CurrentBank, r.Rig.Seq.CurrentSlot));
        Assert.Null(r.Rig.Seq.QueuedSlot);
    }

    [Fact]
    public void ProgramChange_OnWrongChannel_IsIgnored()
    {
        using var r = new HubRig();
        r.Settings.RxProgramChange = true;
        r.Settings.PatternChannel = 4;
        r.Hub.ApplySettings();
        r.In(MidiMessage.Program(0, 20));
        r.Rig.RenderSeconds(0.1);
        Assert.NotEqual(1, r.Rig.Seq.CurrentBank);
        r.In(MidiMessage.Program(3, 20));
        r.Rig.RenderSeconds(0.1);
        Assert.Equal((1, 4), (r.Rig.Seq.CurrentBank, r.Rig.Seq.CurrentSlot));
    }

    [Fact]
    public void TxProgramChange_SendsOnPaletteChange_ButNotAnEchoOfAReceivedOne()
    {
        using var r = new HubRig();
        r.Settings.OutputPorts = ["Out A"];
        r.Settings.TxProgramChange = true;
        r.Settings.RxProgramChange = true;
        r.Settings.ProgramChannel = 3;
        r.Hub.ApplySettings();
        r.Hub.NotifyPaletteChanged(3, 4);
        r.Hub.PumpOutput();
        Assert.Equal([MidiMessage.Program(2, 52)], r.Out.Sent);
        r.Out.Sent.Clear();
        r.In(MidiMessage.Program(2, 70));                 // received -> palette change -> must not be sent back
        r.Rig.RenderSeconds(0.1);
        r.Hub.NotifyPaletteChanged(4, 6);
        r.Hub.PumpOutput();
        Assert.Empty(r.Out.Sent);
        r.Hub.NotifyPaletteChanged(0, 1);
        r.Hub.PumpOutput();
        Assert.Single(r.Out.Sent);
    }

    [Fact]
    public void TxProgramChange_Off_SendsNothing()
    {
        using var r = new HubRig();
        r.Settings.OutputPorts = ["Out A"];
        r.Hub.ApplySettings();
        r.Hub.NotifyPaletteChanged(3, 4);
        r.Hub.PumpOutput();
        Assert.Empty(r.Out.Sent);
    }
}

public class MidiClockSlaveTests
{
    private static MidiClockSlave Feed(double bpm, int ticks, out double endTime, double jitter = 0, int seed = 1, double start = 10, MidiClockSlave? s = null)
    {
        s ??= new MidiClockSlave();
        var rnd = new Random(seed);
        double period = 60.0 / (bpm * 24), t = start;
        for (int i = 0; i < ticks; i++)
        {
            s.OnTick(t + (rnd.NextDouble() * 2 - 1) * jitter);
            t += period;
        }
        endTime = t;
        return s;
    }

    [Theory]
    [InlineData(60)]
    [InlineData(95.5)]
    [InlineData(120)]
    [InlineData(200)]
    public void SteadyClock_EstimatesTempoExactly(double bpm)
    {
        var s = Feed(bpm, 60, out _);
        Assert.Equal(bpm, s.Bpm, 0.01);
    }

    [Fact]
    public void NoEstimateBeforeAFewTicks()
    {
        var s = Feed(120, 4, out _);
        Assert.Equal(0, s.Bpm);
    }

    [Fact]
    public void JitteredClock_StaysWithinAFractionOfAPercent()
    {
        var s = Feed(120, 200, out _, jitter: 0.002, seed: 7);     // +-2 ms on a 20.8 ms tick
        Assert.InRange(s.Bpm, 118.5, 121.5);
    }

    [Fact]
    public void TempoChange_IsFollowedWithinAboutABeatOrTwo()
    {
        var s = Feed(100, 60, out double t);
        Assert.Equal(100, s.Bpm, 0.1);
        Feed(140, 60, out _, start: t, s: s);                      // two beats later
        Assert.Equal(140, s.Bpm, 0.5);
    }

    [Fact]
    public void DroppedTicks_DoNotDisturbTheEstimate_AndKeepTheTickIndexCounting()
    {
        var s = new MidiClockSlave();
        var indices = new List<int>();
        s.Tick += i => indices.Add(i);
        double period = 60.0 / (120 * 24), t = 5;
        for (int i = 0; i < 40; i++) { s.OnTick(t); t += period; }
        int before = indices[^1];
        t += 3 * period;                                            // 3 ticks lost
        s.OnTick(t); t += period;
        Assert.Equal(before + 4, indices[^1]);
        for (int i = 0; i < 30; i++) { s.OnTick(t); t += period; }
        Assert.Equal(120, s.Bpm, 0.3);
    }

    [Fact]
    public void Dropout_LongerThanTheTimeout_RaisesLostOnce_WhileRunning_AndRecovers()
    {
        var s = new MidiClockSlave();
        int lost = 0, stopped = 0;
        s.Lost += () => lost++;
        s.Stopped += () => stopped++;
        s.OnStart(0);
        double t = 1;
        Feed(120, 30, out t, start: t, s: s);
        Assert.True(s.Running);
        Assert.False(s.CheckTimeout(t + 0.2));
        Assert.True(s.CheckTimeout(t + 1.0));
        Assert.False(s.CheckTimeout(t + 2.0));                      // only once
        Assert.Equal(1, lost);
        Assert.False(s.Running);
        Feed(90, 40, out _, start: t + 3, s: s);                    // the clock comes back at another tempo
        Assert.Equal(90, s.Bpm, 0.2);
        Assert.False(s.Running);                                    // needs a new Start / Continue
    }

    [Fact]
    public void Start_Stop_Continue_AndSongPosition()
    {
        var s = new MidiClockSlave();
        var log = new List<string>();
        var ticks = new List<int>();
        s.Started += () => log.Add("start");
        s.Stopped += () => log.Add("stop");
        s.Continued += p => log.Add("cont@" + p);
        s.Tick += i => ticks.Add(i);

        s.OnStart(0);
        s.OnTick(1.0);
        Assert.Equal(0, ticks[^1]);                                 // first tick after Start is tick 0
        for (int i = 1; i < 30; i++) s.OnTick(1.0 + i * 0.0208);
        Assert.Equal(29, ticks[^1]);
        s.OnStop(2);
        Assert.False(s.Running);
        s.OnStop(2.1);                                              // second stop: no second event

        s.OnSongPosition(8);                                        // 8 sixteenths = 2 beats = tick 48
        s.OnContinue(3);
        s.OnTick(3.5);
        Assert.Equal(48, ticks[^1]);
        Assert.True(s.Running);
        Assert.Equal(["start", "stop", "cont@8"], log);

        s.OnStart(4);                                               // Start resets the song position
        Assert.Equal(0, s.SongPosition);
    }
}

public class MidiClockMasterTests
{
    private static (HubRig rig, double seconds) Run(double bpm, int beats)
    {
        var r = new HubRig();
        r.Settings.OutputPorts = ["Out A"];
        r.Settings.TxClock = true;
        r.Hub.ApplySettings();
        r.Rig.Engine.SetGlobal(GlobalParamId.Bpm, (float)bpm);
        r.Rig.Seq.BpmMode = BpmMode.Global;
        r.Rig.Seq.Play();
        double sec = beats * 60.0 / bpm;
        r.Rig.RenderSeconds(sec, block: 256);
        r.Hub.PumpOutput();
        return (r, sec);
    }

    [Theory]
    [InlineData(60, 4)]
    [InlineData(100, 8)]
    [InlineData(120, 8)]
    [InlineData(173, 8)]
    public void SendsStartThen24TicksPerBeat(double bpm, int beats)
    {
        var (r, _) = Run(bpm, beats);
        using (r)
        {
            var sent = r.Out.Sent;
            Assert.Equal(MidiMessage.Start, sent[0].Status);
            int ticks = sent.Count(m => m.Status == MidiMessage.Clock);
            Assert.InRange(ticks, 24 * beats, 24 * beats + 1);     // the tick at t = 0 plus one every 1/24 beat
            Assert.Equal(1, sent.Count(m => m.Status == MidiMessage.Start));
        }
    }

    [Fact]
    public void Stop_SendsStop_AndTicksCease()
    {
        var (r, _) = Run(120, 4);
        using (r)
        {
            r.Rig.Seq.Stop();
            r.Rig.RenderSeconds(0.3);
            r.Hub.PumpOutput();
            int idx = r.Out.Sent.FindIndex(m => m.Status == MidiMessage.Stop);
            Assert.True(idx > 0);
            Assert.DoesNotContain(r.Out.Sent.Skip(idx), m => m.Status == MidiMessage.Clock);
            Assert.Equal(1, r.Out.Sent.Count(m => m.Status == MidiMessage.Stop));
        }
    }

    [Fact]
    public void TxClockOff_SendsNothing()
    {
        using var r = new HubRig();
        r.Settings.OutputPorts = ["Out A"];
        r.Hub.ApplySettings();
        r.Rig.Seq.Play();
        r.Rig.RenderSeconds(1);
        r.Hub.PumpOutput();
        Assert.DoesNotContain(r.Out.Sent, m => m.IsRealtime);
    }

    [Fact]
    public void TicksFollowTempoChanges()
    {
        using var r = new HubRig();
        r.Settings.OutputPorts = ["Out A"];
        r.Settings.TxClock = true;
        r.Hub.ApplySettings();
        r.Rig.Seq.BpmMode = BpmMode.Global;
        r.Rig.Engine.SetGlobal(GlobalParamId.Bpm, 60);
        r.Rig.Seq.Play();
        r.Rig.RenderSeconds(2);                      // 2 beats at 60 -> ~48 ticks
        r.Hub.PumpOutput();
        int a = r.Out.Sent.Count(m => m.Status == MidiMessage.Clock);
        r.Rig.Engine.SetGlobal(GlobalParamId.Bpm, 120);
        r.Rig.RenderSeconds(2);                      // 4 beats at 120 -> ~96 ticks
        r.Hub.PumpOutput();
        int b = r.Out.Sent.Count(m => m.Status == MidiMessage.Clock) - a;
        Assert.InRange(a, 47, 50);
        Assert.InRange(b, 94, 98);
    }
}

public class MidiClockSlaveSequencerTests
{
    /// <summary>Renders <paramref name="seconds"/> while delivering a synthetic external 24 ppqn clock to the hub (timestamps = rendered time).</summary>
    private static void RunWithClock(HubRig r, double bpm, double seconds, ref double nextTick, bool sendClock = true)
    {
        double end = r.Rig.Rendered / (double)SeqRig.Fs + seconds;
        double period = 60.0 / (bpm * 24);
        while (r.Rig.Rendered / (double)SeqRig.Fs < end - 1e-9)
        {
            double blockEnd = r.Rig.Rendered / (double)SeqRig.Fs + 256.0 / SeqRig.Fs;
            while (sendClock && nextTick < blockEnd)
            {
                r.Time = nextTick;
                r.In(MidiMessage.Realtime(MidiMessage.Clock));
                nextTick += period;
            }
            r.Rig.Render(256);
        }
    }

    private static HubRig External()
    {
        var r = new HubRig();
        r.Settings.ClockSource = MidiClockSource.Midi;
        r.Hub.ApplySettings();
        r.Rig.Seq.BpmMode = BpmMode.Global;
        return r;
    }

    [Fact]
    public void Tempo_Follows_TheExternalClock()
    {
        using var r = External();
        double next = 0;
        RunWithClock(r, 133, 2, ref next);
        Assert.Equal(133, r.Rig.Engine.Parameters.Get(GlobalParamId.Bpm), 0.2);
        Assert.Equal(133, r.Hub.ExternalBpm!.Value, 0.1);
        RunWithClock(r, 90, 3, ref next);
        Assert.Equal(90, r.Rig.Engine.Parameters.Get(GlobalParamId.Bpm), 0.5);
        Assert.True(r.Rig.Seq.FollowsExternalClock);
    }

    [Fact]
    public void LocalPlay_DoesNotStart_ItOnlyArms_AndStartsOnTheNextBeatTick()
    {
        using var r = External();
        r.Rig.Seq.SetStepNote(0, 0, 60);
        double next = 0;
        RunWithClock(r, 120, 1, ref next);
        r.Rig.Seq.Play();
        r.Rig.Render(256);
        Assert.False(r.Rig.Seq.IsPlaying);
        RunWithClock(r, 120, 0.6, ref next);              // > one beat (0.5 s): a beat tick arrives
        Assert.True(r.Rig.Seq.IsPlaying);
    }

    [Fact]
    public void Start_StartsOnTheFirstTick_StopStops()
    {
        using var r = External();
        r.Rig.Seq.SetStepNote(0, 0, 60);
        double next = 0;
        RunWithClock(r, 120, 0.5, ref next);
        Assert.False(r.Rig.Seq.IsPlaying);
        r.Time = next;
        r.In(MidiMessage.Realtime(MidiMessage.Start));
        double t0 = r.Rig.Rendered;
        RunWithClock(r, 120, 0.3, ref next);
        Assert.True(r.Rig.Seq.IsPlaying);
        var started = r.Rig.Of(SeqTapKind.Started).Single();
        Assert.InRange(started.Sample - t0, 0, 3 * 256);             // within a few audio blocks of the Start
        Assert.Single(r.Rig.Of(SeqTapKind.NoteOn, 0), e => e.Sample >= started.Sample);   // step 1 plays right at the start
        r.In(MidiMessage.Realtime(MidiMessage.Stop));
        r.Rig.Render(512);
        Assert.False(r.Rig.Seq.IsPlaying);
    }

    [Fact]
    public void Steps_StayLockedToTheExternalClock_OverManyBars()
    {
        using var r = External();
        r.Rig.Seq.SetTrackLength(0, 16);
        for (int i = 0; i < 16; i += 4) r.Rig.Seq.SetStepNote(0, i, 60);
        double next = 0;
        RunWithClock(r, 100, 0.3, ref next);
        r.In(MidiMessage.Realtime(MidiMessage.Start));
        RunWithClock(r, 100, 10, ref next);
        var steps = r.Rig.Of(SeqTapKind.Step, 0);
        Assert.True(steps.Count >= 40);
        // 16th at 100 BPM = 0.15 s: every step stays within ~1 block of its exact grid position
        double stepLen = 60.0 / 100 / 4 * SeqRig.Fs;
        long first = steps[0].Sample;
        for (int i = 0; i < steps.Count; i++)
            Assert.InRange(Math.Abs(steps[i].Sample - (first + i * stepLen)), 0, 700);
    }

    [Fact]
    public void ClockDropout_StopsTheTransport()
    {
        using var r = External();
        r.Rig.Seq.SetStepNote(0, 0, 60);
        double next = 0;
        RunWithClock(r, 120, 0.3, ref next);
        r.In(MidiMessage.Realtime(MidiMessage.Start));
        RunWithClock(r, 120, 1, ref next);
        Assert.True(r.Rig.Seq.IsPlaying);
        double last = r.Time;
        r.Hub.Poll(last + 0.3);
        r.Rig.Render(256);
        Assert.True(r.Rig.Seq.IsPlaying);                // short gap: keep going
        r.Hub.Poll(last + 1.0);
        r.Rig.Render(256);
        Assert.False(r.Rig.Seq.IsPlaying);               // clock lost
    }

    [Fact]
    public void ContinueWithSongPosition_ResumesAtThatPosition()
    {
        using var r = External();
        r.Rig.Seq.SetTrackLength(0, 16);
        for (int i = 0; i < 16; i++) r.Rig.Seq.SetStepNote(0, i, 40 + i);
        double next = 0;
        RunWithClock(r, 120, 0.3, ref next);
        r.In(MidiMessage.SongPositionPointer(8));       // 8 sixteenths -> step 9 (index 8)
        r.In(MidiMessage.Realtime(MidiMessage.Continue));
        RunWithClock(r, 120, 0.2, ref next);
        var first = r.Rig.Of(SeqTapKind.Step, 0).First();
        Assert.Equal(8, first.Step);
    }

    [Fact]
    public void ClockFromAnotherPort_IsIgnored_WhenAPortIsSelected()
    {
        using var r = new HubRig();
        r.Settings.ClockSource = MidiClockSource.Midi;
        r.Settings.ClockInputPort = HubRig.Iac;
        r.Settings.InputPorts = [HubRig.Keys, HubRig.Iac];
        r.Hub.ApplySettings();
        for (int i = 0; i < 30; i++) { r.Time = i * 0.02; r.In(MidiMessage.Realtime(MidiMessage.Clock), HubRig.Keys); }
        Assert.Equal(0, r.Hub.ExternalClock!.Bpm);
        for (int i = 0; i < 30; i++) { r.Time = 1 + i * 0.02; r.In(MidiMessage.Realtime(MidiMessage.Clock), HubRig.Iac); }
        Assert.True(r.Hub.ExternalClock!.Bpm > 0);
    }

    [Fact]
    public void InternalSource_IgnoresIncomingClock()
    {
        using var r = new HubRig();
        r.Hub.ApplySettings();
        r.In(MidiMessage.Realtime(MidiMessage.Start));
        for (int i = 0; i < 30; i++) { r.Time = i * 0.02; r.In(MidiMessage.Realtime(MidiMessage.Clock)); }
        r.Rig.Render(256);
        Assert.False(r.Rig.Seq.IsPlaying);
        Assert.False(r.Rig.Seq.FollowsExternalClock);
        Assert.Null(r.Hub.ExternalBpm);
    }
}

public class MidiPortsThruAndSensingTests
{
    [Fact]
    public void DefaultInputs_AreTheLaunchkeyPorts_OutputsNone()
    {
        using var r = new HubRig();
        r.Hub.ApplySettings();
        Assert.Equal([HubRig.Daw, HubRig.Keys], r.Hub.OpenInputs.OrderBy(x => x).ToArray());
        Assert.Empty(r.Hub.OpenOutputs);
        Assert.Equal(3, r.Hub.AvailableInputs.Count());
    }

    [Fact]
    public void NoLaunchkey_NoInputs()
    {
        using var r = new HubRig(f => { f.Ports.Clear(); f.AddIn(HubRig.Iac); });
        r.Hub.ApplySettings();
        Assert.Empty(r.Hub.OpenInputs);
    }

    [Fact]
    public void MultipleSelectedInputs_AllFeedTheRouter_AndPortsFollowHotplug()
    {
        using var r = new HubRig();
        r.Settings.InputPorts = [HubRig.Iac, HubRig.Keys, "Gone Port"];
        r.Hub.ApplySettings();
        Assert.Equal([HubRig.Iac, HubRig.Keys], r.Hub.OpenInputs.OrderBy(x => x).ToArray());
        r.Factory.Inputs[HubRig.Iac].Raise(MidiMessage.NoteOn(0, 61, 90));
        r.Factory.Inputs[HubRig.Keys].Raise(MidiMessage.NoteOn(0, 62, 90));
        Assert.Equal(2, r.Notes.Count);

        var iac = r.Factory.Inputs[HubRig.Iac];
        r.Factory.Ports.RemoveAll(p => p.Name == HubRig.Iac);     // unplugged
        r.Hub.Rescan();
        Assert.True(iac.Disposed);
        Assert.False(iac.HasHandler);
        Assert.Equal([HubRig.Keys], r.Hub.OpenInputs.ToArray());
        r.Factory.AddIn(HubRig.Iac);                              // plugged in again
        r.Hub.Rescan();
        Assert.Equal(2, r.Hub.OpenInputs.Count);
    }

    [Fact]
    public void PitchBend_GoesToTheEngine()
    {
        using var r = new HubRig();
        r.Hub.ApplySettings();
        r.In(MidiMessage.PitchBend(0, 16383));                    // must not throw; engine queue accepts it
        r.Rig.Render(256);
    }

    [Fact]
    public void ControlChange_IsRaised_WithSource()
    {
        using var r = new HubRig();
        r.Hub.ApplySettings();
        var got = new List<ControllerCc>();
        r.Hub.ControlChange += got.Add;
        r.In(MidiMessage.Cc(2, 21, 99), HubRig.Daw, ControllerSource.Daw);
        Assert.Equal([new ControllerCc(ControllerSource.Daw, 2, 21, 99)], got);
    }

    [Fact]
    public void Thru_ForwardsChannelMessages_ButNotRealtimeNorDawPort()
    {
        using var r = new HubRig();
        r.Settings.OutputPorts = ["Out A"];
        r.Settings.Thru = true;
        r.Hub.ApplySettings();
        r.In(MidiMessage.NoteOn(3, 60, 100));
        r.In(MidiMessage.Cc(3, 74, 10));
        r.In(MidiMessage.PitchBend(3, 9000));
        r.In(MidiMessage.Realtime(MidiMessage.Clock));
        r.In(MidiMessage.NoteOn(0, 61, 100), HubRig.Daw, ControllerSource.Daw);
        r.Hub.PumpOutput();
        Assert.Equal([MidiMessage.NoteOn(3, 60, 100), MidiMessage.Cc(3, 74, 10), MidiMessage.PitchBend(3, 9000)], r.Out.Sent);
    }

    [Fact]
    public void Thru_Off_ForwardsNothing()
    {
        using var r = new HubRig();
        r.Settings.OutputPorts = ["Out A"];
        r.Hub.ApplySettings();
        r.In(MidiMessage.NoteOn(3, 60, 100));
        r.Hub.PumpOutput();
        Assert.Empty(r.Out.Sent);
    }

    [Fact]
    public void KeyboardNotes_GoOutOnTheLayerOutputChannels_ButMidiInputIsNotEchoed()
    {
        using var r = new HubRig();
        r.Settings.OutputPorts = ["Out A"];
        r.Settings.OutChannels = [0, 6, 0, 0];
        r.Hub.ApplySettings();
        r.SelectLayer(1);
        r.Router.NoteOn(NoteSource.Ui, 64, 100);
        r.Router.NoteOff(NoteSource.Ui, 64);
        r.In(MidiMessage.NoteOn(0, 70, 100));                      // from a MIDI input: not echoed without THRU
        r.Hub.PumpOutput();
        Assert.Equal([MidiMessage.NoteOn(5, 64, 100), MidiMessage.NoteOff(5, 64)], r.Out.Sent);
    }

    [Fact]
    public void SequencerNotes_GoOut_OnTheLayerChannels()
    {
        using var r = new HubRig();
        r.Settings.OutputPorts = ["Out A"];
        r.Settings.LayerChannels = [0, 7, 0, 0];
        r.Hub.ApplySettings();
        r.Rig.Seq.SetStepNote(1, 0, 67, 90);
        r.Rig.Seq.Play();
        r.Rig.RenderSeconds(0.5);
        r.Hub.PumpOutput();
        Assert.Contains(MidiMessage.NoteOn(6, 67, 90), r.Out.Sent);
        Assert.Contains(MidiMessage.NoteOff(6, 67), r.Out.Sent);
    }

    [Fact]
    public void TxCc_KnobMove_SendsTheMappedCc_OnlyWhenEnabled_AndOnlyOnChange()
    {
        using var r = new HubRig();
        r.Settings.OutputPorts = ["Out A"];
        r.Hub.ApplySettings();
        r.Hub.NotifyKnobChanged("Cutoff", 0.5);
        r.Hub.PumpOutput();
        Assert.Empty(r.Out.Sent);                                   // TX.CC off

        r.Settings.TxCc = true;
        int cc = r.Map.Find("Cutoff")!.Cc;
        r.Hub.NotifyKnobChanged("Cutoff", 1.0);
        r.Hub.NotifyKnobChanged("Cutoff", 1.0);                     // unchanged: no repeat
        r.Hub.NotifyKnobChanged("Cutoff", 0.0);
        r.Hub.NotifyKnobChanged("NoSuchTarget", 0.5);               // unmapped: nothing
        r.Hub.PumpOutput();
        Assert.Equal([MidiMessage.Cc(0, cc, 127), MidiMessage.Cc(0, cc, 0)], r.Out.Sent);
    }

    [Fact]
    public void TxCc_UsesTheSelectedLayersOutputChannel_ForLayerTargets()
    {
        using var r = new HubRig();
        r.Settings.OutputPorts = ["Out A"];
        r.Settings.TxCc = true;
        r.Settings.OutChannels = [0, 0, 11, 0];
        r.Hub.ApplySettings();
        r.SelectLayer(2);
        r.Hub.NotifyKnobChanged("Cutoff", 1.0);
        r.Hub.PumpOutput();
        Assert.Equal(10, r.Out.Sent.Single().Channel);
    }

    [Fact]
    public void ActiveSensing_Tx_SendsFeEvery300ms()
    {
        using var r = new HubRig();
        r.Settings.OutputPorts = ["Out A"];
        r.Settings.TxActiveSensing = true;
        r.Hub.ApplySettings();
        for (double t = 0; t <= 1.0; t += 0.05) r.Hub.Poll(t);
        int n = r.Out.Sent.Count(m => m.Status == MidiMessage.ActiveSensing);
        Assert.InRange(n, 3, 4);
        r.Settings.TxActiveSensing = false;
        r.Out.Sent.Clear();
        for (double t = 2; t <= 3; t += 0.05) r.Hub.Poll(t);
        Assert.Empty(r.Out.Sent);
    }

    [Fact]
    public void ActiveSensing_RxTimeout_ReleasesAllNotes_OnlyAfterASensingMessageWasSeen()
    {
        using var r = new HubRig();
        r.Settings.RxActiveSensing = true;
        r.Hub.ApplySettings();

        // never saw an FE: a quiet port must not release held notes
        r.Time = 0;
        r.In(MidiMessage.NoteOn(0, 60, 100));
        r.Hub.Poll(5);
        Assert.True(r.Router.NoteOff(NoteSource.Midi, 60) >= 0);

        r.Time = 10;
        r.In(MidiMessage.NoteOn(0, 62, 100));
        r.In(MidiMessage.Realtime(MidiMessage.ActiveSensing));
        r.Hub.Poll(10.2);
        Assert.True(r.Router.NoteOff(NoteSource.Midi, 62) >= 0);    // within the timeout: still held
        r.Router.NoteOn(NoteSource.Midi, 62, 100, 0);
        r.Hub.Poll(10.2);
        r.In(MidiMessage.Realtime(MidiMessage.ActiveSensing));      // renews
        r.Time = 10.3;
        r.In(MidiMessage.Realtime(MidiMessage.ActiveSensing));
        r.Hub.Poll(10.9);                                           // > 400 ms of silence -> all notes off
        Assert.Equal(-1, r.Router.NoteOff(NoteSource.Midi, 62));    // the router forgot the note (voices were released)
        Assert.Equal("All notes off", r.Hub.LastEvent);
    }

    [Fact]
    public void ActiveSensing_Rx_Disabled_DoesNothing()
    {
        using var r = new HubRig();
        r.Hub.ApplySettings();
        r.Time = 1;
        r.In(MidiMessage.NoteOn(0, 60, 100));
        r.In(MidiMessage.Realtime(MidiMessage.ActiveSensing));
        r.Hub.Poll(9);
        Assert.True(r.Router.NoteOff(NoteSource.Midi, 60) >= 0);
    }
}
