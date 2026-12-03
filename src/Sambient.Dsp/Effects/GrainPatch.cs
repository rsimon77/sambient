namespace Sambient.Dsp.Effects;

/// <summary>Grain window shape: raised cosine, flat-top (cosine-tapered) or an exponential decay (reversed for reverse grains: a swell).</summary>
public enum GrainWindow { Hann, Tukey, Exponential }

/// <summary>
/// Where a grain's random pitch interval comes from. FIXED: only the PITCH offset. OCTAVES: -12 / +12. FIFTHS: +7 / +12 / -5 / -12.
/// SCALE: random in-key intervals of the active chord mode scale (see <see cref="GrainFx.SetScale"/>).
/// </summary>
public enum GrainPitchMode { Fixed, Octaves, Fifths, Scale }

/// <summary>The underlying parameter a GRAIN A / GRAIN B macro link moves.</summary>
public enum GrainTarget { None, Size, Density, Position, Warp, Reverse, Spread, Pitch, PitchRand, Feedback }

/// <summary>
/// Fully resolved grain engine parameters. SIZE 10..500 ms; DENSITY = average number of overlapping grains (0.5..40; at most 32 play at once);
/// POSITION = how far back in the capture buffer grains may start (0 = right behind the write head, 1 = anywhere);
/// WARP = playback speed 0.25..2; REVERSE = probability of a reversed grain; SPREAD = stereo scatter 0..1;
/// PITCH = harmonize offset in semitones (-12..+12); PITCHRAND = probability that a grain also takes a random interval of the
/// <see cref="PitchMode"/> set; FEEDBACK = grain output fed back into the capture buffer (0..0.9); FREEZE = the patch holds the buffer.
/// </summary>
public readonly record struct GrainParams(
    float SizeMs, float Overlap, float Position, float Warp, float Reverse, float Spread,
    float PitchSemis, float PitchRand, GrainPitchMode PitchMode, GrainWindow Shape, float Feedback, bool Freeze = false)
{
    public static GrainParams Default => new(120f, 6f, 0.8f, 1f, 0f, 0.7f, 0f, 0f, GrainPitchMode.Fixed, GrainWindow.Hann, 0.1f);

    /// <summary>Clamps every field to its legal range (NaN becomes the default value).</summary>
    public GrainParams Clamped()
    {
        var d = Default;
        static float C(float v, float lo, float hi, float def) => float.IsNaN(v) ? def : Math.Clamp(v, lo, hi);
        return new GrainParams(C(SizeMs, 10f, 500f, d.SizeMs), C(Overlap, 0.5f, 40f, d.Overlap), C(Position, 0f, 1f, d.Position),
            C(Warp, 0.25f, 2f, 1f), C(Reverse, 0f, 1f, 0f), C(Spread, 0f, 1f, d.Spread), C(PitchSemis, -12f, 12f, 0f),
            C(PitchRand, 0f, 1f, 0f), Enum.IsDefined(PitchMode) ? PitchMode : GrainPitchMode.Fixed,
            Enum.IsDefined(Shape) ? Shape : GrainWindow.Hann, C(Feedback, 0f, 0.9f, 0.1f), Freeze);
    }

    private static readonly float LnSize = MathF.Log(50f), LnDens = MathF.Log(80f), LnWarp = MathF.Log(8f);

    internal static float ToNorm(GrainTarget t, in GrainParams p) => t switch
    {
        GrainTarget.Size => MathF.Log(p.SizeMs / 10f) / LnSize,
        GrainTarget.Density => MathF.Log(p.Overlap / 0.5f) / LnDens,
        GrainTarget.Position => p.Position,
        GrainTarget.Warp => MathF.Log(p.Warp / 0.25f) / LnWarp,
        GrainTarget.Reverse => p.Reverse,
        GrainTarget.Spread => p.Spread,
        GrainTarget.Pitch => (p.PitchSemis + 12f) / 24f,
        GrainTarget.PitchRand => p.PitchRand,
        GrainTarget.Feedback => p.Feedback / 0.9f,
        _ => 0f,
    };

    internal GrainParams WithNorm(GrainTarget t, float n)
    {
        n = Math.Clamp(n, 0f, 1f);
        return t switch
        {
            GrainTarget.Size => this with { SizeMs = 10f * MathF.Exp(n * LnSize) },
            GrainTarget.Density => this with { Overlap = 0.5f * MathF.Exp(n * LnDens) },
            GrainTarget.Position => this with { Position = n },
            GrainTarget.Warp => this with { Warp = 0.25f * MathF.Exp(n * LnWarp) },
            GrainTarget.Reverse => this with { Reverse = n },
            GrainTarget.Spread => this with { Spread = n },
            GrainTarget.Pitch => this with { PitchSemis = n * 24f - 12f },
            GrainTarget.PitchRand => this with { PitchRand = n },
            GrainTarget.Feedback => this with { Feedback = n * 0.9f },
            _ => this,
        };
    }
}

