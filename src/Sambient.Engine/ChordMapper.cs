namespace Sambient.Engine;

/// <summary>Chord voicing (<see cref="ParamId.ChordVoicing"/>): CLOSE = stacked as built, OPEN = second-lowest note up an octave, SPREAD = OPEN plus the root an octave below.</summary>
public enum ChordVoicing { Close = 0, Open = 1, Spread = 2 }

/// <summary>Scale of the chord mode (<see cref="GlobalParamId.ScaleType"/>).</summary>
public enum ScaleType { Major = 0, Minor = 1, Dorian = 2, Lydian = 3, Mixolydian = 4, MajorPentatonic = 5, MinorPentatonic = 6 }

/// <summary>
/// Per-layer CHORD mode: one played key becomes up to <see cref="MaxNotes"/> notes. Sits in front of the <see cref="VoiceModeController"/>
/// (see <see cref="SynthLayer"/>), so POLY / MONO / UNISON / ARP and HOLD all see the expanded notes.
///
/// STYLES (<see cref="ParamId.ChordStyle"/>): 0 = OFF; 1..8 DIATONIC: the played note snaps to the nearest degree of the current scale and the
/// chord is stacked from that scale degree (TRIAD, 7TH, 9TH, SUS2, SUS4, ADD9, QUARTAL; POWER is the fixed root + fifth + octave);
/// 9..16 CHORD PAD: the key's pitch class above the scale root selects one of 12 chords of a fixed 4-chord progression
/// (key r: chord r mod 4, colour row r / 4: 0 = plain, 1 = with 7th, 2 = with 9th / colour tone); the chord root is the nearest instance of the
/// chord's root to the played key, so the register follows the key.
///
/// The scale comes from the layer's temperament key when a pure major / minor temperament is active (see <see cref="ResolveScale"/>), else from
/// <see cref="GlobalParamId.ScaleRoot"/> / <see cref="GlobalParamId.ScaleType"/>. Order of operations: build (close stack) -> inversion -> voicing.
///
/// TRACKING. The instance remembers, per source key (0..127), exactly the notes that key produced (<c>_srcNotes</c>) and counts, per output note,
/// how many source keys hold it (<c>_downRefs</c>): the note-off of a source releases exactly its own notes (a note shared with another still-held
/// chord stays), whatever the style is by then. HOLD keeps a second record per source (<c>_latNotes</c>, <c>_latchRefs</c>).
/// Audio thread only; no allocations (fixed arrays, stackalloc scratch, static tables).
/// </summary>
public sealed class ChordMapper
{
    public const int MaxNotes = 8;
    public const int StyleCount = 17;          // 0 = OFF + 16
    public const int PadFirstStyle = 9;

    /// <summary>Short LCD names of the styles (index = style value).</summary>
    public static readonly string[] StyleNames =
        ["OFF", "TRIAD", "7TH", "9TH", "SUS2", "SUS4", "ADD9", "QUART", "POWER",
         "P:1-6-4-5", "P:2-5-1", "P:LYDIA", "P:AEOL", "P:DORI", "P:SUS", "P:MIN2-5", "P:MIXO"];

    public static readonly string[] ScaleNames = ["MAJOR", "MINOR", "DORIAN", "LYDIAN", "MIXOLYD", "MAJ.PENT", "MIN.PENT"];
    public static readonly string[] VoicingNames = ["CLOSE", "OPEN", "SPREAD"];

    /// <summary>Semitones above the root of every scale degree.</summary>
    internal static readonly int[][] Scales =
    [
        [0, 2, 4, 5, 7, 9, 11],   // major
        [0, 2, 3, 5, 7, 8, 10],   // natural minor
        [0, 2, 3, 5, 7, 9, 10],   // dorian
        [0, 2, 4, 6, 7, 9, 11],   // lydian
        [0, 2, 4, 5, 7, 9, 10],   // mixolydian
        [0, 2, 4, 7, 9],          // major pentatonic
        [0, 3, 5, 7, 10],         // minor pentatonic
    ];

