using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Sambient.Seq;

/// <summary>Outcome of reading a project file: the project, or a human-readable error. Warnings list tolerated problems.</summary>
public sealed record ProjectLoadResult(Project? Project, string? Error, IReadOnlyList<string> Warnings)
{
    public bool Ok => Project != null;
    public static ProjectLoadResult Fail(string error) => new(null, error, []);
}

/// <summary>
/// The <c>.sambient</c> project file: ONE versioned JSON document (UTF-8, indented). Palettes reuse the pattern format of
/// <see cref="PatternJson"/>; chains and settings are stored by name. Loading is tolerant (unknown fields ignored, missing
/// fields default, values clamped, unreadable palettes become INIT with a warning); a file that is not a Sambient project yields
/// an error result and never an exception.
/// <code>
/// { "format": "sambient-project", "version": 1, "name": "Evening", "created": "2026-11-27T10:00:00+00:00", "modified": "...",
///   "settings": { "bpmMode": "Pattern", "resetReverb": false, "muteMode": "Sound", "metronomeVolume": 8, "preCount": 2, "masterTuneCents": 0 },
///   "chains": [ { "name": "Song", "entries": [ { "bank": 0, "slot": 3 }, { "bank": 4, "slot": 0 } ],
///                 "loop": true, "repeats": 4, "relaxation": true, "fadeSeconds": 10, "fadeInSeconds": 0 } ],
///   "palettes": [ { "format": "sambient-pattern", "version": 1, "name": "DEEPDRFT", ... }, ... 128 entries (index = bank * 16 + slot) ... ],
///   "samples": {} }
/// </code>
/// SAMPLES. The "samples" section carries the project's own NOISE-layer textures, so a project is self-contained:
/// <code>
/// "samples": { "S1": { "name": "MYPAD", "sampleRate": 32000, "frames": 256000, "channels": 2, "pcm16": "&lt;base64&gt;" }, ... "S8": ... }
/// </code>
/// Keys are "S1".."S8" (NOISE slot, 1-based); only overridden slots are present, every other slot uses the procedural factory
/// texture. <c>pcm16</c> is base64 of little-endian signed 16-bit PCM: interleaved L,R for <c>channels</c> 2, plain samples for 1 (a
/// recording with identical channels is stored once). 8 s stereo at 32 kHz = 1 024 000 bytes ~ 1.4 MB of base64 per slot, so a project
/// with all eight slots replaced is ~11 MB. Entries with other keys, or malformed ones, are skipped with a warning (unknown keys are kept in
/// <see cref="Project.SamplesJson"/> and written back verbatim). If files grow too large the planned container is a zip (<c>project.json</c> +
/// <c>samples/*.wav</c>); the loader would sniff the "PK" magic, so JSON projects keep loading.
/// </summary>
public static class ProjectFile
{
    public const string FormatId = "sambient-project";
    public const int Version = 1;
    public const string Extension = ".sambient";

    // ------------------------------------------------------------ write

