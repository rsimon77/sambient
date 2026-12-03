using Sambient.Dsp.Effects;
using Sambient.Dsp.Params;
using Sambient.Engine;
using Sambient.Seq;

namespace Sambient.PackTool;

/// <summary>
/// Fluent builder for one pattern palette of the pack. Notes are written as names ("C3 E3 G3"; C4 = MIDI 60, the NOISE layer plays its
/// sample at C4), layer levels in dB relative to a unity mix (per-layer offsets and the pattern level come from the calibration table so every preset lands at the
/// same loudness: see <c>--calibrate</c>). Layers are 0..2 (synth) and 3 (NOISE).
/// </summary>
internal sealed class PresetBuilder
{
    public const int Wh = (int)StepNote.Whole1_1;

    private readonly PatternPalette _p;
    private readonly float[] _db = new float[4];
    private readonly float[] _off;
    private readonly float _patternDb;
    private readonly string _category, _description;
    private readonly string[] _tags;

    public PresetBuilder(string name, string category, string description, string[] tags, int bpm, int root, ScaleType scale, ReverbType reverb, int reverbMix, float[] layerOffsetDb, float patternLevelDb)
    {
        _p = new PatternPalette(name);
        _category = category; _description = description; _tags = tags; _off = layerOffsetDb; _patternDb = patternLevelDb;
        _p.SetGlobal(GlobalParamId.Bpm, bpm);
        _p.SetGlobal(GlobalParamId.ScaleRoot, root);
        _p.SetGlobal(GlobalParamId.ScaleType, (float)scale);
        _p.SetGlobal(GlobalParamId.ReverbType, (float)reverb);
        _p.SetGlobal(GlobalParamId.ReverbMix, reverbMix);
        for (int l = 0; l < 4; l++) { _p.SetLayer(l, ParamId.Mute, 0); Seq(l, 1, StepNote.Whole1_1); }
        _p.SetLayer(3, ParamId.NoisePlayMode, 0);
        // layers that are not set up stay silent (-inf) until Syn / Noise gives them a level
        for (int l = 0; l < 4; l++) _db[l] = float.NegativeInfinity;
    }

    // ------------------------------------------------------------------ pitch names

    public static int Midi(string name)
    {
        int pc = name[0] switch { 'C' => 0, 'D' => 2, 'E' => 4, 'F' => 5, 'G' => 7, 'A' => 9, 'B' => 11, _ => throw new ArgumentException(name) };
        int i = 1;
        while (i < name.Length && (name[i] == '#' || name[i] == 'b')) { pc += name[i] == '#' ? 1 : -1; i++; }
        int oct = int.Parse(name[i..]);
        return 12 * (oct + 1) + pc;
    }

    // ------------------------------------------------------------------ layers

    /// <summary>A synth layer. <paramref name="db"/> is the layer's mix level relative to a unity mix (0 dB = LEVEL 63.5).</summary>
    public PresetBuilder Syn(int l, Structure st, int wave, int harm, FilterType ft, int cut, int reso, int atk, int rel, float db,
        int pan = 0, int oct = 0, int rev = 0, int shim = 0, int grain = 0, int pitch = 0, float detune = 63.5f, float bal = 63.5f)
    {
        _db[l] = db;
        _p.SetLayer(l, ParamId.Structure, (float)st); _p.SetLayer(l, ParamId.Wave, wave); _p.SetLayer(l, ParamId.Harmonic, harm);
        _p.SetLayer(l, ParamId.FilterType, (float)ft); _p.SetLayer(l, ParamId.Cutoff, cut); _p.SetLayer(l, ParamId.Resonance, reso);
        _p.SetLayer(l, ParamId.Attack, atk); _p.SetLayer(l, ParamId.Release, rel);
        _p.SetLayer(l, ParamId.Pan, pan); _p.SetLayer(l, ParamId.Octave, oct);
        _p.SetLayer(l, ParamId.ReverbSend, rev); _p.SetLayer(l, ParamId.ShimmerSend, shim); _p.SetLayer(l, ParamId.GrainSend, grain);
        _p.SetLayer(l, ParamId.Pitch, pitch); _p.SetLayer(l, ParamId.Detune, detune); _p.SetLayer(l, ParamId.Balance, bal);
        return this;
    }

