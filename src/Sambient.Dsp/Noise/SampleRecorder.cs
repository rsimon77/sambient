namespace Sambient.Dsp.Noise;

/// <summary>Lifecycle of one recording.</summary>
public enum RecorderState
{
    /// <summary>Nothing armed (initial state, after a cancel).</summary>
    Idle = 0,
    /// <summary>Waiting for the AUTO-REC threshold (or for the next audio block when AUTO-REC is OFF).</summary>
    Armed = 1,
    /// <summary>Capturing into the preallocated buffer; <see cref="SampleRecorder.Progress"/> counts up to the maximum length.</summary>
    Recording = 2,
    /// <summary>Capture finished; the background worker resamples, crossfades, normalises and stores the sample.</summary>
    Processing = 3,
    /// <summary>The sample is in the slot (<see cref="SampleRecorder.LastSlot"/>); a new recording can be armed.</summary>
    Done = 4,
}

/// <summary>What to record and how to finish it.</summary>
/// <param name="Slot">Target slot 1..8.</param>
/// <param name="Processing">Name, loop crossfade (OFF / 1..4 s, EXP / LINE) and normalisation.</param>
/// <param name="AutoRecDb">AUTO-REC threshold in dBFS (-60..-20); null = OFF: recording starts immediately.</param>
/// <param name="MaxSeconds">Longest recording, 1..8 s (default 8).</param>
public sealed record SamplingOptions(int Slot, SampleProcessing Processing, float? AutoRecDb = null, float MaxSeconds = SampleDsp.MaxSeconds);

/// <summary>
/// Sampler for the NOISE slots (the hardware's SAMPLING function). <see cref="Process"/> is called by the engine on the audio thread
/// with the line input block (after the LINE IN gain / mono switch): it is lock-free and allocation-free and only copies into
/// buffers that <see cref="Arm"/> preallocated. A background worker (started by <see cref="Arm"/>) does the heavy part when the
/// capture is complete: resample to 32 kHz, bake the loop crossfade, normalise, then <see cref="NoiseBank.Set"/> and
/// <see cref="Completed"/>. State, progress and the result are readable from any thread without locks.
/// </summary>
public sealed class SampleRecorder
{
    private readonly int _rate;
    private readonly NoiseBank _bank;
    private readonly object _armLock = new();

    private float[]? _l, _r;
    private int _cap;
    private SamplingOptions? _opts;
    private float _thresh;            // linear threshold; 0 = start at once
    private int _state;               // RecorderState
    private int _frames;              // frames captured so far (written by the audio thread)
    private int _stopReq, _cancelReq, _gen;
    private SampleRecorderResult? _last;

    public SampleRecorder(int inputSampleRate, NoiseBank bank)
    {
        _rate = inputSampleRate; _bank = bank;
    }

    /// <summary>Raised on the worker thread when the finished sample has been stored in its slot.</summary>
    public event Action<SampleRecorderResult>? Completed;

    public RecorderState State => (RecorderState)Volatile.Read(ref _state);

    /// <summary>Capture progress 0..1 of the maximum length (0 while armed). 1 once the buffer is full or recording was stopped early.</summary>
    public float Progress
    {
        get
        {
            int cap = Volatile.Read(ref _cap);
            return cap <= 0 ? 0f : Math.Clamp(Volatile.Read(ref _frames) / (float)cap, 0f, 1f);
        }
    }

    /// <summary>Seconds captured so far.</summary>
    public float RecordedSeconds => Volatile.Read(ref _frames) / (float)_rate;

    /// <summary>The slot being recorded / last recorded.</summary>
    public int Slot => Volatile.Read(ref _opts)?.Slot ?? 0;

    /// <summary>Result of the last finished recording (null before the first one).</summary>
    public SampleRecorderResult? LastResult => Volatile.Read(ref _last);

