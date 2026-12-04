using Sambient.Dsp.Effects;
using Sambient.Engine;
using Sambient.Seq;

namespace Sambient.PackTool;

internal static partial class PresetsVol1
{
    // ------------------------------------------------------------------ NATURE

    // RAINFALL: E minor pentatonic. The RAIN texture is the main voice (wandering in the stereo field, thickened by the RAIN grain patch);
    // a sus2 pad, random "drops" (RND STEP shuffles the sparse FM plinks) and a quiet random arpeggio on the held chord.
    private static PackPreset Rainfall() => Mk("RAINFALL", "NATURE", T("rain", "drops", "pentatonic", "cosy"), 64, E, ScaleType.MinorPentatonic, ReverbType.SmallL, 70,
            "Steady rain on the window: the rain texture with grain-thickened drops, random pentatonic plinks and a soft sus2 pad.")
        .Noise(1, 127, FOff, 100, 40, 60, -8, rev: 30, grain: 45).Lfo(3, 1, LfoShape.SmoothRandom, LfoAssign.Pan, 0, 14, 50)
        .Seq(3, 1, Mx).N(3, 0, 1, 90, "C4")
        .Syn(0, P2, 3, 30, LP, 70, 22, 100, 105, -11, pan: -10, rev: 70).Chord(0, 4, Open)
        .Seq(0, 4, Lg).N(0, 0, 1, 80, "E3").N(0, 1, 1, 80, "A2").N(0, 2, 1, 80, "G2").N(0, 3, 1, 80, "D3")
        .Fm(1, 3, 20, BP, 94, 28, 0, 70, -13, 3.0f, 40, 20, pan: 12, rev: 70, shim: 15).Seq(1, 16, E8, rndStep: 2)
        .N(1, 0, 1, 80, "E5").N(1, 1, 1, 74, "G5").N(1, 3, 1, 78, "A5").N(1, 4, 1, 74, "B5").N(1, 6, 1, 78, "D6").N(1, 8, 1, 74, "B5")
        .N(1, 10, 1, 78, "A5").N(1, 11, 1, 74, "G5").N(1, 13, 1, 78, "E5").N(1, 15, 1, 74, "D5")
        .Prob(1, 0, 45).Prob(1, 1, 40).Prob(1, 3, 45).Prob(1, 4, 40).Prob(1, 6, 45).Prob(1, 8, 40).Prob(1, 10, 45).Prob(1, 11, 40).Prob(1, 13, 45).Prob(1, 15, 40)
        .Syn(2, P1, 26, 30, LP, 80, 22, 10, 85, -16, pan: -12, rev: 70, shim: 40).Voice(2, VoiceMode.Arp, ArpType.Random, dice: 60)
        .Seq(2, 16, Qt).N(2, 0, 8, 70, "E4 G4 A4 B4").N(2, 8, 8, 70, "D4 E4 G4 A4")
        .Fx(MasterFxType.TapeDelay, 60, 35).Grain(13, 60, 60, 1, 45, 0)
        .Done();

    // FJORD: D dorian. SEA waves rise and fall (LFO on level and on the filter), a low drone, power-chord "horns" and rare distant bells; TIDE grain.
    private static PackPreset Fjord() => Mk("FJORD", "NATURE", T("sea", "waves", "dorian", "vast"), 56, D, ScaleType.Dorian, ReverbType.LargeL, 85,
            "A cold fjord at dawn: slow sea waves, a deep drone, horn-like power chords and a distant bell, stretched by tidal grains.")
        .Noise(5, 127, LP, 90, 60, 90, -8, rev: 40, grain: 30).Lfo(3, 1, LfoShape.SmoothRandom, LfoAssign.Level, 0, 8, 45)
        .Lfo(3, 2, LfoShape.Sine, LfoAssign.Cutoff, 0, 6, 30)
        .Seq(3, 1, Mx).N(3, 0, 1, 90, "C4")
        .Syn(0, D2, 3, 30, LP, 58, 25, 100, 110, -9, rev: 50)
        .Seq(0, 4, Lg).N(0, 0, 1, 85, "D2").N(0, 1, 1, 85, "A1").N(0, 2, 1, 85, "G1").N(0, 3, 1, 85, "A1")
        .Syn(1, P1, 21, 30, LP, 68, 25, 100, 105, -11, pan: -12, rev: 85, shim: 20, grain: 30).Chord(1, 8, Open)
        .Seq(1, 4, Lg).N(1, 0, 1, 80, "D3").N(1, 1, 1, 80, "C3").N(1, 2, 1, 80, "G2").N(1, 3, 1, 80, "A2")
        .Fm(2, 3, 20, LP, 85, 25, 20, 105, -14, 1.5f, 40, 20, pan: 14, rev: 100, shim: 25)
        .Seq(2, 8, Wh).N(2, 2, 2, 70, "D4").N(2, 6, 2, 70, "A4").Prob(2, 2, 55).Prob(2, 6, 55)
        .Fx(MasterFxType.TiltEq, 40, 30).Grain(14, 70, 60, 3, 50, 50)
        .Done();

