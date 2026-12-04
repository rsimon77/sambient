using Sambient.Dsp.Effects;
using Sambient.Engine;
using Sambient.Seq;

namespace Sambient.PackTool;

internal static partial class PresetsVol1
{
    // ------------------------------------------------------------------ AMBIENT

    // ABYSSAL: D minor. A drone that moves D - A - Bb every 18 s over a rumble bed; sus2 pad chords, rare FM bells smeared by the GRAIN SMEAR patch
    // into the endless (INFINITY.L) reverb. Tape delay ghosts.
    private static PackPreset Abyssal() => Mk("ABYSSAL", "AMBIENT", T("drone", "dark", "deep", "slow"), 55, D, ScaleType.Minor, ReverbType.InfinityL, 90,
            "Deep D minor drone sinking D - A - Bb over a low rumble, sus2 pad chords and rare bells dissolving in a smeared, endless reverb.")
        .Syn(0, D1, 3, 40, LP, 62, 25, 95, 105, -8, rev: 70, detune: 77.5f).Mod(0, LfoShape.Sine, 14, 50)
        .Seq(0, 4, Lg).N(0, 0, 1, 90, "D2").N(0, 1, 1, 90, "A1").N(0, 2, 1, 90, "Bb1").N(0, 3, 1, 90, "A1")
        .Syn(1, P2, 22, 30, LP, 72, 28, 100, 105, -9, pan: -15, rev: 90, shim: 30, grain: 50).Chord(1, 4, Open)
        .Lfo(1, 1, LfoShape.Triangle, LfoAssign.Cutoff, 0, 22, 30)
        .Seq(1, 4, Br).N(1, 0, 1, 80, "D3").N(1, 1, 1, 80, "Bb2").N(1, 2, 1, 80, "C3").N(1, 3, 1, 80, "A2")
        .Fm(2, 3, 20, BP, 92, 40, 12, 100, -14, 3.5f, 52, 20, pan: 12, rev: 95, shim: 40, grain: 40).Mod(2, LfoShape.LowSine, 60, 30)
        .Seq(2, 12, Hf).N(2, 1, 1, 70, "A5").N(2, 3, 1, 66, "D6").N(2, 5, 1, 72, "F6").N(2, 8, 1, 64, "C6").N(2, 10, 1, 70, "E6")
        .Prob(2, 1, 55).Prob(2, 3, 55).Prob(2, 5, 55).Prob(2, 8, 55).Prob(2, 10, 55)
        .Noise(3, 112, LP, 70, 70, 80, -12, rev: 60).Lfo(3, 1, LfoShape.SmoothRandom, LfoAssign.Level, 0, 16, 40)
        .Seq(3, 1, Mx).N(3, 0, 1, 90, "C4")
        .Fx(MasterFxType.TapeDelay, 50, 30).Grain(12, 70, 60, 3, 70, 60)
        .Done();

    // STRATUS: F lydian. Slow 7th-chord clouds (spread voicing) drifting F - G - A - G, tremolo bell tones on top, wind. CLOUD grain thickens the bells.
    private static PackPreset Stratus() => Mk("STRATUS", "AMBIENT", T("pads", "clouds", "lydian", "floating"), 56, F, ScaleType.Lydian, ReverbType.LargeH, 82,
            "Layered F lydian clouds: spread 7th chords change every 9 seconds, ring-modulated tremolo tones float above a soft wind.")
        .Syn(0, P1, 8, 30, LP, 80, 25, 105, 105, -9, pan: -8, rev: 80, shim: 40).Chord(0, 2, Spread)
        .Seq(0, 4, Br).N(0, 0, 1, 85, "F3").N(0, 1, 1, 85, "G3").N(0, 2, 1, 85, "A3").N(0, 3, 1, 85, "G3")
        .Syn(1, D2, 3, 30, LP, 58, 25, 100, 110, -10, rev: 60)
        .Seq(1, 4, Br).N(1, 0, 2, 85, "F2").N(1, 2, 2, 85, "C3")
        .Syn(2, A1, 6, 30, LP, 90, 20, 60, 100, -14, pan: 14, rev: 85, shim: 40, grain: 40).Mod(2, LfoShape.Sine, 40, 60)
        .Seq(2, 8, Hf).N(2, 1, 2, 70, "C5").N(2, 4, 2, 66, "E5").N(2, 6, 1, 64, "A5").Prob(2, 1, 75).Prob(2, 4, 75).Prob(2, 6, 75)
        .Noise(6, 100, LP, 76, 90, 90, -14, rev: 50).Lfo(3, 1, LfoShape.Sine, LfoAssign.Pan, 0, 10, 55)
        .Seq(3, 1, Mx).N(3, 0, 1, 90, "C4")
        .Fx(MasterFxType.Chorus, 30, 40).Grain(0, 70, 60, 2, 60, 40)
        .Done();

