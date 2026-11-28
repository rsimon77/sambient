namespace Sambient.Audio;

/// <summary>
/// Single-producer / single-consumer ring buffer of stereo frames that carries the input device's audio to the engine. The producer is the
/// input stream's callback (<see cref="Write"/>), the consumer is the engine's audio callback (<see cref="Read"/>); the two streams run on
/// different clocks, so the consumer keeps a small jitter buffer: it does not start reading before <see cref="PrefillFrames"/> are queued,
/// answers an underrun with silence (and re-primes), and skips ahead when more than <see cref="HighWaterFrames"/> have piled up (clock
/// drift), so latency stays bounded. Lock-free and allocation-free after construction.
/// </summary>
public sealed class InputRing
{
    private readonly float[] _buf;
    private readonly int _mask;
    private long _w, _r;                 // frame counters; _w written by the producer, _r by the consumer
    private bool _primed;                // consumer-only
    private long _underruns, _overruns, _skips;

    public int CapacityFrames { get; }
    public int PrefillFrames { get; }
    public int HighWaterFrames { get; }

    /// <param name="capacityFrames">Rounded up to a power of two.</param>
    /// <param name="prefillFrames">Frames to accumulate before reading starts (0 = read as soon as a block is complete; used by offline tests).</param>
    /// <param name="highWaterFrames">When more than this is queued the consumer drops the oldest audio (default: capacity / 2).</param>
    public InputRing(int capacityFrames = 16384, int prefillFrames = 1536, int highWaterFrames = 0)
    {
        int cap = 256;
        while (cap < capacityFrames) cap <<= 1;
        CapacityFrames = cap;
        _mask = cap - 1;
        _buf = new float[cap * 2];
        PrefillFrames = Math.Clamp(prefillFrames, 0, cap / 2);
        HighWaterFrames = highWaterFrames > 0 ? Math.Min(highWaterFrames, cap) : cap / 2;
    }

    /// <summary>Frames currently queued.</summary>
    public int Available => (int)(Volatile.Read(ref _w) - Volatile.Read(ref _r));

    /// <summary>Blocks the consumer could not fill (it played silence).</summary>
    public long Underruns => Interlocked.Read(ref _underruns);
    /// <summary>Frames the producer had to drop because the ring was full.</summary>
    public long Overruns => Interlocked.Read(ref _overruns);
    /// <summary>Times the consumer skipped audio to catch up with the producer.</summary>
    public long Skips => Interlocked.Read(ref _skips);

    /// <summary>Producer: appends <paramref name="frames"/> interleaved stereo frames; returns how many fitted.</summary>
    public int Write(ReadOnlySpan<float> interleavedStereo, int frames)
    {
        long w = _w, r = Volatile.Read(ref _r);
        int free = CapacityFrames - (int)(w - r);
        int n = Math.Min(frames, free);
        if (n < frames) Interlocked.Add(ref _overruns, frames - n);
        int pos = (int)(w & _mask);
        int first = Math.Min(n, CapacityFrames - pos);
        interleavedStereo.Slice(0, first * 2).CopyTo(_buf.AsSpan(pos * 2, first * 2));
        if (n > first) interleavedStereo.Slice(first * 2, (n - first) * 2).CopyTo(_buf.AsSpan(0, (n - first) * 2));
        Volatile.Write(ref _w, w + n);
        return n;
    }

    /// <summary>
    /// Consumer: fills <paramref name="interleavedStereo"/> with <paramref name="frames"/> frames. Returns true when they are real input,
    /// false when silence was delivered (not primed yet, or underrun).
    /// </summary>
    public bool Read(Span<float> interleavedStereo, int frames)
    {
        long w = Volatile.Read(ref _w), r = _r;
        int avail = (int)(w - r);
        if (!_primed)
        {
            if (avail < Math.Max(PrefillFrames, frames)) { interleavedStereo.Slice(0, frames * 2).Clear(); return false; }
            _primed = true;
        }
        if (avail > HighWaterFrames)
        {
            int keep = Math.Max(frames, PrefillFrames);
            r = w - keep; avail = keep;
            Interlocked.Increment(ref _skips);
        }
        if (avail < frames)
        {
            Interlocked.Increment(ref _underruns);
            _primed = false;
            interleavedStereo.Slice(0, frames * 2).Clear();
            Volatile.Write(ref _r, r);
            return false;
        }
        int pos = (int)(r & _mask);
        int first = Math.Min(frames, CapacityFrames - pos);
        _buf.AsSpan(pos * 2, first * 2).CopyTo(interleavedStereo);
        if (frames > first) _buf.AsSpan(0, (frames - first) * 2).CopyTo(interleavedStereo.Slice(first * 2));
        Volatile.Write(ref _r, r + frames);
        return true;
    }
}