    /// <summary>Diatonic styles 1..7: scale-step offsets of the chord notes (relative to the root degree). Style 8 (POWER) is fixed intervals.</summary>
    internal static readonly int[][] DiatonicSteps =
    [
        [],                  // 0 OFF
        [0, 2, 4],           // 1 TRIAD
        [0, 2, 4, 6],        // 2 7TH
        [0, 2, 4, 6, 8],     // 3 9TH
        [0, 1, 4],           // 4 SUS2
        [0, 3, 4],           // 5 SUS4
        [0, 2, 4, 8],        // 6 ADD9
        [0, 3, 6],           // 7 QUARTAL (stacked scale fourths)
    ];

    /// <summary>POWER (style 8): root, fifth, octave.</summary>
    internal static readonly int[] PowerIntervals = [0, 7, 12];

    private enum Q { Maj, Min, Dom, Sus2, Sus4, Dim }

    /// <summary>Chord qualities x colour row (0 plain, 1 with 7th, 2 with 9th / colour tone): semitones above the chord root.</summary>
    private static readonly int[][][] Quality =
    [
        [[0, 4, 7], [0, 4, 7, 11], [0, 4, 7, 11, 14]],      // Maj
        [[0, 3, 7], [0, 3, 7, 10], [0, 3, 7, 10, 14]],      // Min
        [[0, 4, 7], [0, 4, 7, 10], [0, 4, 7, 10, 14]],      // Dom
        [[0, 2, 7], [0, 2, 7, 11], [0, 2, 7, 9]],           // Sus2
        [[0, 5, 7], [0, 5, 7, 10], [0, 5, 7, 14]],          // Sus4
        [[0, 3, 6], [0, 3, 6, 10], [0, 3, 6, 10, 14]],      // Dim
    ];

    /// <summary>Chord-pad sets (styles 9..16, index style - 9): 4 chords as (root semitones above the scale root, quality).</summary>
    private static readonly (int Root, Q Quality)[][] PadSets =
    [
        [(0, Q.Maj), (9, Q.Min), (5, Q.Maj), (7, Q.Maj)],        //  9 I - vi - IV - V
        [(2, Q.Min), (7, Q.Dom), (0, Q.Maj), (9, Q.Min)],        // 10 ii - V - I - vi
        [(0, Q.Maj), (2, Q.Maj), (11, Q.Min), (7, Q.Maj)],       // 11 lydian: I - II - vii - V
        [(0, Q.Min), (8, Q.Maj), (3, Q.Maj), (10, Q.Maj)],       // 12 aeolian: i - VI - III - VII
        [(0, Q.Min), (5, Q.Maj), (10, Q.Maj), (7, Q.Min)],       // 13 dorian: i - IV - bVII - v
        [(0, Q.Sus2), (5, Q.Sus2), (7, Q.Sus4), (9, Q.Sus2)],    // 14 suspended: Isus2 - IVsus2 - Vsus4 - VIsus2
        [(2, Q.Dim), (7, Q.Dom), (0, Q.Min), (8, Q.Maj)],        // 15 minor ii - V - i - VI
        [(0, Q.Maj), (10, Q.Maj), (5, Q.Maj), (7, Q.Min)],       // 16 mixolydian: I - bVII - IV - v
    ];

    // ------------------------------------------------------------------ pure expansion

    /// <summary>Scale root pitch class and type for a layer: the temperament key under a pure major / minor temperament, else the global scale.</summary>
    public static void ResolveScale(ParameterStore p, int layer, out int root, out ScaleType type)
    {
        var t = (Temperament)Math.Clamp((int)p.Get(GlobalParamId.Temperament), 0, (int)Temperament.Planetary);
        if (t is Temperament.PureMajor or Temperament.PureMinor)
        {
            root = Math.Clamp((int)p.Get(layer, ParamId.TuningKey), 0, 11);
            type = t == Temperament.PureMajor ? ScaleType.Major : ScaleType.Minor;
            return;
        }
        root = Math.Clamp((int)p.Get(GlobalParamId.ScaleRoot), 0, 11);
        type = (ScaleType)Math.Clamp((int)p.Get(GlobalParamId.ScaleType), 0, Scales.Length - 1);
    }