    /// <summary>ATMOS2 FM layer with the modulator ratio given as a ratio (0.5..15.99) instead of the PITCH knob value.</summary>
    public PresetBuilder Fm(int l, int wave, int harm, FilterType ft, int cut, int reso, int atk, int rel, float db, float ratio, int fmAmt, int feedback,
        int pan = 0, int oct = 0, int rev = 0, int shim = 0, int grain = 0)
        => Syn(l, Structure.Atmos2, wave, harm, ft, cut, reso, atk, rel, db, pan, oct, rev, shim, grain, ParamCurves.Atmos2RatioToPitch(ratio), feedback, fmAmt);

    /// <summary>The NOISE layer: sample slot 1..8 (1 RAIN, 2 FIRE, 3 RMBL, 4 FRST, 5 SEA, 6 WIND, 7 WODS, 8 FLUT), HARMONIC = sample / white-noise balance.</summary>
    public PresetBuilder Noise(int slot, int bal, FilterType ft, int cut, int atk, int rel, float db, int pan = 0, int rev = 0, int shim = 0, int grain = 0,
        bool shot = false, int reso = 30, int pitch = 0)
    {
        const int l = 3;
        _db[l] = db;
        _p.SetLayer(l, ParamId.Wave, slot); _p.SetLayer(l, ParamId.Harmonic, bal); _p.SetLayer(l, ParamId.FilterType, (float)ft);
        _p.SetLayer(l, ParamId.Cutoff, cut); _p.SetLayer(l, ParamId.Resonance, reso); _p.SetLayer(l, ParamId.Attack, atk); _p.SetLayer(l, ParamId.Release, rel);
        _p.SetLayer(l, ParamId.Pan, pan); _p.SetLayer(l, ParamId.ReverbSend, rev); _p.SetLayer(l, ParamId.ShimmerSend, shim); _p.SetLayer(l, ParamId.GrainSend, grain);
        _p.SetLayer(l, ParamId.NoisePlayMode, shot ? 1 : 0); _p.SetLayer(l, ParamId.Pitch, pitch);
        return this;
    }

    public PresetBuilder Voice(int l, VoiceMode vm, ArpType arp = ArpType.Up, int glide = 20, int unison = 40, int dice = 100)
    {
        _p.SetLayer(l, ParamId.VoiceMode, (float)vm); _p.SetLayer(l, ParamId.ArpType, (float)arp);
        _p.SetLayer(l, ParamId.Glide, glide); _p.SetLayer(l, ParamId.UnisonDetune, unison); _p.SetLayer(l, ParamId.ArpProbability, dice);
        return this;
    }

    /// <summary>CHORD mode: style 1..8 diatonic (TRIAD, 7TH, 9TH, SUS2, SUS4, ADD9, QUART, POWER), 9..16 chord-pad progressions.</summary>
    public PresetBuilder Chord(int l, int style, ChordVoicing voicing = ChordVoicing.Close, int inversion = 0)
    {
        _p.SetLayer(l, ParamId.ChordStyle, style); _p.SetLayer(l, ParamId.ChordVoicing, (float)voicing); _p.SetLayer(l, ParamId.ChordInversion, inversion);
        return this;
    }

    public PresetBuilder Mod(int l, LfoShape shape, int rate, int depth)
    {
        _p.SetLayer(l, ParamId.ModShape, (float)shape); _p.SetLayer(l, ParamId.ModRate, rate); _p.SetLayer(l, ParamId.ModDepth, depth);
        return this;
    }

    public PresetBuilder Lfo(int l, int which, LfoShape shape, LfoAssign assign, int trig, int rate, int depth)
    {
        var (sh, a, t, r, d) = which == 1
            ? (ParamId.Lfo1Shape, ParamId.Lfo1Assign, ParamId.Lfo1Trig, ParamId.Lfo1Rate, ParamId.Lfo1Depth)
            : (ParamId.Lfo2Shape, ParamId.Lfo2Assign, ParamId.Lfo2Trig, ParamId.Lfo2Rate, ParamId.Lfo2Depth);
        _p.SetLayer(l, sh, (float)shape); _p.SetLayer(l, a, (float)assign); _p.SetLayer(l, t, trig); _p.SetLayer(l, r, rate); _p.SetLayer(l, d, depth);
        return this;
    }

    // ------------------------------------------------------------------ sequence

    /// <summary>Track length in steps, the step length (NOTE) and RND STEP (0 OFF, 1 = 1, 2 = 2, 3 = 4, 4 = 8, 5 = 16 steps).</summary>
    public PresetBuilder Seq(int l, int length, StepNote note, int rndStep = 0)
    {
        _p.SetLayer(l, ParamId.SeqLength, length); _p.SetLayer(l, ParamId.StepNote, (float)note); _p.SetLayer(l, ParamId.RndStep, rndStep);
        return this;
    }

