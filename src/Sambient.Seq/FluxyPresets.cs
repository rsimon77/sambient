using Sambient.Dsp.Flux;
using Sambient.Engine;

namespace Sambient.Seq;

/// <summary>
/// The factory FLUXY layer presets: sound settings of ONE synth layer with <see cref="Structure.Flux"/>, using the 12 factory sources
/// by slot (see <see cref="FluxBank.FactoryIds"/>). They live in their own list (the 64 factory palettes and the layer presets derived from
/// them stay unchanged) and are offered in the layer preset list under "FLUXY". Names are "FLUXY · ..." and at most 24 characters.
/// Levels are trimmed so a held note sits near -24 dBFS RMS like the palette presets (pinned by a test).
/// </summary>
public static class FluxyPresets
{
    private static readonly Lazy<IReadOnlyList<LayerPreset>> List = new(Build);

    public static IReadOnlyList<LayerPreset> All => List.Value;

    private sealed record Def(string Name, string Source, float Pos, LfoShape Shape, float Rate, float Depth, int Loop, int SubOct, int SubWave,
        float Balance, float Detune, float Pitch, int Octave, FilterType Filter, float Cutoff, float Reso, float Attack, float Release,
        float Level, float Pan, float Reverb, float Shimmer);

    private static readonly Def[] Defs =
    [
        new("FLUXY · BOW DRIFT", "F:BOW1", 40, LfoShape.Triangle, 28, 50, 1, -1, 1, 24, 63.5f, 0, 0, FilterType.LowPass, 100, 25, 70, 90, 91, 0, 60, 20),
        new("FLUXY · LOW BOW TIDE", "F:BOW2", 55, LfoShape.RampDown, 34, 70, 1, -1, 1, 30, 63.5f, 0, -1, FilterType.LowPass, 92, 20, 80, 100, 86, 0, 55, 10),
        new("FLUXY · PLUCK BLOOM", "F:PLUCK", 20, LfoShape.SmoothRandom, 45, 60, 0, 0, 1, 18, 70, 0, 0, FilterType.LowPass, 105, 20, 30, 85, 127, -10, 70, 30),
        new("FLUXY · BREATH PAD", "F:BREATH", 64, LfoShape.ReverseSaw, 30, 55, 2, 0, 1, 22, 63.5f, 0, 0, FilterType.LowPass, 95, 25, 95, 100, 87, 10, 75, 35),
        new("FLUXY · BELL GARDEN", "F:BELL", 10, LfoShape.SmoothRandom, 36, 80, 2, -2, 1, 20, 63.5f, 0, 0, FilterType.LowPass, 110, 15, 50, 105, 76, 0, 90, 40),
        new("FLUXY · GLASS SHIMMER", "F:GLASS", 80, LfoShape.Triangle, 26, 40, 2, 0, 1, 18, 80, 0, 0, FilterType.LowPass, 112, 15, 100, 105, 114, -15, 85, 55),
        new("FLUXY · CHOIR HALL", "F:CHOIR", 45, LfoShape.Triangle, 22, 45, 1, -1, 1, 22, 63.5f, 0, 0, FilterType.LowPass, 98, 20, 90, 105, 93, 15, 85, 30),
        new("FLUXY · DUST DRONE", "F:DUST", 30, LfoShape.RampDown, 25, 100, 2, -2, 1, 30, 63.5f, 0, -1, FilterType.LowPass, 84, 25, 110, 115, 92, 0, 80, 20),
    ];

    private static IReadOnlyList<LayerPreset> Build()
    {
        var list = new List<LayerPreset>();
        foreach (var d in Defs)
        {
            var v = new float[ParamTable.LayerParamCount];
            foreach (var id in Enum.GetValues<ParamId>()) v[(int)id] = ParamTable.Get(id).Default;
            void S(ParamId id, float x) => v[(int)id] = x;
            S(ParamId.Structure, (float)Structure.Flux);
            S(ParamId.FluxSource, FluxBank.SlotOfId(d.Source));
            S(ParamId.FluxLoop, d.Loop); S(ParamId.FluxSubOct, d.SubOct);
            S(ParamId.Wave, d.SubWave); S(ParamId.Harmonic, d.Pos);
            S(ParamId.ModShape, (float)d.Shape); S(ParamId.ModRate, d.Rate); S(ParamId.ModDepth, d.Depth);
            S(ParamId.Balance, d.Balance); S(ParamId.Detune, d.Detune); S(ParamId.Pitch, d.Pitch); S(ParamId.Octave, d.Octave);
            S(ParamId.FilterType, (float)d.Filter); S(ParamId.Cutoff, d.Cutoff); S(ParamId.Resonance, d.Reso);
            S(ParamId.Attack, d.Attack); S(ParamId.Release, d.Release);
            S(ParamId.Level, d.Level); S(ParamId.Pan, d.Pan); S(ParamId.ReverbSend, d.Reverb); S(ParamId.ShimmerSend, d.Shimmer);
            list.Add(new LayerPreset(d.Name, LayerPresetKind.Synth, v, isFactory: true));
        }
        return list;
    }
}