    /// <summary>Expands <paramref name="note"/> with the layer's current CHORD parameters (OFF = the note itself). Returns the note count (ascending, 0..127).</summary>
    public static int ExpandFor(ParameterStore p, int layer, int note, Span<int> dest)
    {
        int style = Math.Clamp((int)p.Get(layer, ParamId.ChordStyle), 0, StyleCount - 1);
        if (style == 0 || layer >= ParameterStore.NoiseLayerIndex) { dest[0] = note; return 1; }
        ResolveScale(p, layer, out int root, out var type);
        return Expand(style, (ChordVoicing)Math.Clamp((int)p.Get(layer, ParamId.ChordVoicing), 0, 2),
            Math.Clamp((int)p.Get(layer, ParamId.ChordInversion), 0, 3), root, type, note, dest);
    }

    /// <summary>
    /// Pure chord expansion. <paramref name="dest"/> must hold at least <see cref="MaxNotes"/> entries. Result: ascending MIDI notes inside 0..127
    /// (notes that would leave the range are dropped), at most <see cref="MaxNotes"/>. Style 0 returns the note itself.
    /// </summary>
    public static int Expand(int style, ChordVoicing voicing, int inversion, int scaleRoot, ScaleType scale, int note, Span<int> dest)
    {
        if (style <= 0 || style >= StyleCount) { dest[0] = note; return 1; }
        Span<int> c = stackalloc int[16];
        int k = 0, bass;
        if (style < PadFirstStyle)
        {
            var deg = Scales[(int)scale];
            int n = deg.Length;
            int rel = (((note - scaleRoot) % 12) + 12) % 12;
            // snap to the nearest scale degree (ties go down)
            int bestD = 0, bestPos = deg[0], bestDist = int.MaxValue;
            for (int i = 0; i < n; i++)
                for (int shift = -12; shift <= 12; shift += 12)
                {
                    int pos = deg[i] + shift, dist = Math.Abs(rel - pos);
                    if (dist < bestDist || (dist == bestDist && pos < bestPos)) { bestDist = dist; bestPos = pos; bestD = i; }
                }
            int root = note + (bestPos - rel);
            bass = root;
            if (style == 8)
                foreach (int iv in PowerIntervals) c[k++] = root + iv;
            else
            {
                int baseAbs = deg[bestD];
                foreach (int step in DiatonicSteps[style])
                {
                    int idx = bestD + step;
                    c[k++] = root + (12 * (idx / n) + deg[idx % n]) - baseAbs;
                }
            }
        }
        else
        {
            int rel = (((note - scaleRoot) % 12) + 12) % 12;
            var (cRoot, q) = PadSets[style - PadFirstStyle][rel % 4];
            int d = cRoot - rel;                       // chord root relative to the played key: nearest instance (-6..+5)
            if (d > 5) d -= 12;
            else if (d < -6) d += 12;
            int root = note + d;
            bass = root;
            foreach (int iv in Quality[(int)q][rel / 4]) c[k++] = root + iv;
        }

        for (int i = 0; i < inversion; i++) { c[0] += 12; Sort(c, k); }
        if (voicing != ChordVoicing.Close && k >= 3) { c[1] += 12; Sort(c, k); }
        if (voicing == ChordVoicing.Spread && k < c.Length) { c[k++] = bass - 12; Sort(c, k); }

        int count = 0;
        for (int i = 0; i < k && count < MaxNotes && count < dest.Length; i++)
            if ((uint)c[i] < 128u && (count == 0 || dest[count - 1] != c[i])) dest[count++] = c[i];
        if (count == 0) { dest[0] = Math.Clamp(note, 0, 127); count = 1; }
        return count;
    }

    private static void Sort(Span<int> a, int n)
    {
        for (int i = 1; i < n; i++)
        {
            int v = a[i], j = i - 1;
            while (j >= 0 && a[j] > v) { a[j + 1] = a[j]; j--; }
            a[j + 1] = v;
        }
    }

    // ------------------------------------------------------------------ per-layer tracking

    private readonly ParameterStore _params;
    private readonly int _layer;
    private readonly byte[] _srcNotes = new byte[128 * MaxNotes];
    private readonly byte[] _srcCount = new byte[128];
    private readonly byte[] _latNotes = new byte[128 * MaxNotes];
    private readonly byte[] _latCount = new byte[128];
    private readonly byte[] _downRefs = new byte[128];
    private readonly byte[] _latchRefs = new byte[128];

