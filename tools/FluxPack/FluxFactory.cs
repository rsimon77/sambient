using Sambient.Dsp.Flux;

namespace Sambient.FluxTool;

/// <summary>One factory source: how it is made and what the bank stores for it.</summary>
/// <summary>
/// <c>Root</c> is the stored root (unpitched sources: C4 = 60). <c>Pitched</c> is what <c>FluxAnalyzer</c> reports for the finished data (pinned by a test, the pack is
/// deterministic). <c>RootDetects</c> is false when the analyzer's detected root is legitimately not the stored one (DUST is a chord whose common fundamental is an octave below the stored root).
/// </summary>
public sealed record SourceSpec(string Id, string Name, string Technique, string Character, double Root, bool Pitched, Func<float[]> Render, bool RootDetects = true);

/// <summary>
/// The 12 FLUXY factory sources (design section 6). Every source is synthesised from code with a physical-model style generator and
/// a fixed seed, so <see cref="BuildEntries"/> is a pure function and the committed <c>factory.bin</c> is reproducible byte for byte.
/// The order and ids must equal <see cref="FluxBank.FactoryIds"/>.
/// </summary>
public static class FluxFactory
{
    private static float[] Bow1()
    {
        var p = new BowParams { Midi = 57, Seconds = 4.0, Seed = 101 };
        return Kit.Finish(Kit.Calibrate(s => StringModels.Bowed(p, s), Kit.Hz(p.Midi), 1.2, 3.0), 0.02);
    }

    private static float[] Bow2()
    {
        var p = new BowParams
        {
            Midi = 40, Seconds = 4.0, Beta = 0.09, Pressure = 0.85, MaxVel = 0.28, RosinNoise = 0.03, SpeedNoiseHz = 45, SpeedNoise = 0.22,
            VibDepth = 0.0018, Attack = 0.5, Release = 0.6, BridgePole = 0.5, BridgeGain = 0.95, OutLp = 6000, PressureSwell = 0.6,
            Body = [(110, 4, 6), (220, 5, 5), (900, 2, 3), (2400, 2, 2)], Seed = 102,
        };
        return Kit.Finish(Kit.Calibrate(s => StringModels.Bowed(p, s), Kit.Hz(p.Midi), 1.2, 3.0), 0.02);
    }

    private static float[] Pluck()
    {
        var p = new PluckParams { Midi = 55, Seconds = 4.0, T60 = 7.0, Damp = 0.30, PickPos = 0.18, Seed = 103 };
        return Kit.Finish(Kit.Calibrate(s => PluckModels.Plucked(p, s), Kit.Hz(p.Midi), 0.05, 0.6), 0.4);
    }

    private static float[] Harp()
    {
        var p = new PluckParams
        {
            Midi = 67, Seconds = 3.5, T60 = 7.0, Damp = 0.25, Stiff = -0.05, PickPos = 0.12, PickBright = 1.6, SecondGain = 0.35, SecondDetuneCents = 1.4,
            Noise = 0.01, BoardMix = 0.12, Seed = 104,
            Soundboard = [(250, 12, 8, 0.55), (410, 14, 7, 0.45), (640, 14, 6, 0.40), (910, 16, 6, 0.35), (1300, 16, 5, 0.30), (2000, 16, 4, 0.25)],
        };
        return Kit.Finish(Kit.Calibrate(s => PluckModels.Plucked(p, s), Kit.Hz(p.Midi), 0.05, 0.5), 0.4);
    }

    private static float[] Breath()
    {
        var p = new FluteParams { Midi = 69, Seconds = 3.5, PressureSwell = 0.3, Seed = 105 };
        return Kit.Finish(Kit.Calibrate(s => WindModels.Flute(p, s), Kit.Hz(p.Midi), 0.8, 2.6), 0.02);
    }

    private static float[] Reed()
    {
        var p = new ReedParams { Midi = 57, Seconds = 4.0, Pressure = 0.72, Attack = 0.5, Seed = 106 };
        return Kit.Finish(Kit.Calibrate(s => WindModels.Reed(p, s), Kit.Hz(p.Midi), 1.2, 3.2), 0.02);
    }

    private static float[] Bell() => Kit.Finish(ModalModels.Bell(4.0, 107), 0.5);
    private static float[] Glass() => Kit.Finish(ModalModels.Glass(4.0, 108), 0.02);
    private static float[] Choir() => Kit.Finish(VoiceModels.Choir(new VoiceParams { Midi = 57, Seconds = 4.0, Seed = 109 }), 0.02);
    private static float[] Vowel() => Kit.Finish(VoiceModels.VowelMorph(110), 0.02);
    private static float[] Tine() => Kit.Finish(ModalModels.Tine(3.5, 111), 0.5);