    // HALCYON: A major pentatonic. A unison drone, open pentatonic triads and an arpeggiated bell shimmer: every note has a SHIMMER send
    // into the INFINITY.H reverb, tilted EQ keeps it airy.
    private static PackPreset Halcyon() => Mk("HALCYON", "AMBIENT", T("shimmer", "pentatonic", "calm", "bright"), 60, A, ScaleType.MajorPentatonic, ReverbType.InfinityH, 85,
            "A calm A pentatonic sky: unison drone, open triads, an arpeggiated bell and shimmering octaves in an endless reverb.")
        .Syn(0, D1, 4, 36, LP, 70, 20, 95, 105, -10, pan: -10, rev: 60, shim: 40, detune: 72).Voice(0, VoiceMode.Unison, unison: 45)
        .Seq(0, 4, Br).N(0, 0, 1, 85, "A2").N(0, 2, 1, 85, "E2")
        .Syn(1, P2, 17, 35, LP, 85, 20, 90, 100, -9, pan: 10, rev: 70, shim: 70).Chord(1, 1, Open)
        .Seq(1, 4, Br).N(1, 0, 1, 80, "A3").N(1, 1, 1, 80, "C#4").N(1, 2, 1, 80, "E3").N(1, 3, 1, 80, "F#3")
        .Fm(2, 3, 20, BP, 96, 30, 8, 95, -14, 2.0f, 55, 25, pan: -14, rev: 90, shim: 60).Voice(2, VoiceMode.Arp, ArpType.UpDown)
        .Seq(2, 32, Qt).N(2, 0, 16, 72, "A4 C#5 E5 F#5").N(2, 16, 16, 72, "B4 E5 F#5 A5")
        .Noise(8, 90, LP, 80, 85, 90, -16, rev: 60, shim: 40)
        .Seq(3, 1, Mx).N(3, 0, 1, 80, "C4")
        .Fx(MasterFxType.TiltEq, 60, 40)
        .Done();

    // LONGWAVE: E dorian, Eno-style loops of 3, 5, 7 (and 1) steps: the combination only repeats after 105 bars, so the harmony keeps shifting.
    private static PackPreset Longwave() => Mk("LONGWAVE", "AMBIENT", T("generative", "polymetric", "dorian", "evolving"), 56, E, ScaleType.Dorian, ReverbType.LargeL, 84,
            "Generative E dorian: pad, pad and bell loops of 3, 5 and 7 steps drift against each other so the chords never repeat.")
        .Syn(0, P1, 8, 28, LP, 80, 25, 90, 100, -9, pan: -14, rev: 80, shim: 20)
        .Seq(0, 3, Wh).N(0, 0, 2, 90, "E3 B3").N(0, 2, 1, 90, "G3 D4")
        .Syn(1, P1, 22, 44, LP, 86, 25, 90, 100, -9, pan: 14, rev: 80, shim: 30)
        .Seq(1, 5, Wh).N(1, 0, 2, 90, "A3 E4").N(1, 3, 2, 90, "F#3 C#4")
        .Fm(2, 25, 24, BP, 94, 32, 6, 95, -13, 3.0f, 52, 26, rev: 90, shim: 50)
        .Seq(2, 7, Wh).N(2, 1, 1, 66, "B5").N(2, 4, 1, 62, "E5").N(2, 6, 1, 64, "G5").Prob(2, 1, 80).Prob(2, 4, 80).Prob(2, 6, 80)
        .Noise(6, 104, LP, 70, 90, 90, -16, rev: 60).Lfo(3, 1, LfoShape.SmoothRandom, LfoAssign.Level, 0, 10, 40)
        .Seq(3, 1, Mx).N(3, 0, 1, 80, "C4")
        .Fx(MasterFxType.TapeDelay, 58, 42)
        .Done();

