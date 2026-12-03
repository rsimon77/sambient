using Sambient.Engine;

namespace Sambient.Seq.Import;

/// <summary>Conversion result: the palette plus everything that could not be carried over faithfully.</summary>
public sealed class AmbientConversion
{
    public required PatternPalette Palette { get; init; }
    public List<string> Warnings { get; } = [];
}

/// <summary>
/// Maps a decoded device pattern onto a Sambient <see cref="PatternPalette"/> (and, experimentally, back). Fields whose meaning is not
/// known are left at the Sambient defaults and reported as warnings. Confidence per field: docs/ambient-pattern-format.md.
/// </summary>
public static class AmbientConverter
{
    /// <summary>Step lock slot -> Sambient parameter (the only slots identified so far; all other locks are dropped).</summary>
    public static readonly (int Slot, ParamId Id)[] LockSlots = [(0, ParamId.Harmonic), (4, ParamId.Resonance), (5, ParamId.Cutoff)];

    public static AmbientConversion ToPalette(AmbientPattern src)
    {
        var pal = new PatternPalette(src.Name);
        var res = new AmbientConversion { Palette = pal };
        var w = res.Warnings;
        var st = src.Settings;

        // ---- pattern globals
        int tenths = st.BpmTenths;
        if (tenths is < 400 or > 2500) w.Add($"tempo {tenths / 10.0:F1} BPM is outside 40-250, clamped");
        else if (tenths % 10 != 0) w.Add($"tempo {tenths / 10.0:F1} BPM rounded to a whole BPM (Sambient tempo is integer)");
        pal.SetGlobal(GlobalParamId.Bpm, (tenths + 5) / 10);
        pal.SetGlobal(GlobalParamId.PatternLevel, DeviceLevelToKnob(st.PatternLevel));
        pal.SetGlobal(GlobalParamId.FxType, st.FxType);
        pal.SetGlobal(GlobalParamId.FxSpeed, st.FxSpeed);
        pal.SetGlobal(GlobalParamId.FxAmount, st.FxAmount);
        pal.SetGlobal(GlobalParamId.ReverbType, st.ReverbType);
        pal.SetGlobal(GlobalParamId.ReverbMix, st.ReverbMix);
        pal.SetGlobal(GlobalParamId.FxRouting, st.FxRouting == 1 ? 1 : 0);
        if (st.FxType > 6) w.Add($"FX type {st.FxType} unknown, clamped");
        if (st.ReverbType is < 1 or > 9) w.Add($"reverb type {st.ReverbType} outside 1-9, clamped");
        if (st.TuneAllCents != 0) w.Add($"pattern TUNE ALL offset {st.TuneAllCents} cents is not applied (Sambient does not store it in a palette)");
        w.Add("temperament / tuning key are not decoded: EQUA is assumed");

        // ---- layers + tracks
        int droppedLocks = 0, oddNoteFields = 0, tooLoud = 0, octaveBaked = 0;
        for (int l = 0; l < 4; l++)
        {
            bool noise = l == 3;
            var b = src.Layers[l];
            var tb = src.TrackBlocks[l];
            void Set(ParamId id, float v) => pal.SetLayer(l, id, v);

            Set(ParamId.Pitch, b.Pitch);
            if (!noise) Set(ParamId.Structure, Math.Min(5, b.Structure));
            // NOISE: the device's LN.IN encoding is not decoded yet, so unknown values clamp to sample slot 8 (not to 9 = LN.IN)
            Set(ParamId.Wave, Math.Clamp(b.Wave + 1, 1, noise ? 8 : ParamTable.MaxWave(l)));
            if (noise && b.Wave > 7) w.Add($"L4: sample slot {b.Wave + 1} unknown, clamped to 8");
            Set(ParamId.Harmonic, noise ? b.Byte8 : b.Harmonic);
            Set(ParamId.Detune, b.Byte6);
            if (!noise) Set(ParamId.Balance, b.Byte8);
            Set(ParamId.ModRate, b.Byte7);
            Set(ParamId.ModDepth, Math.Abs(b.Byte5));
            Set(ParamId.ModShape, Math.Min(23, b.ModShape));
            Set(ParamId.FilterType, Math.Min(3, b.FilterType));
            Set(ParamId.Cutoff, b.Cutoff);
            Set(ParamId.Resonance, b.Resonance);
            Set(ParamId.Attack, b.Attack);
            Set(ParamId.Release, b.Release);
            Set(ParamId.ReverbSend, b.ReverbSend);
            Set(ParamId.ShimmerSend, b.ShimmerSend);
            // The hardware's OCTAVE (byte 31) shifts the keyboard input only: the step notes are stored already shifted (mean stored note
            // follows the octave by ~12 semitones per step over all 64 factory patterns) and sound at exactly the stored pitch.
            // Sambient applies OCTAVE to sequenced notes too, so the imported layer gets 0 (see docs, section 12).
            Set(ParamId.Octave, 0);
            if (b.Octave != 0) octaveBaked++;
            int vm = Math.Min(4, b.VoiceMode);
            Set(ParamId.VoiceMode, vm);
            if (vm is 1 or 2) Set(ParamId.Glide, b.GlideOrDetune);
            else if (vm == 3) Set(ParamId.UnisonDetune, b.GlideOrDetune);

            SetLfo(pal, l, 1, b.Lfo1, w);
            SetLfo(pal, l, 2, b.Lfo2, w);

            Set(ParamId.Level, DeviceLevelToKnob(tb.Level));
            Set(ParamId.Pan, Math.Clamp(tb.Pan, -63, 63));
            Set(ParamId.SeqLength, Math.Clamp(tb.Length, 1, 64));
            Set(ParamId.StepNote, Math.Min(14, tb.NoteIndex));
            Set(ParamId.RndStep, Math.Min(5, tb.RndStep));
            Set(ParamId.Velocity, Math.Clamp(tb.Velocity, 1, 127));
            if (tb.Length is < 1 or > 64) w.Add($"track {l + 1}: length {tb.Length} outside 1-64, clamped");

            int len = Math.Clamp(tb.Length, 1, 64);
            var track = pal.Tracks[l];
            for (int s = 0; s < 64; s++)
            {
                var step = src.StepData[l][s];
                var dst = track.Steps[s];
                for (int slot = 0; slot < AmbientStep.NoteSlots; slot++)
                {
                    var n = step.GetNote(slot);
                    if (n.Note == 0xFF || n.Note > 127) continue;
                    if (n.Velocity is < 1 or > 127) tooLoud++;
                    if (n.Field is not (TieNone or TieStart or TieHold or TieEnd)) oddNoteFields++;
                    if (n.Field is TieHold or TieEnd && IsTieContinuation(src, l, s, n.Note)) continue;   // covered by the note's tie
                    if (dst.Notes.Any(x => x.Note == n.Note)) continue;
                    int tie = n.Field is TieStart or TieHold or TieEnd ? TieLength(src, l, s, n.Note, len) : 1;
                    dst.Notes.Add(StepNoteData.Make(n.Note, Math.Clamp(n.Velocity, 1, 127), tie));
                }
                for (int slot = 0; slot < AmbientStep.LockSlots; slot++)
                {
                    int v = step.GetLock(slot);
                    if (v < 0) continue;
                    int mi = Array.FindIndex(LockSlots, x => x.Slot == slot);
                    if (mi < 0) { droppedLocks++; continue; }
                    var map = LockSlots[mi];
                    if (s < Math.Clamp(tb.Length, 1, 64)) dst.Locks[map.Id] = ParamTable.Clamp(map.Id, v); else droppedLocks++;
                }
            }
        }
        if (octaveBaked > 0) w.Add($"{octaveBaked} layer(s) have an OCTAVE offset: on the hardware it only shifts the keyboard, the stored notes already sound at their written pitch, so OCTAVE is set to 0");
        w.Add("step probability (DICE) is not decoded: every step plays with 100% probability");
        if (droppedLocks > 0) w.Add($"{droppedLocks} parameter lock(s) of not-yet-identified parameters dropped");
        if (tooLoud > 0) w.Add($"{tooLoud} note velocity value(s) outside 1-127 clamped");
        if (oddNoteFields > 0) w.Add($"{oddNoteFields} note(s) carry unexplained length data");
        return res;
    }