    // MEADOW: G major pentatonic. Wind gusts (LFOs on cutoff and pan), warm triads, bird-like FM chirps (short rising groups with probabilities)
    // and a flute-ish mono melody. SCATTER grain makes the chirps flutter.
    private static PackPreset Meadow() => Mk("MEADOW", "NATURE", T("wind", "birds", "pentatonic", "sunny"), 72, G, ScaleType.MajorPentatonic, ReverbType.LargeM, 70,
            "A sunny meadow in G: wind gusts, warm pentatonic triads, chirping FM birds and a quiet flute melody.")
        .Noise(6, 100, LP, 80, 80, 90, -11, rev: 30).Lfo(3, 1, LfoShape.SmoothRandom, LfoAssign.Cutoff, 0, 12, 40).Lfo(3, 2, LfoShape.Triangle, LfoAssign.Pan, 0, 8, 40)
        .Seq(3, 1, Mx).N(3, 0, 1, 90, "C4")
        .Syn(0, P2, 8, 26, LP, 80, 22, 90, 100, -10, pan: -10, rev: 70).Chord(0, 1, Spread)
        .Seq(0, 8, Wh).N(0, 0, 2, 80, "G3").N(0, 2, 2, 80, "E3").N(0, 4, 2, 80, "D3").N(0, 6, 2, 80, "A3")
        .Fm(1, 25, 40, HP, 40, 20, 0, 40, -16, 6.0f, 70, 30, pan: 14, rev: 55, shim: 20, grain: 40)
        .Seq(1, 16, E8).N(1, 0, 1, 76, "G6").N(1, 1, 1, 76, "B6").N(1, 2, 1, 76, "D7").N(1, 8, 1, 74, "E6").N(1, 9, 1, 74, "D6")
        .Prob(1, 0, 55).Prob(1, 1, 55).Prob(1, 2, 55).Prob(1, 8, 45).Prob(1, 9, 45)
        .Syn(2, P1, 8, 50, LP, 88, 22, 40, 90, -13, pan: -14, rev: 75, shim: 20).Voice(2, VoiceMode.Mono, glide: 25)
        .Seq(2, 16, Qt).N(2, 1, 2, 74, "B4").N(2, 4, 1, 70, "A4").N(2, 5, 2, 72, "G4").N(2, 9, 1, 70, "E4").N(2, 10, 2, 74, "D4")
        .Prob(2, 4, 80).Prob(2, 9, 80)
        .Fx(MasterFxType.Chorus, 32, 35).Grain(6, 60, 60, 0, 35, 20)
        .Done();