    // INFRARED: G minor in a flat Pythagorean tuning. A legato drone glides G - D - Bb - F, power chords below a warm overdrive,
    // SLOWMO grain stretching the pad into the dark INFINITY.M reverb.
    private static PackPreset Infrared() => Mk("INFRARED", "AMBIENT", T("dark", "warm", "legato", "drone"), 55, G, ScaleType.Minor, ReverbType.InfinityM, 88,
            "Dark, warm G minor: a gliding legato drone, open power chords and slowed grains in a gently overdriven wash.")
        .Temper(Temperament.PythagoreanFlat, 7, 7, 7, 7)
        .Syn(0, D2, 4, 50, LP, 56, 30, 100, 110, -8, rev: 60, detune: 82).Voice(0, VoiceMode.Legato, glide: 60)
        .Seq(0, 4, Br).N(0, 0, 1, 90, "G2").N(0, 1, 1, 90, "D3").N(0, 2, 1, 90, "Bb2").N(0, 3, 1, 90, "F2")
        .Syn(1, P1, 8, 24, LP, 70, 28, 100, 105, -10, pan: -10, rev: 85, shim: 20, grain: 40).Chord(1, 8, Open).Mod(1, LfoShape.Triangle, 18, 60)
        .Lfo(1, 1, LfoShape.Triangle, LfoAssign.Cutoff, 0, 20, 35)
        .Seq(1, 4, Br).N(1, 0, 1, 85, "G3").N(1, 1, 1, 85, "Eb3").N(1, 2, 1, 85, "F3").N(1, 3, 1, 85, "D3")
        .Fm(2, 3, 20, BP, 88, 40, 20, 105, -14, 2.5f, 40, 40, pan: 12, rev: 95, shim: 30)
        .Seq(2, 16, Hf).N(2, 3, 1, 62, "G4").N(2, 8, 1, 60, "Bb4").N(2, 13, 1, 60, "D5").Prob(2, 3, 55).Prob(2, 8, 55).Prob(2, 13, 55)
        .Noise(3, 126, LP, 50, 100, 100, -10, rev: 40).Lfo(3, 1, LfoShape.Triangle, LfoAssign.Level, 0, 14, 50)
        .Seq(3, 1, Mx).N(3, 0, 1, 90, "C4")
        .Fx(MasterFxType.Overdrive, 40, 25).Grain(7, 60, 70, 3, 55, 50)
        .Done();

    // SOLSTICE: Eb major in a sharp Pythagorean tuning, sunrise mood: two-chord drone, Eb - Ab - Bb - Cm triads (spread, first inversion),
    // a tremolo lead and flute air; CHOIR grain and a reverse delay make the light bloom.
    private static PackPreset Solstice() => Mk("SOLSTICE", "AMBIENT", T("sunrise", "bright", "pythagorean", "warm"), 60, Eb, ScaleType.Major, ReverbType.LargeM, 80,
            "A slow sunrise in Eb major with Pythagorean tuning: drone, spread triads, a tremolo lead and flute air with choir grains.")
        .Temper(Temperament.PythagoreanSharp, 3, 3, 3, 3)
        .Syn(0, D2, 3, 34, LP, 70, 20, 90, 105, -8, rev: 70, detune: 72)
        .Seq(0, 8, Wh).N(0, 0, 4, 85, "Eb2").N(0, 4, 4, 85, "Bb2").Lock(0, 4, ParamId.Harmonic, 55)
        .Syn(1, P2, 22, 36, LP, 88, 22, 90, 95, -9, pan: -10, rev: 80, shim: 40).Chord(1, 1, Spread, 1)
        .Seq(1, 8, Wh).N(1, 0, 2, 80, "Eb3").N(1, 2, 2, 80, "Ab3").N(1, 4, 2, 80, "Bb3").N(1, 6, 2, 80, "C4")
        .Syn(2, A1, 25, 30, LP, 100, 20, 30, 95, -13, pan: 14, rev: 85, shim: 55, grain: 45).Mod(2, LfoShape.Sine, 30, 40)
        .Seq(2, 16, Hf).N(2, 2, 1, 70, "Eb5").N(2, 5, 1, 66, "G5").N(2, 8, 1, 68, "F5").N(2, 11, 1, 66, "Bb5").N(2, 13, 1, 62, "G5")
        .Prob(2, 2, 75).Prob(2, 5, 75).Prob(2, 8, 75).Prob(2, 11, 70).Prob(2, 13, 70)
        .Noise(8, 90, LP, 85, 85, 85, -15, rev: 70, shim: 30)
        .Seq(3, 1, Mx).N(3, 0, 1, 80, "C4")
        .Fx(MasterFxType.ReverseDelay, 50, 35).Grain(15, 70, 60, 2, 50, 40)
        .Done();
}