    public ChordMapper(ParameterStore parameters, int layer) { _params = parameters; _layer = layer; }

    /// <summary>Number of notes the source key <paramref name="src"/> currently holds (0 = none).</summary>
    public int NotesOf(int src) => (uint)src < 128 ? _srcCount[src] : 0;

    /// <summary>Copies the notes of source key <paramref name="src"/> into <paramref name="dest"/>; returns the count.</summary>
    public int GetNotes(int src, Span<int> dest)
    {
        int n = NotesOf(src);
        for (int i = 0; i < n; i++) dest[i] = _srcNotes[src * MaxNotes + i];
        return n;
    }

    /// <summary>Note-on of a source key: expands (at most <paramref name="maxNotes"/> notes, the highest are dropped) and feeds the controller.</summary>
    public void NoteOn(int src, int velocity, int maxNotes, VoiceModeController ctl)
    {
        if ((uint)src >= 128) return;
        Span<int> nw = stackalloc int[MaxNotes];
        int cnt = Math.Min(ExpandFor(_params, _layer, src, nw), Math.Clamp(maxNotes, 1, MaxNotes));
        Span<byte> old = stackalloc byte[MaxNotes];
        int oldCnt = _srcCount[src];
        for (int i = 0; i < oldCnt; i++) old[i] = _srcNotes[src * MaxNotes + i];
        for (int i = 0; i < cnt; i++) { _downRefs[nw[i]]++; _srcNotes[src * MaxNotes + i] = (byte)nw[i]; }
        _srcCount[src] = (byte)cnt;
        for (int i = 0; i < oldCnt; i++)                      // same key pressed again without a release: drop what the new chord does not use
            if (--_downRefs[old[i]] == 0) ctl.NoteOff(old[i]);
        for (int i = 0; i < cnt; i++) ctl.NoteOn(nw[i], velocity);
    }

    /// <summary>Note-off of a source key: releases exactly the notes it produced (a note another held key still uses stays).</summary>
    public void NoteOff(int src, VoiceModeController ctl)
    {
        if ((uint)src >= 128) return;
        int cnt = _srcCount[src];
        if (cnt == 0)
        {
            if (_downRefs[src] == 0) ctl.NoteOff(src);        // untracked: old behaviour
            return;
        }
        _srcCount[src] = 0;
        for (int i = 0; i < cnt; i++)
        {
            int n = _srcNotes[src * MaxNotes + i];
            if (_downRefs[n] > 0 && --_downRefs[n] == 0) ctl.NoteOff(n);
        }
    }

    /// <summary>HOLD: latches the chord of the key, or releases it if this key's chord is latched already.</summary>
    public void HoldToggle(int src, int velocity, int maxNotes, VoiceModeController ctl)
    {
        if ((uint)src >= 128) return;
        int cnt = _latCount[src];
        if (cnt > 0)
        {
            _latCount[src] = 0;
            for (int i = 0; i < cnt; i++)
            {
                int n = _latNotes[src * MaxNotes + i];
                if (_latchRefs[n] > 0 && --_latchRefs[n] == 0 && ctl.IsLatched(n)) ctl.HoldToggle(n, velocity);
            }
            return;
        }
        Span<int> nw = stackalloc int[MaxNotes];
        cnt = Math.Min(ExpandFor(_params, _layer, src, nw), Math.Clamp(maxNotes, 1, MaxNotes));
        for (int i = 0; i < cnt; i++) _latNotes[src * MaxNotes + i] = (byte)nw[i];
        _latCount[src] = (byte)cnt;
        for (int i = 0; i < cnt; i++)
            if (_latchRefs[nw[i]]++ == 0 && !ctl.IsLatched(nw[i])) ctl.HoldToggle(nw[i], velocity);
    }

    /// <summary>Forgets the latch records (call together with <see cref="VoiceModeController.ClearHolds"/>).</summary>
    public void ClearHolds()
    {
        Array.Clear(_latCount); Array.Clear(_latchRefs);
    }

    /// <summary>Forgets everything (panic).</summary>
    public void Reset()
    {
        Array.Clear(_srcCount); Array.Clear(_downRefs); ClearHolds();
    }
}
