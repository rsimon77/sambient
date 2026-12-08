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
        // violin: bow glides from close to the bridge (bright, scratchy) to a mellow position, vibrato, hiss, bridge hill and body resonances
        var p = new BowParams
        {
            Midi = 57, Seconds = 5.0, Beta = 0.10, BetaEnd = 0.15, Seed = 101, Hiss = 0.5, RosinNoise = 0.022, VibHz = 5.7, VibDepth = 0.0055, VibOnset = 0.6,
            Attack = 0.22, OutLp = 10500, Body = [(275, 4, 4), (460, 5, 4), (700, 3, 2), (2200, 2, 6), (3300, 1.5, 12), (4800, 1.5, 8)],
        };
        return Kit.Finish(Kit.Calibrate(s => StringModels.Bowed(p, s), Kit.Hz(p.Midi), 1.2, 3.5), 0.02);
    }

    private static float[] Bow2()
    {
        // cello: long string, heavy bow, noise-modulated bow speed, bow glides towards the bridge (mellow to bright and scrapy), low chest resonances
        var p = new BowParams
        {
            Midi = 40, Seconds = 5.0, Beta = 0.13, BetaEnd = 0.068, Pressure = 0.85, MaxVel = 0.28, RosinNoise = 0.03, SpeedNoiseHz = 45, SpeedNoise = 0.22, Hiss = 0.35,
            VibHz = 4.6, VibDepth = 0.003, VibOnset = 1.0, Attack = 0.5, Release = 0.6, BridgePole = 0.5, BridgeGain = 0.95, OutLp = 5600, PressureSwell = 0.6,
            Body = [(98, 4, 8), (190, 5, 6), (400, 3, 3), (1000, 2.5, 3), (2400, 2, 2)], Seed = 102,
        };
        return Kit.Finish(Kit.Calibrate(s => StringModels.Bowed(p, s), Kit.Hz(p.Midi), 1.2, 3.5), 0.02);
    }

    private static float[] Pluck()
    {
        // guitar-like: bright picked string, re-plucked three times with different pick positions (bridge sparkle, neck mellow), woody body
        var p = new PluckParams
        {
            Midi = 55, Seconds = 5.0, T60 = 6.0, Damp = 0.14, PickPos = 0.12, PickBright = 0.30, Seed = 103, BoardMix = 0.6, OutLp = 8000,
            Replucks = [(1.15, 0.30, 0.65, 0.8), (2.3, 0.07, 0.25, 0.9), (3.5, 0.21, 0.5, 0.7)],
            Soundboard = [(100, 8, 10, 0.4), (200, 10, 8, 0.3), (400, 8, 4, 0.2), (1100, 8, 3, 0.15)],
        };
        return Kit.Finish(Kit.Calibrate(s => PluckModels.Plucked(p, s), Kit.Hz(p.Midi), 0.05, 0.6), 0.4);
    }

    private static float[] Harp()
    {
        // harp: very bright fingered string near its end, plucked again, sympathetic strings and a sparkling soundboard
        var p = new PluckParams
        {
            Midi = 67, Seconds = 4.0, T60 = 7.0, Damp = 0.08, Stiff = -0.03, PickPos = 0.22, PickBright = 0.30, PickShape = 0.55, SecondGain = 0.35, SecondDetuneCents = 1.4,
            Noise = 0.02, BoardMix = 0.2, OutLp = 9500, Seed = 104,
            Replucks = [(1.4, 0.18, 0.3, 0.8), (2.7, 0.26, 0.35, 0.7)],
            Sympathetic = [(Kit.Hz(74), 0.5, 3.5), (Kit.Hz(71), 0.45, 3.5), (Kit.Hz(79), 0.4, 3.0), (Kit.Hz(86), 0.3, 2.5), (Kit.Hz(83), 0.3, 2.5)],
            Soundboard = [(250, 12, 8, 0.55), (410, 14, 7, 0.45), (640, 14, 6, 0.40), (910, 16, 6, 0.35), (1300, 16, 5, 0.30), (2000, 16, 4, 0.25), (3200, 16, 5, 0.3), (4800, 16, 4, 0.25)],
        };
        return Kit.Finish(Kit.Calibrate(s => PluckModels.Plucked(p, s), Kit.Hz(p.Midi), 0.05, 0.5), 0.4);
    }

    private static float[] Breath()
    {
        var p = new BreathParams { Midi = 69, Seconds = 4.5, Seed = 105 };
        return Kit.Finish(WindModels.Breath(p), 0.02);
    }

    private static float[] Reed()
    {
        var p = new ReedParams { Midi = 57, Seconds = 4.5, Pressure = 0.98, PressureStart = 0.66, BorePole = 0.86, BorePoleEnd = 0.38, Attack = 0.35, OutLp = 4600, Noise = 0.006, Seed = 106 };
        return Kit.Finish(Kit.Calibrate(s => WindModels.Reed(p, s), Kit.Hz(p.Midi), 1.2, 3.6), 0.02);
    }

    private static float[] Bell() => Kit.Finish(ModalModels.Bell(5.0, 107), 0.5);
    private static float[] Glass() => Kit.Finish(ModalModels.Glass(5.0, 108), 0.02);
    private static float[] Choir() => Kit.Finish(VoiceModels.Choir(new VoiceParams
    {
        Midi = 57, Seconds = 5.0, Seed = 109,
        DetuneCents = [-24, -14, -4, 6, 15, 26], Onset = [0.0, 0.07, 0.15, 0.22, 0.33, 0.45], FormantShift = [0.95, 0.98, 1.0, 1.02, 1.05, 1.08],
        Attack = 0.7, VibHz = 5.3, VibDepth = 0.0055, Jitter = 0.0016, Shimmer = 0.07, Breath = 0.05, TiltHz = 300, Brilliance = 0.0,
        Vowel = t => Formants.Lerp(Formants.Oo, Formants.Oh, 0.5 - 0.5 * Math.Cos(2 * Math.PI * t / 5.0)),     // "ooh" breathing slowly into "oh" and back
    }), 0.02);
    private static float[] Vowel() => Kit.Finish(VoiceModels.VowelMorph(110), 0.02);
    private static float[] Tine() => Kit.Finish(ModalModels.Tine(4.0, 111), 0.5);

    /// <summary>Detuned pad chord (C, G, C one octave up) of three slowly swelling bowed strings plus a crackling impulse bed through resonators.</summary>
    private static float[] Dust()
    {
        const double Seconds = 5.0; int n = (int)(Seconds * Kit.Rate);
        (double midi, double cents, double start, double gain, ulong seed)[] voices =
            [(60, -7, 0.0, 1.0, 201), (67, 5, 0.7, 0.75, 202), (72, 9, 1.4, 0.55, 203)];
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
        for (int i = 0; i < n; i++) y[i] += 0.45 * strRms * bed[i] / Math.Max(bedRms, 1e-9);
        return Kit.Finish(y, 0.02);
    }

    /// <summary>The 12 sources in slot order (1..12).</summary>
    public static readonly IReadOnlyList<SourceSpec> Specs =
    [
        new("F:BOW1", "BOW1", "violin: bowed-string waveguide with stick-slip friction table, bow gliding from the bridge (bright, scratchy) to a mellow position, vibrato, bow hiss, violin body and bridge-hill resonances", "bright violin, scratchy to mellow", 57, true, Bow1),
        new("F:BOW2", "BOW2", "cello: bowed-string waveguide, long string, high bow force, noise-modulated bow speed, bow gliding towards the bridge, hiss, low chest resonances", "low cello, mellow to bright and scrapy", 40, true, Bow2),
        new("F:PLUCK", "PLUCK", "guitar: extended Karplus-Strong (damping loop, dispersion and fractional-delay all-pass, pick comb, two polarisations), re-plucked three times at different pick positions, woody body resonances", "plucked guitar, re-plucked, long decay", 55, true, Pluck),
        new("F:HARP", "HARP", "harp: Karplus-Strong with a triangular pluck shape and a very light loop damping, re-plucked, five sympathetic strings and a sparkling soundboard", "bright harp with sympathetic shimmer", 67, true, Harp),
        new("F:BREATH", "BREATH", "flute: additive harmonic tone whose upper harmonics grow with the blowing pressure (airy whisper to bright tone), vibrato, jitter, strong jet noise with flutter, noise ringing at the pipe resonances, chiff", "breathy flute, whisper to tone", 69, true, Breath),
        new("F:REED", "REED", "clarinet: single-reed waveguide (inverting bore reflection, reed table), pressure rising from soft to buzzy while the bore reflection brightens, tremolo", "clarinet, odd harmonics, soft to buzzy", 57, true, Reed),
        new("F:BELL", "BELL", "modal synthesis: 12 inharmonic modes with own decays, detuned doublets, strike noise burst", "inharmonic metal bell (C4 default)", 60, false, Bell),
        new("F:GLASS", "GLASS", "rubbed glass: six slightly stretched bowl modes as beating pairs, each with its own slow amplitude wander, friction noise ringing at every mode, upper modes entering one after another", "rubbed glass, beating and shimmering", 72, true, Glass),
        new("F:CHOIR", "CHOIR", "source-filter: six detuned singers (vibrato, jitter, shimmer, staggered entrances) through a dark vowel filter that breathes between \"ooh\" and \"oh\", aspiration noise", "dark choir \"ooh\", wide chorus", 57, false, Choir),
        new("F:VOWEL", "VOWEL", "source-filter duet with strong vibrato and a bright tilt: formants glide ee -> eh -> ah -> oh -> oo along the source", "sung vowel morph ee to oo", 52, true, Vowel),
        new("F:TINE", "TINE", "modal cantilever tine: fundamental doublet, bell-like upper partials that ring on, hammer thump and bark, tremolo, asymmetric pickup nonlinearity", "electric tine with bell overtones and tremolo", 57, true, Tine),
        new("F:DUST", "DUST", "three detuned bowed-waveguide voices (root, fifth, octave) with slow swells plus a crackling impulse bed through resonators", "detuned pad chord with grain (C4 default)", 60, true, Dust, RootDetects: false),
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
