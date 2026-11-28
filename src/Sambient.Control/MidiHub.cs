using System.Diagnostics;
using Sambient.Engine;
using Sambient.Seq;

namespace Sambient.Control;

/// <summary>
/// Everything MIDI between the ports and the engine / sequencer: input from any number of ports, channel routing, program change,
/// pitch bend, THRU, MIDI OUT (keyboard + sequencer notes, CC transmit, PC transmit), clock master / slave, active sensing.
///
/// Threads: input handlers run on driver threads (<see cref="HandleInput"/>), the sequencer calls the <see cref="ISeqMidiSink"/> part
/// on the audio thread (enqueue only), and a worker thread (<see cref="Start"/>) drains the output queue and runs the timers
/// (<see cref="Poll"/>; tests call it directly with a synthetic clock, so no real port or thread is needed).
/// UI-facing state: <see cref="Settings"/> (edit, then call <see cref="ApplySettings"/> for ports / clock changes), the available and
/// open port lists, and the events below. Control-change messages are NOT interpreted here (MIDI learn / knob map / transport live
/// in the view-model): they are raised through <see cref="ControlChange"/>.
/// </summary>
public sealed class MidiHub : IDisposable, ISeqMidiSink, INoteListener
{
    public const double SensingIntervalSeconds = 0.3;
    public const double SensingTimeoutSeconds = 0.4;
    public const double RescanIntervalSeconds = 2.0;

    private readonly IMidiPortFactory _factory;
    private readonly NoteRouter _router;
    private readonly Func<AudioEngine> _engine;
    private readonly Func<Sequencer?> _seq;
    private readonly Func<double> _now;
    private readonly object _portLock = new();
    private readonly Dictionary<string, IMidiInputPort> _inputs = new();
    private readonly Dictionary<string, Action<MidiMessage>> _inputHandlers = new();
    private readonly Dictionary<string, IMidiOutputPort> _outputs = new();
    private volatile IMidiOutputPort[] _outList = [];
    private readonly MidiMsgQueue _out = new(4096);
    private MidiMap? _map;

    private MidiClockSlave? _slave;
    private Sequencer? _attached;
    private double _lastRx, _lastTxSense, _lastRescan;
    private volatile bool _sensingSeen;
    private int _lastTxProgram = -1, _lastRxProgram = -1;
    private readonly int[] _lastCc = new int[16 * 128];
    private Thread? _thread;
    private volatile bool _stop;
    private bool _disposed;

    public MidiSettings Settings { get; }

    /// <summary>All ports CoreMIDI reported at the last <see cref="Rescan"/>.</summary>
    public IReadOnlyList<MidiPortInfo> AvailablePorts { get; private set; } = [];
    public IEnumerable<MidiPortInfo> AvailableInputs => AvailablePorts.Where(p => p.Direction == MidiPortDirection.In);
    public IEnumerable<MidiPortInfo> AvailableOutputs => AvailablePorts.Where(p => p.Direction == MidiPortDirection.Out);
    /// <summary>Names of the inputs / outputs that are really open right now (selected AND present).</summary>
    public IReadOnlyList<string> OpenInputs { get { lock (_portLock) return _inputs.Keys.ToArray(); } }
    public IReadOnlyList<string> OpenOutputs { get { lock (_portLock) return _outputs.Keys.ToArray(); } }
    /// <summary>The external-clock follower while <see cref="MidiSettings.ClockSource"/> is MIDI (else null): BPM, running state.</summary>
    public MidiClockSlave? ExternalClock => _slave;
    /// <summary>Tempo to display: the external estimate while following an external clock, else null.</summary>
    public double? ExternalBpm => _slave is { Bpm: > 0 } s ? s.Bpm : null;
    /// <summary>The Launchkey ports found at the last rescan (for the status line).</summary>
    public LaunchkeyPorts Launchkey { get; private set; } = LaunchkeyPorts.None;

    // ---- events (raised on the MIDI driver thread; marshal to the UI thread yourself)
    public event Action<ControllerCc>? ControlChange;
    public event Action<ControllerPressure>? ChannelPressure;
    /// <summary>A routed note from a MIDI input: (note, on). For the on-screen keyboard highlight.</summary>
    public event Action<int, bool>? NoteActivity;
    /// <summary>A program change selected a palette (bank 0..7, slot 0..15): refresh the palette UI.</summary>
    public event Action<int, int>? ProgramSelected;
    /// <summary>Raised after <see cref="Rescan"/> changed the port lists or the open ports.</summary>
    public event Action? PortsChanged;

