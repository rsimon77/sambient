using Sambient.Dsp.Effects;
using Sambient.Engine;
using Sambient.Seq;

namespace Sambient.PackTool;

internal static partial class PresetsVol1
{
    // ------------------------------------------------------------------ RELAX / HARMONY

    // VELVET: F major, just intonation. The I - vi - IV - V chord pad (8 s per chord), a drone on the roots and a few high FM bells; soft wind.
    private static PackPreset Velvet() => Mk("VELVET", "RELAX", T("warm", "chords", "major", "soft"), 60, F, ScaleType.Major, ReverbType.LargeL, 78,
            "Warm F major pads moving I - vi - IV - V in just intonation, a root drone and a few soft bells.")
        .Temper(Temperament.PureMajor, 5, 5, 5, 5)
        .Syn(0, P2, 8, 28, LP, 82, 22, 85, 95, -9, pan: -10, rev: 80, shim: 20).Chord(0, 9, Open)
        .Seq(0, 8, Wh).N(0, 0, 2, 85, Pk(F, 0)).N(0, 2, 2, 85, Pk(F, 1)).N(0, 4, 2, 85, Pk(F, 2)).N(0, 6, 2, 85, Pk(F, 3))
        .Syn(1, D2, 3, 30, LP, 60, 20, 90, 100, -10, rev: 50)
        .Seq(1, 4, Br).N(1, 0, 1, 85, "F2").N(1, 1, 1, 85, "D2").N(1, 2, 1, 85, "Bb1").N(1, 3, 1, 85, "C2")
        .Fm(2, 3, 22, BP, 90, 30, 4, 90, -14, 2.0f, 45, 24, pan: 14, rev: 85, shim: 30)
        .Seq(2, 16, Hf).N(2, 1, 1, 72, "A5").N(2, 3, 1, 70, "C6").N(2, 5, 1, 70, "D6").N(2, 7, 1, 68, "A5")
        .N(2, 8, 1, 70, "F5").N(2, 10, 1, 70, "D6").N(2, 13, 1, 68, "E6").N(2, 15, 1, 66, "G5")
        .Prob(2, 1, 80).Prob(2, 3, 80).Prob(2, 5, 80).Prob(2, 7, 70).Prob(2, 8, 80).Prob(2, 10, 80).Prob(2, 13, 70).Prob(2, 15, 70)
        .Noise(6, 90, LP, 78, 90, 90, -18, rev: 60)
        .Seq(3, 1, Mx).N(3, 0, 1, 80, "C4")
        .Fx(MasterFxType.Chorus, 30, 45)
        .Done();

    // SUNDAY: G mixolydian. A lazy comping pattern (chord pad MIX: I - bVII - IV - v), a mono bass, marimba-ish FM notes and a woodland murmur.
    private static PackPreset Sunday() => Mk("SUNDAY", "RELAX", T("cosy", "mixolydian", "groove", "gentle"), 70, G, ScaleType.Mixolydian, ReverbType.SmallH, 62,
            "A lazy Sunday in G mixolydian: soft off-beat chord comping, a round mono bass and marimba-like FM notes with tape echoes.")
        .Syn(0, P1, 8, 24, LP, 78, 22, 20, 70, -9, pan: -10, rev: 55).Chord(0, 16)
        .Seq(0, 16, Qt)
        .N(0, 0, 3, 85, Pk(G, 0)).N(0, 3, 1, 60, Pk(G, 0)).N(0, 4, 3, 85, Pk(G, 1)).N(0, 7, 1, 60, Pk(G, 1))
        .N(0, 8, 3, 85, Pk(G, 2)).N(0, 11, 1, 60, Pk(G, 2)).N(0, 12, 3, 85, Pk(G, 3)).N(0, 15, 1, 60, Pk(G, 3))
        .Syn(1, P1, 3, 20, LP, 55, 20, 8, 60, -8, rev: 20).Voice(1, VoiceMode.Mono, glide: 25)
        .Seq(1, 16, Qt).N(1, 0, 2, 95, "G2").N(1, 2, 1, 80, "G2").N(1, 4, 2, 95, "F2").N(1, 6, 1, 80, "F2")
        .N(1, 8, 2, 95, "C2").N(1, 10, 1, 80, "C2").N(1, 12, 2, 95, "D2").N(1, 14, 1, 80, "A2")
        .Fm(2, 3, 20, BP, 92, 30, 0, 70, -13, 2.0f, 40, 20, pan: 12, rev: 60, shim: 20)
        .Seq(2, 16, Qt).N(2, 1, 1, 80, "B4").N(2, 3, 1, 70, "D5").N(2, 6, 1, 76, "E5").N(2, 9, 1, 70, "D5").N(2, 11, 1, 72, "B4").N(2, 14, 1, 70, "A4")
        .Prob(2, 3, 80).Prob(2, 9, 80).Prob(2, 14, 70)
        .Noise(7, 80, LP, 75, 90, 90, -20, rev: 40)
        .Seq(3, 1, Mx).N(3, 0, 1, 70, "C4")
        .Fx(MasterFxType.TapeDelay, 65, 40)
        .Done();

