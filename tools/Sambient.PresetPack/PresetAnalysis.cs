using System.Globalization;
using Sambient.Dsp.Effects;
using Sambient.Engine;
using Sambient.Seq;

namespace Sambient.PackTool;

/// <summary>Quality gates of the pack (shared by the generator tool and the xUnit test that checks the committed pack).</summary>
internal static class Gates
{
    public const double RmsMinDb = -24, RmsMaxDb = -16, PeakMaxDb = -1;
    public const double RenderSeconds = 45, SoloSeconds = 24, SkipSeconds = 4;
    /// <summary>First audible sound within this many seconds after PLAY; a preset tagged "swell" may take longer.</summary>
    public const double FirstSoundSeconds = 2.0, SwellFirstSoundSeconds = 5.0;
    /// <summary>Classic polyphony budget of the hardware (34 oscillators shared by the layers); presets stay within it.</summary>
    public const int MaxOscillators = PolyphonyBudget.Limit;
    /// <summary>A layer that plays notes must be audible on its own (solo, sends included) and within <see cref="SoloSpreadDb"/> of the loudest layer.</summary>
    public const double SoloFloorDb = -52, SoloSpreadDb = 32;
    public const int MinBpm = 55, MaxBpm = 100;
}

internal sealed record RenderResult(double RmsDb, double PeakDb, double LoudnessDb, double FirstSoundSec, int MaxOscillators, int MaxVoices, bool Finite, float[]? Audio);

internal sealed record PresetReportRow(string Name, string Category, int Bpm, string Features, RenderResult Full, double[] SoloRmsDb, List<string> Issues);

/// <summary>Offline render, loudness measurement and static checks of one palette. No audio device is ever opened.</summary>
internal static class PresetAnalysis
{
    private const int Fs = 48000, Block = 256;

    // ------------------------------------------------------------------ rendering

    public static RenderResult Render(PatternPalette p, double seconds, bool keepAudio = false, double skipSeconds = Gates.SkipSeconds)
    {
        var bank = new PatternBank();
        bank.Save(4, 0, p);
        var engine = new AudioEngine(Fs);
        var seq = new Sequencer(engine, bank);
        var waves = new HashSet<int>(); var noise = new HashSet<int>();
        for (int l = 0; l < 4; l++)
        {
            (l == 3 ? noise : waves).Add((int)p.GetLayer(l, ParamId.Wave));
            foreach (var st in p.Tracks[l].Steps) if (st.Locks.TryGetValue(ParamId.Wave, out var w)) (l == 3 ? noise : waves).Add((int)w);
        }
        noise.RemoveWhere(s => s is < 1 or > 8);
        Task.WaitAll(waves.Select(engine.Bank.EnsureBuiltAsync).Concat(noise.Select(engine.Noise.EnsureBuiltAsync)).ToArray());

        seq.SelectPalette(4, 0);
        var buf = new float[Block * 2];
        engine.Render(buf, Block);
        seq.Poll();
        seq.Play();

        int total = (int)(seconds * Fs), skipN = (int)(skipSeconds * Fs);
        var all = new float[total * 2];
        int maxOsc = 0, maxVoices = 0;
        bool finite = true;
        var cost = new int[3];
        for (int l = 0; l < 3; l++) cost[l] = StructureInfo.OscillatorCost((Structure)(int)p.GetLayer(l, ParamId.Structure));
        for (int pos = 0; pos < total; pos += Block)
        {
            int n = Math.Min(Block, total - pos);
            engine.Render(buf, n);
            seq.Poll();
            int osc = engine.NoiseLayer.ActiveVoices;
            for (int l = 0; l < 3; l++) osc += engine.GetLayer(l).ActiveVoices * cost[l];
            maxOsc = Math.Max(maxOsc, osc);
            maxVoices = Math.Max(maxVoices, engine.ActiveVoices);
            Array.Copy(buf, 0, all, pos * 2, n * 2);
        }
        foreach (var x in all) if (!float.IsFinite(x)) { finite = false; break; }

        int m = total - skipN;
        double sumSq = 0; float peak = 0;
        for (int i = 0; i < all.Length; i++) peak = Math.Max(peak, Math.Abs(all[i]));
        for (int i = skipN * 2; i < all.Length; i++) sumSq += (double)all[i] * all[i];
        double rms = Math.Sqrt(sumSq / (2.0 * m));
        return new RenderResult(Db(rms), Db(peak), KWeightedDb(all, skipN, m), FirstSound(all), maxOsc, maxVoices, finite, keepAudio ? all : null);
    }