    /// <summary>Last received message as text (diagnostics line).</summary>
    public string LastEvent { get; private set; } = "";

    public MidiHub(IMidiPortFactory factory, MidiSettings settings, NoteRouter router, Func<AudioEngine> engine, Func<Sequencer?> sequencer,
        MidiMap? map = null, Func<double>? clockSeconds = null)
    {
        _factory = factory; Settings = settings; _router = router; _engine = engine; _seq = sequencer; _map = map;
        var sw = Stopwatch.StartNew();
        _now = clockSeconds ?? (() => sw.Elapsed.TotalSeconds);
        Settings.Normalize();
        _router.ChannelResolver = (ch, sel) => Settings.LayerMask(ch, sel);
        _router.OutputListener = this;
    }

    /// <summary>The CC map used for TX.CC (knob target -> CC number).</summary>
    public void SetMap(MidiMap map) => _map = map;

    // ------------------------------------------------------------------ ports

    /// <summary>Re-lists the ports and (re)opens the selected inputs / outputs; closes selected ports that vanished.</summary>
    public void Rescan()
    {
        IReadOnlyList<MidiPortInfo> list;
        try { list = _factory.List(); } catch { return; }          // CoreMIDI hiccup: keep the previous state
        bool changed;
        lock (_portLock)
        {
            changed = !list.SequenceEqual(AvailablePorts);
            AvailablePorts = list;
            Launchkey = LaunchkeyMk3Detector.Detect(list);
            changed |= ReconcileLocked();
        }
        _lastRescan = _now();
        if (changed) PortsChanged?.Invoke();
    }

    /// <summary>Applies changed settings: ports, clock source, TX.CK, sequencer hookup. Call after editing <see cref="Settings"/> ports / clock.</summary>
    public void ApplySettings()
    {
        Settings.Normalize();
        Rescan();
        HookSequencer();
        PortsChanged?.Invoke();
    }

    /// <summary>The input names that are selected: the explicit list, or (default) the Launchkey MIDI + DAW inputs.</summary>
    public IReadOnlyList<string> SelectedInputNames()
    {
        if (Settings.InputPorts != null) return Settings.InputPorts;
        var lk = Launchkey;
        return new[] { lk.MidiIn, lk.DawIn }.Where(n => n != null).Select(n => n!).ToArray();
    }

    private bool ReconcileLocked()
    {
        bool changed = false;
        var wantIn = SelectedInputNames().Where(n => AvailablePorts.Any(p => p.Direction == MidiPortDirection.In && p.Name == n)).ToHashSet();
        foreach (var name in _inputs.Keys.Where(n => !wantIn.Contains(n)).ToList())
        {
            var p = _inputs[name]; _inputs.Remove(name);
            if (_inputHandlers.Remove(name, out var h)) p.Received -= h;
            p.Dispose(); changed = true;
        }
        foreach (var name in wantIn.Where(n => !_inputs.ContainsKey(n)))
        {
            try
            {
                var p = _factory.OpenInput(name);
                if (p == null) continue;
                var src = LaunchkeyMk3Detector.ClassifyKind(name) == MidiPortKind.Daw ? ControllerSource.Daw : ControllerSource.Keys;
                Action<MidiMessage> h = m => HandleInput(name, src, m);
                p.Received += h;
                _inputs[name] = p; _inputHandlers[name] = h; changed = true;
            }
            catch { /* port busy / gone: retried at the next rescan */ }
        }

        var wantOut = Settings.OutputPorts.Where(n => AvailablePorts.Any(p => p.Direction == MidiPortDirection.Out && p.Name == n)).ToHashSet();
        foreach (var name in _outputs.Keys.Where(n => !wantOut.Contains(n)).ToList()) { _outputs[name].Dispose(); _outputs.Remove(name); changed = true; }
        foreach (var name in wantOut.Where(n => !_outputs.ContainsKey(n)))
        {
            try { if (_factory.OpenOutput(name) is { } o) { _outputs[name] = o; changed = true; } } catch { }
        }
        _outList = _outputs.Values.ToArray();
        return changed;
    }