    /// <summary>Puts the notes of <paramref name="notes"/> (space separated names) on a step; <paramref name="tie"/> = steps the notes sound for.</summary>
    public PresetBuilder N(int l, int step, int tie, int vel, string notes)
    {
        foreach (var n in notes.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            _p.Tracks[l].Steps[step].Notes.Add(StepNoteData.Make(Midi(n), vel, tie));
        return this;
    }

    public PresetBuilder Prob(int l, int step, int percent) { _p.Tracks[l].Steps[step].Probability = percent; return this; }

    public PresetBuilder Lock(int l, int step, ParamId id, float v) { _p.Tracks[l].Steps[step].Locks[id] = v; return this; }

    // ------------------------------------------------------------------ pattern globals

    public PresetBuilder Fx(MasterFxType type, int speed, int amount, bool pre = false)
    {
        _p.SetGlobal(GlobalParamId.FxType, (float)type); _p.SetGlobal(GlobalParamId.FxSpeed, speed); _p.SetGlobal(GlobalParamId.FxAmount, amount);
        _p.SetGlobal(GlobalParamId.FxRouting, pre ? 1 : 0);
        return this;
    }

    /// <summary>GRAIN send effect: patch 0..15 (CLOUD, SHIMMER, OCT DWN, RVSWELL, STUTTER, FROZEN, SCATTER, SLOWMO, FIFTHS, OCT RND, SCALE, GLITCH, SMEAR, RAIN, TIDE, CHOIR), macros A / B (63.5 = as stored), capture length 0..3 = 1/8..1 bar, return level, send into the reverb.</summary>
    public PresetBuilder Grain(int type, int a, int b, int sync, int mix, int toReverb, bool freeze = false)
    {
        _p.SetGlobal(GlobalParamId.GrainType, type); _p.SetGlobal(GlobalParamId.GrainA, a); _p.SetGlobal(GlobalParamId.GrainB, b);
        _p.SetGlobal(GlobalParamId.GrainSync, sync); _p.SetGlobal(GlobalParamId.GrainMix, mix); _p.SetGlobal(GlobalParamId.GrainToReverb, toReverb);
        _p.SetGlobal(GlobalParamId.GrainFreeze, freeze ? 1 : 0);
        return this;
    }

    public PresetBuilder Temper(Temperament t, params int[] keys)
    {
        _p.SetGlobal(GlobalParamId.Temperament, (float)t);
        for (int l = 0; l < keys.Length && l < 4; l++) _p.SetLayer(l, ParamId.TuningKey, keys[l]);
        return this;
    }

    public PresetBuilder PatternLevel(float knob) { _p.SetGlobal(GlobalParamId.PatternLevel, knob); return this; }
    public PresetBuilder Bars(int bars) { _p.PatternBars = bars; return this; }
    public PresetBuilder Rnd() { _p.SetGlobal(GlobalParamId.RndSeq, 1); return this; }

    // ------------------------------------------------------------------ result

    /// <summary>Layer LEVEL / PATTERN LEVEL knob (0..127) of a dB value: -60 dB at 0, 0 dB at 63.5, +6 dB at 127.</summary>
    public static float KnobToDb(float k) => k <= 63.5f ? -60f * (1f - k / 63.5f) : 6f * (k - 63.5f) / 63.5f;

    public static float DbToKnob(float db) => Math.Clamp(db <= 0f ? 63.5f * (1f + db / 60f) : 63.5f + db * 63.5f / 6f, 0f, 127f);

    /// <summary>Applies the layer levels (plus the loudness trim) and returns the finished preset. Layers without a level are muted.</summary>
    /// <summary>The designed (pre-calibration) level of a layer in dB, -inf when the layer is unused.</summary>
    public float BaseDb(int l) => _db[l];

    public PackPreset Done()
    {
        for (int l = 0; l < 4; l++)
        {
            if (float.IsNegativeInfinity(_db[l])) { _p.SetLayer(l, ParamId.Level, 0); _p.SetLayer(l, ParamId.Mute, 1); }
            else _p.SetLayer(l, ParamId.Level, DbToKnob(_db[l] + _off[l]));
        }
        _p.SetGlobal(GlobalParamId.PatternLevel, DbToKnob(_patternDb));
        return new PackPreset { Palette = _p, Category = _category, Tags = _tags, Description = _description };
    }
}