    private static readonly double[] StepBeats = [32, 16, 12, 8, 4, 2, 1.5, 1, 0.75, 4.0 / 3, 0.5, 0.375, 2.0 / 3, 0.25, 0.125];

    /// <summary>Length in seconds of the longest track cycle of the palette (the pattern loop).</summary>
    public static double LoopSeconds(PatternPalette p)
    {
        double bpm = p.GetGlobal(GlobalParamId.Bpm), best = 0;
        for (int l = 0; l < 4; l++)
        {
            if (p.GetLayer(l, ParamId.Mute) >= 0.5f) continue;
            best = Math.Max(best, p.GetLayer(l, ParamId.SeqLength) * StepBeats[(int)p.GetLayer(l, ParamId.StepNote)] * 60.0 / bpm);
        }
        return best;
    }

    /// <summary>
    /// Demo render: PLAY at t = 0, the pattern runs <paramref name="seconds"/> (at least two loops when a loop is longer than half of it, capped at
    /// <paramref name="maxSeconds"/>), then STOP and the reverb rings for <paramref name="tailSeconds"/>; the last 4 s fade out. 48 kHz, 16-bit stereo WAV.
    /// </summary>
    public static (double Seconds, double PeakDb, double RmsDb) RenderDemo(PatternPalette p, string wavPath, double seconds = 60, double maxSeconds = 90, double tailSeconds = 6)
    {
        double run = Math.Min(maxSeconds, Math.Max(seconds, 2 * LoopSeconds(p)));
        var bank = new PatternBank();
        bank.Save(4, 0, p);
        var engine = new AudioEngine(Fs);
        var seq = new Sequencer(engine, bank);
        var waves = new HashSet<int>(); var noise = new HashSet<int>();
        for (int l = 0; l < 4; l++)
        {
            (l == 3 ? noise : waves).Add((int)p.GetLayer(l, ParamId.Wave));
            foreach (var st in p.Tracks[l].Steps) if (st.Locks.TryGetValue(ParamId.Wave, out var w)) (l == 3 ? noise : waves).Add((int)w);
        }
        noise.RemoveWhere(s => s is < 1 or > 8);
        Task.WaitAll(waves.Select(engine.Bank.EnsureBuiltAsync).Concat(noise.Select(engine.Noise.EnsureBuiltAsync)).ToArray());
        seq.SelectPalette(4, 0);
        var buf = new float[Block * 2];
        engine.Render(buf, Block);
        seq.Poll();
        seq.Play();
        int runN = (int)(run * Fs), total = (int)((run + tailSeconds) * Fs);
        var all = new float[total * 2];
        for (int pos = 0; pos < total; pos += Block)
        {
            if (pos >= runN && seq.IsPlaying) seq.Stop();
            int n = Math.Min(Block, total - pos);
            engine.Render(buf, n);
            seq.Poll();
            Array.Copy(buf, 0, all, pos * 2, n * 2);
        }
        int fade = 4 * Fs;
        for (int i = 0; i < fade; i++)
        {
            float g = 1f - (float)i / fade;
            int f = total - fade + i;
            all[f * 2] *= g; all[f * 2 + 1] *= g;
        }
        double sumSq = 0; float peak = 0;
        int skip = (int)(Gates.SkipSeconds * Fs);
        for (int i = 0; i < all.Length; i++) peak = Math.Max(peak, Math.Abs(all[i]));
        for (int i = skip * 2; i < runN * 2; i++) sumSq += (double)all[i] * all[i];
        WriteWav(wavPath, all);
        return (run + tailSeconds, Db(peak), Db(Math.Sqrt(sumSq / (2.0 * (runN - skip)))));
    }