    // EMBERS: A minor. A crackling FIRE texture (random level LFO = crackle intensity), warm 7th chords, a sub drone and sparks (FM bells with
    // probabilities); a trace of bit-crush gives it a worn, lo-fi warmth.
    private static PackPreset Embers() => Mk("EMBERS", "NATURE", T("fire", "night", "campfire", "warm"), 60, A, ScaleType.Minor, ReverbType.SmallH, 72,
            "A campfire at night in A minor: crackling embers, warm 7th chords, a sub drone and sparks that fly up and fade.")
        .Noise(2, 120, LP, 85, 50, 70, -9, rev: 30).Lfo(3, 1, LfoShape.SmoothRandom, LfoAssign.Level, 0, 25, 45)
        .Seq(3, 1, Mx).N(3, 0, 1, 90, "C4")
        .Syn(0, P1, 8, 26, LP, 72, 22, 90, 100, -9, pan: -10, rev: 60).Chord(0, 2, Close)
        .Seq(0, 8, Wh).N(0, 0, 2, 80, "A3").N(0, 2, 2, 80, "F3").N(0, 4, 2, 80, "G3").N(0, 6, 2, 80, "E3")
        .Syn(1, D1, 3, 30, LP, 56, 20, 95, 105, -10, rev: 30)
        .Seq(1, 8, Wh).N(1, 0, 2, 85, "A1").N(1, 2, 2, 85, "F2").N(1, 4, 2, 85, "G1").N(1, 6, 2, 85, "E2")
        .Fm(2, 3, 20, BP, 92, 30, 0, 90, -13, 4.0f, 55, 25, pan: 12, rev: 60, shim: 20)
        .Seq(2, 16, Hf).N(2, 1, 1, 74, "E5").N(2, 4, 1, 70, "C5").N(2, 7, 1, 72, "D5").N(2, 10, 1, 70, "A4").N(2, 14, 1, 72, "E5")
        .Prob(2, 1, 60).Prob(2, 4, 60).Prob(2, 7, 55).Prob(2, 10, 55).Prob(2, 14, 55)
        .Fx(MasterFxType.Crush, 40, 12)
        .Done();

    // DEEPWOOD: C major in Solfeggio tuning. The forest texture changes per bar through WAVE p-locks (woods, forest, wind, sea), a drone, sus4 pads
    // and distant bird-like bells, softened by a tilted EQ.
    private static PackPreset Deepwood() => Mk("DEEPWOOD", "NATURE", T("forest", "solfeggio", "birds", "mystic"), 58, C, ScaleType.Major, ReverbType.SmallH, 74,
            "Deep forest in C with Solfeggio tuning: the woodland texture shifts bar by bar, sus4 pads, a drone and far-off birds.")
        .Temper(Temperament.Solfeggio, 4, 4, 4, 4)
        .Noise(7, 110, LP, 85, 70, 80, -9, rev: 40).Lfo(3, 1, LfoShape.SmoothRandom, LfoAssign.Pan, 0, 12, 40)
        .Seq(3, 4, Br).N(3, 0, 1, 90, "C4").N(3, 1, 1, 90, "C4").N(3, 2, 1, 90, "C4").N(3, 3, 1, 90, "C4")
        .Lock(3, 1, ParamId.Wave, 4).Lock(3, 2, ParamId.Wave, 6).Lock(3, 3, ParamId.Wave, 5)
        .Syn(0, D2, 3, 30, LP, 60, 22, 95, 105, -10, rev: 40)
        .Seq(0, 4, Br).N(0, 0, 1, 85, "C2").N(0, 1, 1, 85, "G1").N(0, 2, 1, 85, "F2").N(0, 3, 1, 85, "G1")
        .Syn(1, P1, 21, 36, LP, 80, 25, 90, 100, -11, pan: -10, rev: 70, shim: 20).Chord(1, 5, Open)
        .Seq(1, 4, Br).N(1, 0, 1, 80, "C3").N(1, 1, 1, 80, "A2").N(1, 2, 1, 80, "F3").N(1, 3, 1, 80, "G3")
        .Fm(2, 25, 40, HP, 40, 20, 0, 50, -16, 5.0f, 65, 30, pan: 14, rev: 70, shim: 20)
        .Seq(2, 16, E8).N(2, 2, 1, 74, "E6").N(2, 3, 1, 74, "G6").N(2, 9, 1, 72, "C6").N(2, 12, 1, 72, "D6").N(2, 13, 1, 72, "E6")
        .Prob(2, 2, 45).Prob(2, 3, 45).Prob(2, 9, 40).Prob(2, 12, 45).Prob(2, 13, 45)
        .Fx(MasterFxType.TiltEq, 45, 35)
        .Done();
}