    private static void SetLfo(PatternPalette pal, int l, int which, AmbientLfo lfo, List<string> w)
    {
        int assign = Math.Min(16, lfo.Assign);
        if (which == 1 && assign is 6 or 7) { w.Add($"L{l + 1}: LFO1 target {assign} is not valid, set to OFF"); assign = 0; }
        if (which == 2 && assign == 16) { w.Add($"L{l + 1}: LFO2 target OSC LEVEL is not valid, set to OFF"); assign = 0; }
        var (sh, asg, tr, ra, de) = which == 1
            ? (ParamId.Lfo1Shape, ParamId.Lfo1Assign, ParamId.Lfo1Trig, ParamId.Lfo1Rate, ParamId.Lfo1Depth)
            : (ParamId.Lfo2Shape, ParamId.Lfo2Assign, ParamId.Lfo2Trig, ParamId.Lfo2Rate, ParamId.Lfo2Depth);
        pal.SetLayer(l, sh, Math.Min(23, lfo.Shape));
        pal.SetLayer(l, asg, assign);
        pal.SetLayer(l, tr, Math.Min(9, lfo.Trig));
        pal.SetLayer(l, ra, lfo.Rate);
        pal.SetLayer(l, de, lfo.Depth);
    }

    // ------------------------------------------------------------------ reverse (experimental)