    // AMBERGLO: Bb major. Jazzy ii7 - V7 - Imaj7 - vi7 (chord pad 251 with 7ths, open voicing), a bass drone walking the roots, a Rhodes-like tremolo
    // tone, a fireplace crackle and a whisper of overdrive.
    private static PackPreset Amberglo() => Mk("AMBERGLO", "RELAX", T("jazzy", "warm", "fireplace", "seventh"), 66, Bb, ScaleType.Major, ReverbType.LargeM, 75,
            "Bb major glow: ii7 - V7 - Imaj7 - vi7 chords, a root-walking bass, a tremolo Rhodes tone and a crackling fire.")
        .Syn(0, P2, 8, 30, LP, 80, 22, 85, 95, -9, pan: -10, rev: 70, shim: 15).Chord(0, 10, Open)
        .Seq(0, 8, Wh).N(0, 0, 2, 82, Pk(Bb, 0, 1)).N(0, 2, 2, 82, Pk(Bb, 1, 1)).N(0, 4, 2, 82, Pk(Bb, 2, 1)).N(0, 6, 2, 82, Pk(Bb, 3, 1))
        .Syn(1, D1, 3, 30, LP, 60, 20, 60, 90, -9, rev: 40)
        .Seq(1, 8, Wh).N(1, 0, 2, 90, "C3").N(1, 2, 2, 90, "F2").N(1, 4, 2, 90, "Bb2").N(1, 6, 2, 90, "G2")
        .Syn(2, A1, 4, 30, LP, 90, 20, 5, 85, -12, pan: 14, rev: 70, grain: 30).Mod(2, LfoShape.Sine, 52, 30)
        .Seq(2, 16, Hf).N(2, 0, 1, 76, "F5").N(2, 2, 1, 70, "D5").N(2, 3, 1, 70, "C5").N(2, 5, 1, 72, "Eb5").N(2, 8, 1, 76, "D5")
        .N(2, 10, 1, 70, "F5").N(2, 12, 1, 70, "G5").N(2, 14, 1, 66, "A5")
        .Prob(2, 3, 80).Prob(2, 5, 80).Prob(2, 10, 80).Prob(2, 14, 70)
        .Noise(2, 90, LP, 70, 60, 80, -22, rev: 30)
        .Seq(3, 1, Mx).N(3, 0, 1, 70, "C4")
        .Fx(MasterFxType.Overdrive, 30, 12).Grain(10, 60, 60, 2, 30, 30)
        .Done();

