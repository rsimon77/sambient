using Sambient.Dsp.Effects;
using Sambient.Engine;
using Sambient.Seq;

namespace Sambient.PackTool;

internal static partial class PresetsVol1
{
    // ------------------------------------------------------------------ DOWNTEMPO

    /// <summary>
    /// Percussion from the NOISE layer: the layer loops a texture, every step gates a short burst of it and WAVE / FILTER / CUTOFF / RELEASE p-locks
    /// pick the "instrument" per step: kick = low-passed RMBL pitched down (C3), snare = band-passed RAIN, hat = high-passed FRST (the base sound).
    /// Patterns are strings over 16th steps ('x' hit, 'o' soft hit, '.' rest); the track length is given and longer strings are cut.
    /// </summary>
    private static PresetBuilder Drums(PresetBuilder b, int len, string kick, string snare, string hat)
    {
        b.Seq(3, len, S16);
        for (int s = 0; s < len; s++)
        {
            char k = s < kick.Length ? kick[s] : '.', sn = s < snare.Length ? snare[s] : '.', h = s < hat.Length ? hat[s] : '.';
            if (k != '.')
            {
                b.N(3, s, 1, k == 'x' ? 112 : 80, "C3").Lock(3, s, ParamId.Wave, 3).Lock(3, s, ParamId.FilterType, (float)LP).Lock(3, s, ParamId.Cutoff, 50).Lock(3, s, ParamId.Release, 55);
            }
            else if (sn != '.')
            {
                b.N(3, s, 1, sn == 'x' ? 100 : 70, "C4").Lock(3, s, ParamId.Wave, 1).Lock(3, s, ParamId.FilterType, (float)BP).Lock(3, s, ParamId.Cutoff, 88).Lock(3, s, ParamId.Release, 50);
            }
            else if (h != '.')
            {
                b.N(3, s, 1, h == 'x' ? 96 : 60, "C4");
            }
        }
        return b;
    }

    // LOWTIDE: A minor, 84 BPM. Boom-bap style half-time beat made of noise bursts, a mono sine bass, open 7th chords (Am7 - Fmaj7) and an arpeggiated FM pluck.
    private static PackPreset Lowtide() => Drums(Mk("LOWTIDE", "DOWNTEMPO", T("beat", "bass", "chill", "7th"), 84, A, ScaleType.Minor, ReverbType.SmallM, 62,
            "Chilled A minor half-time beat from noise bursts, a round mono bass, Am7 - Fmaj7 chords and an arpeggiated FM pluck.")
        .Syn(0, P1, 3, 20, LP, 52, 20, 3, 45, -8, oct: -1, rev: 15).Voice(0, VoiceMode.Mono, glide: 25)
        .Seq(0, 32, S16).N(0, 0, 3, 100, "A2").N(0, 6, 2, 90, "A2").N(0, 10, 2, 95, "C3").N(0, 14, 2, 85, "E3")
        .N(0, 16, 3, 100, "F2").N(0, 22, 2, 90, "F2").N(0, 26, 2, 95, "G2").N(0, 30, 2, 85, "A2")
        .Syn(1, P2, 8, 24, LP, 74, 22, 25, 70, -10, pan: -12, rev: 50).Chord(1, 2, Open)
        .Seq(1, 32, S16).N(1, 0, 14, 82, "A3").N(1, 16, 14, 82, "F3")
        .Fm(2, 3, 20, BP, 90, 30, 0, 55, -13, 2.0f, 45, 20, pan: 14, rev: 55, shim: 15).Voice(2, VoiceMode.Arp, ArpType.UpDown, dice: 75)
        .Seq(2, 16, E8).N(2, 0, 8, 78, "A4 C5 E5 G5").N(2, 8, 8, 78, "F4 A4 C5 E5")
        .Noise(4, 110, HP, 105, 0, 15, -12, rev: 20).Fx(MasterFxType.TapeDelay, 64, 30),
        32, kick: "x.........o.....x.........x.....o", snare: "........x.......x.......x.......", hat: "o.x.o.x.o.x.o.xxo.x.o.x.o.x.o.xo")
        .Done();

