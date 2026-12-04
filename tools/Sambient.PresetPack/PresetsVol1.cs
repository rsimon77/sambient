using Sambient.Dsp.Effects;
using Sambient.Engine;
using Sambient.Seq;

namespace Sambient.PackTool;

/// <summary>
/// "Sambient Presets Vol. 1": 30 original palettes (ambient, cinematic, relax, nature, downtempo, dreamy). One method per preset, the comment
/// above it describes the idea. Layers: 0..2 synth, 3 NOISE (sample slots 1 RAIN, 2 FIRE, 3 RMBL, 4 FRST, 5 SEA, 6 WIND, 7 WODS, 8 FLUT).
/// Step lengths are musical (a WHOLE step is one 4/4 bar); chord-mode layers get single "key" notes that the chord mapper expands, so the
/// notes written here are not always the sounding pitches (see <c>PresetAnalysis.KeyIssues</c>, which checks the expanded notes).
/// </summary>
internal static partial class PresetsVol1
{
    // aliases that keep the preset bodies short
    private const FilterType LP = FilterType.LowPass, HP = FilterType.HighPass, BP = FilterType.BandPass, FOff = FilterType.Off;
    private const StepNote Mx = StepNote.Maxima8_1, Lg = StepNote.Longa4_1, Tr = StepNote.Triple3_1, Br = StepNote.Breve2_1, Wh = StepNote.Whole1_1,
        Hf = StepNote.Half1_2, DQ = StepNote.DottedQuarter, Qt = StepNote.Quarter1_4, DE = StepNote.DottedEighth, HT = StepNote.HalfTriplet,
        E8 = StepNote.Eighth1_8, DS = StepNote.DottedSixteenth, QT = StepNote.QuarterTriplet, S16 = StepNote.Sixteenth1_16;
    private const Structure D1 = Structure.Drone1, D2 = Structure.Drone2, P1 = Structure.Pad1, P2 = Structure.Pad2, A1 = Structure.Atmos1;
    private const int C = 0, Db = 1, D = 2, Eb = 3, E = 4, F = 5, Fs = 6, G = 7, Ab = 8, A = 9, Bb = 10, B = 11;
    private const ChordVoicing Close = ChordVoicing.Close, Open = ChordVoicing.Open, Spread = ChordVoicing.Spread;

    private static readonly string[] PcNames = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"];

    /// <summary>Note name of a MIDI note ("F#3").</summary>
    private static string Nm(int midi) => PcNames[midi % 12] + (midi / 12 - 1);

    /// <summary>
    /// Key for a CHORD PAD style (9..16): chord <paramref name="chord"/> (0..3 of the 4-chord set) with colour row <paramref name="colour"/> (0 plain,
    /// 1 with 7th, 2 with 9th / colour tone), played around octave <paramref name="oct"/> of the scale root.
    /// </summary>
    private static string Pk(int root, int chord, int colour = 0, int oct = 3) => Nm(12 * (oct + 1) + root + chord + 4 * colour);

    private static PresetBuilder Mk(string name, string cat, string[] tags, int bpm, int root, ScaleType scale, ReverbType rv, int mix, string desc)
        {
        var (layers, pl) = CalibrationFor(name);
        return new(name, cat, desc, tags, bpm, root, scale, rv, mix, layers, pl);
    }

    private static string[] T(params string[] t) => t;

    public static PresetPack Build()
    {
        var pack = new PresetPack
        {
            Name = "Sambient Presets Vol. 1",
            Author = "Sambient",
            Description = "30 original ambient, cinematic, relax, nature, downtempo and dreamy pattern palettes that use all four layers, chord mode, GRAIN, "
                + "MIRAGE / SHIMMER reverbs and the p-lock sequencer. / 30 eredeti ambient, filmzenei, relaxációs, természeti, downtempo és álmodozó pattern-palette: "
                + "mind a négy réteget, akkord módot, GRAIN-t, MIRAGE / SHIMMER zengetőt és a p-lock szekvencert használják.",
        };
        Func<PackPreset>[] all =
        [
            // ambient
            Abyssal, Stratus, Halcyon, Longwave, Infrared, Solstice,
            // cinematic
            Horizon, Unrest, Elegy, Ascend, Nebula,
            // relax / harmony
            Velvet, Sunday, Amberglo, Lullaby, Serenity,
            // nature
            Rainfall, Fjord, Meadow, Embers, Deepwood,
            // downtempo
            Lowtide, Nightbus, Duskwalk, Hazydays, Slowburn,
            // dreamy mixes
            Lucid, Cloudnin, Moonpool, Daydream,
        ];
        foreach (var f in all) pack.Presets.Add(f());
        return pack;
    }
}
