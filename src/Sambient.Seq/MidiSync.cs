namespace Sambient.Seq;

/// <summary>
/// What the sequencer sends towards MIDI OUT (implemented by the MIDI hub). Called on the AUDIO thread: implementations must
/// be allocation-free and non-blocking (enqueue only).
/// </summary>
public interface ISeqMidiSink
{
    void NoteOn(int layer, int note, int velocity);
    void NoteOff(int layer, int note);
    /// <summary>The sequencer killed every voice (STOP): send all-notes-off.</summary>
    void AllNotesOff();
    /// <summary>One 24 ppqn clock tick (only while TX.CK is on and the transport runs).</summary>
    void ClockTick();
    void ClockStart();
    void ClockStop();
}

/// <summary>
/// A pluggable external transport: tempo + start/stop + a 24 ppqn tick stream. <see cref="Sequencer.AttachExternalClock"/>
/// makes the sequencer follow one. Events are raised on the caller's (MIDI) thread and must be cheap; they never touch the audio
/// thread directly (the sequencer forwards them through its lock-free command queue).
/// </summary>
public interface ITransportSource
{
    /// <summary>Smoothed tempo estimate in BPM (raised when it moved by more than ~0.05 BPM).</summary>
    event Action<double>? TempoChanged;
    /// <summary>Every clock tick; the argument is the tick index since the last Start / song position (24 per beat).</summary>
    event Action<int>? Tick;
    event Action? Started;
    /// <summary>Continue; the argument is the song position in MIDI beats (16ths).</summary>
    event Action<int>? Continued;
    event Action? Stopped;
    /// <summary>The clock vanished while running (no tick for the timeout period).</summary>
    event Action? Lost;
    /// <summary>Current tempo estimate (0 while unknown).</summary>
    double Bpm { get; }
    bool Running { get; }
}

/// <summary>
/// Follows an external MIDI clock (24 ppqn + Start/Stop/Continue/SPP). Feed it with <c>OnTick/OnStart/...</c> and a timestamp in
/// seconds (any monotonic clock, injected so tests use synthetic time).
///
/// Tempo: the period is measured over a sliding window of <see cref="WindowTicks"/> ticks (one beat by default) using the
/// cumulative tick count, so per-tick jitter averages out (error ~ jitter / window), and a tempo change is followed with a lag of
/// about half the window. A gap that is a whole number of periods (dropped ticks) is counted as that many ticks instead of
/// corrupting the estimate. A gap longer than <see cref="TimeoutSeconds"/> while running raises <see cref="Lost"/>
/// (via <see cref="CheckTimeout"/>), which stops the follower; the estimate re-converges when ticks come back.
/// </summary>
public sealed class MidiClockSlave : ITransportSource
{
    public const int TicksPerBeat = 24;
    private readonly double[] _times;
    private readonly long[] _idx;
    private int _head, _count;
    private long _cum;                  // cumulative tick count (includes inferred dropped ticks)
    private double _lastT = double.NaN, _prevDt = double.NaN;
    private double _bpm, _reported;
    private int _tickIndex;
    private bool _running;
    private int _songPos;

    public int WindowTicks { get; }
    public double TimeoutSeconds { get; set; } = 0.6;
    public double Bpm => _bpm;
    public bool Running => _running;
    /// <summary>Song position pointer in MIDI beats (16ths), as last received.</summary>
    public int SongPosition => _songPos;
    /// <summary>Tick index within the current run (24 per beat).</summary>
    public int TickIndex => _tickIndex;
    public double LastTickTime => _lastT;

    public event Action<double>? TempoChanged;
    public event Action<int>? Tick;
    public event Action? Started;
    public event Action<int>? Continued;
    public event Action? Stopped;
    public event Action? Lost;

    public MidiClockSlave(int windowTicks = TicksPerBeat)
    {
        WindowTicks = Math.Clamp(windowTicks, 6, 96);
        _times = new double[WindowTicks + 1];
        _idx = new long[WindowTicks + 1];
    }

    public void OnTick(double t)
    {
        int n = 1;
        double dt = double.NaN;
        if (!double.IsNaN(_lastT))
        {
            dt = t - _lastT;
            if (dt > TimeoutSeconds || dt <= 0) { ResetEstimate(); dt = double.NaN; }   // long gap (clock restarted) or a bogus timestamp
            else if (_bpm > 0 && !double.IsNaN(_prevDt) && Math.Abs(dt - _prevDt) > _prevDt * 0.15)
            {
                // A gap that is a whole multiple of the established period after a normal gap = dropped ticks. (A tempo jump gives
                // repeated equal gaps, which fails the "after a normal gap" test from the second tick on and is simply followed.)
                double period = 60.0 / (_bpm * TicksPerBeat);
                int k = (int)Math.Round(dt / period);
                if (k >= 2 && k <= 16 && Math.Abs(dt - k * period) < period * 0.35) n = k;
            }
        }
        _prevDt = n > 1 ? dt / n : dt;
        _lastT = t;
        _cum += n;
        Push(t, _cum);
        Estimate();
        _tickIndex += n;
        Tick?.Invoke(_tickIndex);         // also while not running: an armed "wait for the next beat" start needs them
    }

    public void OnStart(double t)
    {
        _songPos = 0; _tickIndex = -1;       // the first tick after Start is tick 0
        _running = true;
        Started?.Invoke();
    }

    public void OnContinue(double t)
    {
        _tickIndex = _songPos * 6 - 1;
        _running = true;
        Continued?.Invoke(_songPos);
    }

    public void OnStop(double t)
    {
        if (!_running) return;
        _running = false;
        Stopped?.Invoke();
    }

    /// <summary>Song position pointer: <paramref name="midiBeats"/> sixteenth notes from the start (14-bit).</summary>
    public void OnSongPosition(int midiBeats) => _songPos = Math.Clamp(midiBeats, 0, 16383);

    /// <summary>Call periodically with the current time. Returns true when the clock was just declared lost.</summary>
    public bool CheckTimeout(double now)
    {
        if (double.IsNaN(_lastT) || now - _lastT <= TimeoutSeconds) return false;
        bool wasRunning = _running;
        ResetEstimate();
        _lastT = double.NaN; _prevDt = double.NaN;
        if (!wasRunning) return false;
        _running = false;
        Lost?.Invoke();
        return true;
    }

    private void ResetEstimate()
    {
        _head = _count = 0; _bpm = 0; _reported = 0;
    }

    private void Push(double t, long cum)
    {
        if (_count < _times.Length) { _times[_count] = t; _idx[_count] = cum; _count++; return; }
        _times[_head] = t; _idx[_head] = cum; _head = (_head + 1) % _times.Length;
    }

    private void Estimate()
    {
        if (_count < 7) return;                                  // need a few ticks before trusting the period
        int newest = (_head + _count - 1) % _times.Length, oldest = _head;
        double span = _times[newest] - _times[oldest];
        long ticks = _idx[newest] - _idx[oldest];
        if (span <= 0 || ticks <= 0) return;
        _bpm = 60.0 / (span / ticks * TicksPerBeat);
        if (Math.Abs(_bpm - _reported) > 0.05) { _reported = _bpm; TempoChanged?.Invoke(_bpm); }
    }
}