    /// <summary>Seconds until the first 50 ms window with an RMS above -45 dBFS (-1 when there is none).</summary>
    private static double FirstSound(float[] all)
    {
        int win = Fs / 20;
        double thr = Math.Pow(10, -45.0 / 10) * 2.0 * win;      // sum of squares over both channels
        for (int s = 0; s + win <= all.Length / 2; s += win / 2)
        {
            double acc = 0;
            for (int i = s * 2; i < (s + win) * 2; i++) acc += (double)all[i] * all[i];
            if (acc > thr) return (double)s / Fs;
        }
        return -1;
    }

    /// <summary>RMS (dBFS) of the palette with only layer <paramref name="layer"/> unmuted.</summary>
    public static double SoloRms(PatternPalette p, int layer)
    {
        var c = p.Clone();
        for (int l = 0; l < 4; l++) if (l != layer) c.SetLayer(l, ParamId.Mute, 1);
        return Render(c, Gates.SoloSeconds).RmsDb;
    }

    private static double Db(double x) => 20 * Math.Log10(Math.Max(x, 1e-9));

    /// <summary>ITU-R BS.1770 K-weighted loudness without gating (48 kHz coefficients).</summary>
    private static double KWeightedDb(float[] interleaved, int startFrame, int frames)
    {
        double total = 0;
        for (int ch = 0; ch < 2; ch++)
        {
            double s1x1 = 0, s1x2 = 0, s1y1 = 0, s1y2 = 0, s2x1 = 0, s2x2 = 0, s2y1 = 0, s2y2 = 0, ss = 0;
            for (int i = 0; i < frames; i++)
            {
                double x = interleaved[(startFrame + i) * 2 + ch];
                double y = 1.53512485958697 * x - 2.69169618940638 * s1x1 + 1.19839281085285 * s1x2 + 1.69065929318241 * s1y1 - 0.73248077421585 * s1y2;
                s1x2 = s1x1; s1x1 = x; s1y2 = s1y1; s1y1 = y;
                double z = y - 2 * s2x1 + s2x2 + 1.99004745483398 * s2y1 - 0.99007225036621 * s2y2;
                s2x2 = s2x1; s2x1 = y; s2y2 = s2y1; s2y1 = z;
                ss += z * z;
            }
            total += ss / frames;
        }
        return -0.691 + 10 * Math.Log10(Math.Max(total, 1e-18));
    }