    // LULLABY: C major pentatonic. A music-box melody (FM bells), triads stacked from the five-note scale (open, soft), a sub drone and flute air.
    private static PackPreset Lullaby() => Mk("LULLABY", "RELAX", T("music-box", "pentatonic", "sleep", "gentle"), 62, C, ScaleType.MajorPentatonic, ReverbType.LargeL, 72,
            "A pentatonic C lullaby: music-box bells on top of soft stacked triads, a sub drone and a little flute air.")
        .Syn(0, P2, 8, 26, LP, 76, 20, 90, 100, -10, pan: -10, rev: 75).Chord(0, 1, Open)
        .Seq(0, 8, Wh).N(0, 0, 2, 80, "C3").N(0, 2, 2, 80, "E3").N(0, 4, 2, 80, "D3").N(0, 6, 2, 80, "G2")
        .Fm(1, 3, 22, BP, 94, 28, 0, 80, -11, 3.0f, 40, 20, pan: 12, rev: 80, shim: 25, grain: 25)
        .Seq(1, 16, Qt).N(1, 0, 1, 80, "C5").N(1, 2, 1, 74, "E5").N(1, 4, 1, 76, "G5").N(1, 6, 1, 72, "E5")
        .N(1, 8, 1, 78, "D5").N(1, 10, 1, 74, "G5").N(1, 12, 1, 76, "A5").N(1, 14, 1, 70, "G5")
        .Prob(1, 6, 85).Prob(1, 10, 85).Prob(1, 14, 80)
        .Syn(2, D1, 3, 28, LP, 58, 20, 95, 105, -11, rev: 40)
        .Seq(2, 2, Lg).N(2, 0, 1, 80, "C2").N(2, 1, 1, 80, "G1")
        .Noise(8, 85, LP, 82, 90, 90, -20, rev: 70)
        .Seq(3, 1, Mx).N(3, 0, 1, 70, "C4")
        .Fx(MasterFxType.Chorus, 28, 35).Grain(0, 60, 60, 2, 30, 30)
        .Done();

    // SERENITY: A dorian. Chord pad DOR (i - IV - bVII - v, spread), roots in the drone and a legato flute-like melody that answers each chord.
    private static PackPreset Serenity() => Mk("SERENITY", "RELAX", T("dorian", "peaceful", "melody", "meditation"), 58, A, ScaleType.Dorian, ReverbType.LargeH, 80,
            "A peaceful A dorian cycle (i - IV - bVII - v) with a singing legato melody over sea air.")
        .Syn(0, P1, 17, 28, LP, 80, 22, 90, 100, -9, pan: -10, rev: 80, shim: 25).Chord(0, 13, Spread)
        .Seq(0, 8, Wh).N(0, 0, 2, 85, Pk(A, 0)).N(0, 2, 2, 85, Pk(A, 1)).N(0, 4, 2, 85, Pk(A, 2)).N(0, 6, 2, 85, Pk(A, 3))
        .Syn(1, D2, 3, 30, LP, 60, 20, 90, 100, -10, rev: 50)
        .Seq(1, 4, Br).N(1, 0, 1, 85, "A2").N(1, 1, 1, 85, "D2").N(1, 2, 1, 85, "G2").N(1, 3, 1, 85, "E2")
        .Syn(2, P1, 8, 50, LP, 88, 22, 40, 90, -12, pan: 12, rev: 80, shim: 20).Voice(2, VoiceMode.Legato, glide: 20)
        .Seq(2, 16, Hf).N(2, 0, 2, 78, "E5").N(2, 2, 1, 72, "C5").N(2, 3, 1, 72, "D5").N(2, 4, 2, 78, "F#5").N(2, 6, 2, 74, "A5")
        .N(2, 8, 2, 78, "G5").N(2, 10, 2, 74, "D5").N(2, 12, 2, 76, "B4").N(2, 14, 2, 74, "E5")
        .Noise(5, 85, LP, 70, 100, 100, -18, rev: 60).Lfo(3, 1, LfoShape.SmoothRandom, LfoAssign.Level, 0, 12, 40)
        .Seq(3, 1, Mx).N(3, 0, 1, 80, "C4")
        .Fx(MasterFxType.TiltEq, 50, 35)
        .Done();
}
