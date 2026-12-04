using Sambient.Dsp.Effects;
using Sambient.Engine;
using Sambient.Seq;

namespace Sambient.PackTool;

internal static partial class PresetsVol1
{
    // ------------------------------------------------------------------ CINEMATIC

    // HORIZON: C minor. A swell (tagged "swell": the first sound may take up to 5 s): saw drone and a 7th-chord pad open up over 6 s while a
    // triangle LFO sweeps the pad filter; RVSWELL grain and the MIRAGE reverb make it huge.
    private static PackPreset Horizon() => Mk("HORIZON", "CINEMATIC", T("swell", "epic", "mirage", "cinematic"), 60, C, ScaleType.Minor, ReverbType.Mirage, 80,
            "A cinematic C minor swell: saw drone and 7th chords bloom over six seconds into the MIRAGE reverb, with distant bell strikes.")
        .Syn(0, D1, 1, 40, LP, 56, 25, 108, 110, -9, rev: 50, detune: 80)
        .Seq(0, 2, Lg).N(0, 0, 1, 90, "C2").N(0, 1, 1, 90, "Ab1")
        .Syn(1, P1, 22, 35, LP, 60, 28, 112, 108, -9, pan: -8, rev: 85, shim: 50, grain: 40).Chord(1, 2, Open)
        .Lfo(1, 1, LfoShape.Triangle, LfoAssign.Cutoff, 0, 8, 70)
        .Seq(1, 4, Lg).N(1, 0, 1, 85, "C3").N(1, 1, 1, 85, "Ab2").N(1, 2, 1, 85, "Eb3").N(1, 3, 1, 85, "Bb2")
        .Fm(2, 3, 20, BP, 94, 30, 4, 110, -13, 3.0f, 55, 25, pan: 12, rev: 95, shim: 60)
        .Seq(2, 8, Wh).N(2, 3, 1, 72, "G5").N(2, 6, 1, 70, "Eb5").Prob(2, 3, 80).Prob(2, 6, 80)
        .Noise(3, 120, LP, 60, 100, 100, -12, rev: 40)
        .Seq(3, 1, Mx).N(3, 0, 1, 90, "C4")
        .Fx(MasterFxType.Chorus, 25, 35).Grain(3, 70, 70, 3, 60, 60)
        .Done();

    // UNREST: A minor. A heartbeat of mono low pulses, quartal pads (stacked fourths: no clear major / minor), metallic ring-modulated hits and a
    // faint crush: tension without a drop.
    private static PackPreset Unrest() => Mk("UNREST", "CINEMATIC", T("tension", "pulse", "quartal", "suspense"), 66, A, ScaleType.Minor, ReverbType.LargeL, 70,
            "Suspense in A minor: a mono heartbeat pulse, quartal pad chords, metallic ring-mod hits and a touch of bit-crush.")
        .Syn(0, P1, 7, 20, LP, 50, 40, 20, 60, -8, oct: -1, rev: 30).Voice(0, VoiceMode.Mono)
        .Seq(0, 8, Qt).N(0, 0, 1, 105, "A1").N(0, 1, 1, 70, "A1").N(0, 4, 1, 105, "A1").N(0, 5, 1, 70, "A1").N(0, 7, 1, 60, "C2")
        .Lfo(0, 1, LfoShape.Triangle, LfoAssign.Cutoff, 9, 30, 40)
        .Syn(1, P2, 20, 50, LP, 70, 40, 105, 105, -10, pan: -12, rev: 85, shim: 30).Chord(1, 7, Spread)
        .Seq(1, 4, Lg).N(1, 0, 1, 85, "A2").N(1, 1, 1, 85, "F3").N(1, 2, 1, 85, "D3").N(1, 3, 1, 85, "E3")
        .Syn(2, A1, 6, 40, BP, 90, 45, 40, 100, -15, pan: 14, rev: 90, shim: 20, grain: 30).Mod(2, LfoShape.Sine, 100, 60)
        .Seq(2, 16, Hf).N(2, 5, 2, 70, "E5").N(2, 12, 2, 70, "A5").Prob(2, 5, 55).Prob(2, 12, 55)
        .Noise(3, 126, LP, 55, 90, 90, -12, rev: 30).Lfo(3, 1, LfoShape.SmoothRandom, LfoAssign.Level, 0, 20, 50)
        .Seq(3, 1, Mx).N(3, 0, 1, 90, "C4")
        .Fx(MasterFxType.Crush, 70, 15).Grain(11, 60, 50, 0, 30, 20)
        .Done();

