namespace Sambient.Engine;

/// <summary>
/// Lock-free, allocation-free sample tap for the spectrum analyzer: a mono ring buffer that the audio thread fills and the UI thread
/// reads without ever blocking it. The writer publishes its running sample count after every block (release); a reader copies the
/// newest window and then re-reads the count (seqlock style): if the writer has lapped the copied region meanwhile, the copy is retried.
/// One writer (audio thread), any number of readers.
/// </summary>
public sealed class SpectrumTap
{
    /// <summary>Ring size (power of two); the largest window that can be read is <see cref="Capacity"/> minus one block.</summary>
    public const int Capacity = 16384;
    private const int Mask = Capacity - 1;

    private readonly float[] _ring = new float[Capacity];
    private long _written;

    /// <summary>Total number of samples written so far (acquire).</summary>
    public long Written => Volatile.Read(ref _written);

    /// <summary>Audio thread: appends a mono block (blocks longer than the ring keep only their tail).</summary>
    public void Write(ReadOnlySpan<float> mono)
    {
        if (mono.Length > Capacity) mono = mono.Slice(mono.Length - Capacity);
        long w = _written;                       // single writer: a plain read is fine
        int pos = (int)(w & Mask);
        int first = Math.Min(mono.Length, Capacity - pos);
        mono.Slice(0, first).CopyTo(_ring.AsSpan(pos));
        if (first < mono.Length) mono.Slice(first).CopyTo(_ring.AsSpan(0));
        Volatile.Write(ref _written, w + mono.Length);
    }

    /// <summary>Audio thread: writes silence (a stopped / switched tap).</summary>
    public void WriteSilence(int count)
    {
        long w = _written;
        for (int i = 0; i < count; i++) _ring[(int)((w + i) & Mask)] = 0f;
        Volatile.Write(ref _written, w + count);
    }

    /// <summary>
    /// UI thread: copies the newest <c>dest.Length</c> samples (oldest first) into <paramref name="dest"/>. Returns false if fewer than
    /// that many samples have been written yet (dest is then zero-filled at the start) - the data is still the newest available.
    /// </summary>
    public bool ReadLatest(Span<float> dest)
    {
        int n = dest.Length;
        if (n > Capacity / 2) throw new ArgumentOutOfRangeException(nameof(dest), "window too large");
        for (int attempt = 0; attempt < 4; attempt++)
        {
            long w1 = Volatile.Read(ref _written);
            long start = w1 - n;
            for (int i = 0; i < n; i++)
            {
                long idx = start + i;
                dest[i] = idx < 0 ? 0f : _ring[(int)(idx & Mask)];
            }
            long w2 = Volatile.Read(ref _written);
            if (w2 - start <= Capacity) return w1 >= n;     // the copied region was not overwritten while reading
        }
        return true;
    }
}