    /// <summary>Serializes the project. <paramref name="overlay"/> substitutes one palette (autosave: the live, not yet saved edit).</summary>
    public static string Serialize(Project p, (int Index, PatternPalette Palette)? overlay = null)
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms, new JsonWriterOptions { Indented = true }))
        {
            w.WriteStartObject();
            w.WriteString("format", FormatId);
            w.WriteNumber("version", Version);
            w.WriteString("name", p.Name);
            w.WriteString("created", p.Created.ToString("o", CultureInfo.InvariantCulture));
            w.WriteString("modified", p.Modified.ToString("o", CultureInfo.InvariantCulture));

            var s = p.Settings;
            w.WriteStartObject("settings");
            w.WriteString("bpmMode", s.BpmMode.ToString());
            w.WriteBoolean("resetReverb", s.ResetReverbOnChange);
            w.WriteString("muteMode", s.MuteMode.ToString());
            w.WriteNumber("metronomeVolume", s.MetronomeVolume);
            w.WriteNumber("preCount", s.PreCount);
            w.WriteNumber("masterTuneCents", s.MasterTuneCents);
            w.WriteEndObject();

            w.WriteStartArray("chains");
            foreach (var c in p.GetChains())
            {
                w.WriteStartObject();
                w.WriteString("name", c.Name);
                w.WriteStartArray("entries");
                foreach (var e in c.Entries) { w.WriteStartObject(); w.WriteNumber("bank", e.Bank); w.WriteNumber("slot", e.Slot); w.WriteEndObject(); }
                w.WriteEndArray();
                w.WriteBoolean("loop", c.Loop);
                w.WriteNumber("repeats", c.Repeats);
                w.WriteBoolean("relaxation", c.Relaxation);
                w.WriteNumber("fadeSeconds", c.FadeSeconds);
                w.WriteNumber("fadeInSeconds", c.FadeInSeconds);
                w.WriteEndObject();
            }
            w.WriteEndArray();

            w.WriteStartObject("waveNames");       // user WAVE names (WT.RN): { "3": "MYWAVE" }
            var wn = p.GetWaveNames();
            for (int i = 0; i < wn.Length; i++)
                if (wn[i] != null) w.WriteString((i + 1).ToString(CultureInfo.InvariantCulture), wn[i]);
            w.WriteEndObject();

            w.WriteStartArray("grainPatches");        // user GRAIN patches stored over factory patches (by factory name)
            foreach (var kv in p.GetGrainPatches().OrderBy(k => k.Key, StringComparer.Ordinal))
            {
                var g = kv.Value;
                w.WriteStartObject();
                w.WriteString("name", kv.Key);
                w.WriteNumber("sizeMs", g.SizeMs); w.WriteNumber("density", g.Overlap); w.WriteNumber("position", g.Position);
                w.WriteNumber("warp", g.Warp); w.WriteNumber("reverse", g.Reverse); w.WriteNumber("spread", g.Spread);
                w.WriteNumber("pitch", g.PitchSemis); w.WriteNumber("pitchRand", g.PitchRand);
                w.WriteString("pitchMode", g.PitchMode.ToString()); w.WriteString("shape", g.Shape.ToString());
                w.WriteNumber("feedback", g.Feedback); w.WriteBoolean("freeze", g.Freeze);
                w.WriteEndObject();
            }
            w.WriteEndArray();

            w.WriteStartArray("palettes");
            for (int i = 0; i < Project.SlotCount; i++)
            {
                var pal = overlay is { } o && o.Index == i ? o.Palette : p.GetPalette(i / PatternBank.SlotsPerBank, i % PatternBank.SlotsPerBank);
                using var doc = JsonDocument.Parse(PatternJson.Serialize(pal));
                doc.RootElement.WriteTo(w);
            }
            w.WriteEndArray();

            w.WritePropertyName("samples");
            WriteSamples(w, p);
            WriteFluxSources(w, p);
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    private static void WriteSamples(Utf8JsonWriter w, Project p)
    {
        w.WriteStartObject();
        // unknown / future entries first (verbatim), except keys this version owns
        if (!string.IsNullOrWhiteSpace(p.SamplesJson))
        {
            try
            {
                using var sd = JsonDocument.Parse(p.SamplesJson);
                if (sd.RootElement.ValueKind == JsonValueKind.Object)
                    foreach (var prop in sd.RootElement.EnumerateObject())
                    {
                        if (SlotOfKey(prop.Name) > 0) continue;
                        prop.WriteTo(w);
                    }
            }
            catch (JsonException) { }
        }
        foreach (int slot in p.UserSampleSlots)
        {
            var u = p.GetUserSample(slot);
            if (u == null) continue;
            w.WriteStartObject("S" + slot.ToString(CultureInfo.InvariantCulture));
            w.WriteString("name", u.Name);
            w.WriteNumber("sampleRate", u.SampleRate);
            w.WriteNumber("frames", u.Frames);
            w.WriteNumber("channels", u.Right == null ? 1 : 2);
            var bytes = new byte[u.Frames * (u.Right == null ? 1 : 2) * 2];
            for (int i = 0; i < u.Frames; i++)
            {
                if (u.Right == null) System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(i * 2), u.Left[i]);
                else
                {
                    System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(i * 4), u.Left[i]);
                    System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(i * 4 + 2), u.Right[i]);
                }
            }
            w.WriteBase64String("pcm16", bytes);
            w.WriteEndObject();
        }
        w.WriteEndObject();
    }

    /// <summary>Written only when at least one FLUXY user slot is filled, so projects without user sources stay byte-identical.</summary>
    private static void WriteFluxSources(Utf8JsonWriter w, Project p)
    {
        var slots = p.UserFluxSlots;
        if (slots.Count == 0) return;
        w.WriteStartArray("fluxSources");
        foreach (int slot in slots)
        {
            var u = p.GetUserFlux(slot);
            if (u == null) continue;
            w.WriteStartObject();
            w.WriteNumber("slot", slot);
            w.WriteString("name", u.Name);
            w.WriteNumber("sampleRate", u.SampleRate);
            w.WriteNumber("root", Math.Round(u.RootMidi, 3));
            w.WriteNumber("frames", u.Frames);
            var bytes = new byte[u.Frames * 2];
            for (int i = 0; i < u.Frames; i++) System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(i * 2), u.Pcm[i]);
            w.WriteBase64String("data", bytes);
            w.WriteEndObject();
        }
        w.WriteEndArray();
    }

    /// <summary>"S1".."S8" -> 1..8, anything else -> 0.</summary>
    private static int SlotOfKey(string key)
        => key.Length == 2 && key[0] == 'S' && key[1] >= '1' && key[1] <= (char)('0' + Sambient.Dsp.Noise.NoiseBank.SlotCount) ? key[1] - '0' : 0;

    /// <summary>
    /// Atomic write: the text goes to "file.tmp" first, the previous version (if any) is copied to "file.bak" (when
    /// <paramref name="keepBackup"/>), then the temp file replaces the target. Throws IOException / UnauthorizedAccessException.
    /// </summary>
    public static void WriteAtomic(string path, string text, bool keepBackup)
    {
        string? dir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, text, new UTF8Encoding(false));
        try
        {
            if (keepBackup && File.Exists(path)) File.Copy(path, Path.ChangeExtension(path, ".bak"), overwrite: true);
            File.Move(tmp, path, overwrite: true);
        }
        catch
        {
            try { File.Delete(tmp); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            throw;
        }
    }

    /// <summary>
    /// Saves to <paramref name="path"/> (atomic, previous version kept as .bak). On success the project's file path is updated, its
    /// modified time stamped and the dirty flag cleared. Returns null on success or the error text.
    /// </summary>
    public static string? Save(Project p, string path, (int Index, PatternPalette Palette)? overlay = null)
    {
        try
        {
            var now = DateTimeOffset.UtcNow;
            var prev = p.Modified;
            p.Modified = now;
            string json = Serialize(p, overlay);
            try { WriteAtomic(path, json, keepBackup: true); }
            catch { p.Modified = prev; throw; }
            p.FilePath = Path.GetFullPath(path);
            p.MarkClean();
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            return e.Message;
        }
    }

    // ------------------------------------------------------------ read

    public static ProjectLoadResult Load(string path)
    {
        string text;
        try { text = File.ReadAllText(path); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            return ProjectLoadResult.Fail($"Cannot read \"{Path.GetFileName(path)}\": {e.Message}");
        }
        var r = Parse(text);
        if (r.Project != null) { r.Project.FilePath = Path.GetFullPath(path); r.Project.MarkClean(); }
        return r;
    }

    public static ProjectLoadResult Parse(string json)
    {
        JsonDocument doc;
        try { doc = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip }); }
        catch (JsonException e) { return ProjectLoadResult.Fail("The file is damaged (not valid JSON): " + e.Message); }
        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return ProjectLoadResult.Fail("The file is not a Sambient project.");
            bool hasFormat = root.TryGetProperty("format", out var f) && f.ValueKind == JsonValueKind.String;
            if (hasFormat && f.GetString() != FormatId) return ProjectLoadResult.Fail($"The file is not a Sambient project (format \"{f.GetString()}\").");
            if (!hasFormat && !root.TryGetProperty("palettes", out _)) return ProjectLoadResult.Fail("The file is not a Sambient project.");

            var warnings = new List<string>();
            try { return new ProjectLoadResult(Read(root, warnings), null, warnings); }
            catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException or ArgumentException or OverflowException)
            {
                return ProjectLoadResult.Fail("The project file is damaged: " + e.Message);
            }
        }
    }

    private static Project Read(JsonElement root, List<string> warnings)
    {
        var proj = Project.CreateNew();
        int version = ProjectFile.Version;
        if (root.TryGetProperty("version", out var ve) && Num(ve, out double v)) version = (int)v;
        if (version > Version) warnings.Add($"Created by a newer Sambient (format version {version}); unknown parts are ignored.");
        proj.LoadedFormatVersion = version;

        string name = root.TryGetProperty("name", out var ne) && ne.ValueKind == JsonValueKind.String ? ne.GetString() ?? "" : "";
        var settings = new ProjectSettings();
        if (root.TryGetProperty("settings", out var se) && se.ValueKind == JsonValueKind.Object) settings = ReadSettings(se);
        proj.LoadMeta(name, settings);

        if (root.TryGetProperty("created", out var ce) && ce.ValueKind == JsonValueKind.String
            && DateTimeOffset.TryParse(ce.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var created)) proj.Created = created;
        if (root.TryGetProperty("modified", out var me) && me.ValueKind == JsonValueKind.String
            && DateTimeOffset.TryParse(me.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var modified)) proj.Modified = modified;

        var chains = new List<SongChain>();
        if (root.TryGetProperty("chains", out var cs) && cs.ValueKind == JsonValueKind.Array)
            foreach (var ce2 in cs.EnumerateArray()) if (ce2.ValueKind == JsonValueKind.Object) chains.Add(ReadChain(ce2));
        proj.LoadChains(chains);

        var waveNames = new List<KeyValuePair<int, string>>();
        if (root.TryGetProperty("waveNames", out var wne) && wne.ValueKind == JsonValueKind.Object)
            foreach (var pr in wne.EnumerateObject())
                if (int.TryParse(pr.Name, NumberStyles.Integer, CultureInfo.InvariantCulture, out int wi) && pr.Value.ValueKind == JsonValueKind.String)
                    waveNames.Add(new(wi, pr.Value.GetString() ?? ""));
        proj.LoadWaveNames(waveNames);

        var grain = new List<KeyValuePair<string, Sambient.Dsp.Effects.GrainParams>>();
        if (root.TryGetProperty("grainPatches", out var gp) && gp.ValueKind == JsonValueKind.Array)
            foreach (var ge in gp.EnumerateArray())
                if (ge.ValueKind == JsonValueKind.Object && ge.TryGetProperty("name", out var gn) && gn.ValueKind == JsonValueKind.String)
                {
                    int gi = Sambient.Dsp.Effects.GrainPatches.IndexOf(gn.GetString());
                    if (gi < 0) { warnings.Add($"Unknown GRAIN patch \"{gn.GetString()}\" ignored."); continue; }
                    grain.Add(new(gn.GetString()!, ReadGrain(ge, Sambient.Dsp.Effects.GrainPatches.Factory[gi].Base)));
                }
        proj.LoadGrainPatches(grain);

        int bad = 0, seen = 0;
        var fluxUserRefs = new SortedSet<int>();          // user slots (1..8) that some FLUXY layer points at
        if (root.TryGetProperty("palettes", out var ps) && ps.ValueKind == JsonValueKind.Array)
        {
            foreach (var pe in ps.EnumerateArray())
            {
                if (seen >= Project.SlotCount) break;
                int bank = seen / PatternBank.SlotsPerBank, slot = seen % PatternBank.SlotsPerBank;
                seen++;
                var pal = pe.ValueKind == JsonValueKind.Object ? PatternJson.TryParse(pe.GetRawText(), warnings) : null;
                if (pal == null) { bad++; pal = new PatternPalette("INIT"); }
                else
                    for (int l = 0; l < SeqLimits.Tracks; l++)
                    {
                        int fs = (int)pal.Layers[l][(int)Sambient.Engine.ParamId.FluxSource];
                        if ((int)pal.Layers[l][(int)Sambient.Engine.ParamId.Structure] == (int)Sambient.Engine.Structure.Flux && fs > Sambient.Dsp.Flux.FluxBank.FactoryCount)
                            fluxUserRefs.Add(fs - Sambient.Dsp.Flux.FluxBank.FactoryCount);
                    }
                proj.LoadSlot(bank, slot, pal);
            }
        }
        for (; seen < Project.SlotCount; seen++)
            proj.LoadSlot(seen / PatternBank.SlotsPerBank, seen % PatternBank.SlotsPerBank, new PatternPalette("INIT"));
        int missing = Project.SlotCount - Math.Min(Project.SlotCount, CountArray(root, "palettes"));
        if (bad > 0) warnings.Add($"{bad} palette(s) could not be read and were replaced by INIT.");
        if (missing > 0) warnings.Add($"{missing} palette(s) were missing and were replaced by INIT.");

        if (root.TryGetProperty("samples", out var sm) && sm.ValueKind == JsonValueKind.Object)
            ReadSamples(sm, proj, warnings);
        if (root.TryGetProperty("fluxSources", out var fx) && fx.ValueKind == JsonValueKind.Array)
            ReadFluxSources(fx, proj, warnings);
        foreach (int slot in fluxUserRefs)
            if (proj.GetUserFlux(slot) == null)
                warnings.Add($"A FLUXY layer uses user source U{slot}, but the project does not contain it; that layer plays only its sub oscillator.");
        return proj;
    }

    private static void ReadSamples(JsonElement sm, Project proj, List<string> warnings)
    {
        var unknown = new Dictionary<string, JsonElement>();
        foreach (var prop in sm.EnumerateObject())
        {
            int slot = SlotOfKey(prop.Name);
            if (slot == 0) { unknown[prop.Name] = prop.Value; continue; }
            var u = ReadSample(prop.Value, out string? problem);
            if (u == null) warnings.Add($"Sample slot {slot} could not be read ({problem}); the factory texture is used instead.");
            else proj.LoadUserSample(slot, u);
        }
        if (unknown.Count > 0)
        {
            using var ms = new MemoryStream();
            using (var w = new Utf8JsonWriter(ms)) { w.WriteStartObject(); foreach (var kv in unknown) { w.WritePropertyName(kv.Key); kv.Value.WriteTo(w); } w.WriteEndObject(); }
            proj.SamplesJson = Encoding.UTF8.GetString(ms.ToArray());
        }
    }

    private static void ReadFluxSources(JsonElement arr, Project proj, List<string> warnings)
    {
        foreach (var e in arr.EnumerateArray())
        {
            int slot = e.ValueKind == JsonValueKind.Object && e.TryGetProperty("slot", out var sl) && Num(sl, out double sn) ? (int)sn : 0;
            if (slot < 1 || slot > Sambient.Dsp.Flux.FluxBank.UserSlots) { warnings.Add("A FLUXY user source with an unknown slot was ignored."); continue; }
            var u = ReadFluxSource(e, out string? problem);
            if (u == null) warnings.Add($"FLUXY user source U{slot} could not be read ({problem}); the slot is empty.");
            else proj.LoadUserFlux(slot, u);
        }
    }

    private static UserFluxSource? ReadFluxSource(JsonElement e, out string? problem)
    {
        problem = null;
        string name = e.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() ?? "" : "";
        if (!e.TryGetProperty("sampleRate", out var sr) || !Num(sr, out double rate) || rate < 8000 || rate > 192000) { problem = "bad sample rate"; return null; }
        float root = e.TryGetProperty("root", out var rt) && Num(rt, out double rn) ? (float)rn : 60f;
        if (!e.TryGetProperty("data", out var d) || d.ValueKind != JsonValueKind.String) { problem = "no audio data"; return null; }
        byte[] bytes;
        try { bytes = d.GetBytesFromBase64(); }
        catch (FormatException) { problem = "damaged audio data"; return null; }
        int frames = bytes.Length / 2;
        if (frames < 1000) { problem = "too short"; return null; }
        if (frames > rate * 8 + 1) { problem = "too long"; return null; }
        var pcm = new short[frames];
        for (int i = 0; i < frames; i++) pcm[i] = System.Buffers.Binary.BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(i * 2));
        return new UserFluxSource(name, root, (int)rate, pcm);
    }

    /// <summary>Maximum frames accepted per stored sample (8 s at 48 kHz, tolerant: a bigger one is rejected rather than trusted).</summary>
    private const int MaxSampleFrames = 48000 * 8 + 1;

    private static UserSample? ReadSample(JsonElement e, out string? problem)
    {
        problem = null;
        if (e.ValueKind != JsonValueKind.Object) { problem = "not an object"; return null; }
        string name = e.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() ?? "" : "";
        if (!e.TryGetProperty("sampleRate", out var sr) || !Num(sr, out double rate) || rate < 1000 || rate > 384000) { problem = "bad sample rate"; return null; }
        int channels = e.TryGetProperty("channels", out var ch) && Num(ch, out double cn) ? (int)cn : 2;
        if (channels is not (1 or 2)) { problem = "bad channel count"; return null; }
        if (!e.TryGetProperty("pcm16", out var pcm) || pcm.ValueKind != JsonValueKind.String) { problem = "no audio data"; return null; }
        byte[] bytes;
        try { bytes = pcm.GetBytesFromBase64(); }
        catch (FormatException) { problem = "damaged audio data"; return null; }
        int frames = bytes.Length / (2 * channels);
        if (frames < 4) { problem = "too short"; return null; }
        if (frames > MaxSampleFrames) { problem = "too long"; return null; }
        var l = new short[frames];
        var r = channels == 2 ? new short[frames] : null;
        for (int i = 0; i < frames; i++)
        {
            if (channels == 1) l[i] = System.Buffers.Binary.BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(i * 2));
            else
            {
                l[i] = System.Buffers.Binary.BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(i * 4));
                r![i] = System.Buffers.Binary.BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(i * 4 + 2));
            }
        }
        return new UserSample(Sambient.Dsp.Noise.SampleNames.Normalize(name), (int)rate, l, r);
    }

    private static Sambient.Dsp.Effects.GrainParams ReadGrain(JsonElement e, Sambient.Dsp.Effects.GrainParams d)
    {
        float F(string n, float def) => e.TryGetProperty(n, out var v) && Num(v, out double x) ? (float)x : def;
        T En<T>(string n, T def) where T : struct, Enum
            => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String && Enum.TryParse<T>(v.GetString(), true, out var r) && Enum.IsDefined(r) ? r : def;
        bool fr = e.TryGetProperty("freeze", out var fv) && fv.ValueKind is JsonValueKind.True ? true : e.TryGetProperty("freeze", out var fv2) && fv2.ValueKind == JsonValueKind.False ? false : d.Freeze;
        return new Sambient.Dsp.Effects.GrainParams(F("sizeMs", d.SizeMs), F("density", d.Overlap), F("position", d.Position), F("warp", d.Warp),
            F("reverse", d.Reverse), F("spread", d.Spread), F("pitch", d.PitchSemis), F("pitchRand", d.PitchRand),
            En("pitchMode", d.PitchMode), En("shape", d.Shape), F("feedback", d.Feedback), fr).Clamped();
    }

    private static int CountArray(JsonElement root, string prop)
        => root.TryGetProperty(prop, out var a) && a.ValueKind == JsonValueKind.Array ? a.GetArrayLength() : 0;

    private static ProjectSettings ReadSettings(JsonElement e)
    {
        var s = new ProjectSettings();
        if (e.TryGetProperty("bpmMode", out var b))
        {
            if (b.ValueKind == JsonValueKind.String && Enum.TryParse<BpmMode>(b.GetString(), true, out var bm)) s = s with { BpmMode = bm };
            else if (Num(b, out double bn)) s = s with { BpmMode = bn >= 1 ? BpmMode.Global : BpmMode.Pattern };
        }
        if (e.TryGetProperty("resetReverb", out var r) && r.ValueKind is JsonValueKind.True or JsonValueKind.False) s = s with { ResetReverbOnChange = r.GetBoolean() };
        if (e.TryGetProperty("muteMode", out var m))
        {
            if (m.ValueKind == JsonValueKind.String && Enum.TryParse<MuteMode>(m.GetString(), true, out var mm)) s = s with { MuteMode = mm };
            else if (Num(m, out double mn)) s = s with { MuteMode = mn >= 1 ? MuteMode.Sequence : MuteMode.Sound };
        }
        if (e.TryGetProperty("metronomeVolume", out var mv) && Num(mv, out double mvn)) s = s with { MetronomeVolume = (int)mvn };
        if (e.TryGetProperty("preCount", out var pc) && Num(pc, out double pcn)) s = s with { PreCount = (int)pcn };
        if (e.TryGetProperty("masterTuneCents", out var mt) && Num(mt, out double mtn)) s = s with { MasterTuneCents = (float)mtn };
        return s.Normalized();
    }

    private static SongChain ReadChain(JsonElement e)
    {
        var c = new SongChain();
        if (e.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String) c.Name = n.GetString() ?? "Song";
        if (e.TryGetProperty("entries", out var es) && es.ValueKind == JsonValueKind.Array)
            foreach (var en in es.EnumerateArray())
            {
                if (en.ValueKind != JsonValueKind.Object) continue;
                if (en.TryGetProperty("bank", out var b) && Num(b, out double bn) && en.TryGetProperty("slot", out var sl) && Num(sl, out double sn))
                {
                    var slot = new ChainSlot((int)bn, (int)sn);
                    if (slot.IsValid) c.Entries.Add(slot);
                }
            }
        if (e.TryGetProperty("loop", out var lp) && lp.ValueKind is JsonValueKind.True or JsonValueKind.False) c.Loop = lp.GetBoolean();
        if (e.TryGetProperty("repeats", out var rp) && Num(rp, out double rn)) c.Repeats = (int)rn;
        if (e.TryGetProperty("relaxation", out var rx) && rx.ValueKind is JsonValueKind.True or JsonValueKind.False) c.Relaxation = rx.GetBoolean();
        if (e.TryGetProperty("fadeSeconds", out var fs) && Num(fs, out double fsn)) c.FadeSeconds = (int)fsn;
        if (e.TryGetProperty("fadeInSeconds", out var fi) && Num(fi, out double fin)) c.FadeInSeconds = (int)fin;
        return c.Normalized();
    }

    private static bool Num(JsonElement e, out double v)
    {
        v = 0;
        if (e.ValueKind == JsonValueKind.Number) return e.TryGetDouble(out v) && double.IsFinite(v);
        if (e.ValueKind == JsonValueKind.String) return double.TryParse(e.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && double.IsFinite(v);
        return false;
    }
}