/// <summary>A macro link: the knob's deflection from its centre (-1..+1) moves the target by Amount (in normalized target units, -1..+1).</summary>
public readonly record struct GrainMacroLink(GrainTarget Target, float Amount);

/// <summary>
/// A grain patch: a short LCD name (at most 8 characters), the base parameters and the two macro knobs GRAIN A / GRAIN B, each moving up to
/// two underlying parameters around the patch values (knob centre = the patch as stored). Immutable; user patches replace a factory patch
/// of the same name (see <see cref="WithBase"/>, the macro links stay those of the factory patch).
/// </summary>
public sealed class GrainPatch
{
    public const int NameMax = 8;
    public string Name { get; }
    public GrainParams Base { get; }
    public GrainMacroLink A1 { get; }
    public GrainMacroLink A2 { get; }
    public GrainMacroLink B1 { get; }
    public GrainMacroLink B2 { get; }
    public bool IsFactory { get; }

    public GrainPatch(string name, in GrainParams p, GrainMacroLink a1, GrainMacroLink a2, GrainMacroLink b1, GrainMacroLink b2, bool isFactory = true)
    {
        name = (name ?? "").Trim().ToUpperInvariant();
        Name = name.Length > NameMax ? name[..NameMax] : name;
        Base = p.Clamped();
        A1 = a1; A2 = a2; B1 = b1; B2 = b2;
        IsFactory = isFactory;
    }

    /// <summary>Same name and macro links, new base parameters (a user patch stored over this one).</summary>
    public GrainPatch WithBase(in GrainParams p) => new(Name, p, A1, A2, B1, B2, isFactory: false);

    /// <summary>The effective parameters for macro positions 0..127 (63.5 = centre = the patch as stored).</summary>
    public GrainParams Resolve(float a127, float b127)
    {
        float a = Math.Clamp((float.IsNaN(a127) ? 63.5f : a127) / 63.5f - 1f, -1f, 1f);
        float b = Math.Clamp((float.IsNaN(b127) ? 63.5f : b127) / 63.5f - 1f, -1f, 1f);
        var p = Base;
        p = Apply(p, A1, a); p = Apply(p, A2, a);
        p = Apply(p, B1, b); p = Apply(p, B2, b);
        return p.Clamped();
    }

    private static GrainParams Apply(in GrainParams p, GrainMacroLink l, float dev)
        => l.Target == GrainTarget.None ? p : p.WithNorm(l.Target, GrainParams.ToNorm(l.Target, p) + l.Amount * dev);
}

/// <summary>The 16 factory grain patches (ordered as the TYPE stepper lists them) and the thread-safe patch bank the engine reads.</summary>
public static class GrainPatches
{
    public const int Count = 16;

    private static GrainMacroLink L(GrainTarget t, float a) => new(t, a);
    private static GrainParams P(float size, float overlap, float pos, float warp, float rev, float spread, float semis, float prand,
        GrainPitchMode mode, GrainWindow shape, float fb, bool freeze = false)
        => new(size, overlap, pos, warp, rev, spread, semis, prand, mode, shape, fb, freeze);