    /// <summary>Detuned pad chord (C, G, C one octave up) of three slowly swelling bowed strings plus a sparse impulse bed through resonators.</summary>
    private static float[] Dust()
    {
        const double Seconds = 4.0; int n = (int)(Seconds * Kit.Rate);
        (double midi, double cents, double start, double gain, ulong seed)[] voices =
            [(60, -7, 0.0, 1.0, 201), (67, 5, 0.6, 0.75, 202), (72, 9, 1.2, 0.55, 203)];
        var y = new double[n];
        foreach (var v in voices)
        {
            var p = new BowParams
            {
                Midi = v.midi, Seconds = Seconds, Pressure = 0.8, MaxVel = 0.12, Attack = 1.3, Release = 0.8, SwellDepth = 0.35,
                VibDepth = 0.0015, VibOnset = 1.5, BridgePole = 0.6, OutLp = 4800, Seed = v.seed, RosinNoise = 0.02,
            };
            double hz = Kit.Hz(v.midi) * Math.Pow(2, v.cents / 1200.0);
            var s = Kit.Calibrate(sc => StringModels.Bowed(p, sc, v.cents, v.start), hz, 1.8, 3.4);
            double rms = Math.Sqrt(s.Skip(n / 4).Select(q => q * q).Average());
            for (int i = 0; i < n; i++) y[i] += v.gain * s[i] / Math.Max(rms, 1e-9);
        }
        double strRms = Math.Sqrt(y.Skip(n / 3).Select(q => q * q).Average());
        // sparse impulse bed: random clicks ringing through three slightly wandering resonances (dust on a record, shimmering)
        var rng = new Rng(204);
        var res = new[] { Biquad.BandPass(Kit.Rate, 820, 14), Biquad.BandPass(Kit.Rate, 1750, 16), Biquad.BandPass(Kit.Rate, 3150, 18) };
        var bed = new double[n];
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)Kit.Rate;
            double imp = rng.Next() < 20.0 / Kit.Rate ? rng.Gauss() * 3.0 : 0.0;
            double s = 0; foreach (var r in res) s += r.Tick(imp);
            bed[i] = s * Kit.Ramp(t, 0.1, 1.0);
        }
        double bedRms = Math.Sqrt(bed.Select(q => q * q).Average());
        for (int i = 0; i < n; i++) y[i] += 0.28 * strRms * bed[i] / Math.Max(bedRms, 1e-9);
        return Kit.Finish(y, 0.02);
    }

    /// <summary>The 12 sources in slot order (1..12).</summary>
    public static readonly IReadOnlyList<SourceSpec> Specs =
    [
        new("F:BOW1", "BOW1", "bowed-string waveguide with stick-slip friction table, bow swell, rosin noise, vibrato drift", "slow warm bowed swell", 57, true, Bow1),
        new("F:BOW2", "BOW2", "bowed-string waveguide, long string, high bow force, noise-modulated bow speed, low body resonances", "low bowed, bright scrape", 40, true, Bow2),
        new("F:PLUCK", "PLUCK", "extended Karplus-Strong: damping loop, dispersion all-pass, fractional-delay all-pass, pick comb, two polarisations", "plucked string, long decay", 55, true, Pluck),
        new("F:HARP", "HARP", "Karplus-Strong with a brighter loop, short pluck position and soundboard modal resonators", "fingered harp-like", 67, true, Harp),
        new("F:BREATH", "BREATH", "waveguide flute: bore and jet delays, cubic jet nonlinearity, breath noise, slow pressure swell", "breathy flute", 69, true, Breath),
        new("F:REED", "REED", "single-reed waveguide (clarinet-like): inverting bore reflection, reed table, slow pressure ramp", "soft reed / harmonium swell", 57, true, Reed),
        new("F:BELL", "BELL", "modal synthesis: 12 inharmonic modes with own decays, detuned doublets, strike noise burst", "inharmonic metal bell (C4 default)", 60, false, Bell),
        new("F:GLASS", "GLASS", "modal synthesis: high-Q mode pairs excited by friction noise that swells in per mode", "glass-harmonica sweep", 72, true, Glass),
        new("F:CHOIR", "CHOIR", "source-filter: four detuned harmonic sources with vibrato, jitter and shimmer through an 'ah' formant filter, breath noise", "voice-like 'ah' cluster", 57, true, Choir),
        new("F:VOWEL", "VOWEL", "the same source-filter with formants gliding a -> o -> u along the source", "sung-like vowel morph", 52, true, Vowel),
        new("F:TINE", "TINE", "modal cantilever tine (fundamental doublet + 6.27x bar mode), hammer thump, asymmetric pickup nonlinearity", "electric tine / e-piano", 57, true, Tine),
        new("F:DUST", "DUST", "three detuned bowed-waveguide voices (root, fifth, octave) with slow swells plus a sparse impulse bed through resonators", "detuned pad chord with grain (C4 default)", 60, true, Dust, RootDetects: false),
    ];

    /// <summary>Renders every source (in parallel; each is deterministic) and returns the pack entries and the float renders.</summary>
    public static (List<FluxPackEntry> Entries, float[][] Audio) Build(string? only = null)
    {
        var specs = Specs.Where(s => only == null || s.Name.Equals(only, StringComparison.OrdinalIgnoreCase)).ToList();
        var audio = new float[specs.Count][];
        Parallel.For(0, specs.Count, i => audio[i] = specs[i].Render());
        var entries = new List<FluxPackEntry>();
        for (int i = 0; i < specs.Count; i++)
            entries.Add(new FluxPackEntry(specs[i].Id, specs[i].Name, (float)specs[i].Root, Kit.Rate, Kit.ToPcm(audio[i])));
        return (entries, audio);
    }

    public static byte[] BuildPack() => FluxPackFormat.Write(Build().Entries);
}