    // ELEGY: D minor in a pure (just) minor tuning. The chord pad AEO (i - VI - III - VII) under a slow legato melody and a drone that follows the roots.
    private static PackPreset Elegy() => Mk("ELEGY", "CINEMATIC", T("emotional", "minor", "strings", "slow"), 62, D, ScaleType.Minor, ReverbType.LargeM, 78,
            "A mournful D minor progression (i - VI - III - VII) with a gliding legato melody over a root drone, in just intonation.")
        .Temper(Temperament.PureMinor, 2, 2, 2, 2)
        .Syn(0, P2, 8, 36, LP, 75, 25, 90, 100, -9, pan: -10, rev: 75, shim: 20, grain: 30).Chord(0, 12, Open)
        .Seq(0, 4, Br).N(0, 0, 1, 85, Pk(D, 0)).N(0, 1, 1, 85, Pk(D, 1)).N(0, 2, 1, 85, Pk(D, 2)).N(0, 3, 1, 85, Pk(D, 3))
        .Syn(1, D1, 3, 36, LP, 62, 25, 90, 105, -9, rev: 60)
        .Seq(1, 4, Br).N(1, 0, 1, 85, "D2").N(1, 1, 1, 85, "Bb1").N(1, 2, 1, 85, "F2").N(1, 3, 1, 85, "C2")
        .Syn(2, P1, 22, 60, LP, 85, 25, 70, 95, -12, pan: 12, rev: 80, shim: 25).Voice(2, VoiceMode.Legato, glide: 25).Mod(2, LfoShape.Sine, 40, 30)
        .Seq(2, 16, Hf).N(2, 0, 2, 80, "A4").N(2, 2, 1, 76, "F4").N(2, 3, 1, 76, "G4").N(2, 4, 2, 80, "G4").N(2, 6, 2, 76, "F4")
        .N(2, 8, 2, 80, "A4").N(2, 10, 2, 80, "C5").N(2, 12, 2, 78, "E4").N(2, 14, 2, 76, "D4")
        .Noise(4, 80, LP, 95, 80, 80, -18, rev: 70)
        .Seq(3, 1, Mx).N(3, 0, 1, 80, "C4")
        .Fx(MasterFxType.Chorus, 35, 40).Grain(14, 60, 60, 2, 40, 30)
        .Done();

    // ASCEND: F lydian. Arpeggiated 7th chords (UP+1 pattern) lift over a drone while FM bells pick random notes from the held chord;
    // SHIMMER grain and the INFINITY.H reverb carry the rise.
    private static PackPreset Ascend() => Mk("ASCEND", "CINEMATIC", T("arpeggio", "uplifting", "lydian", "shimmer"), 72, F, ScaleType.Lydian, ReverbType.InfinityH, 80,
            "Rising F lydian arpeggios over a drone, random FM bells from the held chord and octave shimmer into a vast reverb.")
        .Syn(0, D1, 3, 36, LP, 66, 20, 90, 100, -9, rev: 50)
        .Seq(0, 4, Br).N(0, 0, 2, 85, "F2").N(0, 2, 2, 85, "C3")
        .Syn(1, P1, 8, 28, LP, 92, 25, 40, 90, -11, pan: -10, rev: 75, shim: 40, grain: 35).Voice(1, VoiceMode.Arp, ArpType.UpPlus1)
        .Seq(1, 32, E8).N(1, 0, 8, 80, "F3 A3 C4 E4").N(1, 8, 8, 80, "G3 B3 D4 A3").N(1, 16, 8, 80, "A3 C4 E4 G4").N(1, 24, 8, 80, "G3 B3 D4 A3")
        .Lfo(1, 1, LfoShape.Sine, LfoAssign.Harmonic, 0, 25, 30)
        .Fm(2, 3, 20, BP, 96, 30, 6, 95, -14, 2.0f, 50, 25, pan: 14, rev: 90, shim: 50).Voice(2, VoiceMode.Arp, ArpType.Random, dice: 60)
        .Seq(2, 32, E8).N(2, 0, 16, 72, "C5 E5 A5 D6").N(2, 16, 16, 72, "D5 F5 B5 C6")
        .Noise(6, 90, LP, 85, 90, 90, -16, rev: 50)
        .Seq(3, 1, Mx).N(3, 0, 1, 80, "C4")
        .Fx(MasterFxType.TapeDelay, 60, 40).Grain(1, 70, 60, 2, 55, 50)
        .Done();

    // NEBULA: D lydian in the MIRAGE reverb. Open triads and a drone, an FM piano-ish bell with sparse notes sent into SMEAR grain: every note
    // leaves a cloud. A frost texture adds dust.
    private static PackPreset Nebula() => Mk("NEBULA", "CINEMATIC", T("space", "mirage", "bells", "sparse"), 58, D, ScaleType.Lydian, ReverbType.Mirage, 85,
            "Deep space in D lydian: slow triads, a drone, sparse FM piano bells smeared into clouds by grain and the MIRAGE reverb.")
        .Syn(0, P2, 22, 30, LP, 72, 25, 100, 110, -9, pan: -10, rev: 80, shim: 30).Chord(0, 1, Open)
        .Seq(0, 4, Lg).N(0, 0, 1, 85, "D3").N(0, 1, 1, 85, "E3").N(0, 2, 1, 85, "B2").N(0, 3, 1, 85, "A2")
        .Syn(1, D2, 3, 30, LP, 60, 25, 100, 110, -10, rev: 60)
        .Seq(1, 2, Lg).N(1, 0, 1, 85, "D2").N(1, 1, 1, 85, "A1")
        .Fm(2, 25, 30, LP, 100, 25, 0, 100, -12, 1.0f, 45, 20, pan: 12, rev: 90, shim: 40, grain: 80)
        .Seq(2, 16, Qt).N(2, 0, 1, 80, "F#5").N(2, 3, 1, 72, "A5").N(2, 6, 1, 72, "E5").N(2, 10, 1, 70, "D5").N(2, 13, 1, 70, "C#6")
        .Prob(2, 0, 90).Prob(2, 3, 70).Prob(2, 6, 70).Prob(2, 10, 60).Prob(2, 13, 60)
        .Noise(4, 100, HP, 50, 90, 90, -18, rev: 90, shim: 60, grain: 40)
        .Seq(3, 1, Mx).N(3, 0, 1, 80, "C4")
        .Fx(MasterFxType.TapeDelay, 50, 35).Grain(12, 65, 60, 3, 65, 60)
        .Done();
}