    private const GrainTarget Sz = GrainTarget.Size, De = GrainTarget.Density, Po = GrainTarget.Position, Wa = GrainTarget.Warp,
        Rv = GrainTarget.Reverse, Sp = GrainTarget.Spread, Pi = GrainTarget.Pitch, Pr = GrainTarget.PitchRand, Fb = GrainTarget.Feedback;
    private const GrainWindow H = GrainWindow.Hann, T = GrainWindow.Tukey, E = GrainWindow.Exponential;
    private const GrainPitchMode Fx = GrainPitchMode.Fixed, Oc = GrainPitchMode.Octaves, Fi = GrainPitchMode.Fifths, Sc = GrainPitchMode.Scale;

    /// <summary>A = density + size (more / bigger grains = thicker), B = the pitch / warp / position side, as noted per patch.</summary>
    public static readonly GrainPatch[] Factory =
    [
        // soft unpitched cloud: A thickens, B scatters the stereo image and the start positions
        new("CLOUD",   P(140, 6, 0.8f, 1, 0, 0.8f, 0, 0, Fx, H, 0.12f),       L(De, 0.45f), L(Sz, 0.30f), L(Sp, 0.35f), L(Po, 0.40f)),
        // octave-up shimmer: B adds random octave / fifth sparkle and a little warp
        new("SHIMMER", P(190, 5, 0.6f, 1, 0, 0.7f, 12, 0, Oc, H, 0.35f),       L(De, 0.40f), L(Sz, 0.25f), L(Pr, 0.60f), L(Wa, 0.10f)),
        // octave-down bloom: big slow grains, B walks the pitch up towards the unison and widens the stereo field
        new("OCT DWN", P(260, 4, 0.5f, 1, 0, 0.4f, -12, 0, Fx, H, 0.25f),      L(De, 0.40f), L(Sz, 0.25f), L(Pi, 0.50f), L(Sp, 0.40f)),
        // reverse swell: exponential window reversed = slow rise, abrupt end; B = how many grains play forwards instead
        new("RVSWELL", P(320, 3, 0.35f, 1, 1, 0.6f, 0, 0, Fx, E, 0.30f),       L(De, 0.40f), L(Sz, 0.30f), L(Rv, -0.60f), L(Wa, 0.20f)),
        // regular rhythmic repeats right behind the write head; A = repeat rate + length, B = reverse + position
        new("STUTTER", P(70, 2.2f, 0.0f, 1, 0, 0.2f, 0, 0, Fx, T, 0.20f),      L(De, 0.45f), L(Sz, 0.35f), L(Rv, 0.50f), L(Po, 0.30f)),
        // frozen pad: holds the capture; long grains from everywhere; B = octave/fifth shimmer and warp
        new("FROZEN",  P(380, 9, 1.0f, 1, 0, 1.0f, 0, 0.2f, Fi, H, 0, true),  L(De, 0.35f), L(Sz, 0.25f), L(Pr, 0.60f), L(Wa, 0.12f)),
        // short sparse specks everywhere: A = density + size, B = reverse + start range
        new("SCATTER", P(35, 3, 1.0f, 1, 0.3f, 1.0f, 0, 0, Fx, T, 0.15f),      L(De, 0.45f), L(Sz, 0.35f), L(Rv, 0.40f), L(Po, 0.30f)),
        // half-speed tape drag (an octave down with the speed): B = speed and a touch of reverse
        new("SLOWMO",  P(220, 4, 0.5f, 0.5f, 0.1f, 0.5f, 0, 0, Fx, H, 0.25f), L(De, 0.35f), L(Sz, 0.25f), L(Wa, 0.45f), L(Rv, 0.30f)),
        // harmonic halo: random fifths and octaves above and below
        new("FIFTHS",  P(180, 5, 0.7f, 1, 0, 0.8f, 0, 0.55f, Fi, H, 0.30f),   L(De, 0.40f), L(Sz, 0.30f), L(Pr, 0.45f), L(Sp, 0.30f)),
        // octave shimmer both ways (random up / down octaves)
        new("OCT RND", P(160, 5, 0.7f, 1, 0, 0.8f, 0, 0.7f, Oc, H, 0.25f),     L(De, 0.40f), L(Sz, 0.30f), L(Pr, 0.30f), L(Wa, 0.15f)),
        // random tones of the chord-mode scale: a self-playing harp of the input
        new("SCALE",   P(150, 4, 0.8f, 1, 0, 0.9f, 0, 0.8f, Sc, H, 0.30f),     L(De, 0.40f), L(Sz, 0.25f), L(Pr, 0.20f), L(Po, 0.30f)),
        // micro glitches: tiny grains, faster playback, half of them reversed
        new("GLITCH",  P(16, 3, 1.0f, 1.6f, 0.5f, 1.0f, 0, 0, Fx, T, 0.10f),  L(De, 0.50f), L(Sz, 0.40f), L(Wa, 0.40f), L(Rv, 0.40f)),
        // huge dense grains, slowly drifting: a washed-out smear with feedback
        new("SMEAR",   P(480, 12, 0.9f, 0.9f, 0.2f, 0.9f, 0, 0, Fx, H, 0.45f), L(De, 0.30f), L(Sz, 0.15f), L(Wa, 0.20f), L(Fb, 0.35f)),
        // rain: tiny pitched-up droplets, sparse
        new("RAIN",    P(14, 0.7f, 1.0f, 1, 0, 1.0f, 12, 0.3f, Oc, E, 0.05f), L(De, 0.60f), L(Sz, 0.30f), L(Pr, 0.50f), L(Sp, 0.20f)),
        // tide: slow, half reversed, slightly slowed grains that wash in and out
        new("TIDE",    P(300, 4, 0.7f, 0.75f, 0.5f, 0.8f, 0, 0, Fx, H, 0.30f), L(De, 0.35f), L(Sz, 0.30f), L(Rv, 0.50f), L(Wa, 0.30f)),
        // choir-like pad: a fifth above plus scale tones, very soft grains and a lot of feedback
        new("CHOIR",   P(340, 7, 0.6f, 1, 0, 1.0f, 7, 0.5f, Sc, H, 0.40f),     L(De, 0.35f), L(Sz, 0.25f), L(Pr, 0.50f), L(Pi, 0.30f)),
    ];