    // NIGHTBUS: C# minor, 90 BPM. Jazzy ii-V-i-VI (chord pad "minor 251" with 7ths), mono bass, a Rhodes-like tremolo tone and a swung-feel lo-fi
    // beat; the master crush adds worn tape grit.
    private static PackPreset Nightbus() => Drums(Mk("NIGHTBUS", "DOWNTEMPO", T("lofi", "jazzy", "night", "beat"), 90, Db, ScaleType.Minor, ReverbType.SmallM, 60,
            "A late-night lo-fi ride in C# minor: ii-V-i-VI 7th chords, mono bass, a tremolo electric-piano tone and a dusty beat.")
        .Syn(0, P1, 3, 22, LP, 54, 20, 3, 50, -8, oct: -1, rev: 15).Voice(0, VoiceMode.Mono, glide: 20)
        .Seq(0, 64, S16)
        .N(0, 0, 3, 100, "D#2").N(0, 6, 2, 90, "D#2").N(0, 10, 3, 95, "F#2")
        .N(0, 16, 3, 100, "G#2").N(0, 22, 2, 90, "G#2").N(0, 26, 3, 95, "B2")
        .N(0, 32, 3, 100, "C#2").N(0, 38, 2, 90, "C#2").N(0, 42, 3, 95, "E2")
        .N(0, 48, 3, 100, "A2").N(0, 54, 2, 90, "A2").N(0, 58, 3, 95, "G#2")
        .Syn(1, P2, 8, 26, LP, 76, 22, 20, 70, -10, pan: -12, rev: 45).Chord(1, 15, Open)
        .Seq(1, 64, S16).N(1, 0, 14, 80, Pk(Db, 0, 1)).N(1, 16, 14, 80, Pk(Db, 1, 1)).N(1, 32, 14, 80, Pk(Db, 2, 1)).N(1, 48, 14, 80, Pk(Db, 3, 1))
        .Syn(2, A1, 4, 30, LP, 88, 20, 4, 80, -13, pan: 14, rev: 55, grain: 25).Mod(2, LfoShape.Sine, 52, 30)
        .Seq(2, 32, E8).N(2, 0, 1, 76, "G#4").N(2, 3, 1, 70, "E5").N(2, 6, 1, 72, "D#5").N(2, 8, 2, 76, "B4").N(2, 12, 1, 70, "C#5")
        .N(2, 16, 1, 76, "F#4").N(2, 19, 1, 70, "B4").N(2, 22, 2, 72, "A4").N(2, 28, 1, 70, "G#4")
        .Prob(2, 3, 75).Prob(2, 12, 75).Prob(2, 19, 75).Prob(2, 28, 70)
        .Noise(4, 110, HP, 105, 0, 15, -12, rev: 20).Fx(MasterFxType.Crush, 55, 15),
        32, kick: "x.....o...x.....x.....o...x.....", snare: "........x.......x.......x.......", hat: "x.o.x.o.x.o.x.o.x.o.x.o.x.o.x.xo")
        .Done();