    public static void WriteWav(string path, float[] interleaved)
    {
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        using var w = new BinaryWriter(fs);
        int dataBytes = interleaved.Length * 2;
        w.Write("RIFF"u8); w.Write(36 + dataBytes); w.Write("WAVE"u8);
        w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)2);
        w.Write(Fs); w.Write(Fs * 4); w.Write((short)4); w.Write((short)16);
        w.Write("data"u8); w.Write(dataBytes);
        foreach (var x in interleaved) w.Write((short)Math.Round(Math.Clamp(x, -1f, 1f) * 32767f));
    }

    // ------------------------------------------------------------------ static checks

    private static readonly int[][] ScalePcs =
    [
        [0, 2, 4, 5, 7, 9, 11], [0, 2, 3, 5, 7, 8, 10], [0, 2, 3, 5, 7, 9, 10], [0, 2, 4, 6, 7, 9, 11],
        [0, 2, 4, 5, 7, 9, 10], [0, 2, 4, 7, 9], [0, 3, 5, 7, 10],
    ];

    private static ParameterStore Store(PatternPalette p)
    {
        var ps = new ParameterStore();
        for (int l = 0; l < 4; l++) foreach (var id in Enum.GetValues<ParamId>()) ps.Set(l, id, p.Layers[l][(int)id]);
        foreach (var g in PatternPalette.PatternGlobals) ps.Set(g, p.Globals[(int)g]);
        return ps;
    }

    /// <summary>
    /// Harmony check: every sounding pitch of the synth layers (after the layer's chord mode) must belong to the declared scale
    /// (global SCALE ROOT / TYPE, or the temperament key under a pure major / minor temperament). The leading tone of a minor-family
    /// scale is allowed (it is the V chord of the chord-pad progressions). Returns the offending notes.
    /// </summary>
    public static List<string> KeyIssues(PatternPalette p, out int checkedNotes)
    {
        var issues = new List<string>();
        checkedNotes = 0;
        var ps = Store(p);
        Span<int> dest = stackalloc int[ChordMapper.MaxNotes];
        for (int l = 0; l < 3; l++)
        {
            if (p.GetLayer(l, ParamId.Mute) >= 0.5f) continue;
            ChordMapper.ResolveScale(ps, l, out int root, out var type);
            var pcs = ScalePcs[(int)type];
            bool minorish = type is ScaleType.Minor or ScaleType.Dorian or ScaleType.MinorPentatonic;
            int len = (int)p.GetLayer(l, ParamId.SeqLength);
            for (int s = 0; s < len; s++)
                foreach (var note in p.Tracks[l].Steps[s].Notes)
                {
                    int n = ChordMapper.ExpandFor(ps, l, note.Note, dest);
                    for (int k = 0; k < n; k++)
                    {
                        checkedNotes++;
                        int rel = ((dest[k] - root) % 12 + 12) % 12;
                        if (Array.IndexOf(pcs, rel) >= 0 || (minorish && rel == 11 && p.GetLayer(l, ParamId.ChordStyle) >= ChordMapper.PadFirstStyle)) continue;
                        issues.Add($"L{l + 1} step {s + 1}: note {dest[k]} is outside {NoteName(root)} {ChordMapper.ScaleNames[(int)type]}");
                    }
                }
        }
        return issues;
    }

    private static readonly string[] Pc = ["C", "C#", "D", "Eb", "E", "F", "F#", "G", "Ab", "A", "Bb", "B"];
    public static string NoteName(int pc) => Pc[((pc % 12) + 12) % 12];

    /// <summary>Static validity: parameter ranges, names, tempo, note / tie placement, step content of silent tracks.</summary>
    public static List<string> StaticIssues(PackPreset pp, bool requireTempoRange = true)
    {
        var issues = new List<string>();
        var p = pp.Palette;
        string n = p.Name.TrimEnd();
        if (n.Length is < 4 or > 8 || n.Any(c => !(char.IsAsciiLetterUpper(c) || char.IsAsciiDigit(c)))) issues.Add($"name \"{n}\" must be 4..8 characters A-Z / 0-9");
        if (pp.Category.Length == 0 || pp.Description.Length < 20 || pp.Tags.Count == 0) issues.Add("category / tags / description missing");
        float bpm = p.GetGlobal(GlobalParamId.Bpm);
        if (requireTempoRange && (bpm < Gates.MinBpm || bpm > Gates.MaxBpm)) issues.Add($"BPM {bpm} outside {Gates.MinBpm}..{Gates.MaxBpm}");
        if (p.GetGlobal(GlobalParamId.Transpose) != 0) issues.Add("TRANSPOSE must be 0 (the key lives in SCALE ROOT)");
        foreach (var id in Enum.GetValues<ParamId>())
            for (int l = 0; l < 4; l++)
            {
                float v = p.Layers[l][(int)id];
                if (v != ParamTable.Clamp(id, v) || (id == ParamId.Wave && v > ParamTable.MaxWave(l))) issues.Add($"L{l + 1} {id} = {v} out of range");
            }
        foreach (var g in PatternPalette.PatternGlobals)
        {
            float v = p.Globals[(int)g];
            if (v != ParamTable.Clamp(g, v)) issues.Add($"{g} = {v} out of range");
        }
        for (int l = 0; l < 4; l++)
        {
            int len = (int)p.GetLayer(l, ParamId.SeqLength);
            for (int s = 0; s < SeqLimits.MaxSteps; s++)
            {
                var st = p.Tracks[l].Steps[s];
                if (st.IsEmpty) continue;
                if (s >= len) { issues.Add($"L{l + 1} step {s + 1} lies beyond the track length {len}"); continue; }
                foreach (var no in st.Notes)
                    if (s + no.Tie > len) issues.Add($"L{l + 1} step {s + 1}: tie {no.Tie} runs past the end of the track ({len})");
                if (st.Notes.Count > SeqLimits.MaxNotesPerStep) issues.Add($"L{l + 1} step {s + 1}: too many notes");
            }
            bool muted = p.GetLayer(l, ParamId.Mute) >= 0.5f;
            bool hasNotes = p.Tracks[l].Steps.Any(s => s.Notes.Count > 0);
            if (!muted && !hasNotes) issues.Add($"L{l + 1} is unmuted but has no notes");
        }
        return issues;
    }

    // ------------------------------------------------------------------ gates

    public static PresetReportRow Analyze(PackPreset pp, double seconds = Gates.RenderSeconds)
    {
        var p = pp.Palette;
        var issues = StaticIssues(pp);
        issues.AddRange(KeyIssues(p, out _));
        var full = Render(p, seconds);
        var solo = new double[4];
        for (int l = 0; l < 4; l++)
            solo[l] = p.GetLayer(l, ParamId.Mute) >= 0.5f ? double.NaN : SoloRms(p, l);
        issues.AddRange(LevelIssues(pp, full, solo));
        return new PresetReportRow(p.Name.TrimEnd(), pp.Category, (int)p.GetGlobal(GlobalParamId.Bpm), Features(p), full, solo, issues);
    }

    public static List<string> LevelIssues(PackPreset pp, RenderResult full, double[] soloRms)
    {
        var issues = new List<string>();
        if (!full.Finite) issues.Add("NaN / Inf in the output");
        if (full.RmsDb is < Gates.RmsMinDb or > Gates.RmsMaxDb) issues.Add($"RMS {full.RmsDb:F1} dBFS outside [{Gates.RmsMinDb}, {Gates.RmsMaxDb}]");
        if (full.PeakDb > Gates.PeakMaxDb) issues.Add($"peak {full.PeakDb:F1} dBFS above {Gates.PeakMaxDb}");
        double limit = pp.Tags.Contains("swell") ? Gates.SwellFirstSoundSeconds : Gates.FirstSoundSeconds;
        if (full.FirstSoundSec < 0 || full.FirstSoundSec > limit) issues.Add($"first sound at {full.FirstSoundSec:F1} s (limit {limit:F0} s)");
        if (full.MaxOscillators > Gates.MaxOscillators) issues.Add($"{full.MaxOscillators} oscillators exceed the budget of {Gates.MaxOscillators}");
        double loudest = soloRms.Where(double.IsFinite).DefaultIfEmpty(-99).Max();
        for (int l = 0; l < 4; l++)
        {
            if (!double.IsFinite(soloRms[l])) continue;
            if (soloRms[l] < Gates.SoloFloorDb) issues.Add($"L{l + 1} is nearly inaudible alone ({soloRms[l]:F1} dBFS)");
            else if (soloRms[l] < loudest - Gates.SoloSpreadDb) issues.Add($"L{l + 1} is {loudest - soloRms[l]:F0} dB below the loudest layer");
        }
        return issues;
    }

    // ------------------------------------------------------------------ description

    private static readonly string[] StructNames = ["DRONE1", "DRONE2", "PAD1", "PAD2", "ATMOS1", "ATMOS2"];
    private static readonly string[] ReverbNames = ["OFF", "SMALL.L", "SMALL.M", "SMALL.H", "LARGE.L", "LARGE.M", "LARGE.H", "INF.L", "INF.M", "INF.H", "MIRAGE"];
    private static readonly string[] FxNames = ["OFF", "TAPE", "REV.DLY", "DRIVE", "CRUSH", "TILT", "CHORUS"];
    private static readonly string[] TempNames = ["EQUA", "PR.MJ", "PR.MN", "PY.SH", "PY.FL", "SLFG", "CHKR", "PLNT"];

    /// <summary>Compact list of the synth features a palette uses (for the report table).</summary>
    public static string Features(PatternPalette p)
    {
        var f = new List<string>();
        f.Add(string.Join("/", Enumerable.Range(0, 3).Where(l => p.GetLayer(l, ParamId.Mute) < 0.5f).Select(l => StructNames[(int)p.GetLayer(l, ParamId.Structure)]).Distinct()));
        if (p.GetLayer(3, ParamId.Mute) < 0.5f) f.Add("NOISE" + (int)p.GetLayer(3, ParamId.Wave) + (p.GetLayer(3, ParamId.NoisePlayMode) >= 0.5f ? "-shot" : ""));
        var vm = Enumerable.Range(0, 3).Select(l => (VoiceMode)(int)p.GetLayer(l, ParamId.VoiceMode)).Where(v => v != VoiceMode.Poly).Distinct().ToList();
        if (vm.Count > 0) f.Add(string.Join("/", vm.Select(v => v.ToString().ToUpperInvariant())));
        var cs = Enumerable.Range(0, 3).Select(l => (int)p.GetLayer(l, ParamId.ChordStyle)).Where(s => s > 0).Distinct().ToList();
        if (cs.Count > 0) f.Add("CHORD " + string.Join("/", cs.Select(s => ChordMapper.StyleNames[s])));
        f.Add(NoteName((int)p.GetGlobal(GlobalParamId.ScaleRoot)) + " " + ChordMapper.ScaleNames[(int)p.GetGlobal(GlobalParamId.ScaleType)]);
        int t = (int)p.GetGlobal(GlobalParamId.Temperament);
        if (t != 0) f.Add(TempNames[t]);
        f.Add("RVB " + ReverbNames[(int)p.GetGlobal(GlobalParamId.ReverbType)]);
        int fx = (int)p.GetGlobal(GlobalParamId.FxType);
        if (fx != 0) f.Add(FxNames[fx]);
        bool grain = Enumerable.Range(0, 4).Any(l => p.GetLayer(l, ParamId.GrainSend) > 0);
        if (grain) f.Add("GRAIN " + GrainPatches.Factory[(int)p.GetGlobal(GlobalParamId.GrainType)].Name + (p.GetGlobal(GlobalParamId.GrainFreeze) >= 0.5f ? "+FRZ" : ""));
        if (Enumerable.Range(0, 4).Any(l => p.GetLayer(l, ParamId.ShimmerSend) > 0)) f.Add("SHIMMER");
        int lfos = 0;
        for (int l = 0; l < 4; l++)
        {
            if (p.GetLayer(l, ParamId.Lfo1Assign) > 0) lfos++;
            if (p.GetLayer(l, ParamId.Lfo2Assign) > 0) lfos++;
        }
        if (lfos > 0) f.Add(lfos + " LFO");
        if (Enumerable.Range(0, 3).Any(l => p.GetLayer(l, ParamId.ModDepth) > 0)) f.Add("MOD");
        int locks = p.Tracks.Sum(tr => tr.Steps.Sum(s => s.Locks.Count));
        if (locks > 0) f.Add(locks + " p-locks");
        if (p.Tracks.Any(tr => tr.Steps.Any(s => s.Probability < 100))) f.Add("prob");
        if (Enumerable.Range(0, 4).Any(l => p.GetLayer(l, ParamId.RndStep) > 0)) f.Add("RND STEP");
        var lens = Enumerable.Range(0, 4).Where(l => p.GetLayer(l, ParamId.Mute) < 0.5f).Select(l => (int)p.GetLayer(l, ParamId.SeqLength)).ToList();
        if (lens.Distinct().Count() > 1) f.Add("polymeter " + string.Join("/", lens));
        return string.Join(", ", f);
    }

    public static string F(double v) => v.ToString("F1", CultureInfo.InvariantCulture);
}
