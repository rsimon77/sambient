using Sambient.Engine;
using Sambient.Seq;
using Sambient.Seq.Import;

namespace Sambient.Tools;

/// <summary>--ambient-dump &lt;file.syx|zip&gt;: prints the decoded fields of Sonicware Ambient pattern exports per layer / track, plus the conversion warnings.</summary>
internal static class AmbientDump
{
    public static int Run(string path, IReadOnlyDictionary<string, string>? opts = null)
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        string? renderPath = null; double seconds = 20;
        if (opts != null) { opts.TryGetValue("render", out renderPath); if (opts.TryGetValue("seconds", out var sec)) double.TryParse(sec, out seconds); }
        SoloLayer = opts != null && opts.TryGetValue("solo", out var so) && int.TryParse(so, out int sl) ? sl - 1 : -1;
        foreach (var r in AmbientSyx.ReadFile(path))
        {
            Console.WriteLine($"=== {r.Source}");
            if (r.Parsed == null) { Console.WriteLine("  ERROR: " + r.Error); continue; }
            foreach (var w in r.Parsed.Warnings) Console.WriteLine("  container warning: " + w);
            Dump(r.Parsed.Pattern, $"checksum {r.Parsed.Checksum}", renderPath, seconds);
        }
        return 0;
    }

    /// <summary>--ambient-factory &lt;firmware.syx&gt; [--name ZER0] [--render out.wav --seconds N]: the same dump for the factory patterns of a firmware image.</summary>
    public static int RunFactory(string path, IReadOnlyDictionary<string, string>? opts = null)
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        string? renderPath = null, name = null; double seconds = 20;
        SoloLayer = opts != null && opts.TryGetValue("solo", out var so) && int.TryParse(so, out int sl) ? sl - 1 : -1;
        if (opts != null)
        {
            opts.TryGetValue("render", out renderPath); opts.TryGetValue("name", out name);
            if (opts.TryGetValue("seconds", out var sec)) double.TryParse(sec, out seconds);
        }
        var fi = new FileInfo(path);
        if (!fi.Exists || fi.Length > AmbientFirmware.MaxFirmwareBytes) { Console.Error.WriteLine("firmware file missing or too large"); return 1; }
        List<AmbientFactoryPattern> pats;
        try { pats = AmbientFirmware.ReadFactoryPatterns(File.ReadAllBytes(path), name); }
        catch (AmbientFormatException e) { Console.Error.WriteLine("ERROR: " + e.Message); return 1; }
        if (pats.Count == 0) { Console.Error.WriteLine("no matching factory pattern"); return 1; }
        foreach (var f in pats)
        {
            Console.WriteLine($"=== factory #{f.Index + 1} (bank {f.Index / 8 + 1}, slot {f.Index % 8 + 1}) {f.Name}: {f.StoredSteps} step records stored");
            Dump(f.Pattern, "compact SQSD", renderPath != null && pats.Count > 1 ? Path.ChangeExtension(renderPath, null) + "_" + f.Name + ".wav" : renderPath, seconds);
        }
        return 0;
    }

    private static void Dump(AmbientPattern p, string info, string? renderPath, double seconds)
    {
        {
            var s = p.Settings;
            Console.WriteLine($"  name {p.Name}  {info}");
            Console.WriteLine($"  BPM {s.BpmTenths / 10.0:F1}  level {s.PatternLevel}  FX type {s.FxType} speed {s.FxSpeed} amount {s.FxAmount} routing {s.FxRouting}  reverb type {s.ReverbType} mix {s.ReverbMix}  tuneAll {s.TuneAllCents}c");
            Console.WriteLine($"  unidentified SQPS bytes: [{Convert.ToHexString(s.Raw.AsSpan(0, 8))}] @15={s.Raw[15]:X2} @17..={s.Raw[17]:X2}");
            for (int l = 0; l < 4; l++)
            {
                var b = p.Layers[l]; var t = p.TrackBlocks[l];
                Console.WriteLine($"  L{l + 1}: struct {b.Structure} wave {b.Wave + 1} harm {b.Harmonic} pitch {b.Pitch} | filt {b.FilterType} cut {b.Cutoff} res {b.Resonance} | A {b.Attack} R {b.Release} | rev {b.ReverbSend} shim {b.ShimmerSend} | oct {b.Octave} voice {b.VoiceMode}/{b.GlideOrDetune}");
                Console.WriteLine($"      b5 {b.Byte5} b6 {b.Byte6} b7 {b.Byte7} b8 {b.Byte8} modShape {b.ModShape} key {b.TuningKey} | LFO1 {b.Lfo1} | LFO2 {b.Lfo2}");
                Console.WriteLine($"      track: len {t.Length} note {t.NoteIndex} level {t.Level} pan {t.Pan} rnd {t.RndStep} vel {t.Velocity}");
                int notes = 0, locks = 0; var tokens = new List<string>();
                for (int i = 0; i < 64; i++)
                {
                    var st = p.StepData[l][i];
                    var ns = Enumerable.Range(0, 6).Select(st.GetNote).Where(n => n.Note != 0xFF).ToList();
                    notes += ns.Count;
                    for (int k = 0; k < 28; k++) if (st.GetLock(k) >= 0) locks++;
                    if (ns.Count > 0 && i < t.Length && tokens.Count < 24) tokens.Add($"{i + 1}:{string.Join('+', ns.Select(n => n.Note))}");
                }
                Console.WriteLine($"      steps: {notes} notes, {locks} lock values; first: {string.Join(' ', tokens)}");
            }
            var c = AmbientConverter.ToPalette(p);
            foreach (var w in c.Warnings) Console.WriteLine("  convert: " + w);
            if (renderPath != null) Render(c.Palette, renderPath, seconds);
        }
    }

    private const int Fs = 48000, Block = 256;
    /// <summary>--solo N (1..4): silences the other layers and sets this one to unity level (diagnosis only).</summary>
    private static int SoloLayer = -1;

    /// <summary>Offline render of the converted palette through the engine + sequencer (no audio device, nothing persisted).</summary>
    private static void Render(PatternPalette pal, string path, double seconds)
    {
        // diagnosis: the solo layer renders at unity level (63.5 = 0 dB) so that layer spectra can be fitted against a recording
        if (SoloLayer >= 0) for (int l = 0; l < 4; l++) pal.SetLayer(l, ParamId.Level, l == SoloLayer ? 63.5f : 0);
        var project = Project.CreateNew("AmbientImport");
        project.SetPalette(4, 0, pal);
        var bank = new PatternBank(project);
        var engine = new AudioEngine(Fs);
        var seq = new Sequencer(engine, bank);
        var waves = new HashSet<int>(); var noise = new HashSet<int>();
        for (int l = 0; l < 4; l++) (l == 3 ? noise : waves).Add((int)pal.GetLayer(l, ParamId.Wave));
        Task.WaitAll(waves.Select(engine.Bank.EnsureBuiltAsync).Concat(noise.Select(engine.Noise.EnsureBuiltAsync)).ToArray());
        seq.SelectPalette(4, 0);
        engine.Render(new float[Block * 2], Block);
        seq.Poll();
        seq.Play();
        int total = (int)(seconds * Fs);
        var all = new float[total * 2]; var buf = new float[Block * 2];
        float peak = 0; double sumSq = 0; bool finite = true;
        for (int pos = 0; pos < total; pos += Block)
        {
            int n = Math.Min(Block, total - pos);
            engine.Render(buf, n); seq.Poll();
            for (int i = 0; i < n * 2; i++) { float v = buf[i]; if (!float.IsFinite(v)) finite = false; all[pos * 2 + i] = v; peak = Math.Max(peak, Math.Abs(v)); sumSq += (double)v * v; }
        }
        using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
        using (var w = new BinaryWriter(fs))
        {
            int bytes = all.Length * 2;
            w.Write("RIFF"u8); w.Write(36 + bytes); w.Write("WAVE"u8); w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)2);
            w.Write(Fs); w.Write(Fs * 4); w.Write((short)4); w.Write((short)16); w.Write("data"u8); w.Write(bytes);
            foreach (var s in all) w.Write((short)Math.Round(Math.Clamp(s, -1f, 1f) * 32767f));
        }
        double rms = Math.Sqrt(sumSq / all.Length);
        Console.WriteLine($"  rendered {seconds:F0} s: peak {peak:F3} ({20 * Math.Log10(Math.Max(peak, 1e-9)):F1} dBFS), RMS {20 * Math.Log10(Math.Max(rms, 1e-9)):F1} dBFS, finite={finite} -> {path}");
    }
}