    /// <summary>
    /// Arms a recording (non-RT; allocates the capture buffer the first time). Returns false when a recording is already armed, running
    /// or being processed. With AUTO-REC OFF the recording starts with the next audio block.
    /// </summary>
    public bool Arm(SamplingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.Slot < 1 || options.Slot > NoiseBank.SlotCount) throw new ArgumentOutOfRangeException(nameof(options));
        lock (_armLock)
        {
            var st = State;
            if (st is RecorderState.Armed or RecorderState.Recording or RecorderState.Processing) return false;
            int cap = (int)Math.Clamp(Math.Round(options.MaxSeconds * _rate), _rate, (double)SampleDsp.MaxSeconds * _rate);
            if (_l == null || _l.Length < cap) { _l = new float[cap]; _r = new float[cap]; }
            Volatile.Write(ref _cap, cap);
            Volatile.Write(ref _frames, 0);
            _stopReq = _cancelReq = 0;
            _thresh = options.AutoRecDb is { } db ? MathF.Pow(10f, Math.Clamp(db, -60f, -20f) * 0.05f) : 0f;
            Volatile.Write(ref _opts, options);
            Volatile.Write(ref _state, (int)RecorderState.Armed);
            int gen = ++_gen;
            var t = new Thread(() => Worker(gen)) { IsBackground = true, Name = "Sambient sampler", Priority = ThreadPriority.BelowNormal };
            t.Start();
            return true;
        }
    }

    /// <summary>Stops early: a running recording is finished with what was captured so far; an armed one is cancelled.</summary>
    public void Stop() => Volatile.Write(ref _stopReq, 1);

    /// <summary>Throws the capture away (armed or recording).</summary>
    public void Cancel() => Volatile.Write(ref _cancelReq, 1);

    // ---------------------------------------------------------------- audio thread

    /// <summary>Feeds one block of (post-gain) line input. Audio thread: no locks, no allocation.</summary>
    public void Process(ReadOnlySpan<float> l, ReadOnlySpan<float> r, int n)
    {
        int st = Volatile.Read(ref _state);
        if (st != (int)RecorderState.Armed && st != (int)RecorderState.Recording) return;
        if (Volatile.Read(ref _cancelReq) != 0) { Transition(st, RecorderState.Idle); return; }

        int start = 0;
        if (st == (int)RecorderState.Armed)
        {
            if (Volatile.Read(ref _stopReq) != 0) { Transition(st, RecorderState.Idle); return; }
            if (_thresh > 0f)
            {
                start = -1;
                for (int i = 0; i < n; i++)
                    if (MathF.Abs(l[i]) >= _thresh || MathF.Abs(r[i]) >= _thresh) { start = i; break; }
                if (start < 0) return;
            }
            Volatile.Write(ref _frames, 0);
            if (!Transition(st, RecorderState.Recording)) return;
        }

        var bl = _l!; var br = _r!;
        int have = _frames, cap = _cap;
        int take = Math.Min(n - start, cap - have);
        if (take > 0)
        {
            l.Slice(start, take).CopyTo(bl.AsSpan(have, take));
            r.Slice(start, take).CopyTo(br.AsSpan(have, take));
            have += take;
            Volatile.Write(ref _frames, have);
        }
        if (have >= cap || Volatile.Read(ref _stopReq) != 0) Transition((int)RecorderState.Recording, RecorderState.Processing);
    }

    private bool Transition(int from, RecorderState to) => Interlocked.CompareExchange(ref _state, (int)to, from) == from;

    // ---------------------------------------------------------------- worker (non-RT)

    private void Worker(int gen)
    {
        while (true)
        {
            var st = State;
            if (gen != Volatile.Read(ref _gen) || st == RecorderState.Idle) return;                 // cancelled
            if (st == RecorderState.Processing) break;
            if (Volatile.Read(ref _cancelReq) != 0 || (st == RecorderState.Armed && Volatile.Read(ref _stopReq) != 0))
            {
                if (Transition((int)st, RecorderState.Idle)) return;   // also works while the engine is not running
                continue;
            }
            Thread.Sleep(8);
        }
        var o = Volatile.Read(ref _opts)!;
        SampleRecorderResult res;
        try
        {
            int n = Volatile.Read(ref _frames);
            var l = _l!.AsSpan(0, n).ToArray();
            bool mono = _l.AsSpan(0, n).SequenceEqual(_r!.AsSpan(0, n));
            var r = mono ? l : _r!.AsSpan(0, n).ToArray();
            var s = SampleDsp.Build(l, r, _rate, o.Processing);
            _bank.Set(o.Slot, s);
            res = new SampleRecorderResult(o.Slot, s, null);
        }
        catch (Exception e)
        {
            res = new SampleRecorderResult(o.Slot, null, e.Message);
        }
        Volatile.Write(ref _last, res);
        Volatile.Write(ref _state, (int)RecorderState.Done);
        Completed?.Invoke(res);
    }
}

/// <summary>Outcome of a finished recording: the stored sample, or an error text.</summary>
public sealed record SampleRecorderResult(int Slot, NoiseSample? Sample, string? Error)
{
    public bool Ok => Sample != null;
}
