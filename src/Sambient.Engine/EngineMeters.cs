namespace Sambient.Engine;

/// <summary>The points of the signal flow that have a level meter (see <see cref="EngineMeters"/>).</summary>
public enum MeterId
{
    Layer1, Layer2, Layer3, Layer4,     // each layer after mute (before the sends)
    SendReverb, SendShimmer,            // the send buses feeding the reverb
    ReverbWet,                          // reverb / shimmer return
    FxOut,                              // right after the master FX (independent of PRE / POST routing)
    PatternOut,                         // right after the pattern level
    VolumeOut,                          // after the master volume, before the soft clipper
    SendGrain,                          // the grain send bus
    GrainOut,                           // grain return (after its mix level)
}

/// <summary>
/// Lock-free peak meters at the main points of the signal flow, for the FX chain view. The audio thread folds the peak of every chunk
/// into a running maximum (<see cref="Note"/>) and publishes once per <c>Render</c> call with a gentle decay (<see cref="EndBlock"/>);
/// any thread reads <see cref="Peak"/>. No allocation, no locks: a handful of float writes per block.
/// </summary>
public sealed class EngineMeters
{
    public const int Count = 12;
    private const float DecayPerBlock = 0.9f;
    private readonly float[] _run = new float[Count], _held = new float[Count];
    private readonly float[] _pub = new float[Count];

    /// <summary>Audio thread: folds a sample magnitude into the running maximum of the current block.</summary>
    internal void Note(MeterId id, float magnitude)
    {
        if (magnitude > _run[(int)id]) _run[(int)id] = magnitude;
    }

    /// <summary>Audio thread: folds the peak of a stereo pair of buffers.</summary>
    internal void Note(MeterId id, ReadOnlySpan<float> l, ReadOnlySpan<float> r)
    {
        float m = _run[(int)id];
        for (int i = 0; i < l.Length; i++)
        {
            float a = MathF.Abs(l[i]), b = MathF.Abs(r[i]);
            if (a > m) m = a;
            if (b > m) m = b;
        }
        _run[(int)id] = m;
    }

    /// <summary>Audio thread, once per <c>Render</c>: applies the decay and publishes.</summary>
    internal void EndBlock()
    {
        for (int i = 0; i < Count; i++)
        {
            float v = Math.Max(_run[i], _held[i] * DecayPerBlock);
            if (float.IsNaN(v)) v = 0f;
            _held[i] = v; _run[i] = 0f;
            Volatile.Write(ref _pub[i], v);
        }
    }

    /// <summary>Any thread: the published peak (linear, 0 = silence, about 1 = full scale) of a meter point.</summary>
    public float Peak(MeterId id) => Volatile.Read(ref _pub[(int)id]);
}
