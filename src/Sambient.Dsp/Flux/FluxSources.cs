namespace Sambient.Dsp.Flux;

/// <summary>
/// The seam between the engine and wherever FLUXY sources live. The engine (<c>SynthLayer</c>) asks its provider for the selected
/// source (<c>ParamId.FluxSource</c>, 1-based: 1..12 factory, 13..20 user slots U1..U8) at the start of every render block while
/// the layer's structure is FLUX, and hands the reference to its voices; a sounding voice keeps the reference it started with.
///
/// Contract (audio thread): <see cref="Get"/> is called on the audio thread, so it must be wait-free: no locks, no I/O, no
/// allocation, no building. It returns the already built source or null ("no source": the layer then plays its sub oscillator
/// only). Loading and analysis happen elsewhere (worker thread) and publish the finished immutable <see cref="FluxSource"/> with a
/// reference exchange (<c>Volatile.Write</c> / <c>Interlocked.Exchange</c>). Stage 2 (FluxBank) implements this interface; the engine
/// has no other dependency on where the sources come from.
/// </summary>
public interface IFluxSourceProvider
{
    /// <summary>The built source for the 1-based <paramref name="index"/>, or null when it does not exist or is not built yet. Wait-free.</summary>
    FluxSource? Get(int index);
}

/// <summary>
/// Built-in stand-in provider used until the factory bank exists (and by tests that need no bank): every index returns the same
/// small synthetic tone, <see cref="Tone"/> (3 s, root C4, slowly evolving harmonic content so the slices differ). Built once per
/// process on the first access of this class (never on the audio thread: the engine constructor touches it).
/// </summary>
public sealed class BuiltInFluxProvider : IFluxSourceProvider
{
    /// <summary>The shared instance.</summary>
    public static readonly BuiltInFluxProvider Instance = new();

    /// <summary>The synthetic test source (root C4 = MIDI 60).</summary>
    public FluxSource Tone { get; }

    private BuiltInFluxProvider()
    {
        Tone = BuildTone();
    }

    /// <inheritdoc />
    public FluxSource? Get(int index) => Tone;

    /// <summary>Synthesises the test tone: 3 s at 32 kHz, harmonics of exactly 261.6256 Hz whose weights drift slowly.</summary>
    internal static float[] SynthesizeTone(int sampleRate = 32000, double seconds = 3.0, double hz = 261.6255653005986)
    {
        int n = (int)(seconds * sampleRate);
        var x = new float[n];
        const int partials = 14;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)sampleRate, u = t / seconds;
            double swell = Math.Min(1.0, t / 0.08);   // 80 ms attack
            double env = swell * (0.55 + 0.45 * Math.Cos(2.0 * Math.PI * u));
            double sum = 0;
            for (int k = 1; k <= partials; k++)
            {
                double bright = 0.5 + 0.5 * Math.Cos(2.0 * Math.PI * (u * (0.6 + 0.07 * k) + 0.11 * k));
                sum += Math.Sin(2.0 * Math.PI * hz * k * t) * bright / (k * (1.0 + 0.2 * k));
            }
            x[i] = (float)(sum * env);
        }
        return x;
    }

    private static FluxSource BuildTone()
    {
        var x = SynthesizeTone();
        if (!FluxAnalyzer.TryBuild(x, 32000, "B:TONE", "TEST", 60f, out var src, out var err) || src == null)
            throw new InvalidOperationException("built-in FLUX test tone failed to analyse: " + err);
        return src;
    }
}
