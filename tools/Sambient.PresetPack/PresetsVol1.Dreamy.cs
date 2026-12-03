using Sambient.Dsp.Effects;
using Sambient.Engine;
using Sambient.Seq;

namespace Sambient.PackTool;

internal static partial class PresetsVol1
{
    // ------------------------------------------------------------------ DREAMY MIXES

    // LUCID: A lydian. Two arpeggiators (UP+2 on a pad, DOWN on bells) over the LYD chord pad (I - II - vii - V); the GRAIN SCALE patch turns grains
    // into scale-quantised sparkles and a high SHIMMER send lifts everything; flute air in the NOISE layer.
    private static PackPreset Lucid() => Mk("LUCID", "DREAMY", T("arpeggio", "lydian", "sparkle", "lucid"), 74, A, ScaleType.Lydian, ReverbType.LargeH, 78,
            "A lucid A lydian dream: two interlocking arpeggios over I - II - vii - V chords, scale-quantised grain sparkles and shimmer.")
        .Syn(0, P2, 22, 28, LP, 84, 22, 80, 100, -10, pan: -10, rev: 75, shim: 30).Chord(0, 11, Open)
        .Seq(0, 8, Wh).N(0, 0, 2, 82, Pk(A, 0)).N(0, 2, 2, 82, Pk(A, 1)).N(0, 4, 2, 82, Pk(A, 2)).N(0, 6, 2, 82, Pk(A, 3))
        .Syn(1, P1, 8, 30, LP, 94, 22, 10, 80, -11, pan: -14, rev: 70, shim: 50, grain: 40).Voice(1, VoiceMode.Arp, ArpType.UpPlus2)
        .Seq(1, 32, E8).N(1, 0, 8, 78, "A3 C#4 E4 B4").N(1, 8, 8, 78, "B3 D#4 F#4 C#5").N(1, 16, 8, 78, "G#3 B3 D#4 F#4").N(1, 24, 8, 78, "E3 G#3 B3 C#4")
        .Fm(2, 3, 20, BP, 96, 30, 0, 85, -13, 2.0f, 48, 24, pan: 14, rev: 85, shim: 60, grain: 50).Voice(2, VoiceMode.Arp, ArpType.Down, dice: 65)
        .Seq(2, 32, E8).N(2, 0, 16, 74, "E5 A5 C#6 F#6").N(2, 16, 16, 74, "D#5 G#5 B5 F#6")
        .Noise(8, 85, LP, 85, 90, 90, -17, rev: 70, shim: 40)
        .Seq(3, 1, Mx).N(3, 0, 1, 75, "C4")
        .Fx(MasterFxType.TapeDelay, 62, 38).Grain(10, 65, 60, 2, 55, 50)
        .Done();

    // CLOUDNIN: E major pentatonic. A choir-like pad with CHOIR grains (pitch-quantised voices), bells in the 5-note scale, a ring-mod tremolo "harp"
    // and sea air; INFINITY.M reverb.
    private static PackPreset Cloudnin() => Mk("CLOUDNIN", "DREAMY", T("choir", "pentatonic", "floating", "heavenly"), 66, E, ScaleType.MajorPentatonic, ReverbType.InfinityM, 80,
            "Floating on cloud nine in E: a choir-like pad with CHOIR grains, pentatonic bells and a tremolo harp in an endless reverb.")
        .Syn(0, P2, 22, 36, LP, 82, 22, 100, 105, -9, pan: -10, rev: 80, shim: 40, grain: 60).Chord(0, 6, Open)
        .Seq(0, 4, Br).N(0, 0, 1, 82, "E3").N(0, 1, 1, 82, "C#3").N(0, 2, 1, 82, "G#2").N(0, 3, 1, 82, "B2")
        .Syn(1, D1, 3, 30, LP, 60, 20, 100, 105, -11, rev: 50)
        .Seq(1, 2, Lg).N(1, 0, 1, 82, "E2").N(1, 1, 1, 82, "B1")
        .Syn(2, A1, 4, 30, LP, 92, 20, 40, 95, -13, pan: 14, rev: 80, shim: 50).Mod(2, LfoShape.Sine, 45, 45)
        .Seq(2, 16, Hf).N(2, 1, 2, 72, "B4").N(2, 4, 2, 70, "E5").N(2, 7, 1, 70, "F#5").N(2, 10, 2, 72, "G#5").N(2, 13, 2, 68, "C#6")
        .Prob(2, 1, 75).Prob(2, 4, 75).Prob(2, 7, 70).Prob(2, 10, 75).Prob(2, 13, 70)
        .Noise(5, 85, LP, 70, 100, 100, -18, rev: 60, shim: 30).Lfo(3, 1, LfoShape.Sine, LfoAssign.Level, 0, 8, 45)
        .Seq(3, 1, Mx).N(3, 0, 1, 75, "C4")
        .Fx(MasterFxType.Chorus, 30, 40).Grain(15, 70, 60, 3, 60, 50)
        .Done();