    public static GrainPatch Get(int index) => Factory[Math.Clamp(index, 0, Count - 1)];

    /// <summary>Index of the factory patch with this name (case-insensitive), or -1.</summary>
    public static int IndexOf(string? name)
    {
        string n = (name ?? "").Trim();
        for (int i = 0; i < Count; i++) if (string.Equals(Factory[i].Name, n, StringComparison.OrdinalIgnoreCase)) return i;
        return -1;
    }

    public static IReadOnlyList<string> Names { get; } = Factory.Select(p => p.Name).ToArray();
}

/// <summary>
/// The 16 patch slots the engine plays: the factory patches, individually replaceable by user patches. Writers (UI thread) swap an immutable
/// patch object; the audio thread reads it with a volatile read. No locks, no allocation on the audio thread.
/// </summary>
public sealed class GrainPatchBank
{
    private readonly GrainPatch[] _slots = (GrainPatch[])GrainPatches.Factory.Clone();

    public GrainPatch Get(int index) => Volatile.Read(ref _slots[Math.Clamp(index, 0, GrainPatches.Count - 1)]);
    public void Set(int index, GrainPatch patch) => Volatile.Write(ref _slots[Math.Clamp(index, 0, GrainPatches.Count - 1)], patch);
    public void ResetToFactory() { for (int i = 0; i < GrainPatches.Count; i++) Set(i, GrainPatches.Factory[i]); }
}