    // ------------------------------------------------------------------ sequencer hookup (clock master / slave, sink)

    /// <summary>Hooks the current sequencer (call again whenever it is rebuilt): MIDI OUT sink, TX.CK, external clock, palette-change TX.</summary>
    public void HookSequencer()
    {
        var seq = _seq();
        if (!ReferenceEquals(seq, _attached))
        {
            if (_attached != null) _attached.PaletteChanged -= OnPaletteChanged;
            _attached = seq;
            if (seq != null) seq.PaletteChanged += OnPaletteChanged;
        }
        if (seq == null) return;
        seq.MidiSink = this;
        seq.TransmitClock = Settings.TxClock;
        if (Settings.ClockSource == MidiClockSource.Midi)
        {
            if (_slave == null) _slave = new MidiClockSlave();
            seq.AttachExternalClock(_slave);
        }
        else
        {
            _slave = null;
            seq.AttachExternalClock(null);
        }
    }

    private void OnPaletteChanged()
    {
        var s = _attached;
        if (s != null && s.CurrentBank >= 0) NotifyPaletteChanged(s.CurrentBank, s.CurrentSlot);
    }

    // ------------------------------------------------------------------ input

    private string? ClockPort()
    {
        if (Settings.ClockInputPort is { } p) return p;
        lock (_portLock)
            return _inputs.Keys.OrderBy(k => LaunchkeyMk3Detector.ClassifyKind(k) == MidiPortKind.Daw ? 1 : 0).ThenBy(k => k, StringComparer.Ordinal).FirstOrDefault();   // a DAW port rarely carries the clock
    }

    /// <summary>Handles one message from an input port (driver thread; public so tests can inject messages).</summary>
    public void HandleInput(string port, ControllerSource source, MidiMessage m)
    {
        double now = _now();
        _lastRx = now;
        if (m.Status == MidiMessage.ActiveSensing) { _sensingSeen = true; return; }

        if (m.Status >= 0xF0)
        {
            HandleSystem(port, m, now);
            return;
        }
        if (!m.IsChannelMessage) return;
        if (Settings.Thru && source == ControllerSource.Keys) Enqueue(m);

        int ch = m.Channel;
        switch (m.Kind)
        {
            case MidiMessage.NoteOnStatus when m.Data2 == 0:
            case MidiMessage.NoteOffStatus:
                if (source != ControllerSource.Keys) return;
                _router.NoteOff(NoteSource.Midi, m.Data1);
                LastEvent = $"Note off {m.Data1} (ch {ch + 1})";
                NoteActivity?.Invoke(m.Data1, false);
                break;
            case MidiMessage.NoteOnStatus:
                if (source != ControllerSource.Keys) return;
                int layer = _router.NoteOn(NoteSource.Midi, m.Data1, m.Data2, ch);
                LastEvent = $"Note on {m.Data1} vel {m.Data2} (ch {ch + 1}" + (layer >= 0 ? $" -> L{layer + 1})" : " ignored)");
                if (layer >= 0) NoteActivity?.Invoke(m.Data1, true);
                break;
            case MidiMessage.ControlChangeStatus:
                LastEvent = $"CC {m.Data1} = {m.Data2} ({source}, ch {ch + 1})";
                ControlChange?.Invoke(new ControllerCc(source, ch, m.Data1, m.Data2));
                break;
            case MidiMessage.PitchBendStatus:
                if (source == ControllerSource.Keys) _engine().PitchBend((m.Value14 - 8192) / 8192f);
                break;
            case MidiMessage.ChannelPressureStatus:
                ChannelPressure?.Invoke(new ControllerPressure(source, ch, m.Data1));
                break;
            case MidiMessage.ProgramChangeStatus:
                HandleProgramChange(ch, m.Data1);
                break;
        }
    }

    private void HandleSystem(string port, MidiMessage m, double now)
    {
        var slave = _slave;
        if (slave == null || Settings.ClockSource != MidiClockSource.Midi || port != ClockPort()) return;
        switch (m.Status)
        {
            case MidiMessage.Clock: slave.OnTick(now); break;
            case MidiMessage.Start: slave.OnStart(now); break;
            case MidiMessage.Continue: slave.OnContinue(now); break;
            case MidiMessage.Stop: slave.OnStop(now); break;
            case MidiMessage.SongPosition: slave.OnSongPosition(m.Value14); break;
        }
    }