    // MOONPOOL: D minor pentatonic in chakra tuning. Raindrop-like water (RAIN texture, high-passed so only the sparkle remains), quartal pad,
    // a drone and FM droplets that echo in a reverse delay; the Chakra tuning gives a faint bowl-like colour.
    private static PackPreset Moonpool() => Mk("MOONPOOL", "DREAMY", T("water", "night", "chakra", "droplets"), 62, D, ScaleType.MinorPentatonic, ReverbType.LargeH, 78,
            "A moonlit pool in D: glittering water, quartal pads, a drone and droplets in a reverse echo, in chakra tuning.")
        .Temper(Temperament.Chakra, 2, 2, 2, 2)
        .Syn(0, P2, 20, 40, LP, 74, 25, 100, 105, -10, pan: -10, rev: 85, shim: 30).Chord(0, 7, Spread)
        .Seq(0, 4, Br).N(0, 0, 1, 82, "D3").N(0, 1, 1, 82, "F3").N(0, 2, 1, 82, "A2").N(0, 3, 1, 82, "C3")
        .Syn(1, D2, 3, 30, LP, 58, 20, 100, 110, -10, rev: 50)
        .Seq(1, 2, Lg).N(1, 0, 1, 82, "D2").N(1, 1, 1, 82, "A1")
        .Fm(2, 3, 20, BP, 94, 28, 0, 85, -12, 3.5f, 50, 20, pan: 14, rev: 90, shim: 40, grain: 40)
        .Seq(2, 16, E8, rndStep: 2).N(2, 0, 1, 78, "D5").N(2, 2, 1, 74, "F5").N(2, 5, 1, 76, "A5").N(2, 7, 1, 72, "C6").N(2, 9, 1, 76, "D6")
        .N(2, 12, 1, 74, "A5").N(2, 14, 1, 72, "F5")
        .Prob(2, 0, 50).Prob(2, 2, 45).Prob(2, 5, 50).Prob(2, 7, 45).Prob(2, 9, 50).Prob(2, 12, 45).Prob(2, 14, 45)
        .Noise(1, 90, HP, 60, 80, 80, -15, pan: 0, rev: 60, shim: 30).Lfo(3, 1, LfoShape.SmoothRandom, LfoAssign.Pan, 0, 14, 55)
        .Seq(3, 1, Mx).N(3, 0, 1, 80, "C4")
        .Fx(MasterFxType.ReverseDelay, 55, 38).Grain(13, 60, 60, 1, 40, 40)
        .Done();

    // DAYDREAM: C lydian, 70 BPM. The showcase: a UNISON pad, the LYD chord pad on a 9-step loop, an FM bell on a 7-step loop with RND STEP,
    // a 5-step noise layer that p-locks WAVE (flute / wind / sea) and moves through the stereo field, PRE-routed chorus, TIDE grain and the SMALL.L room.
    private static PackPreset Daydream() => Mk("DAYDREAM", "DREAMY", T("showcase", "polymetric", "lydian", "unison"), 70, C, ScaleType.Lydian, ReverbType.SmallL, 72,
            "The all-rounder in C lydian: a unison drone, chord-pad changes on a 9-step loop, random bells on 7 steps and a shifting noise bed on 5.")
        .Syn(0, D1, 4, 40, LP, 68, 20, 85, 50, -10, pan: -8, rev: 60, shim: 30, detune: 74).Voice(0, VoiceMode.Unison, unison: 50)
        .Seq(0, 3, Br).N(0, 0, 1, 85, "C2").N(0, 1, 1, 85, "G1").N(0, 2, 1, 85, "D2")
        .Syn(1, P2, 22, 30, LP, 82, 22, 70, 50, -9, pan: -12, rev: 70, shim: 35, grain: 35).Chord(1, 11, Close)
        .Seq(1, 9, Wh).N(1, 0, 2, 82, Pk(C, 0)).N(1, 2, 2, 82, Pk(C, 1)).N(1, 4, 2, 82, Pk(C, 2)).N(1, 6, 3, 82, Pk(C, 3))
        .Fm(2, 25, 24, BP, 96, 30, 2, 70, -13, 3.0f, 55, 26, pan: 14, rev: 85, shim: 55).Seq(2, 7, Qt, rndStep: 1)
        .N(2, 0, 1, 78, "E5").N(2, 1, 1, 72, "G5").N(2, 3, 1, 74, "B5").N(2, 4, 1, 72, "D6").N(2, 6, 1, 70, "F#5")
        .Prob(2, 1, 70).Prob(2, 3, 70).Prob(2, 4, 65)
        .Noise(8, 90, LP, 85, 80, 90, -15, rev: 60, shim: 30).Lfo(3, 1, LfoShape.SmoothRandom, LfoAssign.Pan, 0, 10, 50)
        .Seq(3, 5, Br).N(3, 0, 1, 80, "C4").N(3, 1, 1, 80, "C4").N(3, 2, 1, 80, "C4").N(3, 3, 1, 80, "C4").N(3, 4, 1, 80, "C4")
        .Lock(3, 1, ParamId.Wave, 6).Lock(3, 2, ParamId.Wave, 5).Lock(3, 3, ParamId.Wave, 8).Lock(3, 4, ParamId.Wave, 6)
        .Fx(MasterFxType.Chorus, 28, 40, pre: true).Grain(14, 65, 60, 2, 45, 40)
        .Done();
}