    /// <summary>Experimental: a Sambient palette as a device pattern. Only the fields identified in the format notes are written.</summary>
    // Per-note length marker in the step record (byte 2 of each 4-byte note entry): a plain note lasts one step; a tied note is
    // repeated in every step it spans: START, HOLD in the middle steps, END on its last step (the END step is part of the note).
    // A HOLD/END without a START in the previous step is a tie wrapping round from the end of the pattern (Sambient ties cannot
    // wrap, so the remainder starts a new note at the first step).
    public const int TieNone = 0x10, TieStart = 0x13, TieHold = 0x14, TieEnd = 0x15;

    private static int FieldOf(AmbientPattern src, int layer, int step, int note)
    {
        var st = src.StepData[layer][step];
        for (int k = 0; k < AmbientStep.NoteSlots; k++) { var n = st.GetNote(k); if (n.Note == note) return n.Field; }
        return -1;
    }

    /// <summary>True when the HOLD/END entry at <paramref name="step"/> continues a tie begun in the previous step.</summary>
    private static bool IsTieContinuation(AmbientPattern src, int layer, int step, int note)
        => step > 0 && FieldOf(src, layer, step - 1, note) is TieStart or TieHold;

    /// <summary>Length in steps of the tie beginning at <paramref name="step"/> (START, or an orphan HOLD): up to and including
    /// the END step, clamped to the track length. A run that never ends holds to the end of the track.</summary>
    private static int TieLength(AmbientPattern src, int layer, int step, int note, int len)
    {
        int n = 1;
        for (int s = step + 1; s < len; s++)
        {
            int f = FieldOf(src, layer, s, note);
            if (f == TieHold) n++;
            else { if (f == TieEnd) n++; break; }
        }
        return n;
    }

    private static void PutNote(AmbientStep st, int note, int velocity, int field)
    {
        for (int slot = 0; slot < AmbientStep.NoteSlots; slot++)
            if (st.Raw[slot * 4] == 0xFF) { st.SetNote(slot, note, velocity, field); return; }
    }

    /// <summary>
    /// The device's LEVEL / PTN LVL (0..127: -inf .. +6 dB, 0 dB in the middle) is an amplitude-linear taper
    /// (gain = v / 63.5): factory pads at level 10–20 are clearly audible on the hardware recordings. Sambient's LEVEL knob is
    /// dB-linear (0 = -60 dB), so the device value is converted to the Sambient knob value giving the same gain.
    /// </summary>
    public static float DeviceLevelToKnob(int device)
    {
        if (device <= 0) return 0f;
        double db = 20 * Math.Log10(device / 63.5);
        double k = db <= 0 ? 63.5 * (1 + db / 60) : 63.5 + 63.5 * db / 6;
        return (float)Math.Clamp(Math.Round(k, 1), 1, 127);
    }

    /// <summary>Inverse of <see cref="DeviceLevelToKnob"/> (Sambient knob -> device value).</summary>
    public static int KnobToDeviceLevel(float knob)
        => (int)Math.Clamp(Math.Round(63.5 * Sambient.Dsp.Params.ParamCurves.LevelGain(knob)), 0, 127);

