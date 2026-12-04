namespace Sambient.Dsp.Flux;

/// <summary>
/// One FLUXY source: a short mono instrument recording cut into <see cref="SliceCount"/> time slices, each with its own loop,
/// plus the band-limited mip levels the oscillator needs for upward transposition. Built by <see cref="FluxAnalyzer"/> on a
/// worker thread and IMMUTABLE afterwards, so one instance is shared by every voice and layer without synchronisation
/// (the same property <c>Wavetable</c> has). Nothing here is touched by the audio thread except read-only array access.
///
/// Layout. Every level has the same length and the same indexing: level k is the region low-passed to about 0.23 / 2^k of the
/// sample rate and stored at the FULL rate (not decimated), so the oscillator's cubic interpolator sees data that is far from
/// its Nyquist frequency and its images stay below -60 dB. Index <see cref="DataOffset"/> is the first frame of the analysed
/// region; <see cref="FrameCount"/> frames follow, then zeros (guard for the 4-point interpolator). Memory: 4 levels x 4 bytes
/// per frame (16 B/frame, 2 MB for a 4 s source, 4 MB for the 8 s maximum).
/// </summary>
public sealed class FluxSource
{
    /// <summary>Number of slices every source is cut into.</summary>
    public const int SliceCount = 256;
    /// <summary>Number of mip levels (0 = full rate, k = decimated by 2^k).</summary>
    public const int MipLevels = 4;
    /// <summary>Level-0 index of the first region frame (leading zeros guard the interpolator and the mip filters).</summary>
    public const int DataOffset = 16;
    /// <summary>Longest loop crossfade the oscillator can ask for, in seconds (LOOP = LONG); every slice window reserves it.</summary>
    public const double MaxFadeSeconds = 0.060;
    /// <summary>Number of loop settings (LOOP: 0 = SHORT, 1 = MED, 2 = LONG); every slice has one loop length and one gain per setting.</summary>
    public const int LoopSets = 3;
    /// <summary>Target loop length of each setting in seconds (pitched sources round to whole periods, very short sources cap them).</summary>
    public static readonly double[] LoopSeconds = [0.020, 0.150, 0.420];
    /// <summary>Loop crossfade length of each setting in seconds (SHORT 5 ms, MED 20 ms, LONG 60 ms).</summary>
    public static readonly double[] LoopFadeSeconds = [0.005, 0.020, 0.060];
    /// <summary>Natural attack: the source's own onset plays unchanged for this long (source seconds) ...</summary>
    public const double OnsetHoldSeconds = 0.080;
    /// <summary>... then crossfades into the scanned loop over this long (so the onset is gone after 200 ms of source time).</summary>
    public const double OnsetFadeSeconds = 0.120;
    /// <summary>Longest region a source keeps, in seconds.</summary>
    public const double MaxRegionSeconds = 8.0;

    internal readonly float[][] Mips;
    internal readonly int[] Starts;        // SliceCount + 1 entries (last = end of the region), level-0 indices, zero-crossing aligned
    internal readonly double[][] LoopTables;   // [LoopSets][SliceCount]: loop length of each slice in level-0 frames (see FluxAnalyzer)
    internal readonly float[][] GainTables;    // [LoopSets][SliceCount]: loudness-normalisation gain of each slice (global -3 dBFS peak gain included)
    internal readonly double OnsetHold, OnsetEnd;   // natural attack: level-0 frames from the region start (hold, then crossfade until end)
    internal double[] Loops => LoopTables[0];
    internal float[] Gains => GainTables[0];
    internal readonly float[] Over;        // peak overview for the UI (<see cref="OverviewLength"/> entries)

    /// <summary>Entries of <see cref="Overview"/>.</summary>
    public const int OverviewLength = 512;

    internal FluxSource(string id, string name, int sampleRate, float rootMidi, bool pitched, double periodFrames, int frameCount,
        float[][] mips, int[] starts, double[][] loopTables, float[][] gainTables, float[] overview, double onsetHold, double onsetEnd)
    {
        Id = id; Name = name; SampleRate = sampleRate; RootMidi = rootMidi; Pitched = pitched; PeriodFrames = periodFrames;
        FrameCount = frameCount; Mips = mips; Starts = starts; LoopTables = loopTables; GainTables = gainTables; Over = overview;
        OnsetHold = onsetHold; OnsetEnd = onsetEnd;
    }

    /// <summary>Stable identifier (factory: <c>F:BOW1</c>; user slots: <c>U:1</c>).</summary>
    public string Id { get; }
    /// <summary>Display name (at most 8 characters in the factory bank).</summary>
    public string Name { get; }
    /// <summary>Sample rate of the stored data (32000 for the factory bank and user imports).</summary>
    public int SampleRate { get; }
    /// <summary>MIDI pitch (fractional) at which the data plays back unchanged: detected, stored or user supplied; 60 for unpitched sources.</summary>
    public float RootMidi { get; }
    /// <summary>True when a stable pitch was detected: loops are whole numbers of periods and the loop crossfade is linear (coherent signals).</summary>
    public bool Pitched { get; }
    /// <summary>Detected period in level-0 frames, 0 for unpitched sources.</summary>
    public double PeriodFrames { get; }
    /// <summary>Frames of the analysed region (after the region trim).</summary>
    public int FrameCount { get; }

    /// <summary>Level-0 start index of each slice (<see cref="SliceCount"/> + 1 entries, the last is the end of the region).</summary>
    public ReadOnlySpan<int> SliceStarts => Starts;
    /// <summary>Loop length of each slice in level-0 frames for the SHORT setting (whole periods when pitched).</summary>
    public ReadOnlySpan<double> SliceLoops => Loops;
    /// <summary>Loop length of each slice in level-0 frames for LOOP setting <paramref name="set"/> (0 SHORT, 1 MED, 2 LONG).</summary>
    public ReadOnlySpan<double> SliceLoopsFor(int set) => LoopTables[set];
    /// <summary>Playback gain of each slice for the SHORT setting (loudness normalisation).</summary>
    public ReadOnlySpan<float> SliceGains => Gains;
    /// <summary>Playback gain of each slice for LOOP setting <paramref name="set"/>.</summary>
    public ReadOnlySpan<float> SliceGainsFor(int set) => GainTables[set];
    /// <summary>Natural-attack hold and end in level-0 frames from the region start (see <see cref="OnsetHoldSeconds"/>).</summary>
    public (double Hold, double End) Onset => (OnsetHold, OnsetEnd);
    /// <summary>Peak magnitude overview of the region, <see cref="OverviewLength"/> bins (for the slice view).</summary>
    public ReadOnlySpan<float> Overview => Over;
    /// <summary>The padded sample data of a mip level 0..3 (see the class remarks for the layout).</summary>
    public ReadOnlySpan<float> Data(int level) => Mips[level];
    /// <summary>Region length in seconds.</summary>
    public double Seconds => FrameCount / (double)SampleRate;

    /// <summary>Loop crossfade length in level-0 frames for <paramref name="seconds"/> (clamped to <see cref="MaxFadeSeconds"/>).</summary>
    public double FadeFrames(double seconds) => Math.Min(seconds, MaxFadeSeconds) * SampleRate;
}