    private void HandleProgramChange(int ch, int program)
    {
        LastEvent = $"Program {program} (ch {ch + 1})";
        if (!Settings.RxProgramChange || !Settings.AcceptsProgramChannel(ch)) return;
        var (bank, slot) = MidiSettings.PaletteOf(program);
        var seq = _seq();
        if (seq == null || bank > 7) return;
        _lastRxProgram = program;
        seq.SelectPalette(bank, slot);           // queued like any palette select while playing, immediate when stopped
        ProgramSelected?.Invoke(bank, slot);
    }

    // ------------------------------------------------------------------ output

    private void Enqueue(MidiMessage m) { if (_outList.Length > 0) _out.TryEnqueue(Pack(m)); }
    private static uint Pack(MidiMessage m) => (uint)(m.Status << 16 | m.Data1 << 8 | m.Data2);
    private static MidiMessage Unpack(uint v) => new((byte)(v >> 16), (byte)(v >> 8), (byte)v);

    /// <summary>Number of queued, not yet sent output messages.</summary>
    public int PendingOutput => _out.Count;

    /// <summary>Sends everything queued to all open outputs. Normally run by the worker thread; tests call it directly.</summary>
    public void PumpOutput()
    {
        var outs = _outList;
        while (_out.TryDequeue(out var v))
        {
            var m = Unpack(v);
            foreach (var o in outs) { try { o.Send(m); } catch { } }
        }
    }

    // keyboard notes (router OutputListener) -------------------------------------------------
    void INoteListener.NoteOn(int layer, int note, int velocity) => Enqueue(MidiMessage.NoteOn(Settings.OutChannel0(layer), note, Math.Max(1, velocity)));
    void INoteListener.NoteOff(int layer, int note) => Enqueue(MidiMessage.NoteOff(Settings.OutChannel0(layer), note));

    // sequencer notes + clock (audio thread) ---------------------------------------------------
    void ISeqMidiSink.NoteOn(int layer, int note, int velocity) => Enqueue(MidiMessage.NoteOn(Settings.OutChannel0(layer), note, Math.Max(1, velocity)));
    void ISeqMidiSink.NoteOff(int layer, int note) => Enqueue(MidiMessage.NoteOff(Settings.OutChannel0(layer), note));
    void ISeqMidiSink.AllNotesOff()
    {
        for (int l = 0; l < MidiChannels.Layers; l++) Enqueue(MidiMessage.Cc(Settings.OutChannel0(l), 123, 0));
    }
    void ISeqMidiSink.ClockTick() => Enqueue(MidiMessage.Realtime(MidiMessage.Clock));
    void ISeqMidiSink.ClockStart() => Enqueue(MidiMessage.Realtime(MidiMessage.Start));
    void ISeqMidiSink.ClockStop() => Enqueue(MidiMessage.Realtime(MidiMessage.Stop));

    /// <summary>TX.CC: a knob was moved by the user (not by MIDI). Sends its mapped CC; <paramref name="normalized"/> is 0..1.</summary>
    public void NotifyKnobChanged(string target, double normalized)
    {
        if (!Settings.TxCc || _outList.Length == 0 || _map?.Find(target) is not { } b) return;
        int ch = b.Channel is { } c ? c - 1
            : MidiTargets.IsLayerTarget(target) ? Settings.OutChannel0(SelectedLayer())
            : Settings.PatternChannel is >= 1 and <= 16 ? Settings.PatternChannel - 1 : 0;
        int value = (int)Math.Round(Math.Clamp(normalized, 0, 1) * 127);
        int key = ch * 128 + b.Cc;
        if (_lastCc[key] == value + 1) return;           // no change at 7-bit resolution
        _lastCc[key] = value + 1;
        Enqueue(MidiMessage.Cc(ch, b.Cc, value));
    }

    private int SelectedLayer() => _router.SelectedLayer;

    /// <summary>TX.PC: the palette changed (bank 0..7, slot 0..15). Not echoed when it came from a received program change.</summary>
    public void NotifyPaletteChanged(int bank, int slot)
    {
        int p = MidiSettings.ProgramOf(bank, slot);
        if (p == _lastTxProgram) return;
        _lastTxProgram = p;
        if (!Settings.TxProgramChange) return;
        if (p == _lastRxProgram) { _lastRxProgram = -1; return; }
        Enqueue(MidiMessage.Program(Settings.ProgramTxChannel0, p));
    }