    public static AmbientPattern FromPalette(PatternPalette pal)
    {
        var p = new AmbientPattern { Name = pal.Name.TrimEnd() };
        var st = p.Settings;
        st.BpmTenths = (int)Math.Round(pal.GetGlobal(GlobalParamId.Bpm) * 10);
        st.PatternLevel = KnobToDeviceLevel(pal.GetGlobal(GlobalParamId.PatternLevel));
        st.FxType = (int)pal.GetGlobal(GlobalParamId.FxType);
        st.FxSpeed = (int)Math.Round(pal.GetGlobal(GlobalParamId.FxSpeed));
        st.FxAmount = (int)Math.Round(pal.GetGlobal(GlobalParamId.FxAmount));
        st.ReverbType = Math.Max(1, (int)pal.GetGlobal(GlobalParamId.ReverbType));
        st.ReverbMix = (int)Math.Round(pal.GetGlobal(GlobalParamId.ReverbMix));
        st.FxRouting = (int)pal.GetGlobal(GlobalParamId.FxRouting);
        for (int l = 0; l < 4; l++)
        {
            var b = p.Layers[l]; var tb = p.TrackBlocks[l];
            int G(ParamId id) => (int)Math.Round(pal.GetLayer(l, id));
            b.Pitch = G(ParamId.Pitch);
            b.Structure = l == 3 ? 6 : G(ParamId.Structure);
            b.Wave = G(ParamId.Wave) - 1;
            b.Harmonic = l == 3 ? 1 : G(ParamId.Harmonic);
            b.Byte6 = G(ParamId.Detune);
            b.Byte8 = l == 3 ? G(ParamId.Harmonic) : G(ParamId.Balance);
            b.Byte7 = G(ParamId.ModRate);
            b.Byte5 = Math.Min(63, G(ParamId.ModDepth));
            b.ModShape = G(ParamId.ModShape);
            b.FilterType = G(ParamId.FilterType);
            b.Cutoff = G(ParamId.Cutoff); b.Resonance = G(ParamId.Resonance);
            b.Attack = G(ParamId.Attack); b.Release = G(ParamId.Release);
            b.ReverbSend = G(ParamId.ReverbSend); b.ShimmerSend = G(ParamId.ShimmerSend);
            b.Octave = G(ParamId.Octave);
            b.VoiceMode = G(ParamId.VoiceMode);
            b.GlideOrDetune = b.VoiceMode == 3 ? G(ParamId.UnisonDetune) : G(ParamId.Glide);
            b.Lfo1 = new(G(ParamId.Lfo1Assign), G(ParamId.Lfo1Shape), G(ParamId.Lfo1Trig), G(ParamId.Lfo1Depth), G(ParamId.Lfo1Rate));
            b.Lfo2 = new(G(ParamId.Lfo2Assign), G(ParamId.Lfo2Shape), G(ParamId.Lfo2Trig), G(ParamId.Lfo2Depth), G(ParamId.Lfo2Rate));
            tb.Level = KnobToDeviceLevel(pal.GetLayer(l, ParamId.Level)); tb.Pan = G(ParamId.Pan); tb.Length = G(ParamId.SeqLength);
            tb.NoteIndex = G(ParamId.StepNote); tb.RndStep = G(ParamId.RndStep); tb.Velocity = G(ParamId.Velocity);
            for (int s = 0; s < 64; s++)
            {
                var src = pal.Tracks[l].Steps[s]; var dst = p.StepData[l][s];
                // the device stores the notes already shifted by the layer's OCTAVE (see ToPalette), so bake it in
                foreach (var n in src.Notes.Take(AmbientStep.NoteSlots))
                    for (int k = 0; k < Math.Max(1, n.Tie) && s + k < 64; k++)
                        PutNote(p.StepData[l][s + k], Math.Clamp(n.Note + 12 * b.Octave, 0, 127), n.Velocity, n.Tie <= 1 ? TieNone : k == 0 ? TieStart : k == n.Tie - 1 ? TieEnd : TieHold);
                foreach (var (slotNo, id) in LockSlots)
                    if (src.Locks.TryGetValue(id, out var v)) dst.SetLock(slotNo, (int)Math.Round(v));
            }
        }
        return p;
    }
}