    // DUSKWALK: E dorian in planetary tuning, 80 BPM. A slow walking beat, the DOR chord pad (i - IV - bVII - v), mono sub, a high pentatonic-ish
    // plucked arpeggio and a chorus; wide LARGE.L reverb for the evening air.
    private static PackPreset Duskwalk() => Drums(Mk("DUSKWALK", "DOWNTEMPO", T("evening", "dorian", "walk", "pluck"), 80, E, ScaleType.Dorian, ReverbType.LargeL, 66,
            "An evening walk in E dorian with planetary tuning: a slow beat, DOR chord-pad changes, a deep mono bass and a plucked arpeggio.")
        .Temper(Temperament.Planetary, 3, 3, 3, 3)
        .Syn(0, P1, 3, 20, LP, 52, 20, 4, 55, -8, oct: -1, rev: 15).Voice(0, VoiceMode.Mono, glide: 30)
        .Seq(0, 64, S16).N(0, 0, 6, 100, "E2").N(0, 10, 4, 90, "E2").N(0, 16, 6, 100, "A2").N(0, 26, 4, 90, "A2")
        .N(0, 32, 6, 100, "D2").N(0, 42, 4, 90, "D2").N(0, 48, 6, 100, "B1").N(0, 58, 4, 90, "B2")
        .Syn(1, P2, 17, 26, LP, 78, 22, 40, 80, -10, pan: -12, rev: 65, shim: 15).Chord(1, 13, Spread)
        .Seq(1, 64, S16).N(1, 0, 15, 80, Pk(E, 0)).N(1, 16, 15, 80, Pk(E, 1)).N(1, 32, 15, 80, Pk(E, 2)).N(1, 48, 15, 80, Pk(E, 3))
        .Fm(2, 3, 20, BP, 92, 30, 0, 60, -13, 3.0f, 45, 20, pan: 14, rev: 60, shim: 20, grain: 20).Voice(2, VoiceMode.Arp, ArpType.Up, dice: 70)
        .Seq(2, 32, E8).N(2, 0, 16, 76, "E5 G5 B5 D6").N(2, 16, 16, 76, "A4 C#5 E5 F#5")
        .Noise(4, 110, HP, 105, 0, 15, -12, rev: 25).Fx(MasterFxType.Chorus, 30, 40),
        64, kick: "x.......o.x.....x.......o.x.....x.......o.x.....x.......o.x.....",
        snare: "........x...............x...............x...............x...............",
        hat: "..o...o...o...o...o...o...o...o...o...o...o...o...o...o...o...o...")
        .Done();

    // HAZYDAYS: F major, 96 BPM. Sunny, bossa-like groove: chord pad 1645 comping, a bouncy mono bass, a bell-like FM melody and a short tape echo.
    private static PackPreset Hazydays() => Drums(Mk("HAZYDAYS", "DOWNTEMPO", T("sunny", "bossa", "groove", "major"), 96, F, ScaleType.Major, ReverbType.SmallH, 58,
            "Sunny F major with a bossa-like groove: comping I-vi-IV-V chords, a bouncy bass, a bell melody and a dubby tape echo.")
        .Syn(0, P1, 3, 20, LP, 56, 20, 3, 40, -8, oct: -1, rev: 15).Voice(0, VoiceMode.Mono, glide: 15)
        .Seq(0, 64, S16).N(0, 0, 3, 100, "F2").N(0, 6, 2, 90, "C3").N(0, 10, 3, 95, "F2").N(0, 16, 3, 100, "D2").N(0, 22, 2, 90, "A2").N(0, 26, 3, 95, "D2")
        .N(0, 32, 3, 100, "Bb1").N(0, 38, 2, 90, "F2").N(0, 42, 3, 95, "Bb1").N(0, 48, 3, 100, "C2").N(0, 54, 2, 90, "G2").N(0, 58, 3, 95, "C2")
        .Syn(1, P2, 8, 24, LP, 82, 22, 6, 60, -10, pan: -12, rev: 45).Chord(1, 9, Close)
        .Seq(1, 64, S16)
        .N(1, 0, 3, 82, Pk(F, 0)).N(1, 6, 2, 70, Pk(F, 0)).N(1, 10, 3, 76, Pk(F, 0))
        .N(1, 16, 3, 82, Pk(F, 1)).N(1, 22, 2, 70, Pk(F, 1)).N(1, 26, 3, 76, Pk(F, 1))
        .N(1, 32, 3, 82, Pk(F, 2)).N(1, 38, 2, 70, Pk(F, 2)).N(1, 42, 3, 76, Pk(F, 2))
        .N(1, 48, 3, 82, Pk(F, 3)).N(1, 54, 2, 70, Pk(F, 3)).N(1, 58, 3, 76, Pk(F, 3))
        .Fm(2, 3, 22, BP, 94, 28, 0, 65, -12, 2.0f, 42, 20, pan: 14, rev: 50, shim: 20)
        .Seq(2, 32, E8).N(2, 0, 1, 80, "A5").N(2, 3, 1, 74, "C6").N(2, 6, 2, 76, "G5").N(2, 12, 1, 74, "F5").N(2, 14, 1, 70, "A5")
        .N(2, 16, 1, 80, "D6").N(2, 19, 1, 74, "C6").N(2, 22, 2, 76, "A5").N(2, 28, 1, 74, "G5").N(2, 30, 1, 70, "E6")
        .Prob(2, 3, 75).Prob(2, 14, 75).Prob(2, 19, 75).Prob(2, 30, 70)
        .Noise(4, 110, HP, 105, 0, 15, -12, rev: 20).Fx(MasterFxType.TapeDelay, 70, 38),
        64, kick: "x.....o...x.....x.....o.....x...x.....o...x.....x.....o.....x...", snare: "....x.......x.......x.......x.......x.......x.......x.......x.......",
        hat: "x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.")
        .Done();