    // ------------------------------------------------------------------ timers

    /// <summary>One timer tick at time <paramref name="now"/> (seconds): active sensing TX / RX, clock-loss detection, port rescan, output drain.</summary>
    public void Poll(double now)
    {
        if (Settings.TxActiveSensing && _outList.Length > 0 && now - _lastTxSense >= SensingIntervalSeconds)
        {
            _lastTxSense = now;
            Enqueue(MidiMessage.Realtime(MidiMessage.ActiveSensing));
        }
        if (Settings.RxActiveSensing && _sensingSeen && now - _lastRx > SensingTimeoutSeconds)
        {
            _sensingSeen = false;                       // fire once; re-armed by the next FE
            AllNotesOff();
        }
        _slave?.CheckTimeout(now);
        PumpOutput();
    }

    /// <summary>Releases every sounding note (router, voices, sustain) and the output side too.</summary>
    public void AllNotesOff()
    {
        _router.Clear();
        var e = _engine();
        e.AllNotesOff();
        e.Sustain(false);
        e.PitchBend(0f);
        LastEvent = "All notes off";
    }

    /// <summary>Starts the worker thread (output drain every ~1 ms, timers, 2 s port rescan).</summary>
    public void Start()
    {
        if (_thread != null) return;
        Rescan();
        HookSequencer();
        _thread = new Thread(() =>
        {
            while (!_stop)
            {
                double now = _now();
                try
                {
                    Poll(now);
                    if (now - _lastRescan >= RescanIntervalSeconds) Rescan();
                }
                catch { /* never let a port error kill the worker */ }
                Thread.Sleep(1);
            }
        }) { IsBackground = true, Name = "Sambient MIDI", Priority = ThreadPriority.AboveNormal };
        _thread.Start();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _stop = true;
        _thread?.Join(500);
        if (_attached != null) { _attached.PaletteChanged -= OnPaletteChanged; _attached.MidiSink = null; _attached.AttachExternalClock(null); }
        lock (_portLock)
        {
            foreach (var (name, p) in _inputs) { if (_inputHandlers.TryGetValue(name, out var h)) p.Received -= h; p.Dispose(); }
            foreach (var o in _outputs.Values) o.Dispose();
            _inputs.Clear(); _outputs.Clear(); _outList = [];
        }
        if (ReferenceEquals(_router.OutputListener, this)) _router.OutputListener = null;
    }
}

/// <summary>Bounded multi-producer / single-consumer lock-free queue of packed MIDI messages (audio thread, UI and MIDI threads produce).</summary>
internal sealed class MidiMsgQueue
{
    private struct Slot { public long Seq; public uint Value; }
    private readonly Slot[] _slots;
    private readonly long _mask;
    private long _tail, _head;

    public MidiMsgQueue(int capacity)
    {
        _slots = new Slot[capacity];
        _mask = capacity - 1;
        for (int i = 0; i < capacity; i++) _slots[i].Seq = i;
    }

    public int Count => (int)Math.Max(0, Volatile.Read(ref _tail) - Volatile.Read(ref _head));

    public bool TryEnqueue(uint v)
    {
        long pos = Volatile.Read(ref _tail);
        while (true)
        {
            ref Slot s = ref _slots[pos & _mask];
            long dif = Volatile.Read(ref s.Seq) - pos;
            if (dif == 0)
            {
                long prev = Interlocked.CompareExchange(ref _tail, pos + 1, pos);
                if (prev == pos) { s.Value = v; Volatile.Write(ref s.Seq, pos + 1); return true; }
                pos = prev;
            }
            else if (dif < 0) return false;          // full: drop (the pump is far behind)
            else pos = Volatile.Read(ref _tail);
        }
    }

    public bool TryDequeue(out uint v)
    {
        long pos = _head;
        ref Slot s = ref _slots[pos & _mask];
        if (Volatile.Read(ref s.Seq) - (pos + 1) < 0) { v = 0; return false; }
        v = s.Value;
        Volatile.Write(ref s.Seq, pos + _mask + 1);
        Volatile.Write(ref _head, pos + 1);
        return true;
    }
}