    // SLOWBURN: G minor, 88 BPM. Brooding: AEO chord pad (i - VI - III - VII), a growling mono bass, dub-style reverse delay and an overdrive hint.
    private static PackPreset Slowburn() => Drums(Mk("SLOWBURN", "DOWNTEMPO", T("brooding", "dub", "minor", "bass"), 88, G, ScaleType.Minor, ReverbType.LargeL, 60,
            "A brooding G minor smoulder: i - VI - III - VII chords, a growling mono bass, a dubby reverse delay and a pinch of drive.")
        .Syn(0, P1, 7, 24, LP, 60, 25, 3, 50, -8, oct: -1, rev: 10).Voice(0, VoiceMode.Mono, glide: 30)
        .Seq(0, 64, S16).N(0, 0, 4, 105, "G2").N(0, 6, 3, 90, "G2").N(0, 12, 3, 90, "Bb2")
        .N(0, 16, 4, 105, "Eb2").N(0, 22, 3, 90, "Eb2").N(0, 28, 3, 90, "G2")
        .N(0, 32, 4, 105, "Bb1").N(0, 38, 3, 90, "Bb1").N(0, 44, 3, 90, "D2")
        .N(0, 48, 4, 105, "F2").N(0, 54, 3, 90, "F2").N(0, 60, 3, 90, "A2")
        .Syn(1, P2, 8, 22, LP, 70, 25, 40, 80, -10, pan: -12, rev: 65, shim: 10).Chord(1, 12, Open)
        .Seq(1, 64, S16).N(1, 0, 15, 82, Pk(G, 0)).N(1, 16, 15, 82, Pk(G, 1)).N(1, 32, 15, 82, Pk(G, 2)).N(1, 48, 15, 82, Pk(G, 3))
        .Fm(2, 3, 20, LP, 85, 30, 0, 75, -13, 1.5f, 40, 30, pan: 14, rev: 70, shim: 15)
        .Seq(2, 32, Qt).N(2, 2, 1, 76, "D5").N(2, 6, 1, 72, "Bb4").N(2, 10, 2, 76, "G4").N(2, 18, 1, 72, "C5").N(2, 22, 1, 72, "Bb4").N(2, 26, 2, 76, "F4")
        .Prob(2, 2, 80).Prob(2, 6, 80).Prob(2, 18, 80).Prob(2, 22, 70)
        .Noise(4, 110, HP, 105, 0, 15, -12, rev: 25).Fx(MasterFxType.Overdrive, 40, 20),
        64, kick: "x.......x.......o.....x.........x.....o.....x.......x.....o.....x.", snare: "........x...............x...............x...............x...............",
        hat: "..o...x...o...x...o...x...o...x...o...x...o...x...o...x...o...x...")
        .Done();
}
